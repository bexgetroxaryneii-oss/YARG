using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using YARG.Core.Chart;
using YARG.Core.Logging;
using YARG.Helpers.Extensions;
using YARG.Settings;

namespace YARG.Gameplay.HUD
{
    public enum LyricDisplayMode
    {
        Disabled,
        Normal,
        Transparent,
        NoBackground,
    }

    public class LyricBar : GameplayBehaviour
    {
        [SerializeField]
        private GameObject _normalBackground;
        [SerializeField]
        private GameObject _transparentBackground;
        [SerializeField]
        private LyricBarPhrase _phrasePrefab;
        [SerializeField]
        private CanvasGroup _canvas;
        [SerializeField]
        private RectTransform _vocalPlayerHudContainer;

        private readonly List<double>     _fadeStartTimings = new();
        private          int              _fadeIndex;
        private          LyricBarPhrase[] _lyricTextObjects;
        private          SongChart        _songChart;

        private const int    PHRASE_OBJECT_COUNT       = 3;
        private const double PHRASE_DISTANCE_THRESHOLD = 2.0; // At least 2 * FADE_DURATION, to allow for fade in/out
        private const double MAX_TRANSITION_DURATION   = 0.3;
        private const double FADE_DURATION             = 0.5;

        private bool ShouldEnable =>
            !(GameManager.IsPractice || SettingsManager.Settings.LyricDisplay.Value == LyricDisplayMode.Disabled);

        protected override void GameplayAwake()
        {
            var lyricSetting = SettingsManager.Settings.LyricDisplay.Value;

            if (!ShouldEnable)
            {
                gameObject.SetActive(false);
                return;
            }

            switch (lyricSetting)
            {
                case LyricDisplayMode.Normal:
                    _normalBackground.SetActive(true);
                    _transparentBackground.SetActive(false);
                    break;
                case LyricDisplayMode.Transparent:
                    _normalBackground.SetActive(false);
                    _transparentBackground.SetActive(true);
                    break;
                case LyricDisplayMode.NoBackground:
                    _normalBackground.SetActive(false);
                    _transparentBackground.SetActive(false);
                    break;
            }
        }

        public void SetVocalPlayerLayout()
        {
            var corners = new Vector3[4];
            _vocalPlayerHudContainer.GetWorldCorners(corners);
            transform.position = transform.position.WithY(corners[0].y);
        }

        protected override void OnChartLoaded(SongChart chart)
        {
            _songChart = chart;
            if (_songChart.Lyrics.Phrases.Count < 1)
            {
                gameObject.SetActive(false);
                return;
            }

            if (GameManager.IsPractice || SettingsManager.Settings.LyricDisplay.Value == LyricDisplayMode.Disabled)
            {
                // The object is already disabled in GameplayAwake, but that doesn't stop OnChartLoaded from being called
                return;
            }
            // If there are fewer phrases than PHRASE_OBJECT_COUNT, don't create more than we need
            var phraseCount = Math.Min(_songChart.Lyrics.Phrases.Count, PHRASE_OBJECT_COUNT);

            _lyricTextObjects = new LyricBarPhrase[phraseCount];
            for (int i = 0; i < phraseCount; i++)
            {
                var phraseObject = Instantiate(_phrasePrefab, _canvas.transform);
                _lyricTextObjects[i] = phraseObject;
            }
            BuildLyricTimings();
        }

