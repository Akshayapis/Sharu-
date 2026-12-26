using RoyalSheru.Characters;
using RoyalSheru.Core;
using UnityEngine;

namespace RoyalSheru.Missions
{
    public class MissionObjectiveMarker : Interactable
    {
        public MissionSystem MissionSystem;
        private Vector3 initialPosition;

        private void Awake()
        {
            InteractionLabel = "Mission objective";
            InteractionRadius = 5f;
            initialPosition = transform.position;
        }

        private void Update()
        {
            transform.position = initialPosition + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.25f;
            transform.Rotate(0f, 60f * Time.deltaTime, 0f);
        }

        public void SetPosition(Vector3 position)
        {
            transform.position = position;
            initialPosition = position;
        }

        public override void Interact(PlayerController player)
        {
            if (MissionSystem != null) MissionSystem.InteractNearby(player);
        }
    }
}
