using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace YARG.Editor.IosPort
{
    /// <summary>
    /// YARG iOS port: previewing the touch layout in Unity's Device Simulator.
    /// <para>
    /// "YARG iOS > Preview in iPhone Simulator" switches the Game view to the simulator and
    /// enters Play mode. A command file (<c>../preview/cmd.txt</c> beside the project, one
    /// command per line) lets the editor be driven without a keyboard; the results go to
    /// <c>../preview/result.txt</c>. Commands:
    /// refresh, play, stop, devices, device &lt;name part&gt;, rotate &lt;0|90|180|270&gt;,
    /// tap &lt;x&gt; &lt;y&gt; (game pixels, from the top left), dump &lt;type name&gt;.
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    public static class IosPreview
    {
        private static readonly string Folder =
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "preview"));
        private static readonly string CommandFile = Path.Combine(Folder, "cmd.txt");
        private static readonly string ResultFile = Path.Combine(Folder, "result.txt");

        private static double _nextPoll;

        static IosPreview()
        {
            EditorApplication.update += Poll;
        }

        [MenuItem("YARG iOS/Preview in iPhone Simulator")]
        public static void Preview()
        {
            PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.SimulatorView);
            EditorApplication.EnterPlaymode();
        }

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _nextPoll)
            {
                return;
            }
            _nextPoll = EditorApplication.timeSinceStartup + 0.5;

            if (!File.Exists(CommandFile))
            {
                return;
            }

            string[] lines;
            try
            {
                lines = File.ReadAllLines(CommandFile);
                File.Delete(CommandFile);
            }
            catch (IOException)
            {
                return; // Still being written.
            }

            var result = new StringBuilder();
            foreach (var line in lines.Select(l => l.Trim()).Where(l => l.Length > 0))
            {
                try
                {
                    result.AppendLine("> " + line).AppendLine(Run(line));
                }
                catch (Exception e)
                {
                    result.AppendLine("> " + line).AppendLine("ERROR " + e);
                }
            }
            File.WriteAllText(ResultFile, result.ToString());
        }

        private static string Run(string line)
        {
            var parts = line.Split(new[] { ' ' }, 2);
            string arg = parts.Length > 1 ? parts[1].Trim() : "";
            switch (parts[0].ToLowerInvariant())
            {
                case "refresh":
                    AssetDatabase.Refresh();
                    return "refreshed";
                case "play":
                    Preview();
                    return "entering play mode";
                case "stop":
                    EditorApplication.ExitPlaymode();
                    return "leaving play mode";
                case "devices":
                    return string.Join("\n", SimulatorDevices().Select((d, i) => $"{i}: {d}"));
                case "device":
                    return SelectDevice(arg);
                case "rotate":
                    return Rotate(int.Parse(arg));
                case "tap":
                    var xy = arg.Split(' ').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    return Tap(xy[0], xy[1]);
                case "drag":
                    var d = arg.Split(' ').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                    return Drag(d[0], d[1], d[2], d[3]);
                case "inputs":
                    return string.Join(Environment.NewLine, UnityEngine.InputSystem.InputSystem.devices.Select(dev =>
                        $"{dev.displayName} [{dev.layout}] native={dev.native} enabled={dev.enabled} id={dev.deviceId}"));
                case "comps":
                    return Components(arg);
                case "geometry":
                    YARG.Input.Touch.TouchTapLanes.LogGeometry = true;
                    return "will log on the next touch";
                case "touchbot":
                    if (arg == "on" || arg == "off" || arg == "sweep" || arg == "sloppy" || arg == "sloppysweep" || arg == "chords" || arg == "holdall" || arg == "holdgreen" || arg == "human" || arg == "sloppyhuman" || arg == "swipehuman" || arg == "lazyhuman")
                    {
                        YARG.Input.Touch.TouchTapLanes.TestBotLazy = arg == "lazyhuman";
                        YARG.Input.Touch.TouchTapLanes.TestBotSwipe = arg == "swipehuman";
                        YARG.Input.Touch.TouchTapLanes.TestBotHuman = arg.EndsWith("human");
                        YARG.Input.Touch.TouchTapLanes.TestBotHold = arg == "holdall" ? 2 : arg == "holdgreen" ? 1 : 0;
                        YARG.Input.Touch.TouchTapLanes.TestBotChords = arg == "chords";
                        YARG.Input.Touch.TouchTapLanes.TestBotSweep = arg.EndsWith("sweep");
                        YARG.Input.Touch.TouchTapLanes.TestBotSloppy = arg.StartsWith("sloppy");
                        YARG.Input.Touch.TouchTapLanes.TestBotOn = arg != "off";
                        YARG.Input.Touch.TouchTapLanes.Injected.Clear();
                    }
                    return YARG.Input.Touch.TouchTapLanes.TestBotOn + ": " + YARG.Input.Touch.TouchTapLanes.TestBotStatus;
                case "set":
                    return SetSetting(arg);
                case "fingers":
                    return Fingers(arg);
                case "log":
                    return LogTail(arg);
                case "dump":
                    return Dump(arg);
                case "find":
                    return Find(arg);
                case "touch":
                    return Touch(arg);
                case "android" when !Application.isPlaying:
                    // Runs the build right here (a delayCall waits for the editor window to be
                    // focused). The result is written once the build is done.
                    try
                    {
                        var report = YARG.Editor.AndroidPort.AndroidPortBuild.BuildApk();
                        return $"Android build {report.summary.result}: {report.summary.totalErrors} errors";
                    }
                    catch (Exception e)
                    {
                        return "Android build failed: " + e.Message;
                    }
                case "android":
                    // Builds the APK after this command returns (the build switches the editor
                    // to Android and takes a while).
                    EditorApplication.delayCall += () =>
                    {
                        if (Application.isPlaying)
                        {
                            EditorApplication.ExitPlaymode();
                        }
                        EditorApplication.delayCall += () =>
                        {
                            try
                            {
                                YARG.Editor.AndroidPort.AndroidPortBuild.BuildApk();
                            }
                            catch (Exception e)
                            {
                                Debug.LogError("[Android port] Build failed: " + e);
                            }
                        };
                    };
                    return "building the Android APK";
                case "editorname":
                    YARG.Editor.AndroidPort.AndroidPortBuild.RestoreEditorName();
                    return "product name: " + PlayerSettings.productName;
                case "playsong":
                {
                    // Opens difficulty select for the first song whose name contains the text
                    // (prefers the one with a guitar part and the most notes... the first match).
                    if (!Application.isPlaying || YARG.Menu.MenuManager.Instance == null)
                    {
                        return "no menus";
                    }
                    var song = YARG.Song.SongContainer.Titles.Values.SelectMany(list => list)
                        .FirstOrDefault(e => e.Name.Original.IndexOf(arg, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (song == null)
                    {
                        return "no song named " + arg;
                    }
                    YARG.GlobalVariables.State.SetPlaybackSong(song);
                    YARG.Menu.MenuManager.Instance.PushMenu(YARG.Menu.MenuManager.Menu.DifficultySelect);
                    return $"opened {song.Name.Original} - {song.Artist.Original}";
                }
                case "current":
                    return Application.isPlaying && YARG.Menu.MenuManager.Instance != null
                        ? YARG.Menu.MenuManager.Instance.CurrentMenu.ToString() : "no menus";
                case "menu":
                    // Opens a menu directly: a MenuManager.Menu name, or "Settings" / "Back".
                    if (!Application.isPlaying || YARG.Menu.MenuManager.Instance == null)
                    {
                        return "no menus";
                    }
                    if (arg.Equals("Settings", StringComparison.OrdinalIgnoreCase))
                    {
                        YARG.Menu.Settings.SettingsMenu.Instance.gameObject.SetActive(true);
                        return "settings opened";
                    }
                    if (arg.Equals("Back", StringComparison.OrdinalIgnoreCase))
                    {
                        if (YARG.Menu.Settings.SettingsMenu.Instance.gameObject.activeSelf)
                        {
                            YARG.Menu.Settings.SettingsMenu.Instance.gameObject.SetActive(false);
                            return "settings closed";
                        }
                        YARG.Menu.MenuManager.Instance.PopMenu();
                        return "popped to " + YARG.Menu.MenuManager.Instance.CurrentMenu;
                    }
                    if (!Enum.TryParse<YARG.Menu.MenuManager.Menu>(arg, true, out var menu))
                    {
                        return "menus: " + string.Join(", ", Enum.GetNames(typeof(YARG.Menu.MenuManager.Menu)));
                    }
                    YARG.Menu.MenuManager.Instance.PushMenu(menu);
                    return "opened " + menu;
                case "tmp":
                    return string.Join("\n", Resources.FindObjectsOfTypeAll<TMPro.TMP_Text>()
                        .Where(t => t.gameObject.scene.IsValid() && t.name.IndexOf(arg, StringComparison.OrdinalIgnoreCase) >= 0)
                        .Select(t => $"{GetPath(t.transform)}: text='{t.text}' size={t.fontSize} auto={t.enableAutoSizing} " +
                            $"min={t.fontSizeMin} max={t.fontSizeMax} wrap={t.textWrappingMode} rect={t.rectTransform.rect.size} " +
                            $"bounds={t.textBounds.size}"));
                case "objects":
                    return Objects(arg);
                case "canvases":
                    return Canvases();
                case "addsongs":
                    return AddSongs(arg);
                default:
                    return "unknown command";
            }
        }

        // ---- Device Simulator (internal API, reached by reflection) ----

        private static EditorWindow SimulatorWindow()
        {
            return Resources.FindObjectsOfTypeAll<EditorWindow>()
                .FirstOrDefault(w => w.GetType().Name.Contains("Simulator"));
        }

        /// <summary>Every object reachable from the simulator window, for finding its state.</summary>
        private static IEnumerable<object> Walk(object root, int depth = 4)
        {
            var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            var queue = new Queue<(object, int)>();
            queue.Enqueue((root, 0));
            while (queue.Count > 0)
            {
                var (obj, d) = queue.Dequeue();
                if (obj == null || !seen.Add(obj))
                {
                    continue;
                }
                yield return obj;
                if (d >= depth)
                {
                    continue;
                }
                foreach (var field in obj.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var type = field.FieldType;
                    if (type.IsPrimitive || type == typeof(string) || type.IsEnum || type.IsPointer)
                    {
                        continue;
                    }
                    object value;
                    try
                    {
                        value = field.GetValue(obj);
                    }
                    catch
                    {
                        continue;
                    }
                    if (value is UnityEngine.Object uo && uo is not ScriptableObject && uo is not EditorWindow)
                    {
                        continue;
                    }
                    if (value is IEnumerable enumerable && value is not string)
                    {
                        continue;
                    }
                    queue.Enqueue((value, d + 1));
                }
            }
        }

        private static object FindWithMember(string member)
        {
            var window = SimulatorWindow();
            return window == null ? null : Walk(window).FirstOrDefault(o =>
                o.GetType().GetMember(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Length > 0);
        }

        private static List<string> SimulatorDevices()
        {
            var owner = FindWithMember("m_Devices");
            if (owner == null)
            {
                return new List<string> { "(simulator not found: run 'play' first)" };
            }
            var devices = (IEnumerable) owner.GetType()
                .GetField("m_Devices", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .GetValue(owner);
            var names = new List<string>();
            foreach (var device in devices)
            {
                names.Add(device.ToString());
            }
            return names;
        }

        private static string SelectDevice(string namePart)
        {
            var owner = FindWithMember("m_Devices");
            if (owner == null)
            {
                return "simulator not found";
            }
            var type = owner.GetType();
            var devices = ((IEnumerable) type.GetField("m_Devices", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .GetValue(owner)).Cast<object>().ToList();
            int index = devices.FindIndex(d => d.ToString().IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0);
            if (index < 0)
            {
                return "no device matches; devices:\n" + string.Join("\n", devices);
            }

            var indexProperty = type.GetProperty("deviceIndex", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (indexProperty != null && indexProperty.CanWrite)
            {
                indexProperty.SetValue(owner, index);
                SimulatorWindow()?.Repaint();
                return $"selected {devices[index]}";
            }

            // Otherwise a method that takes the index (the device list menu's callback).
            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                var ps = method.GetParameters();
                if (ps.Length == 1 && ps[0].ParameterType == typeof(int) &&
                    method.Name.IndexOf("Device", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    method.Name.IndexOf("Select", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    ps.Length == 1 && ps[0].ParameterType == typeof(int) && method.Name.Contains("OnDevice"))
                {
                    method.Invoke(owner, new object[] { index });
                    return $"selected {devices[index]} via {method.Name}";
                }
            }
            return "no selection method found on " + type.FullName + "\n" + Dump(type.Name);
        }

        private static string Rotate(int degrees)
        {
            var window = SimulatorWindow();
            if (window == null)
            {
                return "simulator not found";
            }
            foreach (var obj in Walk(window))
            {
                // The simulator's toolbar keeps the rotation on its UserInterfaceController.
                var property = obj.GetType().Name == "UserInterfaceController"
                    ? obj.GetType().GetProperty("Rotation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    : null;
                if (property != null && property.CanWrite)
                {
                    property.SetValue(obj, degrees);
                    window.Repaint();
                    return $"rotated to {degrees} on {obj.GetType().Name}";
                }
            }
            return "no rotation property found";
        }

        private static string Dump(string typeName)
        {
            var window = SimulatorWindow();
            var sb = new StringBuilder();
            if (window == null)
            {
                return "simulator not found";
            }
            foreach (var obj in Walk(window))
            {
                var type = obj.GetType();
                if (typeName.Length > 0 && type.Name.IndexOf(typeName, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }
                sb.AppendLine("== " + type.FullName);
                const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                foreach (var f in type.GetFields(all))
                {
                    object v;
                    try { v = f.GetValue(obj); } catch { v = "?"; }
                    sb.AppendLine($"  field {f.FieldType.Name} {f.Name} = {v}");
                }
                foreach (var p in type.GetProperties(all))
                {
                    sb.AppendLine($"  prop {p.PropertyType.Name} {p.Name} {(p.CanWrite ? "rw" : "r")}");
                }
                foreach (var m in type.GetMethods(all | BindingFlags.DeclaredOnly))
                {
                    sb.AppendLine($"  method {m.Name}({string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name))})");
                }
            }
            return sb.ToString();
        }

        // ---- Songs ----

        /// <summary>Adds a song folder (if new), saves the settings and rescans, like Scan Songs.</summary>
        private static string AddSongs(string folder)
        {
            if (!Application.isPlaying)
            {
                return "not playing";
            }
            var folders = YARG.Settings.SettingsManager.Settings.SongFolders;
            if (!folders.Contains(folder))
            {
                folders.Add(folder);
                YARG.Settings.SettingsManager.SaveSettings();
            }
            Rescan();
            return "scanning " + string.Join(", ", folders);
        }

        private static async void Rescan()
        {
            using var context = new YARG.LoadingContext();
            await YARG.Song.SongContainer.RunRefresh(false, context);
            UnityEngine.Debug.Log($"[iOS preview] Scan done: {YARG.Song.SongContainer.Count} songs");
        }

        // ---- Inspecting the UI ----

        private static string Describe(RectTransform r)
        {
            var canvas = r.GetComponent<Canvas>();
            return $"{GetPath(r)} active={r.gameObject.activeInHierarchy} aMin={r.anchorMin} aMax={r.anchorMax} " +
                $"pos={r.anchoredPosition} size={r.sizeDelta} rect={r.rect.size}" +
                (canvas ? $" CANVAS mode={canvas.renderMode} root={canvas.isRootCanvas}" : "");
        }

        private static string Find(string namePart)
        {
            var sb = new StringBuilder();
            foreach (var r in Resources.FindObjectsOfTypeAll<RectTransform>())
            {
                if (r.gameObject.scene.IsValid() && r.name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    sb.AppendLine(Describe(r));
                    for (var p = r.parent as RectTransform; p != null; p = p.parent as RectTransform)
                    {
                        sb.AppendLine("   ^ " + Describe(p));
                    }
                }
            }
            return sb.Length == 0 ? "nothing named " + namePart : sb.ToString();
        }

        /// <summary>Presses the simulated touchscreen for a fifth of a second (a real finger, as far as the game is concerned).</summary>
        private static string Touch(string arg)
        {
            var xy = arg.Split(' ').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var screen = UnityEngine.InputSystem.Touchscreen.current;
            if (!Application.isPlaying || screen == null)
            {
                return "no touchscreen";
            }
            var position = new Vector2(xy[0], Screen.height - xy[1]);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(screen, new UnityEngine.InputSystem.LowLevel.TouchState
            {
                touchId = 77, phase = UnityEngine.InputSystem.TouchPhase.Began, position = position,
            });
            double release = EditorApplication.timeSinceStartup + 0.2;
            void Release()
            {
                if (EditorApplication.timeSinceStartup < release)
                {
                    return;
                }
                EditorApplication.update -= Release;
                if (screen.added)
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(screen, new UnityEngine.InputSystem.LowLevel.TouchState
                    {
                        touchId = 77, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = position,
                    });
                }
            }
            EditorApplication.update += Release;
            return $"touching {screen.displayName} at {position}";
        }

        private static string Objects(string namePart)
        {
            var sb = new StringBuilder();
            foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (!t.gameObject.scene.IsValid() || t is RectTransform ||
                    t.name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }
                var r = t.GetComponent<Renderer>();
                sb.AppendLine($"{GetPath(t)} active={t.gameObject.activeInHierarchy} layer={LayerMask.LayerToName(t.gameObject.layer)} " +
                    $"pos={t.position} scale={t.lossyScale} rot={t.rotation.eulerAngles}" +
                    (r ? $" renderer={r.enabled} bounds={r.bounds.center}/{r.bounds.size} mat={(r.sharedMaterial ? r.sharedMaterial.shader.name : "none")}" : ""));
            }
            return sb.Length == 0 ? "nothing named " + namePart : sb.ToString();
        }

        private static string Components(string namePart)
        {
            var sb = new StringBuilder();
            foreach (var r in Resources.FindObjectsOfTypeAll<RectTransform>())
            {
                if (r.gameObject.scene.IsValid() && r.name.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    sb.AppendLine(GetPath(r) + ": " + string.Join(", ", r.GetComponents<Component>().Select(c =>
                        c is UnityEngine.UI.Graphic g ? $"{c.GetType().Name}(a={g.color.a:0.00})" : c.GetType().Name)));
                    foreach (Transform child in r)
                    {
                        sb.AppendLine("   - " + child.name + ": " + string.Join(", ", child.GetComponents<Component>().Select(c =>
                            c is UnityEngine.UI.Graphic g ? $"{c.GetType().Name}(a={g.color.a:0.00})" : c.GetType().Name)) +
                            (child is RectTransform cr ? $" aMin={cr.anchorMin} aMax={cr.anchorMax}" : ""));
                    }
                }
            }
            return sb.ToString();
        }

        private static string Canvases()
        {
            var sb = new StringBuilder($"Screen {Screen.width}x{Screen.height} safeArea {Screen.safeArea}" + Environment.NewLine);
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas)
                {
                    continue;
                }
                var scaler = c.GetComponent<UnityEngine.UI.CanvasScaler>();
                sb.AppendLine($"{GetPath(c.transform)} mode={c.renderMode} active={c.gameObject.activeInHierarchy} " +
                    $"scaler={(scaler ? scaler.uiScaleMode + " ref=" + scaler.referenceResolution : "none")}");
                foreach (Transform child in c.transform)
                {
                    if (child is RectTransform r)
                    {
                        sb.AppendLine("   - " + Describe(r));
                    }
                }
            }
            sb.AppendLine("layout object: " + (GameObject.Find("[iOS Menu Layout]") != null));
            return sb.ToString();
        }

        // ---- Taps ----

        /// <summary>Clicks the UI element at a point given in game pixels from the top left.</summary>
        private static string Tap(float x, float y)
        {
            if (!Application.isPlaying || EventSystem.current == null)
            {
                return "not playing";
            }

            var data = new PointerEventData(EventSystem.current)
            {
                position = new Vector2(x, Screen.height - y),
                button = PointerEventData.InputButton.Left,
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0)
            {
                return $"nothing at {x},{y} (screen {Screen.width}x{Screen.height})";
            }

            var target = hits[0].gameObject;
            data.pointerCurrentRaycast = hits[0];
            data.pointerPressRaycast = hits[0];
            var down = ExecuteEvents.ExecuteHierarchy(target, data, ExecuteEvents.pointerDownHandler);
            data.pointerPress = down ?? ExecuteEvents.GetEventHandler<IPointerClickHandler>(target);
            data.rawPointerPress = target;
            ExecuteEvents.Execute(data.pointerPress, data, ExecuteEvents.pointerUpHandler);
            var click = ExecuteEvents.GetEventHandler<IPointerClickHandler>(target);
            if (click != null)
            {
                ExecuteEvents.Execute(click, data, ExecuteEvents.pointerClickHandler);
            }
            return $"tapped {GetPath(target.transform)} (down: {(down ? down.name : "-")}, click: {(click ? click.name : "-")})";
        }

        /// <summary>Drags from one point to another (game pixels from the top left), in steps.</summary>
        private static string Drag(float x0, float y0, float x1, float y1)
        {
            if (!Application.isPlaying || EventSystem.current == null)
            {
                return "not playing";
            }
            var data = new PointerEventData(EventSystem.current)
            {
                position = new Vector2(x0, Screen.height - y0),
                pressPosition = new Vector2(x0, Screen.height - y0),
                button = PointerEventData.InputButton.Left,
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (hits.Count == 0)
            {
                return "nothing to drag";
            }
            var target = hits[0].gameObject;
            data.pointerPressRaycast = hits[0];
            var handler = ExecuteEvents.GetEventHandler<IDragHandler>(target);
            if (handler == null)
            {
                return $"no drag handler above {GetPath(target.transform)}";
            }
            ExecuteEvents.Execute(handler, data, ExecuteEvents.initializePotentialDrag);
            ExecuteEvents.Execute(handler, data, ExecuteEvents.beginDragHandler);
            const int steps = 10;
            for (int i = 1; i <= steps; i++)
            {
                var next = new Vector2(Mathf.Lerp(x0, x1, i / (float) steps), Screen.height - Mathf.Lerp(y0, y1, i / (float) steps));
                data.delta = next - data.position;
                data.position = next;
                ExecuteEvents.Execute(handler, data, ExecuteEvents.dragHandler);
            }
            ExecuteEvents.Execute(handler, data, ExecuteEvents.endDragHandler);
            return $"dragged {GetPath(handler.transform)}";
        }

        /// <summary>"set Name value": changes a setting (toggle, slider...) and saves.</summary>
        private static string SetSetting(string arg)
        {
            var parts = arg.Split(' ');
            var settings = YARG.Settings.SettingsManager.Settings;
            var property = settings.GetType().GetProperty(parts[0]);
            if (property == null)
            {
                return "no setting " + parts[0];
            }
            var setting = property.GetValue(settings);
            var valueProperty = setting.GetType().GetProperty("Value");
            object value = Convert.ChangeType(parts[1], valueProperty.PropertyType, System.Globalization.CultureInfo.InvariantCulture);
            valueProperty.SetValue(setting, value);
            YARG.Settings.SettingsManager.SaveSettings();
            return $"{parts[0]} = {valueProperty.GetValue(setting)}";
        }

        /// <summary>"fingers x,y x,y ..." (game pixels from the top left); no points lifts them all.</summary>
        private static string Fingers(string arg)
        {
            var fingers = YARG.Input.Touch.TouchTapLanes.Injected;
            fingers.Clear();
            int id = 1000;
            foreach (var point in arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var xy = point.Split(',').Select(v => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                fingers[id++] = new Vector2(xy[0], Screen.height - xy[1]);
            }
            return $"{fingers.Count} test finger(s) down";
        }

        /// <summary>The last log lines containing a text.</summary>
        private static string LogTail(string contains)
        {
            string path = Path.Combine(Folder, "..", "unity-editor.log");
            var lines = new List<string>();
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            {
                stream.Seek(Math.Max(0, stream.Length - 400000), SeekOrigin.Begin);
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Contains(contains))
                    {
                        lines.Add(line);
                    }
                }
            }
            return string.Join(Environment.NewLine, lines.Skip(Math.Max(0, lines.Count - 15)));
        }

        private static string GetPath(Transform t)
        {
            return t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;
        }

        private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
        {
            public static readonly ReferenceEqualityComparer Instance = new();
            public new bool Equals(object a, object b) => ReferenceEquals(a, b);
            public int GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }
    }
}
