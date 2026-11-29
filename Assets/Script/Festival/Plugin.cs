using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YARG.Core.Logging;

namespace ClaudeStrife.FestivalSkin
{
    /// <summary>
    /// The Festival Skin mod by Claude Strife - X, built into the YARG iOS port. The mod ran as a
    /// BepInEx plugin; here its settings follow Settings > Graphics > Festival Theme, and the
    /// hooks it patched in with Harmony are direct calls in YARG (see the *Patches classes).
    /// </summary>
    internal static class Plugin
    {
        /// <summary>A read-only stand-in for a BepInEx config entry.</summary>
        internal sealed class Cfg<T>
        {
            private readonly Func<T> _get;
            public Cfg(Func<T> get) => _get = get;
            public T Value => _get();
        }

        internal sealed class Logger
        {
            public void LogInfo(object message) => YargLogger.LogInfo("[Festival Skin] " + message);
            public void LogWarning(object message) => YargLogger.LogWarning("[Festival Skin] " + message);
        }

        internal static readonly Cfg<bool> Enabled = new(() => YARG.Menu.FestivalTheme.On);
        internal static readonly Cfg<bool> HudOn = new(() => true);
        internal static readonly Cfg<bool> PadRules = new(() => true);
        internal static readonly Cfg<bool> OverdriveAnytime = new(() => true);
        internal static readonly Cfg<bool> Names = new(() => true);
        internal static readonly Cfg<bool> PadDifficulty = new(() => true);
        internal static readonly Cfg<bool> StageOn = new(() => true);
        internal static readonly Cfg<float> StageBrightness = new(() => 0.7f);
        internal static readonly Cfg<bool> StageOverSongBackgrounds = new(() => true);
        internal static readonly Cfg<bool> LogosOn = new(() => true);
        internal static readonly Cfg<float> GoldStarEase = new(() => 0.6f);
        internal static readonly Cfg<bool> MenuThemeOn = new(() => true);

        internal static readonly HashSet<SkinPart> Parts = new();
        internal static readonly Logger Log = new();

        /// <summary>Runs the stage and HUD, and re-applies every skin part when the theme is switched.</summary>
        private sealed class Runner : MonoBehaviour
        {
            private bool _wasOn;

            private void Start() => _wasOn = Enabled.Value;

            private void LateUpdate()
            {
                bool on = Enabled.Value;
                if (on != _wasOn)
                {
                    _wasOn = on;
                    foreach (var part in Parts.ToList())
                    {
                        if (part != null)
                        {
                            part.Apply();
                        }
                    }
                    Log.LogInfo(on ? "on" : "off");
                }

                YARG.Core.Engine.BaseEngine.StarScoreThresholdsHook = on ? EaseGoldStar : null;

                Stage.Tick();
                Hud.Tick();
            }
        }

        private static int[] EaseGoldStar(int[] thresholds)
        {
            GoldStarPatch.Set(ref thresholds);
            return thresholds;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("[Festival Skin]");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
        }
    }
}
