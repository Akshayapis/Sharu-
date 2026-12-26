using UnityEngine;
using UnityEngine.EventSystems;
using RoyalSheru.Core;

namespace RoyalSheru.UI
{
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
