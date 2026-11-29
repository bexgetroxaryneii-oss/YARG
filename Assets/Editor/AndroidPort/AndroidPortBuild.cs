using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace YARG.Editor.AndroidPort
{
    /// <summary>
    /// YARG Android port: builds YARG-Mobile.apk (arm64, Android 8+). Run
    /// android-port/build-natives.sh first (BASS, yarg_audio, STB, SQLite and the MIDI
    /// switch-off). Signed with Unity's debug key, for sideloading.
    /// Made by Claude Strife - X.
    /// </summary>
    public static class AndroidPortBuild
    {
        public const string PACKAGE_ID = "com.claudestrife.yargmobile";
        public const string BASE_VERSION = "0.15";
        public const string OUTPUT = "build/Android/YARG-Mobile.apk";
        private const string NATIVE_FOLDER = "Assets/Plugins/Android/libs/arm64-v8a";

        [MenuItem("YARG/Android Port/Build APK")]
        public static void Build()
        {
            var report = BuildApk();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }

        public static BuildReport BuildApk()
        {
            if (!Directory.Exists(NATIVE_FOLDER) || !File.Exists(Path.Combine(NATIVE_FOLDER, "libbass.so")))
            {
                throw new BuildFailedException("Android native libraries are missing: run android-port/build-natives.sh");
            }

            ConfigureTools();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }

            var target = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(target, PACKAGE_ID);
            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            // Android 14. "Highest installed" can pick a preview platform (android-37.0) whose version
            // this Unity's Gradle tools cannot read.
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions) 34;
            PlayerSettings.Android.forceInternetPermission = true; // The Wi-Fi Remote.
            PlayerSettings.Android.renderOutsideSafeArea = true;   // Edge to edge; the UI keeps to the safe area.
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.productName = "YARG Mobile";

            string defines = PlayerSettings.GetScriptingDefineSymbols(target);
            foreach (string define in new[] { "ENABLE_JSON_CATALOG", "ZSTRING_TEXTMESHPRO_SUPPORT" })
            {
                if (!defines.Split(';').Contains(define))
                {
                    defines = string.IsNullOrEmpty(defines) ? define : defines + ";" + define;
                }
            }
            PlayerSettings.SetScriptingDefineSymbols(target, defines);

            // Landscape and portrait; OrientationRules keeps the large menus landscape.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Version: "0.15 (Build N)", N from YARG_ANDROID_BUILD_NUMBER or counted up locally.
            // (bundleVersion is shared with iOS, which needs a plain number: put back afterwards.)
            int build = NextBuildNumber();
            string sharedVersion = PlayerSettings.bundleVersion;
            PlayerSettings.Android.bundleVersionCode = build;
            PlayerSettings.bundleVersion = $"{BASE_VERSION} (Build {build})";

            SetUpNativePlugins();
            ExcludeDesktopNativePlugins();
            EditorUserBuildSettings.buildAppBundle = false;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(OUTPUT)!);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OUTPUT,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };

            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                PlayerSettings.bundleVersion = sharedVersion;
                RestoreEditorName();
            }
            Debug.Log($"[Android port] Build {build} {report.summary.result}: {report.summary.totalErrors} errors, " +
                $"{report.summary.totalSize / (1024 * 1024)} MB -> {OUTPUT}");
            return report;
        }

        /// <summary>
        /// The product name picks the editor's data folder (AppData/LocalLow/YARC/&lt;name&gt;), so
        /// after a build it goes back to the project's own "YARG" (the apps are "YARG Mobile").
        /// </summary>
        public static void RestoreEditorName()
        {
            PlayerSettings.productName = EDITOR_PRODUCT_NAME;
        }

        private const string EDITOR_PRODUCT_NAME = "YARG";

        /// <summary>
        /// Points Unity at an Android SDK, NDK and JDK when its own are not installed: those
        /// that came with another Unity on this computer (Preferences > External Tools).
        /// </summary>
        public static void ConfigureTools()
        {
            var settings = Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
            if (settings == null)
            {
                throw new BuildFailedException("Unity's Android Build Support is not installed for this editor");
            }

            string own = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            const string hubEditors = @"C:\Program Files\Unity\Hub\Editor";
            string donor = !Directory.Exists(hubEditors) ? null : Directory.GetDirectories(hubEditors)
                .SelectMany(version => new[]
                {
                    Path.Combine(version, "Editor", "Data", "PlaybackEngines", "AndroidPlayer"),
                    Path.Combine(version, "Editor", "Editor", "Data", "PlaybackEngines", "AndroidPlayer"),
                })
                .FirstOrDefault(path => Directory.Exists(Path.Combine(path, "NDK")) && Directory.Exists(Path.Combine(path, "SDK")));

            void Use(string property, string folder)
            {
                var info = settings.GetProperty(property, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                string current = info?.GetValue(null) as string;
                if (info == null || (!string.IsNullOrEmpty(current) && Directory.Exists(current)))
                {
                    return;
                }
                string mine = Path.Combine(own, folder);
                string path = Directory.Exists(mine) ? mine : donor != null ? Path.Combine(donor, folder) : null;
                if (path != null && Directory.Exists(path))
                {
                    info.SetValue(null, path);
                    Debug.Log($"[Android port] {property} = {path}");
                }
            }

            Use("sdkRootPath", "SDK");
            Use("ndkRootPath", "NDK");
            Use("jdkRootPath", "OpenJDK");
        }

        private static int NextBuildNumber()
        {
            string fromEnv = Environment.GetEnvironmentVariable("YARG_ANDROID_BUILD_NUMBER");
            if (int.TryParse(fromEnv, out int number) && number > 0)
            {
                return number;
            }
            const string counter = "android-port/.work/build-number.txt";
            int last = File.Exists(counter) && int.TryParse(File.ReadAllText(counter).Trim(), out int read) ? read : 0;
            Directory.CreateDirectory(Path.GetDirectoryName(counter)!);
            File.WriteAllText(counter, (last + 1).ToString());
            return last + 1;
        }

        /// <summary>The Android libraries: Android, arm64 only.</summary>
        private static void SetUpNativePlugins()
        {
            AssetDatabase.Refresh();
            foreach (string path in Directory.GetFiles(NATIVE_FOLDER, "*.so"))
            {
                string asset = path.Replace('\\', '/');
                if (AssetImporter.GetAtPath(asset) is not PluginImporter importer)
                {
                    continue;
                }
                importer.SetCompatibleWithAnyPlatform(false);
                importer.SetCompatibleWithEditor(false);
                importer.SetCompatibleWithPlatform(BuildTarget.Android, true);
                importer.SetPlatformData(BuildTarget.Android, "CPU", "ARM64");
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// Desktop native plugins (Linux .so, macOS .dylib/.bundle, Windows .dll) set to
        /// "Any Platform" would otherwise be packed into the APK. Turn Android off for every
        /// native plugin outside an "Android" folder. Managed assemblies are left alone.
        /// </summary>
        private static void ExcludeDesktopNativePlugins()
        {
            int changed = 0;
            foreach (var importer in PluginImporter.GetAllImporters())
            {
                string path = importer.assetPath;
                if (!importer.isNativePlugin || !path.StartsWith("Assets/") ||
                    path.Split('/').Any(part => part.Equals("Android", StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                bool any = importer.GetCompatibleWithAnyPlatform();
                if (any ? importer.GetExcludeFromAnyPlatform(BuildTarget.Android)
                        : !importer.GetCompatibleWithPlatform(BuildTarget.Android))
                {
                    continue;
                }

                if (any)
                {
                    importer.SetExcludeFromAnyPlatform(BuildTarget.Android, true);
                }
                importer.SetCompatibleWithPlatform(BuildTarget.Android, false);
                importer.SaveAndReimport();
                changed++;
                Debug.Log($"[Android port] Excluded desktop plugin from Android: {path}");
            }
            Debug.Log($"[Android port] Excluded {changed} desktop native plugins from Android");
        }
    }
}
