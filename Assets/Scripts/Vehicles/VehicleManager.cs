using System.Collections.Generic;
using UnityEngine;
using RoyalSheru.AI;
using RoyalSheru.Characters;
using RoyalSheru.Core;
using RoyalSheru.Save;
using RoyalSheru.World;

namespace RoyalSheru.Vehicles
{
    /// <summary>Owns the playable fleet, traffic, convoy and summoned character AI.</summary>
    public class VehicleManager : MonoBehaviour
    {
        public List<VehicleController> Vehicles = new List<VehicleController>();
        public List<VehicleController> PlayerVehicles = new List<VehicleController>();
        public List<TrafficAI> Traffic = new List<TrafficAI>();
        public List<ConvoyController> Convoy = new List<ConvoyController>();
        public List<NPCController> Followers = new List<NPCController>();
        private WorldBuilder world;
        private bool initialized;
        private static readonly string[] PaintNames = { "Royal Red", "Midnight Blue", "Gold Crown", "Pearl White", "Forest Green" };
        private static readonly Color[] PaintColors = {
            new Color(0.55f, 0.025f, 0.04f), new Color(0.04f, 0.12f, 0.38f), new Color(0.85f, 0.58f, 0.10f),
            new Color(0.92f, 0.92f, 0.88f), new Color(0.08f, 0.30f, 0.16f)
        };

        public void Initialize(WorldBuilder worldBuilder)
        {
            if (initialized) return;
            initialized = true;
            world = worldBuilder;
            VehicleController sedan = SpawnRaw("royal_sedan", new Vector3(-45f, 0.5f, -57f));
            VehicleController bike = SpawnRaw("street_bike", new Vector3(-37f, 0.5f, -57f));
            if (sedan != null) PlayerVehicles.Add(sedan);
            if (bike != null) PlayerVehicles.Add(bike);
            SpawnRaw("desert_jeep", new Vector3(-45f, 0.5f, -88f));
            SpawnRaw("police_interceptor", new Vector3(45f, 0.5f, 20f));
            SpawnTraffic(7);
            SpawnCivilians(8);
        }

        public VehicleController SpawnRaw(string id, Vector3 position)
        {
            VehicleDefinition definition = VehicleCatalog.Get(id);
            if (definition == null)
            {
                Debug.LogWarning("Royal Sheru cannot spawn unknown vehicle ID: " + id);
                return null;
            }
            GameObject root = VehicleFactory.Create(definition, position);
            if (root == null) return null;
            VehicleController vehicle = root.GetComponent<VehicleController>();
            if (vehicle == null)
            {
                Destroy(root);
                return null;
            }
            Vehicles.Add(vehicle);
            GameManager manager = GameManager.Instance;
            if (manager != null && manager.Save != null) ApplySavedPaint(vehicle);
            return vehicle;
        }

        public VehicleController SpawnVehicle(string id, Vector3? position = null, bool requireUnlock = true)
        {
            VehicleDefinition definition = VehicleCatalog.Get(id);
            GameManager manager = GameManager.Instance;
            if (definition == null || manager == null || manager.Save == null) return null;
            if (requireUnlock && !manager.Save.IsVehicleUnlocked(id))
            {
                if (manager.UI != null) manager.UI.ShowToast("Unlock " + definition.DisplayName + " in the Garage first.");
                return null;
            }
            Vector3 spawn = position ?? GetSpawnPosition();
            VehicleController vehicle = SpawnRaw(id, spawn);
            if (vehicle == null) return null;
            if (!PlayerVehicles.Contains(vehicle)) PlayerVehicles.Add(vehicle);
            if (manager.UI != null) manager.UI.ShowToast(definition.DisplayName + " spawned. Walk up and press Interact.");
            return vehicle;
        }

        public VehicleController BuyAndSpawn(string id)
        {
            VehicleDefinition definition = VehicleCatalog.Get(id);
            GameManager manager = GameManager.Instance;
            if (definition == null || manager == null || manager.Save == null) return null;
            if (manager.Save.IsVehicleUnlocked(id)) return SpawnVehicle(id);
            if (!manager.Save.Spend(definition.Price))
            {
                if (manager.UI != null) manager.UI.ShowToast("Not enough money. Complete missions to earn cash.");
                return null;
            }
            manager.Save.UnlockVehicle(id);
            return SpawnVehicle(id, null, false);
        }

        private void ApplySavedPaint(VehicleController vehicle)
        {
            if (vehicle == null || vehicle.Definition == null) return;
            GameManager manager = GameManager.Instance;
            if (manager == null || manager.Save == null) return;
            string selected = manager.Save.GetVehiclePaint(vehicle.Definition.Id);
            for (int i = 0; i < PaintNames.Length; i++)
                if (PaintNames[i] == selected) vehicle.SetPaintColor(PaintColors[i]);
        }

        public void CyclePaint(VehicleController vehicle)
        {
            if (vehicle == null || vehicle.Definition == null) return;
            GameManager manager = GameManager.Instance;
            if (manager == null || manager.Save == null) return;
            SaveSystem save = manager.Save;
            string selected = save.GetVehiclePaint(vehicle.Definition.Id);
            int index = 0;
            for (int i = 0; i < PaintNames.Length; i++) if (PaintNames[i] == selected) index = i;
            index = (index + 1) % PaintNames.Length;
            save.SetVehiclePaint(vehicle.Definition.Id, PaintNames[index]);
            PlayerVehicles.RemoveAll(owned => owned == null);
            foreach (VehicleController owned in PlayerVehicles)
                if (owned.Definition != null && owned.Definition.Id == vehicle.Definition.Id)
                    owned.SetPaintColor(PaintColors[index]);
            vehicle.SetPaintColor(PaintColors[index]);
            if (manager.UI != null) manager.UI.ShowToast(vehicle.Definition.DisplayName + " paint: " + PaintNames[index]);
        }

