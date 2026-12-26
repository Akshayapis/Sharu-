using System.Collections.Generic;
using UnityEngine;
using RoyalSheru.Core;
using RoyalSheru.Utils;

namespace RoyalSheru.Vehicles
{
    /// <summary>Original low-poly vehicle models, built entirely from Unity primitives.</summary>
    public static class VehicleFactory
    {
        public static GameObject Create(VehicleDefinition definition, Vector3 position)
        {
            GameObject root = UnityObjectFactory.Empty(definition.DisplayName, position);
            root.layer = GameConstants.VehicleLayer;
            VehicleController controller = root.AddComponent<VehicleController>();
            controller.Definition = definition;
            controller.Build();
            VehicleInteraction interaction = root.AddComponent<VehicleInteraction>();
            interaction.Vehicle = controller;
            return root;
        }
    }
}
