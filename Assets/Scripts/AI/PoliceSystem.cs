using System.Collections.Generic;
using UnityEngine;
using RoyalSheru.Characters;
using RoyalSheru.Core;
using RoyalSheru.Utils;
using RoyalSheru.Vehicles;
using RoyalSheru.World;

namespace RoyalSheru.AI
{
    /// <summary>Wanted stars, patrols, pursuit, search/decay, roadblocks and helicopter response.</summary>
    public class PoliceSystem : MonoBehaviour
    {
        public int WantedLevel { get; private set; }
        public List<PoliceVehicleAI> Units = new List<PoliceVehicleAI>();
        public List<NPCController> Officers = new List<NPCController>();
        public GameObject Roadblock { get; private set; }
        public PoliceVehicleAI Helicopter { get; private set; }
        private float lastCrimeTime = -100f;
        private float spawnTimer;
        private float decayTimer;
        private float roadblockTimer;
        private WorldBuilder world;

        public void Initialize(WorldBuilder worldBuilder)
        {
            world = worldBuilder;
            WantedLevel = RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.Save != null
                ? RoyalSheru.Core.GameManager.Instance.Save.Data.wantedLevel : 0;
            spawnTimer = 2f;
            for (int i = 0; i < 2 + WantedLevel; i++) SpawnPatrol();
        }

        private void Update()
        {
            GameManager manager = RoyalSheru.Core.GameManager.Instance;
            if (world == null || manager == null || manager.Player == null || !manager.GameStarted || manager.IsPaused) return;
            Units.RemoveAll(unit => unit == null || unit.Vehicle == null);
            Officers.RemoveAll(officer => officer == null);
            if (Helicopter != null && Helicopter.Vehicle == null) Helicopter = null;
            spawnTimer -= Time.deltaTime;
            decayTimer -= Time.deltaTime;
            if (WantedLevel > 0 && Time.time - lastCrimeTime > 18f && decayTimer <= 0f)
            {
                bool nearby = false;
                foreach (PoliceVehicleAI unit in Units)
                    if (unit != null && unit.Vehicle != null && Vector3.Distance(unit.Vehicle.transform.position, RoyalSheru.Core.GameManager.Instance.Player.transform.position) < 28f) nearby = true;
                if (!nearby)
                {
                    decayTimer = 7f;
                    SetWantedLevel(WantedLevel - 1);
                }
            }
            if (spawnTimer <= 0f)
            {
                spawnTimer = WantedLevel > 0 ? 4f : 12f;
                int desired = 2 + WantedLevel;
                if (Units.Count < desired) SpawnPatrol();
                if (WantedLevel >= 2 && Officers.Count < WantedLevel) SpawnOfficer();
            }
            if (WantedLevel >= 3 && Roadblock == null)
            {
                SpawnRoadblock();
                roadblockTimer = 35f;
            }
            if (roadblockTimer > 0f)
            {
                roadblockTimer -= Time.deltaTime;
                if (roadblockTimer <= 0f && Roadblock != null)
                {
                    Destroy(Roadblock);
                    Roadblock = null;
                }
            }
            if (WantedLevel >= 4 && Helicopter == null) SpawnHelicopter();
            if (WantedLevel == 0 && Helicopter != null && Helicopter.Vehicle != null && Vector3.Distance(Helicopter.Vehicle.transform.position, RoyalSheru.Core.GameManager.Instance.Player.transform.position) > 100f)
            {
                Destroy(Helicopter.gameObject);
                Helicopter = null;
            }
        }

        public void CommitCrime(int amount = 1)
        {
            lastCrimeTime = Time.time;
            decayTimer = 7f;
            SetWantedLevel(WantedLevel + Mathf.Max(1, amount));
            GameManager manager = RoyalSheru.Core.GameManager.Instance;
            if (manager != null && manager.Player != null && manager.Audio != null)
                manager.Audio.PlaySiren(manager.Player.transform.position);
        }

        public void SetWantedLevel(int level)
        {
            WantedLevel = Mathf.Clamp(level, 0, 5);
            if (RoyalSheru.Core.GameManager.Instance != null)
            {
                if (RoyalSheru.Core.GameManager.Instance.Save != null)
                {
                    RoyalSheru.Core.GameManager.Instance.Save.Data.wantedLevel = WantedLevel;
                    RoyalSheru.Core.GameManager.Instance.Save.Save();
                }
                RoyalSheru.Core.GameManager.Instance.RefreshHUD();
            }
        }

