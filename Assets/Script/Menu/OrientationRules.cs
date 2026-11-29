using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using YARG.Menu.Settings;

namespace YARG.Menu
{
    /// <summary>
    /// YARG iOS port: which screens may turn to portrait. The main menu, the music library,
    /// difficulty select, loading and gameplay (with its pause menu) follow the phone; the
    /// settings and the other large menus stay landscape, turning the screen back if needed.
    /// </summary>
    public sealed class OrientationRules : MonoBehaviour
    {
        private static readonly HashSet<MenuManager.Menu> _portraitMenus = new()
        {
            MenuManager.Menu.None,
            MenuManager.Menu.MainMenu,
            MenuManager.Menu.MusicLibrary,
            MenuManager.Menu.DifficultySelect,
        };

        private bool? _portraitAllowed;
        private int _forceFrames;

#if (UNITY_IOS && !UNITY_EDITOR) || YARG_MOBILE_UI
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("[Orientation Rules]");
            DontDestroyOnLoad(go);
            go.AddComponent<OrientationRules>();
        }
#endif

        /// <summary>Whether the screen showing now may be portrait.</summary>
        public static bool PortraitAllowed
        {
            get
            {
                var settings = SettingsMenu.Instance;
                if (settings != null && settings.gameObject.activeInHierarchy)
                {
                    return false;
                }

                string scene = SceneManager.GetActiveScene().name;
                if (scene.Contains("Calibration") || scene.Contains("CharacterSelect"))
                {
                    return false;
                }

                var menus = MenuManager.Instance;
                if (menus != null && menus.isActiveAndEnabled)
                {
                    return _portraitMenus.Contains(menus.CurrentMenu);
                }

                // Loading and gameplay.
                return true;
            }
        }

        private void LateUpdate()
        {
            bool allowed = PortraitAllowed;
            if (allowed != _portraitAllowed)
            {
                _portraitAllowed = allowed;
                Screen.autorotateToPortrait = allowed;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;

                if (!allowed && Screen.height > Screen.width)
                {
                    // Turn the screen now, then let it follow the phone between the two landscapes.
                    Screen.orientation = ScreenOrientation.LandscapeLeft;
                    _forceFrames = 10;
                    return;
                }
                Screen.orientation = ScreenOrientation.AutoRotation;
            }

            if (_forceFrames > 0 && --_forceFrames == 0)
            {
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
        }
    }
}
