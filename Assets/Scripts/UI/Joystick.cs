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
}
