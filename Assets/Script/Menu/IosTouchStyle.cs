using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace YARG.Menu
{
    /// <summary>
    /// YARG iOS port: touch-friendly styling added at runtime.
    /// Menu entries (main menu, game modes) get a rounded card behind them that is the
    /// tap target for the whole row, and a chevron, so they read and work as buttons.
    /// </summary>
    public static class IosTouchStyle
    {
        private const string CARD_NAME = "[Touch Card]";
        private const float CARD_LEFT = -40f;
        private const float CARD_EXTRA_HEIGHT = 22f;
        private const float ENTRY_SPACING = 18f;

        public static readonly Color CardColor = new(0.04f, 0.09f, 0.17f, 0.72f);
        public static readonly Color OutlineColor = new(0.35f, 0.85f, 1f, 0.9f);

        private static Sprite _rounded;

        /// <summary>A white rounded rectangle, sliced so it stretches to any size.</summary>
        public static Sprite RoundedSprite
        {
            get
            {
                if (_rounded != null)
                {
                    return _rounded;
                }

                const int size = 64, radius = 20;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };

                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        // Distance outside the rounded corner, antialiased over one pixel.
                        float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                        float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                        float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                        float alpha = Mathf.Clamp01(radius + 0.5f - distance);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte) (alpha * 255));
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, true);

                _rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f,
                    0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
                return _rounded;
            }
        }

        /// <summary>Makes an <see cref="Image"/> a rounded card of the given colour.</summary>
        public static Image AddRoundedImage(GameObject gameObject, Color color)
        {
            var image = gameObject.GetComponent<Image>();
            if (image == null)
            {
                image = gameObject.AddComponent<Image>();
            }
            image.sprite = RoundedSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = color;
            return image;
        }

        /// <summary>
        /// Puts a card behind every entry of each vertical list of menu entries under
        /// <paramref name="root"/> (entries are the children of a "Menu Options" object).
        /// Safe to call more than once.
        /// </summary>
        public static void DecorateMenuEntries(Transform root)
        {
#if UNITY_IOS || YARG_MOBILE_UI
            foreach (var group in root.GetComponentsInChildren<VerticalLayoutGroup>(true))
            {
                if (group.gameObject.name != "Menu Options")
                {
                    continue;
                }

                group.spacing = Mathf.Max(group.spacing, ENTRY_SPACING);
                foreach (Transform entry in group.transform)
                {
                    if (entry is RectTransform rect && entry.Find(CARD_NAME) == null)
                    {
                        AddCard(rect);
                    }
                }
            }
#endif
        }

        /// <summary>
        /// The touch layout for the main menu and game modes menu (they share one layout):
        /// the options fill the left side, the logo sits top right and the message of the day
        /// bottom right. Positions are in full-screen terms; <see cref="IosMenuLayout"/> then
        /// pulls everything into the safe area.
        /// </summary>
        public static void ApplyMainMenuLayout(Transform root)
        {
#if UNITY_IOS || YARG_MOBILE_UI
            if (root.Find("Menu Options") is RectTransform options)
            {
                var fitter = options.GetComponent<ContentSizeFitter>();
                if (fitter != null)
                {
                    fitter.enabled = false;
                }

                if (options.GetComponent<VerticalLayoutGroup>() is { } group)
                {
                    group.childControlWidth = true;
                    group.childForceExpandWidth = true;
                    group.childControlHeight = true;
                    group.childForceExpandHeight = true;
                    group.childAlignment = TextAnchor.MiddleLeft;
                    group.spacing = ENTRY_SPACING;
                }

                foreach (Transform entry in options)
                {
                    // Sized by the column, not by the label, so every card is the same.
                    if (entry.GetComponent<ContentSizeFitter>() is { } entryFitter)
                    {
                        entryFitter.enabled = false;
                    }
                    if (entry.GetComponent<HorizontalLayoutGroup>() is { } row)
                    {
                        row.childAlignment = TextAnchor.MiddleLeft;
                    }

                    // "NEW" badges all in one place, just left of the chevron.
                    if (entry.Find("Badge Container") is RectTransform badge)
                    {
                        var element = badge.GetComponent<LayoutElement>() ?? badge.gameObject.AddComponent<LayoutElement>();
                        element.ignoreLayout = true;
                        badge.anchorMin = badge.anchorMax = new Vector2(1f, 0.5f);
                        badge.pivot = new Vector2(1f, 0.5f);
                        badge.anchoredPosition = new Vector2(-BADGE_RIGHT, 0f);

                        // The badge itself fills its holder, so every badge ends at the same place.
                        if (badge.childCount > 0 && badge.GetChild(0) is RectTransform inner)
                        {
                            var size = inner.rect.size;
                            if (size.x > 1f && size.y > 1f)
                            {
                                badge.sizeDelta = size;
                            }
                            inner.anchorMin = Vector2.zero;
                            inner.anchorMax = Vector2.one;
                            inner.pivot = new Vector2(0.5f, 0.5f);
                            inner.offsetMin = inner.offsetMax = Vector2.zero;
                        }
                    }

                    foreach (var text in entry.GetComponentsInChildren<TextMeshProUGUI>(true))
                    {
                        if (text.transform.parent == entry)
                        {
                            text.fontSize *= ENTRY_TEXT_SCALE;
                        }
                    }
                }
            }

            if (root.Find("Logo") is RectTransform logo)
            {
                // The version line ("v0.15 - iOS Build N - ...") right-aligned under the logo,
                // shrinking to fit instead of running off the screen.
                if (logo.Find("Version") is RectTransform version)
                {
                    if (version.GetComponent<TextMeshProUGUI>() is { } versionText)
                    {
                        versionText.enableAutoSizing = true;
                        versionText.fontSizeMin = 12f;
                        versionText.fontSizeMax = 22f; // Scaled up with the logo.
                        versionText.enableWordWrapping = false;
                    }
                }
            }

            // Only the options and the logo: the message of the day and the social links go.
            foreach (var name in new[] { "Socials", "Message of the Day" })
            {
                if (root.Find(name) is { } extra)
                {
                    extra.gameObject.SetActive(false);
                }
            }

            // Positions: landscape or portrait, redone whenever the phone is turned.
            if (root.GetComponent<MainMenuOrientation>() == null)
            {
                root.gameObject.AddComponent<MainMenuOrientation>();
            }
#endif
        }

        /// <summary>Lays the main menu out for the current orientation whenever it changes.</summary>
        private sealed class MainMenuOrientation : MonoBehaviour
        {
            private Vector2 _laidOutFor = new(-1f, -1f);

            private void LateUpdate()
            {
                // Redone when the phone turns and when the canvas size settles (starting up in
                // portrait, the canvas is still its landscape size for the first frames).
                var canvas = GetComponentInParent<Canvas>();
                var size = canvas != null && canvas.rootCanvas.transform is RectTransform rect ? rect.rect.size : Vector2.zero;
                size = new Vector2(Mathf.Round(size.x), Mathf.Round(size.y));
                if (IosMenuLayout.IsPortrait != (size.y > size.x))
                {
                    return; // The canvas has not caught up with the screen yet.
                }
                if (size != _laidOutFor)
                {
                    _laidOutFor = size;
                    LayoutMainMenu(transform, IosMenuLayout.IsPortrait);
                }
            }
        }

        /// <summary>
        /// Landscape: the options fill the left column, the logo sits top right.
        /// Portrait: the logo is centred in the top quarter and the options are full-width
        /// cards filling the rest of the screen.
        /// </summary>
        private static void LayoutMainMenu(Transform root, bool portrait)
        {
            if (root.Find("Menu Options") is RectTransform options)
            {
                options.pivot = new Vector2(0f, 0.5f);
                if (portrait)
                {
                    IosMenuLayout.Place(options, new Vector2(0f, 0f), new Vector2(1f, PORTRAIT_MENU_TOP));
                    options.offsetMin = new Vector2(PORTRAIT_SIDE + 30f, PORTRAIT_MENU_BOTTOM);
                    options.offsetMax = new Vector2(-PORTRAIT_SIDE, 0f);
                }
                else
                {
                    IosMenuLayout.Place(options, new Vector2(0f, 0f), new Vector2(MENU_COLUMN, 1f));
                    options.offsetMin = new Vector2(MENU_LEFT, MENU_BOTTOM);
                    options.offsetMax = new Vector2(0f, -MENU_TOP);
                }
            }

            if (root.Find("Logo") is RectTransform logo)
            {
                var version = logo.Find("Version") as RectTransform;
                var versionText = version != null ? version.GetComponent<TextMeshProUGUI>() : null;
                if (portrait)
                {
                    // Centred in the top quarter, the version line centred under it.
                    IosMenuLayout.Place(logo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
                    logo.pivot = new Vector2(0.5f, 0.5f);
                    logo.anchoredPosition = new Vector2(0f, -(1f - PORTRAIT_MENU_TOP) / 2f * CanvasHeight(logo) + 30f);
                    logo.localScale = Vector3.one * PORTRAIT_LOGO_SCALE;
                    if (version != null)
                    {
                        version.anchorMin = new Vector2(0f, 0f);
                        version.anchorMax = new Vector2(1f, 0f);
                        version.pivot = new Vector2(0.5f, 1f);
                        version.offsetMin = new Vector2(-VERSION_EXTRA_WIDTH / 2f, -VERSION_HEIGHT);
                        version.offsetMax = new Vector2(VERSION_EXTRA_WIDTH / 2f, 0f);
                    }
                    if (versionText != null)
                    {
                        versionText.alignment = TextAlignmentOptions.Top;
                    }
                }
                else
                {
                    IosMenuLayout.Place(logo, new Vector2(1f, 1f), new Vector2(1f, 1f));
                    logo.pivot = new Vector2(1f, 1f);
                    logo.anchoredPosition = new Vector2(-SIDE_MARGIN, -LOGO_TOP);
                    logo.localScale = Vector3.one * LOGO_SCALE;
                    if (version != null)
                    {
                        version.anchorMin = new Vector2(0f, 0f);
                        version.anchorMax = new Vector2(1f, 0f);
                        version.pivot = new Vector2(1f, 1f);
                        version.offsetMin = new Vector2(-VERSION_EXTRA_WIDTH, -VERSION_HEIGHT);
                        version.offsetMax = new Vector2(0f, 0f);
                    }
                    if (versionText != null)
                    {
                        versionText.alignment = TextAlignmentOptions.TopRight;
                    }
                }
            }
        }

        /// <summary>The height of the canvas an element is on, in its units.</summary>
        private static float CanvasHeight(Transform element)
        {
            var canvas = element.GetComponentInParent<Canvas>();
            return canvas != null && canvas.rootCanvas.transform is RectTransform rect ? rect.rect.height : 1920f;
        }

        private const float PORTRAIT_MENU_TOP = 0.72f; // The options fill the screen below this.
        private const float PORTRAIT_SIDE = 40f;
        private const float PORTRAIT_MENU_BOTTOM = 300f; // Above the help bar and the now-playing card.
        private const float PORTRAIT_LOGO_SCALE = 1.5f;
        private const float MENU_COLUMN = 0.42f; // Width of the options column (screen fraction).
        private const float MENU_LEFT = 70f;
        private const float MENU_TOP = 110f; // Below the status line (FPS, clock).
        private const float MENU_BOTTOM = 100f; // Above the help bar.
        private const float SIDE_MARGIN = 60f;
        private const float LOGO_TOP = 60f;
        private const float ENTRY_TEXT_SCALE = 1.2f;
        private const float LOGO_SCALE = 2.1f;
        private const float BADGE_RIGHT = 80f; // Room for the chevron.
        private const float VERSION_EXTRA_WIDTH = 260f;
        private const float VERSION_HEIGHT = 44f;

        private static void AddCard(RectTransform entry)
        {
            // Before the card exists, so its own chevron text is not picked up.
            var label = entry.GetComponentInChildren<TextMeshProUGUI>(true);

            var card = new GameObject(CARD_NAME, typeof(RectTransform));
            var rect = (RectTransform) card.transform;
            rect.SetParent(entry, false);
            rect.SetAsFirstSibling();

            // Out of the entry's layout, a fixed width from the entry's left edge, so every
            // card is the same size whatever the length of its label.
            card.AddComponent<LayoutElement>().ignoreLayout = true;
            // Across the whole entry (entries fill the menu column), reaching a little left
            // to sit behind the selection marker.
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = new Vector2(CARD_LEFT, -CARD_EXTRA_HEIGHT / 2f);
            rect.offsetMax = new Vector2(0f, CARD_EXTRA_HEIGHT / 2f);

            // The card's image is the tap target; taps go up to the entry's button.
            AddRoundedImage(card, CardColor).raycastTarget = true;

            var chevron = new GameObject("Chevron", typeof(RectTransform));
            var chevronRect = (RectTransform) chevron.transform;
            chevronRect.SetParent(rect, false);
            chevronRect.anchorMin = new Vector2(1f, 0f);
            chevronRect.anchorMax = new Vector2(1f, 1f);
            chevronRect.pivot = new Vector2(1f, 0.5f);
            chevronRect.sizeDelta = new Vector2(60f, 0f);
            chevronRect.anchoredPosition = new Vector2(-12f, 0f);

            var text = chevron.AddComponent<TextMeshProUGUI>();
            if (label != null)
            {
                text.font = label.font;
                text.fontSize = label.fontSize * 0.8f;
            }
            text.text = ">";
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 1f, 1f, 0.75f);
            text.raycastTarget = false;
        }
    }
}
