using UnityEngine;
using UnityEngine.EventSystems;
using RoyalSheru.Core;

namespace RoyalSheru.UI
{
    public class Joystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform Knob;
        private RectTransform rect;
        private float radius = 55f;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
        }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);
        public void OnDrag(PointerEventData eventData)
        {
            if (rect == null) rect = GetComponent<RectTransform>();
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out local)) return;
            local = Vector2.ClampMagnitude(local, radius);
            if (Knob != null) Knob.anchoredPosition = local;
            InputBridge.Move = local / radius;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            InputBridge.Move = Vector2.zero;
            if (Knob != null) Knob.anchoredPosition = Vector2.zero;
        }
    }

    public class CameraTouchArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private Vector2 lastPosition;
        private bool dragging;

        public void OnPointerDown(PointerEventData eventData)
        {
            lastPosition = eventData.position;
            dragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            Vector2 delta = eventData.position - lastPosition;
            lastPosition = eventData.position;
            InputBridge.CameraDelta = new Vector2(delta.x * 0.12f, -delta.y * 0.12f);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            dragging = false;
            InputBridge.CameraDelta = Vector2.zero;
        }
    }
}
