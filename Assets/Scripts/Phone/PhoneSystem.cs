using UnityEngine;
using RoyalSheru.Core;
using RoyalSheru.UI;
using RoyalSheru.World;

namespace RoyalSheru.Phone
{
    /// <summary>Routes every in-game smartphone application to a real gameplay system.</summary>
    public class PhoneSystem : MonoBehaviour
    {
        public void OpenApp(string app)
        {
            GameManager manager = GameManager.Instance;
            if (manager == null || manager.UI == null || manager.Vehicles == null) return;
            if (manager.Audio != null) manager.Audio.PlayUI();
            switch (app)
            {
                case "Vehicle Spawn":
                    manager.UI.ShowGarage("Vehicle Spawn");
                    break;
                case "Character Customization":
                    manager.UI.ShowCustomization();
                    break;
                case "Bodyguard Calling":
                    manager.Vehicles.CallBodyguards();
                    manager.UI.ShowPhoneResult("Bodyguards called", "Two royal bodyguards are following and protecting you.");
                    break;
                case "Chhotu Sheru Calling":
                    manager.Vehicles.CallChhotu();
                    manager.UI.ShowPhoneResult("Chhotu Sheru called", "Chhotu Sheru is on the way to assist you.");
                    break;
                case "Convoy System":
                    manager.Vehicles.SpawnConvoy();
                    manager.UI.ShowPhoneResult("Convoy ready", "Two AI-driven royal vehicles are following you.");
                    break;
                case "Missions":
                    if (manager.Missions != null) manager.UI.ShowMissions();
                    break;
                case "GPS Map":
                    if (manager.World != null) manager.UI.ShowMap();
                    break;
                case "Weather":
                    manager.CycleWeather();
                    manager.UI.ShowPhoneResult("Weather updated", manager.DayNight != null ? "Current weather: " + manager.DayNight.Weather : "Weather changed");
                    break;
                case "Settings":
                    if (manager.Save != null) manager.UI.ShowSettings();
                    break;
                case "Weapon Selection":
                    manager.UI.ShowWeapons();
                    break;
            }
        }
    }
}