        private void BuildLyricTimings()
        {
            var phrases = _songChart.Lyrics.Phrases;
            LyricBarPhrase.PhraseTransitionData previousPhraseTransitionData = null;
            for (int i = 0; i < phrases.Count; i++)
            {
                var currentPhrase = phrases[i];
                int textObjectIndex = i % PHRASE_OBJECT_COUNT;

                var phraseData = new LyricBarPhrase.PhraseTransitionData
                {
                    Phrase = currentPhrase,
                };

                if (i == 0)
                {
                    // First phrase fades in
                    double initialFadeInTime = currentPhrase.Time - FADE_DURATION;
                    phraseData.UpcomingTransition =
                        new LyricBarPhrase.TransitionTiming(initialFadeInTime, initialFadeInTime);
                    phraseData.ActiveTransition =
                        new LyricBarPhrase.TransitionTiming(initialFadeInTime, initialFadeInTime);
                    previousPhraseTransitionData = phraseData;
                    _lyricTextObjects[textObjectIndex].AddPhrase(phraseData);
                    _fadeStartTimings.Add(initialFadeInTime);
                    continue;
                }

                /*
                 * Ignoring fade-ins and fade-outs, it should work like such:
                 * A phrase's upcoming transition should be the same length as the previous phrase's main transition.
                 * A previous phrase's exit transition should be the same length as the current phrase's main transition.
                 * A phrase's transition to Main should be as large as possible up to MAXIMUM_TRANSITION_TIME,
                 *  but otherwise equal to the distance from the end of the previous phrase's last lyric.
                 */

                double phraseGap = currentPhrase.Time - previousPhraseTransitionData!.Phrase.TimeEnd;
                if (phraseGap > PHRASE_DISTANCE_THRESHOLD)
                {
                    double fadeInTime = currentPhrase.Time - FADE_DURATION;
                    double fadeOutTime = previousPhraseTransitionData.Phrase.TimeEnd;
                    // This is a fade in/out, so transitions should be instant, and occur when the lyric bar is fully faded out.
                    phraseData.ActiveTransition =
                        new LyricBarPhrase.TransitionTiming(fadeInTime, fadeInTime);
                    phraseData.UpcomingTransition =
                        new LyricBarPhrase.TransitionTiming(fadeInTime, fadeInTime);
                    previousPhraseTransitionData.ExitTransition =
                        new LyricBarPhrase.TransitionTiming(fadeOutTime + FADE_DURATION, fadeOutTime + FADE_DURATION);
                    _fadeStartTimings.Add(fadeOutTime);
                    _fadeStartTimings.Add(fadeInTime);
                }
                else
                {
                    // distanceFromLastLyric needs to be different from phraseGap, since often the end of the previous phrase = the start of the current one
                    // And therefore phraseGap = 0, which is not helpful for determining transition times
                    // And the fades look weird if you were to use distanceFromLastLyric for them, since, especially for .charts, lyrics have no length.
                    double distanceFromLastLyric = currentPhrase.Time -
                        previousPhraseTransitionData.Phrase.Lyrics.Last().TimeEnd;
                    double activeTransitionTime = Math.Min(distanceFromLastLyric, MAX_TRANSITION_DURATION);
                    phraseData.ActiveTransition = new LyricBarPhrase.TransitionTiming(
                        currentPhrase.Time - activeTransitionTime,
                        currentPhrase.Time);
                    phraseData.UpcomingTransition = new LyricBarPhrase.TransitionTiming(
                        previousPhraseTransitionData.ActiveTransition.Time,
                        previousPhraseTransitionData.ActiveTransition.TimeEnd);
                    previousPhraseTransitionData.ExitTransition = new LyricBarPhrase.TransitionTiming(
                        phraseData.ActiveTransition.Time,
                        phraseData.ActiveTransition.TimeEnd);
                }

                if (i == phrases.Count - 1)
                {
                    // Last phrase fades out
                    phraseData.ExitTransition =
                        new LyricBarPhrase.TransitionTiming(currentPhrase.TimeEnd + FADE_DURATION,
                            currentPhrase.TimeEnd + FADE_DURATION);
                    _fadeStartTimings.Add(currentPhrase.TimeEnd);
                }

                previousPhraseTransitionData = phraseData;
                _lyricTextObjects[textObjectIndex].AddPhrase(phraseData);
            }
        }

        public void SetSongTime(double time)
        {
            if (!ShouldEnable)
            {
                return;
            }

            // In case we are disabled already
            enabled = true;

            // Tell LyricBarPhrase about the new time
            foreach (var lyricTextObject in _lyricTextObjects)
            {
                lyricTextObject.gameObject.SetActive(true);
                lyricTextObject.SetSongTime(time);
            }

            SetFadeTime(time);
        }

        private void SetFadeTime(double time)
        {
            _fadeIndex = 0;

            // set the fade start index
            while (_fadeStartTimings.Count > 0 && _fadeIndex < _fadeStartTimings.Count &&
                _fadeStartTimings[_fadeIndex] < time + FADE_DURATION)
            {
                _fadeIndex++;
            }

            if (_fadeIndex > _fadeStartTimings.Count - 1)
            {
                enabled = false;
                return;
            }

            // We don't want to call SetAlpha when we are not in a fade in Update for performance,
            // so call it once here to set the alpha to whatever it should be at the current time
            SetAlpha(_fadeStartTimings[_fadeIndex]);
        }

        private void SetAlpha(double fadeStartTime)
        {
            var startValue = _fadeIndex % 2 == 0 ? 0f : 1f;
            var targetValue = _fadeIndex % 2 == 0 ? 1f : 0f;
            var progress = Mathf.Clamp01((float) (1 - (fadeStartTime + FADE_DURATION - GameManager.VisualTime) /
                FADE_DURATION));
            _canvas.alpha = DOVirtual.EasedValue(startValue, targetValue, progress, Ease.InOutSine);
        }

