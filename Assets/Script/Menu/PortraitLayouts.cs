using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YARG.Menu
{
    /// <summary>
    /// YARG iOS port: portrait layouts for menus whose landscape layout is side by side.
    /// Each switches when the phone is turned and restores YARG's layout in landscape.
    /// </summary>
    public static class PortraitLayouts
    {
        /// <summary>Adds the portrait switch to a menu canvas that has one (called as canvases are found).</summary>
        public static void Attach(Canvas canvas)
        {
            if (canvas.name == "MusicLibraryMenu" && canvas.transform.Find("Horizontal Layout") is { } library &&
                library.GetComponent<MusicLibraryPortrait>() == null)
            {
                library.gameObject.AddComponent<MusicLibraryPortrait>();
            }
            if (canvas.name == "DifficultySelectMenu" && canvas.GetComponent<DifficultySelectPortrait>() == null)
            {
                canvas.gameObject.AddComponent<DifficultySelectPortrait>();
            }
            if (canvas.transform.Find("Pause Menu Manager") is { } pause && pause.GetComponent<PauseMenuPortrait>() == null)
            {
                pause.gameObject.AddComponent<PauseMenuPortrait>();
            }
        }

        /// <summary>
        /// Pause menu in portrait: under the stats line, its options larger (they only take the
        /// left of the screen otherwise).
        /// </summary>
        // Panels kept inside the safe area by IosMenuLayout are moved through it (by the anchors
        // they were given), so the safe-area padding stays right in both orientations.
        private static readonly Dictionary<RectTransform, (Vector2 min, Vector2 max)> _originals = new();

        /// <summary>How far portrait lowers the top of the menus (room for the status line).</summary>
        private const float PORTRAIT_TOP_DROP = 0.035f;

        /// <summary>
        /// Lowers a fitted panel's top edge in portrait, or puts it back. False when the rect
        /// is not one IosMenuLayout fits (the caller moves it itself then).
        /// </summary>
        private static bool PlaceTop(RectTransform rect, bool portrait)
        {
            if (!_originals.TryGetValue(rect, out var original))
            {
                if (!IosMenuLayout.TryGetPlacement(rect, out var min, out var max))
                {
                    return false;
                }
                original = (min, max);
                _originals[rect] = original;
            }
            var anchorMin = original.min;
            var anchorMax = original.max;
            if (portrait)
            {
                bool flat = original.max.y - original.min.y < 0.0001f;
                anchorMax.y -= PORTRAIT_TOP_DROP;
                if (flat)
                {
                    anchorMin.y = anchorMax.y;
                }
            }
            IosMenuLayout.Place(rect, anchorMin, anchorMax);
            return true;
        }

        private static bool IsPlaced(RectTransform rect) => _originals.ContainsKey(rect);

        private sealed class PauseMenuPortrait : MonoBehaviour
        {
            private const float TOP = 0.905f;
            private const float SCALE = 1.35f;

            private int _laidOut = -1;
            private readonly Dictionary<RectTransform, (Vector2 min, Vector2 max, Vector2 pivot, Vector2 offMin, Vector2 offMax, Vector3 scale)> _saved = new();

            private void LateUpdate()
            {
                int portrait = IosMenuLayout.IsPortrait ? 1 : 0;
                if (portrait == _laidOut)
                {
                    return;
                }
                _laidOut = portrait;

                RestoreOptions();
                foreach (var (rect, state) in _saved)
                {
                    if (rect == null)
                    {
                        continue;
                    }
                    if (!PlaceTop(rect, false))
                    {
                        rect.anchorMin = state.min;
                        rect.anchorMax = state.max;
                    }
                    rect.pivot = state.pivot;
                    rect.offsetMin = state.offMin;
                    rect.offsetMax = state.offMax;
                    rect.localScale = state.scale;
                }
                if (portrait == 0)
                {
                    return;
                }

                foreach (Transform child in transform)
                {
                    if (child is not RectTransform rect || child.name == "Background" || rect.anchorMax.y < 0.9f)
                    {
                        continue;
                    }
                    _saved.TryAdd(rect, (rect.anchorMin, rect.anchorMax, rect.pivot, rect.offsetMin, rect.offsetMax, rect.localScale));
                    var offMin = rect.offsetMin;
                    var offMax = rect.offsetMax;
                    if (!PlaceTop(rect, true))
                    {
                        rect.anchorMax = new Vector2(rect.anchorMax.x, TOP);
                        if (Mathf.Approximately(rect.anchorMin.y, rect.anchorMax.y) || rect.anchorMin.y > TOP)
                        {
                            rect.anchorMin = new Vector2(rect.anchorMin.x, TOP);
                        }
                    }
                    rect.offsetMin = offMin;
                    rect.offsetMax = offMax;

                    if (child.name != "Header" && rect.anchorMax.y - rect.anchorMin.y > 0.01f)
                    {
                        // Larger, keeping its top-left corner and the space it fills.
                        var size = rect.rect.size;
                        rect.pivot = new Vector2(0f, 1f);
                        rect.offsetMin = offMin;
                        rect.offsetMax = offMax;
                        rect.localScale = Vector3.one * SCALE;
                        rect.offsetMax = new Vector2(offMax.x - size.x * (1f - 1f / SCALE), offMax.y);
                        rect.offsetMin = new Vector2(offMin.x, offMin.y + size.y * (1f - 1f / SCALE) + BOTTOM_GAP);

                        // The options fill the panel down to the help bar, in larger type.
                        if (child.Find("Container/Inner Container") is { } options &&
                            options.GetComponent<VerticalLayoutGroup>() is { } group)
                        {
                            _groups[group] = (group.childControlHeight, group.childForceExpandHeight);
                            group.childControlHeight = true;
                            group.childForceExpandHeight = true;
                            foreach (var text in options.GetComponentsInChildren<TMPro.TMP_Text>(true))
                            {
                                _texts[text] = text.fontSize;
                                text.fontSize *= OPTION_TEXT_SCALE;
                            }
                        }
                    }
                }
            }

            private const float OPTION_TEXT_SCALE = 1.35f;
            private const float BOTTOM_GAP = 40f;
            private readonly Dictionary<VerticalLayoutGroup, (bool control, bool expand)> _groups = new();
            private readonly Dictionary<TMPro.TMP_Text, float> _texts = new();

            private void RestoreOptions()
            {
                foreach (var (group, state) in _groups)
                {
                    if (group != null)
                    {
                        group.childControlHeight = state.control;
                        group.childForceExpandHeight = state.expand;
                    }
                }
                foreach (var (text, size) in _texts)
                {
                    if (text != null)
                    {
                        text.fontSize = size;
                    }
                }
                _groups.Clear();
                _texts.Clear();
            }
        }

        /// <summary>
        /// Difficulty select in portrait: the header sits under the stats line with room for its
        /// title, and the player card is larger.
        /// </summary>
        private sealed class DifficultySelectPortrait : MonoBehaviour
        {
            private const float TOP = 0.905f;
            private const float CARD_SCALE = 1.5f;
            private const float CARD_GAP = 60f;

            private int _laidOut = -1;
            private readonly Dictionary<RectTransform, (Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Vector3 scale)> _saved = new();

            private void LateUpdate()
            {
                int portrait = IosMenuLayout.IsPortrait ? 1 : 0;
                if (portrait == _laidOut)
                {
                    return;
                }
                _laidOut = portrait;

                foreach (var (rect, state) in _saved)
                {
                    if (rect == null)
                    {
                        continue;
                    }
                    if (!(IsPlaced(rect) && PlaceTop(rect, false)))
                    {
                        rect.anchorMin = state.min;
                        rect.anchorMax = state.max;
                    }
                    rect.anchoredPosition = state.pos;
                    rect.sizeDelta = state.size;
                    rect.localScale = state.scale;
                }
                if (portrait == 0)
                {
                    return;
                }

                foreach (string name in new[] { "GenericHeader", "Menu", "Loading Phrase" })
                {
                    if (transform.Find(name) is RectTransform part)
                    {
                        Save(part);
                        if (!PlaceTop(part, true))
                        {
                            part.anchorMin = new Vector2(part.anchorMin.x, TOP);
                            part.anchorMax = new Vector2(part.anchorMax.x, TOP);
                        }
                    }
                }
                if (transform.Find("Menu") is RectTransform card)
                {
                    card.localScale = Vector3.one * CARD_SCALE;
                    card.anchoredPosition += new Vector2(0f, -CARD_GAP);
                }
                // The title fits on one line beside the song name.
                foreach (string name in new[] { "GenericHeader/Double Header Text", "GenericHeader/Single Header Text" })
                {
                    if (transform.Find(name) is RectTransform title)
                    {
                        Save(title);
                        title.sizeDelta = new Vector2(-420f, title.sizeDelta.y);
                        title.anchoredPosition = new Vector2(-160f + 50f, title.anchoredPosition.y);
                    }
                }
            }

            private void Save(RectTransform rect)
            {
                if (!_saved.ContainsKey(rect))
                {
                    _saved[rect] = (rect.anchorMin, rect.anchorMax, rect.anchoredPosition, rect.sizeDelta, rect.localScale);
                }
            }
        }

        /// <summary>
        /// Music library in portrait: the song list on top, the sidebar below as a detail card
        /// (album art on the left, the song's details on the right, instrument difficulties along
        /// the bottom).
        /// </summary>
        private sealed class MusicLibraryPortrait : MonoBehaviour
        {
            private const float SPLIT = 0.5f;         // The detail card takes the bottom of the screen up to here.
            private const float HEADER_HEIGHT = 250f;
            private const float DIFFICULTIES_HEIGHT = 270f;
            private const float COVER_OVERHANG = 44f; // The cover's play button hangs below its box.
            private const float ROW_TEXT_SCALE = 1.3f;
            private const float COVER_ART = 380f;     // The size YARG draws the small cover at.
            private const float GAP = 16f;
            private const float SIDE = 24f;

            private int _laidOut = -1;
            private Vector2 _laidOutSize;
            private readonly Dictionary<RectTransform, (Vector2 min, Vector2 max, Vector2 pivot, Vector2 offMin, Vector2 offMax)> _saved = new();
            private readonly Dictionary<TMPro.TMP_Text, (float size, float min, float max)> _rowTexts = new();
            private float _nextTextScan;
            private (bool control, bool expand)? _leftGroupWidth;
            private VerticalLayoutGroup _difficultiesGroup;
            private float? _headerHeight;
            private float? _backgroundHeight;
            private RectTransform _cover;
            private readonly Dictionary<HorizontalOrVerticalLayoutGroup, TextAnchor> _alignments = new();

            private void CentreGroup(Transform target)
            {
                if (target != null && target.GetComponent<HorizontalOrVerticalLayoutGroup>() is { } group)
                {
                    if (!_alignments.ContainsKey(group))
                    {
                        _alignments[group] = group.childAlignment;
                    }
                    group.childAlignment = TextAnchor.UpperCenter;
                }
            }

            private void LateUpdate()
            {
                int portrait = IosMenuLayout.IsPortrait ? 1 : 0;
                var canvas = GetComponentInParent<Canvas>();
                var size = canvas != null && canvas.rootCanvas.transform is RectTransform rect ? rect.rect.size : Vector2.zero;
                size = new Vector2(Mathf.Round(size.x), Mathf.Round(size.y));
                if ((portrait == 1) != (size.y > size.x))
                {
                    return; // The canvas has not caught up with the screen yet.
                }
                if (portrait != _laidOut || size != _laidOutSize)
                {
                    _laidOut = portrait;
                    _laidOutSize = size;
                    Layout(portrait == 1);
                    _nextTextScan = 0f;
                }
                if (Time.unscaledTime >= _nextTextScan)
                {
                    _nextTextScan = Time.unscaledTime + 0.5f;
                    ScaleRowTexts(portrait == 1);
                }
            }

            /// <summary>Portrait: the song rows' text is larger (the rows are full width).</summary>
            private void ScaleRowTexts(bool portrait)
            {
                var songs = transform.Find("Left/Main Area/Songs Container And Scrollbar/Songs Container");
                if (songs == null)
                {
                    return;
                }
                float scale = portrait ? ROW_TEXT_SCALE : 1f;
                foreach (var text in songs.GetComponentsInChildren<TMPro.TMP_Text>(true))
                {
                    if (!_rowTexts.TryGetValue(text, out var size))
                    {
                        size = (text.fontSize, text.fontSizeMin, text.fontSizeMax);
                        _rowTexts[text] = size;
                    }
                    if (text.enableAutoSizing)
                    {
                        text.fontSizeMax = size.max * scale;
                        text.fontSizeMin = size.min * scale;
                    }
                    else if (!Mathf.Approximately(text.fontSize, size.size * scale))
                    {
                        text.fontSize = size.size * scale;
                    }
                }
            }

            private void Layout(bool portrait)
            {
                var row = GetComponent<HorizontalLayoutGroup>();
                var left = transform.Find("Left") as RectTransform;
                var sidebar = transform.Find("Sidebar") as RectTransform;
                var inner = sidebar != null ? sidebar.Find("Inner Container") as RectTransform : null;
                var innerGroup = inner != null ? inner.GetComponent<VerticalLayoutGroup>() : null;
                if (row == null || left == null || sidebar == null)
                {
                    return;
                }

                row.enabled = !portrait;
                if (innerGroup != null)
                {
                    innerGroup.enabled = !portrait;
                }

                // The list column's own layout sizes its children to fixed landscape widths;
                // in portrait they take the column's width.
                var leftGroup = left.GetComponent<VerticalLayoutGroup>();
                if (leftGroup != null)
                {
                    _leftGroupWidth ??= (leftGroup.childControlWidth, leftGroup.childForceExpandWidth);
                    leftGroup.childControlWidth = portrait || _leftGroupWidth.Value.control;
                    leftGroup.childForceExpandWidth = portrait || _leftGroupWidth.Value.expand;
                }

                if (!portrait)
                {
                    PlaceTop((RectTransform) transform, false);
                    foreach (var (rect, state) in _saved)
                    {
                        if (rect != null)
                        {
                            rect.anchorMin = state.min;
                            rect.anchorMax = state.max;
                            rect.pivot = state.pivot;
                            rect.offsetMin = state.offMin;
                            rect.offsetMax = state.offMax;
                        }
                    }
                    SetFitParent(inner, true);
                    SetHeaderHeight(null);
                    if (_cover != null)
                    {
                        _cover.localScale = Vector3.one;
                    }
                    foreach (var (group, alignment) in _alignments)
                    {
                        if (group != null)
                        {
                            group.childAlignment = alignment;
                        }
                    }
                    if (_difficultiesGroup != null)
                    {
                        _difficultiesGroup.enabled = true;
                    }
                    LayoutRebuilder.MarkLayoutForRebuild((RectTransform) transform);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(left);
                    return;
                }

                // The help bar and the now-playing card sit over the bottom of the screen.
                const float bottomReserve = 300f;

                // The menu starts lower, under the stats line.
                PlaceTop((RectTransform) transform, true);

                Set(left, new Vector2(0f, SPLIT), new Vector2(1f, 1f), new Vector2(SIDE, GAP / 2f), new Vector2(-SIDE, 0f));
                Set(sidebar, new Vector2(0f, 0f), new Vector2(1f, SPLIT), new Vector2(SIDE, bottomReserve), new Vector2(-SIDE, -GAP / 2f));

                // Header: the title and back button on top, the search bar full width under them.
                if (left.Find("Main Area/Header") is RectTransform header)
                {
                    SetHeaderHeight(HEADER_HEIGHT);
                    const float titleY = -75f;
                    foreach (string name in new[] { "Single Header Text", "Double Header Text", "Button" })
                    {
                        if (header.Find(name) is RectTransform part)
                        {
                            float x = part.anchoredPosition.x;
                            Set(part, new Vector2(part.anchorMin.x, 1f), new Vector2(part.anchorMax.x, 1f), part.offsetMin, part.offsetMax);
                            part.anchoredPosition = new Vector2(x, titleY + (name == "Double Header Text" ? 12f : 0f));
                        }
                    }
                    if (header.Find("SearchField") is RectTransform search)
                    {
                        Set(search, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(100f, 22f), new Vector2(-40f, 22f + 58f), new Vector2(0.5f, 0f));
                    }
                }

                if (inner != null)
                {
                    SetFitParent(inner, false);
                    const float pad = 24f;

                    // Difficulties along the bottom (both rows of rings inside the card), the cover
                    // as a square on the left above them, the details to its right.
                    float upperBottom = DIFFICULTIES_HEIGHT + pad;
                    // The cover art is a fixed size; its box matches it and is scaled to fit the card.
                    float room = inner.rect.height - upperBottom - pad * 2f;
                    float coverScale = Mathf.Clamp(room / (COVER_ART + COVER_OVERHANG), 0.4f, 1f);
                    float side = COVER_ART * coverScale;
                    if (inner.Find("Album Cover Container") is RectTransform cover)
                    {
                        Set(cover, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, new Vector2(0f, 1f));
                        cover.sizeDelta = new Vector2(COVER_ART, COVER_ART);
                        cover.anchoredPosition = new Vector2(pad, -pad);
                        cover.localScale = Vector3.one * coverScale;
                        _cover = cover;
                    }
                    if (inner.Find("Infos") is RectTransform infos)
                    {
                        Set(infos, new Vector2(0f, 0f), new Vector2(1f, 1f),
                            new Vector2(pad * 2f + side, upperBottom), new Vector2(-pad, -pad));
                        // The source and charter boxes are narrower than the rest: centred.
                        CentreGroup(infos);
                        CentreGroup(infos.Find("Source Icon Container"));
                        LayoutRebuilder.ForceRebuildLayoutImmediate(infos);
                    }
                    if (inner.Find("Difficulties Display") is RectTransform difficulties)
                    {
                        Set(difficulties, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(pad, pad / 2f),
                            new Vector2(-pad, pad / 2f + DIFFICULTIES_HEIGHT));
                        _difficultiesGroup ??= difficulties.GetComponent<VerticalLayoutGroup>();
                        if (_difficultiesGroup != null)
                        {
                            _difficultiesGroup.enabled = false;
                        }
                        if (difficulties.Find("Instrument Difficulties") is RectTransform rings)
                        {
                            Set(rings, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
                        }
                    }
                    if (inner.Find("Padding") is RectTransform padding)
                    {
                        Set(padding, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                    }
                }

                LayoutRebuilder.ForceRebuildLayoutImmediate(left);
            }

            private void SetHeaderHeight(float? height)
            {
                if (transform.Find("Left/Main Area/Header") is not RectTransform header ||
                    header.GetComponent<LayoutElement>() is not { } element)
                {
                    return;
                }
                _headerHeight ??= element.preferredHeight;
                float h = height ?? _headerHeight.Value;
                element.preferredHeight = h;
                element.minHeight = Mathf.Min(element.minHeight, h);
                if (header.Find("Background") is RectTransform background)
                {
                    _backgroundHeight ??= background.sizeDelta.y;
                    background.sizeDelta = new Vector2(background.sizeDelta.x, height.HasValue ? h : _backgroundHeight.Value);
                }
            }

            private void Set(RectTransform rect, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax, Vector2? pivot = null)
            {
                if (!_saved.ContainsKey(rect))
                {
                    _saved[rect] = (rect.anchorMin, rect.anchorMax, rect.pivot, rect.offsetMin, rect.offsetMax);
                }
                if (pivot.HasValue)
                {
                    rect.pivot = pivot.Value;
                }
                rect.anchorMin = min;
                rect.anchorMax = max;
                rect.offsetMin = offMin;
                rect.offsetMax = offMax;
            }

            private static void SetFitParent(Transform inner, bool on)
            {
                if (inner == null)
                {
                    return;
                }
                foreach (var behaviour in inner.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour != null && behaviour.GetType().Name == "LayoutElementFitParent")
                    {
                        behaviour.enabled = on;
                    }
                }
            }
        }
    }
}
