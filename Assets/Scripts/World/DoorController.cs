using RoyalSheru.Characters;
using RoyalSheru.Core;
using UnityEngine;

namespace RoyalSheru.World
{
    public class DoorController : Interactable
    {
        public Transform Pivot;
        public float OpenAngle = 95f;
        public bool IsOpen;
        private float targetAngle;

        private void Awake()
        {
            InteractionLabel = "Open / close door";
            InteractionRadius = 3f;
            if (Pivot != null) targetAngle = Pivot.localEulerAngles.y;
        }

        private void Update()
        {
            if (Pivot == null) return;
            float current = Pivot.localEulerAngles.y;
            float next = Mathf.LerpAngle(current, targetAngle, Time.deltaTime * 7f);
            Pivot.localRotation = Quaternion.Euler(0f, next, 0f);
        }

        public override void Interact(PlayerController player)
        {
            IsOpen = !IsOpen;
            targetAngle = IsOpen ? OpenAngle : 0f;
            InteractionLabel = IsOpen ? "Close door" : "Open door";
        }
    }
}
