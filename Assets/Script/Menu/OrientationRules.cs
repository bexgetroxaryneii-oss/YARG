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
    /// A song stays in the orientation it started in until it is left.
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

        private enum Mode
        {
            Any,       // Follows the phone, portrait included.
            Landscape, // Either landscape.
            Portrait,  // Held in portrait.
        }

        private Mode? _mode;
        private bool? _songInPortrait;

        /// <summary>A song is being played (from loading it to leaving its scene).</summary>
        private static bool InSong => GlobalVariables.Instance != null && GlobalVariables.Instance.CurrentScene == SceneIndex.Gameplay;

        private void LateUpdate()
        {
            // A song keeps the orientation it started in until it is left.
            Mode mode;
            if (InSong)
            {
                _songInPortrait ??= Screen.height > Screen.width;
                mode = _songInPortrait.Value ? Mode.Portrait : Mode.Landscape;
            }
            else
            {
                _songInPortrait = null;
                mode = PortraitAllowed ? Mode.Any : Mode.Landscape;
            }

            if (mode != _mode)
            {
                _mode = mode;
                _forceFrames = 0;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToPortrait = mode != Mode.Landscape;
                Screen.autorotateToLandscapeLeft = mode != Mode.Portrait;
                Screen.autorotateToLandscapeRight = mode != Mode.Portrait;

                if (mode == Mode.Portrait)
                {
                    Screen.orientation = ScreenOrientation.Portrait;
                    return;
                }
                if (mode == Mode.Landscape && Screen.height > Screen.width)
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
