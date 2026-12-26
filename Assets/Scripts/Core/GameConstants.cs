using UnityEngine;

namespace RoyalSheru.Core
{
    public static class GameConstants
    {
        public const string GameTitle = "ROYAL SHERU";
        public const string GameSubtitle = "KING OF THE CITY";
        public const string SaveKey = "RoyalSheru.Save.v1";
        public const int WorldSize = 480;
        public const int GroundLayer = 0;
        public const int VehicleLayer = 6;
        public const int PlayerLayer = 7;

        public static readonly Color Gold = new Color(0.95f, 0.68f, 0.16f, 1f);
        public static readonly Color RoyalRed = new Color(0.48f, 0.025f, 0.055f, 1f);
        public static readonly Color Ink = new Color(0.025f, 0.028f, 0.04f, 1f);
        public static readonly Color Ivory = new Color(0.96f, 0.94f, 0.86f, 1f);
    }

    public enum VehicleKind
    {
        Car,
        LuxuryCar,
        SUV,
        Jeep,
        SportsBike,
        Superbike,
        PoliceCar,
        RacingCar,
        Helicopter,
        Aircraft
    }

    public enum WeaponKind
    {
        RoyalBaton,
        GoldChain,
        Taser
    }

    public enum WeatherKind
    {
        Clear,
        Rain,
        Fog
    }
}
