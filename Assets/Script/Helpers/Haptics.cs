using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using YARG.Settings;

namespace YARG.Helpers
{
    /// <summary>
    /// YARG iOS / Android ports: haptic feedback through the iPhone's Taptic Engine or the
    /// Android vibration motor. iPhone: the Taptic Engine
    /// (UIImpactFeedbackGenerator, in Classes/IosPort/YargHaptics.m added by
    /// IosPortPostprocess). The strength comes from Settings > Graphics > Haptic Strength
    /// (0 turns it off). Elsewhere these calls do nothing.
    /// </summary>
    public static class Haptics
    {
        public enum Kind
        {
            /// <summary>A light tick: menu buttons, note taps, the pause button.</summary>
            Tap = 0,
            /// <summary>A firmer knock: Star Power going off.</summary>
            Strong = 1,
        }

        private const float MIN_INTERVAL = 1f / 60f;
        private static float _last;

        public static void Play(Kind kind = Kind.Tap)
        {
            if (!SettingsManager.SettingContainer.IsInitialized || !SettingsManager.Settings.Haptics.Value)
            {
                return;
            }

            float strength = SettingsManager.Settings.HapticStrength.Value / 100f;
            if (strength <= 0f || Time.unscaledTime - _last < MIN_INTERVAL)
            {
                return;
            }
            _last = Time.unscaledTime;

#if UNITY_IOS && !UNITY_EDITOR
            YargHapticImpact(Mathf.Clamp01(kind == Kind.Strong ? strength * 1.3f : strength), (int) kind);
#elif UNITY_ANDROID && !UNITY_EDITOR
            AndroidVibrate(kind, strength);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static AndroidJavaClass _effects;
        private static bool _vibratorFailed;

        /// <summary>
        /// Android port: a short one-shot vibration whose strength follows the slider
        /// (VibrationEffect, Android 8+).
        /// </summary>
        private static void AndroidVibrate(Kind kind, float strength)
        {
            if (_vibratorFailed)
            {
                return;
            }
            try
            {
                if (_vibrator == null)
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    _effects = new AndroidJavaClass("android.os.VibrationEffect");
                }
                long milliseconds = kind == Kind.Strong ? 32 : 14;
                int amplitude = Mathf.Clamp(Mathf.RoundToInt((kind == Kind.Strong ? strength * 1.3f : strength) * 255f), 1, 255);
                using var effect = _effects.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude);
                _vibrator.Call("vibrate", effect);
            }
            catch (System.Exception)
            {
                _vibratorFailed = true;
            }

            // Never true: makes Unity add the VIBRATE permission to the app.
            if (strength > 100f)
            {
                Handheld.Vibrate();
            }
        }
#endif

        /// <summary>
        /// A tick for every tap on anything pressable in the UI (menu items, toggles, sliders,
        /// dialog buttons, the pause button...), found by what the tap lands on, so no menu is
        /// missed. The touch lanes give their own feedback.
        /// </summary>
        private sealed class UiTaps : MonoBehaviour
        {
            private readonly List<RaycastResult> _hits = new();
            private PointerEventData _data;

            private void Update()
            {
                var events = EventSystem.current;
                if (events == null)
                {
                    return;
                }

                var screen = Touchscreen.current;
                if (screen != null)
                {
                    foreach (var touch in screen.touches)
                    {
                        if (touch.press.wasPressedThisFrame)
                        {
                            Check(events, touch.position.ReadValue());
                        }
                    }
                }
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    Check(events, mouse.position.ReadValue());
                }
            }

            private void Check(EventSystem events, Vector2 position)
            {
                _data ??= new PointerEventData(events);
                _data.Reset();
                _data.position = position;
                _hits.Clear();
                events.RaycastAll(_data, _hits);
                if (_hits.Count == 0)
                {
                    return;
                }

                var target = _hits[0].gameObject;
                if (target.name == "Tap Surface")
                {
                    return; // The touch lanes.
                }
                if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(target) != null ||
                    ExecuteEvents.GetEventHandler<IPointerDownHandler>(target) != null)
                {
                    Play();
                }
            }
        }

#if UNITY_IOS || YARG_MOBILE_UI
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateUiTaps()
        {
            var go = new GameObject("[Haptics]");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<UiTaps>();
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void YargHapticImpact(float intensity, int style);
#endif
    }
}
