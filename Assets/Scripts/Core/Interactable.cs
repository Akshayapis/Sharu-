using UnityEngine;

namespace RoyalSheru.Core
{
    /// <summary>Implemented by doors, vehicles, mission markers and other real world interactions.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public string InteractionLabel = "Interact";
        public float InteractionRadius = 3f;
        public abstract void Interact(RoyalSheru.Characters.PlayerController player);
    }
}
