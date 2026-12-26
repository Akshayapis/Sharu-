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
            if (definition == null)
            {
                Debug.LogWarning("Royal Sheru could not create a vehicle with an unknown definition.");
                return null;
            }
            GameObject root = UnityObjectFactory.Empty(definition.DisplayName, position);
            root.layer = GameConstants.VehicleLayer;
            VehicleController controller = root.AddComponent<VehicleController>();
            controller.Definition = definition;
            controller.Build();
            VehicleInteraction interaction = root.AddComponent<VehicleInteraction>();
            interaction.Vehicle = controller;
            // Primitive children start on Default; put the whole vehicle on its gameplay layer.
            UnityObjectFactory.SetLayerRecursive(root, GameConstants.VehicleLayer);
            return root;
        }
    }
}