        public VehicleController GetPlayerVehicle(string id)
        {
            GameManager manager = GameManager.Instance;
            PlayerController player = manager != null ? manager.Player : null;
            if (player != null && player.CurrentVehicle != null && player.CurrentVehicle.Definition != null && player.CurrentVehicle.Definition.Id == id)
                return player.CurrentVehicle;
            return PlayerVehicles.FindLast(vehicle => vehicle != null && vehicle.Definition != null && vehicle.Definition.Id == id);
        }

        public Vector3 GetSpawnPosition()
        {
            GameManager manager = GameManager.Instance;
            PlayerController player = manager != null ? manager.Player : null;
            if (player == null) return world != null ? world.PlayerSpawn : Vector3.zero;
            Transform vehicleTransform = player.CurrentVehicle != null ? player.CurrentVehicle.transform : player.transform;
            return player.transform.position + vehicleTransform.forward * 6f + vehicleTransform.right * 3f + Vector3.up * 0.5f;
        }

        public void SpawnTraffic(int count)
        {
            if (world == null || world.RoadNodes.Count == 0) return;
            string[] ids = { "downtown_gt", "royal_sedan", "gold_suv", "street_racer" };
            for (int i = 0; i < count; i++)
            {
                Vector3 position = world.RoadNodes[Random.Range(0, world.RoadNodes.Count)];
                position.y = 0.5f;
                VehicleController vehicle = SpawnRaw(ids[Random.Range(0, ids.Length)], position);
                if (vehicle == null) continue;
                vehicle.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                TrafficAI ai = vehicle.gameObject.AddComponent<TrafficAI>();
                ai.Vehicle = vehicle;
                ai.World = world;
                ai.Destination = world.RoadNodes[Random.Range(0, world.RoadNodes.Count)];
                Traffic.Add(ai);
            }
        }

        public void SpawnCivilians(int count)
        {
            if (world == null || world.RoadNodes.Count == 0) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 position = world.RoadNodes[Random.Range(0, world.RoadNodes.Count)] + new Vector3(Random.Range(-8f, 8f), 1f, Random.Range(-8f, 8f));
                NPCController.Create(NPCRole.Civilian, "City civilian " + i, position);
            }
        }

        public void SpawnConvoy()
        {
            GameManager manager = GameManager.Instance;
            PlayerController player = manager != null ? manager.Player : null;
            if (player == null) return;
            ClearConvoy();
            string[] ids = { "royal_sedan", "gold_suv" };
            for (int i = 0; i < ids.Length; i++)
            {
                Vector3 position = player.transform.position - player.transform.forward * (8f + i * 5f) + player.transform.right * (i == 0 ? -4f : 4f) + Vector3.up * 0.5f;
                VehicleController vehicle = SpawnRaw(ids[i], position);
                if (vehicle == null) continue;
                ConvoyController ai = vehicle.gameObject.AddComponent<ConvoyController>();
                ai.Vehicle = vehicle;
                ai.Target = player.transform;
                ai.Offset = new Vector3(i == 0 ? -4f : 4f, 0f, -8f - i * 5f);
                Convoy.Add(ai);
            }
            if (manager.UI != null) manager.UI.ShowToast("Royal convoy is following you.");
        }

        public void ClearConvoy()
        {
            foreach (ConvoyController item in Convoy)
            {
                if (item == null || item.Vehicle == null) continue;
                Vehicles.Remove(item.Vehicle);
                Destroy(item.Vehicle.gameObject);
            }
            Convoy.Clear();
        }

        public void CallBodyguards()
        {
            GameManager manager = GameManager.Instance;
            PlayerController player = manager != null ? manager.Player : null;
            if (player == null) return;
            RemoveFollowers(NPCRole.Bodyguard);
            for (int i = 0; i < 2; i++)
            {
                Vector3 position = player.transform.position + player.transform.right * (i == 0 ? -2f : 2f) + Vector3.up * 1f;
                NPCController guard = NPCController.Create(NPCRole.Bodyguard, "Royal bodyguard " + i, position, player.transform);
                if (guard != null) Followers.Add(guard);
            }
            if (manager.UI != null) manager.UI.ShowToast("Two black-suit bodyguards are protecting you.");
        }

        public void CallChhotu()
        {
            GameManager manager = GameManager.Instance;
            PlayerController player = manager != null ? manager.Player : null;
            if (player == null) return;
            RemoveFollowers(NPCRole.Chhotu);
            Vector3 position = player.transform.position + player.transform.right * 2f + Vector3.up * 1f;
            NPCController chhotu = NPCController.Create(NPCRole.Chhotu, "Chhotu Sheru", position, player.transform);
            if (chhotu != null) Followers.Add(chhotu);
            if (manager.UI != null) manager.UI.ShowToast("Chhotu Sheru: “Boss, I am ready for the city!”");
        }

        private void RemoveFollowers(NPCRole role)
        {
            Followers.RemoveAll(item =>
            {
                if (item == null) return true;
                if (item.Role == role)
                {
                    Destroy(item.gameObject);
                    return true;
                }
                return false;
            });
        }
    }
}
