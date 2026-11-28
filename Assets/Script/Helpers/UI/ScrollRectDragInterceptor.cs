using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YARG.Helpers.UI
{
    /// <summary>
    /// Thanks Unity...
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public class ScrollRectDragInterceptor : MonoBehaviour, IEndDragHandler, IBeginDragHandler
    {
        private ScrollRect scroll;

        private void Awake()
        {
            scroll = GetComponent<ScrollRect>();
        }

        // iOS port: on a touch screen, dragging is how lists scroll, so the scroll view keeps
        // handling drags (the desktop build stops it so a drag never moves the list).
        public void OnBeginDrag(PointerEventData data)
        {
#if !(UNITY_IOS || YARG_MOBILE_UI)
            scroll.StopMovement();
            scroll.enabled = false;
#endif
        }

        public void OnEndDrag(PointerEventData data)
        {
#if !(UNITY_IOS || YARG_MOBILE_UI)
            scroll.enabled = true;
#endif
        }
    }
}