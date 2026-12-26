using System.Collections.Generic;
using UnityEngine;
using RoyalSheru.AI;
using RoyalSheru.Characters;
using RoyalSheru.Core;
using RoyalSheru.World;

namespace RoyalSheru.Vehicles
{
    /// <summary>Owns the playable fleet, traffic, convoy and summoned character AI.</summary>
    public class VehicleManager : MonoBehaviour
    {
        public List<VehicleController> Vehicles = new List<VehicleController>();
        public List<TrafficAI> Traffic = new List<TrafficAI>();
        public List<ConvoyController> Convoy = new List<ConvoyController>();
        public List<NPCController> Followers = new List<NPCController>();
        private WorldBuilder world;

        public void Initialize(WorldBuilder worldBuilder)
        {
            world = worldBuilder;
            SpawnRaw("royal_sedan", new Vector3(-45f, 0.5f, -57f));
            SpawnRaw("street_bike", new Vector3(-37f, 0.5f, -57f));
            SpawnRaw("desert_jeep", new Vector3(-45f, 0.5f, -88f));
            SpawnRaw("police_interceptor", new Vector3(45f, 0.5f, 20f));
            SpawnTraffic(7);
            SpawnCivilians(8);
        }

        public VehicleController SpawnRaw(string id, Vector3 position)
        {
            VehicleDefinition definition = VehicleCatalog.Get(id);
            GameObject root = VehicleFactory.Create(definition, position);
            VehicleController vehicle = root.GetComponent<VehicleController>();
            Vehicles.Add(vehicle);
            return vehicle;
        }

        public VehicleController SpawnVehicle(string id, Vector3? position = null, bool requireUnlock = true)
        {
            VehicleDefinition definition = VehicleCatalog.Get(id);
            if (requireUnlock && !RoyalSheru.Core.GameManager.Instance.Save.IsVehicleUnlocked(id))
            {
                if (RoyalSheru.Core.GameManager.Instance.UI != null) RoyalSheru.Core.GameManager.Instance.UI.ShowToast("Unlock " + definition.DisplayName + " in the Garage first.");
                return null;
            }
            Vector3 spawn = position ?? GetSpawnPosition();
            VehicleController vehicle = SpawnRaw(id, spawn);
            if (RoyalSheru.Core.GameManager.Instance.UI != null) RoyalSheru.Core.GameManager.Instance.UI.ShowToast(definition.DisplayName + " spawned. Walk up and press Interact.");
            return vehicle;
        }

        public VehicleController BuyAndSpawn(string id)
        {
            VehicleDefinition definition = VehicleCatalog.Get(id);
            if (RoyalSheru.Core.GameManager.Instance.Save.IsVehicleUnlocked(id)) return SpawnVehicle(id);
            if (!RoyalSheru.Core.GameManager.Instance.Save.Spend(definition.Price))
            {
                if (RoyalSheru.Core.GameManager.Instance.UI != null) RoyalSheru.Core.GameManager.Instance.UI.ShowToast("Not enough money. Complete missions to earn cash.");
                return null;
            }
            RoyalSheru.Core.GameManager.Instance.Save.UnlockVehicle(id);
            return SpawnVehicle(id, null, false);
        }

        public Vector3 GetSpawnPosition()
        {
            PlayerController player = RoyalSheru.Core.GameManager.Instance.Player;
            if (player == null) return world != null ? world.PlayerSpawn : Vector3.zero;
            Vector3 forward = player.IsInVehicle ? player.CurrentVehicle.transform.forward : player.transform.forward;
            Vector3 right = player.IsInVehicle ? player.CurrentVehicle.transform.right : player.transform.right;
            return player.transform.position + forward * 6f + right * 3f + Vector3.up * 0.5f;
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
            PlayerController player = RoyalSheru.Core.GameManager.Instance.Player;
            if (player == null) return;
            ClearConvoy();
            string[] ids = { "royal_sedan", "gold_suv" };
            for (int i = 0; i < ids.Length; i++)
            {
                Vector3 position = player.transform.position - player.transform.forward * (8f + i * 5f) + player.transform.right * (i == 0 ? -4f : 4f) + Vector3.up * 0.5f;
                VehicleController vehicle = SpawnRaw(ids[i], position);
                ConvoyController ai = vehicle.gameObject.AddComponent<ConvoyController>();
                ai.Vehicle = vehicle;
                ai.Target = player.transform;
                ai.Offset = new Vector3(i == 0 ? -4f : 4f, 0f, -8f - i * 5f);
                Convoy.Add(ai);
            }
            if (RoyalSheru.Core.GameManager.Instance.UI != null) RoyalSheru.Core.GameManager.Instance.UI.ShowToast("Royal convoy is following you.");
        }

        public void ClearConvoy()
        {
            foreach (ConvoyController item in Convoy)
                if (item != null && item.Vehicle != null) Destroy(item.Vehicle.gameObject);
            Convoy.Clear();
        }

        public void CallBodyguards()
        {
            PlayerController player = RoyalSheru.Core.GameManager.Instance.Player;
            if (player == null) return;
            RemoveFollowers(NPCRole.Bodyguard);
            for (int i = 0; i < 2; i++)
            {
                Vector3 position = player.transform.position + player.transform.right * (i == 0 ? -2f : 2f) + Vector3.up * 1f;
                NPCController guard = NPCController.Create(NPCRole.Bodyguard, "Royal bodyguard " + i, position, player.transform);
                Followers.Add(guard);
            }
            if (RoyalSheru.Core.GameManager.Instance.UI != null) RoyalSheru.Core.GameManager.Instance.UI.ShowToast("Two black-suit bodyguards are protecting you.");
        }

        public void CallChhotu()
        {
            PlayerController player = RoyalSheru.Core.GameManager.Instance.Player;
            if (player == null) return;
            RemoveFollowers(NPCRole.Chhotu);
            Vector3 position = player.transform.position + player.transform.right * 2f + Vector3.up * 1f;
            NPCController chhotu = NPCController.Create(NPCRole.Chhotu, "Chhotu Sheru", position, player.transform);
            Followers.Add(chhotu);
            if (RoyalSheru.Core.GameManager.Instance.UI != null) RoyalSheru.Core.GameManager.Instance.UI.ShowToast("Chhotu Sheru: “Boss, I am ready for the city!”");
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