        public void ReduceWanted(int amount = 1) => SetWantedLevel(WantedLevel - amount);

        private void SpawnPatrol()
        {
            if (world == null || world.RoadNodes.Count == 0) return;
            PlayerController player = RoyalSheru.Core.GameManager.Instance != null ? RoyalSheru.Core.GameManager.Instance.Player : null;
            if (player == null) return;
            Vector3 position = world.RoadNodes[Random.Range(0, world.RoadNodes.Count)];
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 candidate = world.RoadNodes[Random.Range(0, world.RoadNodes.Count)];
                float distance = Vector3.Distance(candidate, player.transform.position);
                if (distance > 25f && distance < 100f) { position = candidate; break; }
            }
            position.y = 0.5f;
            GameObject root = VehicleFactory.Create(VehicleCatalog.Get("police_interceptor"), position);
            if (root == null) return;
            PoliceVehicleAI ai = root.AddComponent<PoliceVehicleAI>();
            ai.Vehicle = root.GetComponent<VehicleController>();
            ai.Police = this;
            ai.PatrolPoint = position;
            Units.Add(ai);
        }

        private void SpawnOfficer()
        {
            PlayerController player = RoyalSheru.Core.GameManager.Instance != null ? RoyalSheru.Core.GameManager.Instance.Player : null;
            if (player == null) return;
            Vector3 position = player.transform.position + new Vector3(Random.Range(-18f, 18f), 1f, Random.Range(-18f, 18f));
            NPCController officer = NPCController.Create(NPCRole.Police, "Police officer", position);
            if (officer != null) Officers.Add(officer);
        }

        private void SpawnRoadblock()
        {
            PlayerController player = RoyalSheru.Core.GameManager.Instance != null ? RoyalSheru.Core.GameManager.Instance.Player : null;
            if (player == null) return;
            Vector3 forward = player.IsInVehicle && player.CurrentVehicle != null ? player.CurrentVehicle.transform.forward : player.transform.forward;
            Vector3 center = player.transform.position + forward * 28f;
            center.y = 0.5f;
            Roadblock = UnityObjectFactory.Empty("Police roadblock", center);
            Material orange = UnityObjectFactory.CreateMaterial("Roadblock orange", new Color(1f, 0.25f, 0.02f), 0.1f, 0.4f);
            Material white = UnityObjectFactory.CreateMaterial("Roadblock white", Color.white, 0.1f, 0.4f);
            for (int i = -2; i <= 2; i++)
            {
                Vector3 local = Vector3.right * i * 3f;
                UnityObjectFactory.Cube("Roadblock barrier", local, new Vector3(2.6f, 1.1f, 0.5f), i % 2 == 0 ? orange : white, Roadblock.transform, true);
                UnityObjectFactory.Cube("Roadblock leg", local + Vector3.down * 0.8f, new Vector3(0.18f, 1.6f, 0.18f), white, Roadblock.transform);
            }
            Roadblock.transform.rotation = Quaternion.LookRotation(forward);
        }

        private void SpawnHelicopter()
        {
            PlayerController player = RoyalSheru.Core.GameManager.Instance != null ? RoyalSheru.Core.GameManager.Instance.Player : null;
            if (player == null) return;
            Vector3 position = player.transform.position - player.transform.forward * 35f + Vector3.up * 25f;
            GameObject root = VehicleFactory.Create(VehicleCatalog.Get("royal_heli"), position);
            if (root == null) return;
            PoliceVehicleAI ai = root.AddComponent<PoliceVehicleAI>();
            ai.Vehicle = root.GetComponent<VehicleController>();
            ai.Police = this;
            ai.PatrolPoint = position;
            Helicopter = ai;
            Units.Add(ai);
        }

        public void OnNpcKilled(NPCController npc)
        {
            Officers.RemoveAll(item => item == null || item == npc);
        }

        public void OnPlayerRespawn()
        {
            SetWantedLevel(0);
            lastCrimeTime = Time.time;
        }
    }
}
