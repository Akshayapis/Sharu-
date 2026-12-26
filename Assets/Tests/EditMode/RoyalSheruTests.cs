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
        public void VehicleCatalog_UnknownIdDoesNotFallBackToAnotherVehicle()
        {
            Assert.IsNull(VehicleCatalog.Get("not_a_real_vehicle"));
            Assert.IsNull(VehicleCatalog.Get(null));
        }

        [Test]
        public void VehicleFactory_UnknownDefinitionDoesNotCreateGameObject()
        {
            GameObject root = VehicleFactory.Create(null, Vector3.zero);
            Assert.IsNull(root);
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
        public void MissionSystem_UnknownIdDoesNotStartMission()
        {
            GameObject host = new GameObject("Mission test host");
            MissionSystem system = host.AddComponent<MissionSystem>();
            system.Initialize();
            Assert.IsFalse(system.StartMission("not_a_real_mission"));
            Assert.IsFalse(system.IsActive);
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
        public void VehiclePaint_IsSerializedPerVehicle()
        {
            RoyalSheruSaveData data = new RoyalSheruSaveData();
            data.vehiclePaints.Add(new VehiclePaintData("royal_sedan", "Midnight Blue"));
            string json = JsonUtility.ToJson(data);
            RoyalSheruSaveData loaded = JsonUtility.FromJson<RoyalSheruSaveData>(json);
            Assert.IsNotNull(loaded.vehiclePaints);
            Assert.AreEqual(1, loaded.vehiclePaints.Count);
            Assert.AreEqual("royal_sedan", loaded.vehiclePaints[0].vehicleId);
            Assert.AreEqual("Midnight Blue", loaded.vehiclePaints[0].paintName);
        }

        [Test]
        public void WorldHeightfield_IsFlatAtCitySpawn()
        {
            GameObject host = new GameObject("World test host");
            WorldBuilder world = host.AddComponent<WorldBuilder>();
            Assert.AreEqual(0f, world.HeightAt(0f, 0f), 0.001f);
            Object.DestroyImmediate(host);
        }

        [Test]
        public void StreamerDoesNotDeactivateCollidableMountains()
        {
            GameObject worldHost = new GameObject("Streamer world test");
            WorldBuilder world = worldHost.AddComponent<WorldBuilder>();
            GameObject mountain = new GameObject("Mountain");
            mountain.AddComponent<MeshFilter>();
            mountain.AddComponent<MeshRenderer>();
            BoxCollider collider = mountain.AddComponent<BoxCollider>();
            mountain.transform.position = new Vector3(1000f, 0f, 0f);
            world.StreamingObjects.Add(mountain);
            GameObject target = new GameObject("Streamer target");
            WorldStreamer streamer = worldHost.AddComponent<WorldStreamer>();
            streamer.Initialize(world, target.transform);
            streamer.RenderDistance = 1f;
            // Invoke the private streaming tick without requiring Play Mode.
            typeof(WorldStreamer).GetMethod("Update", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(streamer, null);
            Assert.IsTrue(mountain.activeSelf);
            Assert.IsTrue(collider.enabled);
            Assert.IsFalse(mountain.GetComponent<Renderer>().enabled);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(mountain);
            Object.DestroyImmediate(worldHost);
        }
    }
}
