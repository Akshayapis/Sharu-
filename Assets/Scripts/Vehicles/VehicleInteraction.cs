using RoyalSheru.Characters;
using RoyalSheru.Core;

namespace RoyalSheru.Vehicles
{
    public class VehicleInteraction : Interactable
    {
        public VehicleController Vehicle;

        private void Awake()
        {
            InteractionLabel = "Enter vehicle";
            InteractionRadius = 3.5f;
        }

        public override void Interact(PlayerController player)
        {
            if (Vehicle != null) player.EnterVehicle(Vehicle);
        }
    }
}
