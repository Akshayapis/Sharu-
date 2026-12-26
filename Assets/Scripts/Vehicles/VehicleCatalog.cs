using System.Collections.Generic;
using UnityEngine;
using RoyalSheru.Core;

namespace RoyalSheru.Vehicles
{
    [System.Serializable]
    public class VehicleDefinition
    {
        public string Id;
        public string DisplayName;
        public VehicleKind Kind;
        public int Price;
        public float TopSpeed;
        public float Acceleration;
        public Color BodyColor;

        public VehicleDefinition(string id, string name, VehicleKind kind, int price, float topSpeed, float acceleration, Color color)
        {
            Id = id;
            DisplayName = name;
            Kind = kind;
            Price = price;
            TopSpeed = topSpeed;
            Acceleration = acceleration;
            BodyColor = color;
        }
    }

    public static class VehicleCatalog
    {
        private static readonly List<VehicleDefinition> Definitions = new List<VehicleDefinition>
        {
            new VehicleDefinition("royal_sedan", "Royal Sedan", VehicleKind.LuxuryCar, 0, 34f, 20f, new Color(0.55f, 0.025f, 0.04f)),
            new VehicleDefinition("street_bike", "Street Bike", VehicleKind.SportsBike, 0, 38f, 24f, new Color(0.08f, 0.10f, 0.14f)),
            new VehicleDefinition("gold_suv", "Gold Crown SUV", VehicleKind.SUV, 18000, 30f, 17f, new Color(0.72f, 0.52f, 0.12f)),
            new VehicleDefinition("desert_jeep", "Desert Jeep", VehicleKind.Jeep, 12000, 28f, 18f, new Color(0.45f, 0.30f, 0.12f)),
            new VehicleDefinition("royal_superbike", "Royal Superbike", VehicleKind.Superbike, 24000, 46f, 29f, new Color(0.65f, 0.03f, 0.06f)),
            new VehicleDefinition("downtown_gt", "Downtown GT", VehicleKind.Car, 16000, 42f, 25f, new Color(0.08f, 0.28f, 0.55f)),
            new VehicleDefinition("police_interceptor", "Police Interceptor", VehicleKind.PoliceCar, 0, 40f, 23f, new Color(0.04f, 0.08f, 0.18f)),
            new VehicleDefinition("street_racer", "Street Racer", VehicleKind.RacingCar, 30000, 50f, 30f, new Color(0.85f, 0.85f, 0.88f)),
            new VehicleDefinition("royal_heli", "Royal Helicopter", VehicleKind.Helicopter, 45000, 42f, 18f, new Color(0.48f, 0.025f, 0.055f)),
            new VehicleDefinition("city_aircraft", "City Aircraft", VehicleKind.Aircraft, 60000, 55f, 20f, new Color(0.85f, 0.85f, 0.80f))
        };

        public static IReadOnlyList<VehicleDefinition> All => Definitions;
        public static VehicleDefinition Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return Definitions.Find(item => item.Id == id);
        }
    }
}
