using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YARG.Menu
{
    /// <summary>
    /// YARG iOS port: fits every screen-space menu canvas to the phone.
    /// <list type="bullet">
    /// <item>Content is pulled in horizontally to the safe area, clear of the Dynamic Island
    /// and the rounded corners. Full-screen backgrounds are left edge to edge, so the game
    /// still fills the whole screen.</item>
    /// <item>Menus are drawn at the "Menu Size" setting (bigger text and bigger touch targets).</item>
    /// </list>
    /// Canvases are found as they appear (scene loads, pause menu, dialogs), and refitted when
    /// the phone is turned around (the island swaps sides) or the setting changes.
    /// </summary>
    public sealed class IosMenuLayout : MonoBehaviour
    {
        public const float DEFAULT_SCALE = 1.1f;
        private const float MIN_SCALE = 1f, MAX_SCALE = 1.4f;
        private const float SCAN_INTERVAL = 0.5f;
        private const float TOP_INSET = 0.03f; // Fraction of the screen height.
        private const int MAX_CONTAINER_DEPTH = 3;
        private const string TOUCH_OVERLAY_NAME = "[Touch Guitar Overlay]";

        private static IosMenuLayout _instance;
        private static float _scale = DEFAULT_SCALE;

        private sealed class CanvasState
        {
            public CanvasScaler Scaler;
            public Vector2 ReferenceResolution;
            public float ScaleFactor;
            public float Match;
            public readonly List<(RectTransform Rect, Vector2 Min, Vector2 Max)> Fitted = new();
            public readonly HashSet<RectTransform> Known = new();
            public Rect AppliedSafeArea;
            public float AppliedScale;
        }

        private readonly Dictionary<Canvas, CanvasState> _canvases = new();
        private readonly List<Canvas> _dead = new();
        private float _nextScan;

        public static bool IsPortrait => Screen.height > Screen.width;

        private int _tweakedFor = -1;

        /// <summary>
        /// Portrait: the version watermark is hidden (it would run into the status line; the
        /// main menu shows the version under the logo) and the help bar is larger.
        /// </summary>
        private void UpdateOrientationTweaks()
        {
            FitHelpButtons();
            int portrait = IsPortrait ? 1 : 0;
            if (portrait == _tweakedFor)
            {
                return;
            }
            _tweakedFor = portrait;
            bool p = portrait == 1;

            foreach (var watermark in FindObjectsByType<YARG.Menu.Persistent.DevWatermark>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (var text in watermark.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
                {
                    text.enabled = !p;
                }
            }

            // Help bar: in portrait the music player gets its own black card above the bar (the
            // bar keeps the buttons), and everything is a little larger.
            var helpBar = YARG.Menu.Persistent.HelpBar.Instance;
            if (helpBar != null && helpBar.transform is RectTransform bar)
            {
                bar.sizeDelta = new Vector2(bar.sizeDelta.x, p ? HELP_BAR_PORTRAIT : HELP_BAR_LANDSCAPE);

                if (bar.Find("Music Player") is RectTransform player)
                {
                    _playerLayout ??= (player.anchorMin, player.anchorMax, player.pivot, player.sizeDelta, player.anchoredPosition);
                    var card = player.Find(PLAYER_CARD) ?? MakePlayerCard(player);
                    card.gameObject.SetActive(p);
                    if (p)
                    {
                        player.anchorMin = new Vector2(0f, 1f);
                        player.anchorMax = new Vector2(1f, 1f);
                        player.pivot = new Vector2(0.5f, 0f);
                        // Scaled up for touch; the rect is sized so the card still spans the bar.
                        float scale = PLAYER_PORTRAIT_SCALE;
                        float width = bar.rect.width;
                        player.localScale = Vector3.one * scale;
                        player.sizeDelta = new Vector2((width - 2f * PLAYER_CARD_SIDE) / scale - width, PLAYER_CARD_HEIGHT / scale);
                        player.anchoredPosition = new Vector2(0f, PLAYER_CARD_GAP);
                    }
                    else
                    {
                        var (min, max, pivot, size, position) = _playerLayout.Value;
                        player.anchorMin = min;
                        player.anchorMax = max;
                        player.pivot = pivot;
                        player.sizeDelta = size;
                        player.anchoredPosition = position;
                        player.localScale = Vector3.one;
                    }
                }
            }
        }

        /// <summary>
        /// The help bar's buttons: larger in portrait, but never wider than the bar (menus show
        /// different buttons, so this is checked every frame).
        /// </summary>
        private static void FitHelpButtons()
        {
            var helpBar = YARG.Menu.Persistent.HelpBar.Instance;
            if (helpBar == null || helpBar.transform is not RectTransform bar ||
                bar.Find("Button Container") is not RectTransform buttons)
            {
                return;
            }
            float scale = 1f;
            if (IsPortrait)
            {
                float width = LayoutUtility.GetPreferredWidth(buttons);
                float room = bar.rect.width - 60f;
                scale = width > 1f ? Mathf.Min(HELP_BUTTONS_PORTRAIT_SCALE, room / width) : HELP_BUTTONS_PORTRAIT_SCALE;
            }
            if (!Mathf.Approximately(buttons.localScale.x, scale))
            {
                buttons.localScale = Vector3.one * scale;
            }
        }

        private const string PLAYER_CARD = "[Player Card]";
        private const float PLAYER_CARD_HEIGHT = 130f;
        private const float PLAYER_PORTRAIT_SCALE = 1.4f;
        private const float HELP_BUTTONS_PORTRAIT_SCALE = 1.35f;
        private const float PLAYER_CARD_GAP = 14f;
        private const float PLAYER_CARD_SIDE = 60f;
        private (Vector2, Vector2, Vector2, Vector2, Vector2)? _playerLayout;

        private static Transform MakePlayerCard(RectTransform player)
        {
            var card = new GameObject(PLAYER_CARD, typeof(RectTransform));
            var rect = (RectTransform) card.transform;
            rect.SetParent(player, false);
            rect.SetAsFirstSibling();
            card.AddComponent<LayoutElement>().ignoreLayout = true;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            YARG.Menu.IosTouchStyle.AddRoundedImage(card, new Color(0f, 0f, 0f, 0.92f)).raycastTarget = false;
            return rect;
        }

        private const float HELP_BAR_LANDSCAPE = 75f;
        private const float HELP_BAR_PORTRAIT = 125f;

        /// <summary>
        /// Sets a menu element's anchors in full-screen terms (before the safe area). Use this
        /// instead of setting the anchors directly once the element may have been fitted, so a
        /// layout change (rotation) is kept and fitted again.
        /// </summary>
        /// <summary>
        /// The anchors a safe-area-fitted rect was given (before fitting), if it is one.
        /// Change them with <see cref="Place"/> so the fitting stays right.
        /// </summary>
        public static bool TryGetPlacement(RectTransform rect, out Vector2 anchorMin, out Vector2 anchorMax)
        {
            anchorMin = anchorMax = default;
            if (_instance == null)
            {
                return false;
            }
            foreach (var state in _instance._canvases.Values)
            {
                int index = state.Fitted.FindIndex(f => f.Rect == rect);
                if (index >= 0)
                {
                    (_, anchorMin, anchorMax) = state.Fitted[index];
                    return true;
                }
            }
            return false;
        }

        public static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            if (_instance == null)
            {
                return;
            }
            foreach (var state in _instance._canvases.Values)
            {
                int index = state.Fitted.FindIndex(f => f.Rect == rect);
                if (index >= 0)
                {
                    state.Fitted[index] = (rect, anchorMin, anchorMax);
                    Apply(state, Screen.safeArea);
                    return;
                }
            }
        }

        /// <summary>Menu size as a multiplier (1 = YARG's desktop size).</summary>
        public static void SetScale(float scale)
        {
            _scale = Mathf.Clamp(scale, MIN_SCALE, MAX_SCALE);
            if (_instance != null)
            {
                _instance.RefitAll();
            }
        }

#if (UNITY_IOS && !UNITY_EDITOR) || YARG_MOBILE_UI
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("[iOS Menu Layout]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<IosMenuLayout>();
        }
#endif

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _nextScan = 0f;
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + SCAN_INTERVAL;
                Scan();
            }

            UpdateOrientationTweaks();

            var safeArea = Screen.safeArea;
            foreach (var (canvas, state) in _canvases)
            {
                if (canvas == null)
                {
                    _dead.Add(canvas);
                    continue;
                }

                if (state.AppliedSafeArea != safeArea || !Mathf.Approximately(state.AppliedScale, _scale))
                {
                    Apply(state, safeArea);
                }
            }

            foreach (var canvas in _dead)
            {
                _canvases.Remove(canvas);
            }
            _dead.Clear();
        }

        private void Scan()
        {
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var canvas in canvases)
            {
                if (_canvases.TryGetValue(canvas, out var known))
                {
                    // Menus and popups can be added to a canvas after it was first seen.
                    int before = known.Fitted.Count;
                    CollectFitted((RectTransform) canvas.transform, known, 0);
                    if (known.Fitted.Count != before)
                    {
                        Apply(known, Screen.safeArea);
                    }
                    continue;
                }

                if (!IsMenuCanvas(canvas))
                {
                    continue;
                }

                var state = new CanvasState { Scaler = canvas.GetComponent<CanvasScaler>() };
                if (state.Scaler != null)
                {
                    state.ReferenceResolution = state.Scaler.referenceResolution;
                    state.ScaleFactor = state.Scaler.scaleFactor;
                    state.Match = state.Scaler.matchWidthOrHeight;
                }

                CollectFitted((RectTransform) canvas.transform, state, 0);
                _canvases.Add(canvas, state);
                PortraitLayouts.Attach(canvas);
                Apply(state, Screen.safeArea);
            }
        }

        private void RefitAll()
        {
            foreach (var (canvas, state) in _canvases)
            {
                if (canvas != null)
                {
                    Apply(state, Screen.safeArea);
                }
            }
        }

        private static bool IsMenuCanvas(Canvas canvas)
        {
            if (canvas.renderMode == RenderMode.WorldSpace || canvas.transform is not RectTransform)
            {
                return false;
            }

            // Only root canvases: nested ones move with their parent.
            var parent = canvas.transform.parent;
            if (parent != null && parent.GetComponentInParent<Canvas>(true) != null)
            {
                return false;
            }

            // The touch pads fit themselves to the safe area; the Festival HUD and stage are
            // laid out from where the highway is on screen.
            string name = canvas.gameObject.name;
            return name != TOUCH_OVERLAY_NAME && !name.Contains("(Claude Strife - X)");
        }

        /// <summary>
        /// Picks the rects to pull into the safe area: everything under the canvas, except
        /// full-screen backgrounds. Full-screen containers with no graphic of their own are
        /// looked through, so a background inside them stays full-screen too.
        /// </summary>
        private static void CollectFitted(RectTransform parent, CanvasState state, int depth)
        {
            foreach (Transform child in parent)
            {
                if (child is not RectTransform rect)
                {
                    continue;
                }

                if (IsFullScreen(rect))
                {
                    bool hasGraphic = rect.GetComponent<Graphic>() != null;
                    if (hasGraphic && IsBackground(rect))
                    {
                        continue;
                    }

                    // A layout group places its children itself (it would undo their anchors), so
                    // such a container is padded as a whole instead of looked through.
                    if (!hasGraphic && depth < MAX_CONTAINER_DEPTH && rect.GetComponent<ScrollRect>() == null &&
                        rect.GetComponent<LayoutGroup>() == null)
                    {
                        CollectFitted(rect, state, depth + 1);
                        continue;
                    }
                }

                if (state.Known.Add(rect))
                {
                    state.Fitted.Add((rect, rect.anchorMin, rect.anchorMax));
                    AddSideFill(rect);
                }
            }
        }

        private const string SIDE_FILL_NAME = "[Safe Area Side Fill]";

        /// <summary>
        /// A full-width opaque panel (the settings menu, say) pulled into the safe area would
        /// leave the screen edges see-through, showing the menu behind it. Black strips beside the
        /// panel fill the edges outside it.
        /// </summary>
        private static void AddSideFill(RectTransform rect)
        {
            if (rect.anchorMin.x > 0f || rect.anchorMax.x < 1f || rect.Find(SIDE_FILL_NAME) != null)
            {
                return;
            }

            var panel = OpaqueGraphic(rect);
            if (panel == null)
            {
                foreach (Transform child in rect)
                {
                    if (child is RectTransform c && c.anchorMin == Vector2.zero && c.anchorMax == Vector2.one &&
                        (panel = OpaqueGraphic(c)) != null)
                    {
                        break;
                    }
                }
            }
            if (panel == null)
            {
                return;
            }

            // Black: a panel's own colour is often white tinting a dark sprite.
            var color = Color.black;
            var fill = new GameObject(SIDE_FILL_NAME, typeof(RectTransform));
            var fillRect = (RectTransform) fill.transform;
            fillRect.SetParent(rect, false);
            fillRect.SetAsFirstSibling();
            fill.AddComponent<LayoutElement>().ignoreLayout = true;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;

            // Below the panel when it sits on the bottom edge (in portrait the safe area lifts it
            // above the home indicator).
            if (rect.anchorMin.y <= 0f)
            {
                var below = new GameObject("Below", typeof(RectTransform));
                var belowRect = (RectTransform) below.transform;
                belowRect.SetParent(fillRect, false);
                belowRect.anchorMin = new Vector2(0f, 0f);
                belowRect.anchorMax = new Vector2(1f, 0f);
                belowRect.pivot = new Vector2(0.5f, 1f);
                belowRect.sizeDelta = new Vector2(2000f, 1000f);
                belowRect.anchoredPosition = Vector2.zero;
                var belowImage = below.AddComponent<Image>();
                belowImage.color = color;
                belowImage.raycastTarget = false;
            }

            // Left and right of the panel, far enough out to reach the screen edges.
            for (int side = 0; side < 2; side++)
            {
                var strip = new GameObject(side == 0 ? "Left" : "Right", typeof(RectTransform));
                var stripRect = (RectTransform) strip.transform;
                stripRect.SetParent(fillRect, false);
                stripRect.anchorMin = new Vector2(side, 0f);
                stripRect.anchorMax = new Vector2(side, 1f);
                stripRect.pivot = new Vector2(1 - side, 0.5f);
                stripRect.sizeDelta = new Vector2(1000f, 0f);
                stripRect.anchoredPosition = Vector2.zero;
                var image = strip.AddComponent<Image>();
                image.color = color;
                image.raycastTarget = false;
            }
        }

        private static Graphic OpaqueGraphic(RectTransform rect)
        {
            var graphic = rect.GetComponent<Graphic>();
            return graphic != null && graphic.enabled && graphic.color.a >= 0.9f ? graphic : null;
        }

        private static bool IsFullScreen(RectTransform rect)
        {
            return rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one &&
                rect.offsetMin.sqrMagnitude < 1f && rect.offsetMax.sqrMagnitude < 1f;
        }

        private static bool IsBackground(RectTransform rect)
        {
            if (rect.childCount == 0)
            {
                return true;
            }

            string name = rect.name.ToLowerInvariant();
            // The gameplay venue / video picture fills the whole screen too.
            return name.Contains("background") || name.Contains("blur") || name == "bg" || name.Contains("dim") ||
                name.Contains("venue output");
        }

        private static void Apply(CanvasState state, Rect safeArea)
        {
            state.AppliedSafeArea = safeArea;
            state.AppliedScale = _scale;

            if (state.Scaler != null)
            {
                if (state.Scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    if (IsPortrait)
                    {
                        // Portrait: sized from the width, as a 1080 x 1920 screen.
                        state.Scaler.referenceResolution = new Vector2(1080f, 1920f) / _scale;
                        state.Scaler.matchWidthOrHeight = 0f;
                    }
                    else
                    {
                        state.Scaler.referenceResolution = state.ReferenceResolution / _scale;
                        state.Scaler.matchWidthOrHeight = state.Match;
                    }
                }
                else if (state.Scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
                {
                    state.Scaler.scaleFactor = state.ScaleFactor * _scale;
                }
            }

            // Landscape: the island and the corners are on the sides. Portrait: the island is at
            // the top and the home indicator at the bottom.
            float left = 0f, right = 1f, bottom = 0f, top = 1f - TOP_INSET;
            if (Screen.width > 0 && Screen.height > 0)
            {
                left = safeArea.xMin / Screen.width;
                right = safeArea.xMax / Screen.width;
                if (IsPortrait)
                {
                    bottom = safeArea.yMin / Screen.height;
                    top = safeArea.yMax / Screen.height;
                }
            }

            foreach (var (rect, min, max) in state.Fitted)
            {
                if (rect == null)
                {
                    continue;
                }

                // Also a small gap at the top, so nothing touches the top edge of the screen.
                rect.anchorMin = new Vector2(Mathf.Lerp(left, right, min.x), Mathf.Lerp(bottom, top, min.y));
                rect.anchorMax = new Vector2(Mathf.Lerp(left, right, max.x), Mathf.Lerp(bottom, top, max.y));
            }
        }
    }
}
