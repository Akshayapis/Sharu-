using NUnit.Framework;
using UnityEngine;
using RoyalSheru.Missions;
using RoyalSheru.Save;
using RoyalSheru.Vehicles;
using RoyalSheru.World;

namespace RoyalSheru.Tests
{
    public class RoyalSheruTests
    {
        [Test]
        public void VehicleCatalog_ContainsPlayableGroundAndAirVehicles()
        {
            Assert.AreEqual(10, VehicleCatalog.All.Count);
            Assert.IsNotNull(VehicleCatalog.Get("royal_sedan"));
            Assert.IsNotNull(VehicleCatalog.Get("royal_heli"));
        }

        [Test]
        public void MissionCatalog_ContainsFifteenOriginalMissions()
        {
            GameObject host = new GameObject("Mission test host");
            MissionSystem system = host.AddComponent<MissionSystem>();
            system.Initialize();
            Assert.AreEqual(15, system.Definitions.Count);
            Assert.AreEqual(15, system.Definitions.FindAll(item => !string.IsNullOrEmpty(item.Id)).Count);
            Object.DestroyImmediate(host);
        }

        [Test]
        public void SaveProfile_HasPersistentDefaults()
        {
            RoyalSheruSaveData data = new RoyalSheruSaveData();
            Assert.Greater(data.money, 0);
            Assert.IsTrue(data.unlockedVehicles.Contains("royal_sedan"));
            Assert.IsTrue(data.unlockedVehicles.Contains("street_bike"));
        }

        [Test]
        public void WorldHeightfield_IsFlatAtCitySpawn()
        {
            GameObject host = new GameObject("World test host");
            WorldBuilder world = host.AddComponent<WorldBuilder>();
            Assert.AreEqual(0f, world.HeightAt(0f, 0f), 0.001f);
            Object.DestroyImmediate(host);
        }
    }
}
