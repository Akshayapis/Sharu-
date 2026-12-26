using RoyalSheru.Characters;
using RoyalSheru.Core;
using UnityEngine;

namespace RoyalSheru.World
{
    public class WorldMarker : Interactable
    {
        public string LocationName;
        public Vector3 Destination;
        private Vector3 initialPosition;

        private void Awake()
        {
            InteractionLabel = "Set GPS: " + LocationName;
            InteractionRadius = 4f;
            initialPosition = transform.position;
        }

        private void Update()
        {
            transform.position = initialPosition + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.25f);
            transform.Rotate(0f, 45f * Time.deltaTime, 0f);
        }

        public override void Interact(PlayerController player)
        {
            if (RoyalSheru.Core.GameManager.Instance != null)
                RoyalSheru.Core.GameManager.Instance.SetGPS(Destination, LocationName);
        }
    }
}
