using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YARG.Menu
{
    /// <summary>
    /// YARG mobile ports: every button, toggle, slider or field smaller than a fingertip gets an
    /// invisible hit area around it, so a tap near it counts (YARG's desktop menus have many
    /// small buttons: connect, delete, add, duplicate...). The look does not change. New menu
    /// items are picked up as they appear.
    /// </summary>
    public sealed class TouchTargets : MonoBehaviour
    {
        /// <summary>The smallest comfortable target, in inches (about 8 mm).</summary>
        private const float MIN_INCHES = 0.32f;
        private const float SCAN_INTERVAL = 0.5f;
        private const string AREA_NAME = "[Touch Area]";

        private readonly HashSet<int> _done = new();
        private readonly Vector3[] _corners = new Vector3[4];
        private Selectable[] _buffer = new Selectable[256];
        private float _nextScan;

#if UNITY_IOS || UNITY_ANDROID || YARG_MOBILE_UI
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject("[Touch Targets]");
            DontDestroyOnLoad(go);
            go.AddComponent<TouchTargets>();
        }
#endif

        private void Update()
        {
            if (Time.unscaledTime < _nextScan)
            {
                return;
            }
            _nextScan = Time.unscaledTime + SCAN_INTERVAL;

            if (Selectable.allSelectableCount > _buffer.Length)
            {
                _buffer = new Selectable[Selectable.allSelectableCount * 2];
            }
            int count = Selectable.AllSelectablesNoAlloc(_buffer);
            float minPixels = (Screen.dpi > 0f ? Screen.dpi : 400f) * MIN_INCHES;
            for (int i = 0; i < count; i++)
            {
                var selectable = _buffer[i];
                if (selectable != null && !_done.Contains(selectable.GetInstanceID()))
                {
                    Expand(selectable, minPixels);
                }
            }
        }

        private void Expand(Selectable selectable, float minPixels)
        {
            if (selectable.transform is not RectTransform rect)
            {
                _done.Add(selectable.GetInstanceID());
                return;
            }
            var canvas = selectable.GetComponentInParent<Canvas>();
            if (canvas == null || canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ||
                canvas.rootCanvas.name == "[Touch Guitar Overlay]")
            {
                _done.Add(selectable.GetInstanceID());
                return;
            }

            // On-screen size, in pixels (overlay canvases draw in screen space).
            rect.GetWorldCorners(_corners);
            float width = Mathf.Abs(_corners[2].x - _corners[0].x);
            float height = Mathf.Abs(_corners[2].y - _corners[0].y);
            if (width < 1f || height < 1f || rect.rect.width < 1f || rect.rect.height < 1f)
            {
                return; // Not laid out yet: try again on the next scan.
            }
            _done.Add(selectable.GetInstanceID());
            if ((width >= minPixels && height >= minPixels) || rect.Find(AREA_NAME) != null)
            {
                return;
            }

            // Extra room on each side, in the rect's own units.
            float extraX = Mathf.Max(0f, minPixels - width) / 2f * rect.rect.width / width;
            float extraY = Mathf.Max(0f, minPixels - height) / 2f * rect.rect.height / height;

            var area = new GameObject(AREA_NAME, typeof(RectTransform)) { layer = rect.gameObject.layer };
            var areaRect = (RectTransform) area.transform;
            areaRect.SetParent(rect, false);
            areaRect.SetAsFirstSibling();
            areaRect.anchorMin = Vector2.zero;
            areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = new Vector2(-extraX, -extraY);
            areaRect.offsetMax = new Vector2(extraX, extraY);
            area.AddComponent<LayoutElement>().ignoreLayout = true;
            var image = area.AddComponent<Image>();
            image.color = Color.clear; // Invisible, but still catches taps (passed on to the button).
            image.raycastTarget = true;
        }
    }
}