        private void Update()
        {
            var fadeStartTime = _fadeStartTimings[_fadeIndex];

            if (GameManager.VisualTime <= fadeStartTime)
            {
                return;
            }

            SetAlpha(fadeStartTime);

            if (GameManager.VisualTime < fadeStartTime + FADE_DURATION)
            {
                return;
            }

            YargLogger.LogFormatTrace("Lyric bar fade {0} complete at time {1}", _fadeIndex,
                GameManager.VisualTime);
            if (_fadeIndex == _fadeStartTimings.Count - 1)
            {
                // No more fades, lyric bar is done
                enabled = false;
                return;
            }

            _fadeIndex++;
        }

        public async void Rewind(double targetVisualTime, float duration)
        {
            foreach (var lyricTextObject in _lyricTextObjects)
            {
                lyricTextObject.gameObject.SetActive(true);
                lyricTextObject.RewindTargetTime = targetVisualTime;
            }
            await UniTask.Delay(TimeSpan.FromSeconds(duration));
            foreach (var lyricTextObject in _lyricTextObjects)
            {
                lyricTextObject.RewindTargetTime = null;
            }
            SetFadeTime(targetVisualTime);
        }

#if UNITY_IOS || UNITY_ANDROID || YARG_MOBILE_UI
        // ---- Mobile ports: a bigger lyric bar in portrait ----
        // Twice the size, grown upward from where it was to just under the screen's safe area
        // (clear of the Dynamic Island). If there is not that much room above it, the panels
        // below are pushed down by the difference (see PortraitPush).

        private const float PORTRAIT_SCALE = 2f;
        private const float PORTRAIT_TOP_MARGIN = 6f; // Canvas units under the safe area.

        /// <summary>Screen y (pixels) of the lyric bar's bottom edge in portrait; NaN when not shown.</summary>
        public static float PortraitBottom = float.NaN;
        /// <summary>Screen pixels the bigger lyric bar needs the panels below it to move down.</summary>
        public static float PortraitPush;

        private bool _layoutSaved;
        private Vector2 _savedPivot, _savedPosition, _savedSize;
        private Vector3 _savedScale;
        private string _layoutKey;
        private readonly Vector3[] _corners = new Vector3[4];

        private void LateUpdate()
        {
            bool portrait = Screen.height > Screen.width;
            bool shown = portrait && _lyricTextObjects != null && isActiveAndEnabled;
            string key = $"{shown} {Screen.width}x{Screen.height} {Screen.safeArea}";
            if (key == _layoutKey)
            {
                return;
            }
            _layoutKey = key;

            var rect = (RectTransform) transform;
            if (!_layoutSaved)
            {
                _layoutSaved = true;
                _savedPivot = rect.pivot;
                _savedPosition = rect.anchoredPosition;
                _savedSize = rect.sizeDelta;
                _savedScale = rect.localScale;
            }
            rect.pivot = _savedPivot;
            rect.anchoredPosition = _savedPosition;
            rect.sizeDelta = _savedSize;
            rect.localScale = _savedScale;
            PortraitBottom = float.NaN;
            PortraitPush = 0f;
            if (!shown)
            {
                return;
            }

            // Where it is now, in screen pixels (an overlay canvas's world space).
            rect.GetWorldCorners(_corners);
            float bottom = _corners[0].y;
            float height = _corners[1].y - bottom;
            float width = rect.rect.width;
            var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
            float pixelsPerUnit = canvas.scaleFactor;
            if (height <= 1f || width <= 1f || pixelsPerUnit <= 0f)
            {
                _layoutKey = null; // Not laid out yet: try again next frame.
                return;
            }

            // Half as wide, then doubled: the same width on screen, everything twice as big.
            rect.sizeDelta = new Vector2(_savedSize.x - width / 2f, _savedSize.y);
            rect.localScale = new Vector3(PORTRAIT_SCALE, PORTRAIT_SCALE, 1f);

            float newHeight = height * PORTRAIT_SCALE;
            float safeTop = Screen.safeArea.yMax - PORTRAIT_TOP_MARGIN * pixelsPerUnit;
            float newBottom = Mathf.Min(bottom, safeTop - newHeight);
            PortraitPush = bottom - newBottom;
            PortraitBottom = newBottom;

            // Place by the bottom edge (pivot at the bottom, centre stays put horizontally).
            float bottomShift = newBottom - bottom;
            rect.pivot = new Vector2(_savedPivot.x, 0f);
            rect.anchoredPosition = new Vector2(_savedPosition.x,
                _savedPosition.y - _savedSize.y * _savedPivot.y + bottomShift / pixelsPerUnit);

            // Long lines shrink to fit the width rather than spill over.
            foreach (var text in GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                text.fontSizeMin = Mathf.Min(text.fontSizeMin, 10f);
            }
        }

        private void OnDisable()
        {
            PortraitBottom = float.NaN;
            PortraitPush = 0f;
            _layoutKey = null;
        }
#endif
    }
}