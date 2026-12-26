using System.Collections.Generic;
using UnityEngine;
using RoyalSheru.AI;
using RoyalSheru.Characters;
using RoyalSheru.Core;
using RoyalSheru.Utils;
using RoyalSheru.Vehicles;

namespace RoyalSheru.Missions
{
    /// <summary>Real objective state machines for fifteen original open-world missions.</summary>
    public class MissionSystem : MonoBehaviour
    {
        public List<MissionDefinition> Definitions = new List<MissionDefinition>();
        public MissionDefinition ActiveDefinition { get; private set; }
        public bool IsActive => ActiveDefinition != null;
        public string ObjectiveText = "Choose a mission from the phone or Missions menu.";
        public int Stage { get; private set; }
        public float TimeRemaining { get; private set; }
        public int KillProgress { get; private set; }
        private MissionObjectiveMarker marker;
        private readonly List<NPCController> missionEnemies = new List<NPCController>();
        private int checkpointIndex;

        public void Initialize()
        {
            if (Definitions.Count > 0) return;
            Definitions.Add(new MissionDefinition("vip_delivery", "VIP Delivery", "Collect the VIP at the palace and deliver them to the shopping mall.", MissionKind.Deliver, new Vector3(45f, 0f, -57f), 1800f, 180f) { Pickup = new Vector3(-105f, 0f, 48f), RequiresPickup = true });
            Definitions.Add(new MissionDefinition("car_delivery", "Car Delivery", "Deliver the provided Downtown GT to the luxury houses.", MissionKind.VehicleDelivery, new Vector3(75f, 0f, 65f), 2200f, 180f) { RequiredVehicle = "downtown_gt", RewardVehicle = "downtown_gt" });
            Definitions.Add(new MissionDefinition("royal_convoy", "Royal Convoy Protection", "Call the convoy and escort it to Royal Stadium.", MissionKind.Convoy, new Vector3(120f, 0f, 5f), 2500f, 180f));
            Definitions.Add(new MissionDefinition("palace_defence", "Palace Defence", "Defeat three attackers outside the Royal Palace.", MissionKind.Defence, new Vector3(-105f, 0f, 48f), 3000f, 150f) { RequiredKills = 3 });
            Definitions.Add(new MissionDefinition("cargo_recovery", "Cargo Recovery", "Reach the airport cargo pad and interact with the recovered crate.", MissionKind.Interact, new Vector3(75f, 0f, -110f), 1600f, 150f));
            Definitions.Add(new MissionDefinition("rescue_mission", "Hospital Rescue", "Reach the hospital and interact to rescue the civilian.", MissionKind.Rescue, new Vector3(-45f, 0f, 20f), 1800f, 150f));
            Definitions.Add(new MissionDefinition("street_race", "Downtown Street Race", "Pass every checkpoint in a vehicle before the timer expires.", MissionKind.Race, Vector3.zero, 2600f, 120f) { Checkpoints = new[] { new Vector3(0f, 0f, 45f), new Vector3(75f, 0f, 75f), new Vector3(120f, 0f, 35f), new Vector3(0f, 0f, 0f) } });
            Definitions.Add(new MissionDefinition("police_escape", "Police Escape", "Earn three wanted stars, then break line of sight and reduce them to zero.", MissionKind.PoliceEscape, new Vector3(0f, 0f, 18f), 2000f, 180f));
            Definitions.Add(new MissionDefinition("treasure_mission", "Royal Treasure", "Enter the palace treasure room and interact with the chest.", MissionKind.Treasure, new Vector3(-75f, 0f, 120f), 4000f, 180f) { RewardVehicle = "royal_superbike" });
            Definitions.Add(new MissionDefinition("boss_challenge", "Boss Challenge", "Defeat the rival boss at Royal Stadium.", MissionKind.Boss, new Vector3(120f, 0f, 5f), 5000f, 150f) { RequiredKills = 1, RewardVehicle = "street_racer" });
            Definitions.Add(new MissionDefinition("fuel_run", "Fuel Run", "Collect fuel supplies at the garage and deliver them to the petrol pump.", MissionKind.Deliver, new Vector3(25f, 0f, -100f), 1400f, 150f) { Pickup = new Vector3(-45f, 0f, -88f), RequiresPickup = true });
            Definitions.Add(new MissionDefinition("airport_transfer", "Airport Transfer", "Drive the provided Desert Jeep to the airport landing area.", MissionKind.VehicleDelivery, new Vector3(75f, 0f, -110f), 2400f, 180f) { RequiredVehicle = "desert_jeep", RewardVehicle = "royal_heli" });
            Definitions.Add(new MissionDefinition("mall_shopping", "Mall Shopping", "Visit the shopping mall and interact with the royal shopping desk.", MissionKind.Interact, new Vector3(45f, 0f, -57f), 1200f, 120f));
            Definitions.Add(new MissionDefinition("desert_expedition", "Desert Expedition", "Explore the desert landmark before the expedition timer ends.", MissionKind.Reach, new Vector3(-150f, 0f, 135f), 2000f, 150f));
            Definitions.Add(new MissionDefinition("stadium_race", "Stadium Grand Prix", "Complete the stadium checkpoint circuit in a vehicle.", MissionKind.Race, Vector3.zero, 3200f, 90f) { Checkpoints = new[] { new Vector3(120f, 0f, 5f), new Vector3(155f, 0f, 35f), new Vector3(120f, 0f, 65f), new Vector3(85f, 0f, 35f), new Vector3(120f, 0f, 5f) } });
        }

        private void Update()
        {
            if (!IsActive) return;
            GameManager manager = GameManager.Instance;
            if (manager == null || manager.Player == null || !manager.GameStarted || manager.IsPaused) return;
            PlayerController player = manager.Player;
            if (ActiveDefinition.TimeLimit > 0f)
            {
                TimeRemaining -= Time.deltaTime;
                if (TimeRemaining <= 0f)
                {
                    FailActive("Time expired.");
                    return;
                }
            }
            switch (ActiveDefinition.Kind)
            {
                case MissionKind.PoliceEscape:
                    UpdatePoliceEscape(manager);
                    break;
                case MissionKind.Defence:
                case MissionKind.Boss:
                    ObjectiveText = ActiveDefinition.Title + ": defeated " + KillProgress + "/" + ActiveDefinition.RequiredKills;
                    if (KillProgress >= ActiveDefinition.RequiredKills) CompleteActive();
                    break;
                case MissionKind.Race:
                    UpdateRace(player);
                    break;
                case MissionKind.Deliver:
                    UpdateDelivery(player);
                    break;
                case MissionKind.VehicleDelivery:
                case MissionKind.AircraftDelivery:
                    UpdateVehicleDelivery(player);
                    break;
                case MissionKind.Convoy:
                    UpdateConvoy(manager, player);
                    break;
                case MissionKind.Reach:
                    ObjectiveText = "Explore " + ActiveDefinition.Title + " — follow the gold marker.";
                    if (FlatDistance(player.transform.position, ActiveDefinition.Target) <= ActiveDefinition.Radius) CompleteActive();
                    break;
                case MissionKind.Interact:
                case MissionKind.Rescue:
                case MissionKind.Treasure:
                    ObjectiveText = ActiveDefinition.Title + ": reach the marker and press Interact (E).";
                    break;
            }
        }

        private void UpdatePoliceEscape(GameManager manager)
        {
            if (manager.Police == null)
            {
                ObjectiveText = "Police response is unavailable.";
                return;
            }
            if (Stage == 0)
            {
                if (manager.Police.WantedLevel >= 3)
                {
                    Stage = 1;
                    SetMarker(ActiveDefinition.Target + Vector3.up * 2f);
                }
                ObjectiveText = "Earn three wanted stars, then break line of sight.";
                return;
            }
            if (manager.Police.WantedLevel == 0) CompleteActive();
            else ObjectiveText = "Escape police — wanted level " + manager.Police.WantedLevel + "/5";
        }

        private void UpdateDelivery(PlayerController player)
        {
            if (Stage == 0 && ActiveDefinition.RequiresPickup)
            {
                if (FlatDistance(player.transform.position, ActiveDefinition.Pickup) <= ActiveDefinition.Radius)
                {
                    Stage = 1;
                    SetMarker(ActiveDefinition.Target + Vector3.up * 2f);
                    ObjectiveText = "Pickup collected. Deliver to the gold marker.";
                }
                else ObjectiveText = "Collect the pickup at the gold marker.";
                return;
            }
            ObjectiveText = "Deliver to the gold marker.";
            if (FlatDistance(player.transform.position, ActiveDefinition.Target) <= ActiveDefinition.Radius) CompleteActive();
        }

        private void UpdateVehicleDelivery(PlayerController player)
        {
            bool correctVehicle = player.IsInVehicle && player.CurrentVehicle != null && player.CurrentVehicle.Definition != null &&
                (string.IsNullOrEmpty(ActiveDefinition.RequiredVehicle) || player.CurrentVehicle.Definition.Id == ActiveDefinition.RequiredVehicle);
            if (ActiveDefinition.Kind == MissionKind.AircraftDelivery && player.IsInVehicle && player.CurrentVehicle != null)
                correctVehicle = correctVehicle && player.CurrentVehicle.IsFlying;
            ObjectiveText = !player.IsInVehicle ? "Enter the provided mission vehicle." : !correctVehicle ? "Use the required mission vehicle: " + ActiveDefinition.RequiredVehicle : "Drive to the gold marker.";
            if (correctVehicle && FlatDistance(player.transform.position, ActiveDefinition.Target) <= ActiveDefinition.Radius) CompleteActive();
        }

        private void UpdateConvoy(GameManager manager, PlayerController player)
        {
            bool convoyReady = manager.Vehicles != null && manager.Vehicles.Convoy.Exists(item => item != null && item.Vehicle != null);
            ObjectiveText = convoyReady ? "Escort the royal convoy to Royal Stadium." : "Call the convoy from the phone, then reach the stadium.";
            if (convoyReady && FlatDistance(player.transform.position, ActiveDefinition.Target) <= ActiveDefinition.Radius) CompleteActive();
        }

        private void UpdateRace(PlayerController player)
        {
            if (ActiveDefinition.Checkpoints == null || ActiveDefinition.Checkpoints.Length == 0)
            {
                FailActive("Race checkpoints are missing.");
                return;
            }
            if (checkpointIndex < 0 || checkpointIndex >= ActiveDefinition.Checkpoints.Length)
            {
                FailActive("Race checkpoint index is invalid.");
                return;
            }
            if (!player.IsInVehicle)
            {
                ObjectiveText = "Enter a vehicle to start the race.";
                return;
            }
            Vector3 checkpoint = ActiveDefinition.Checkpoints[checkpointIndex];
            ObjectiveText = "Checkpoint " + (checkpointIndex + 1) + "/" + ActiveDefinition.Checkpoints.Length + " — follow the gold marker.";
            if (FlatDistance(player.transform.position, checkpoint) <= 7f)
            {
                checkpointIndex++;
                if (checkpointIndex >= ActiveDefinition.Checkpoints.Length) CompleteActive();
                else SetMarker(ActiveDefinition.Checkpoints[checkpointIndex] + Vector3.up * 2f);
            }
        }

        public bool StartMission(string id)
        {
            Initialize();
            GameManager manager = GameManager.Instance;
            if (manager == null) return false;
            if (IsActive)
            {
                if (manager.UI != null) manager.UI.ShowToast("Finish or cancel the active mission first.");
                return false;
            }
            MissionDefinition definition = Definitions.Find(item => item.Id == id);
            if (definition == null) return false;
            if (definition.Kind == MissionKind.Race && (definition.Checkpoints == null || definition.Checkpoints.Length == 0))
            {
                if (manager.UI != null) manager.UI.ShowToast("This race has no checkpoints.");
                return false;
            }

            ActiveDefinition = definition;
            Stage = 0;
            checkpointIndex = 0;
            KillProgress = 0;
            TimeRemaining = definition.TimeLimit;
            ObjectiveText = definition.Description;
            CleanupMarker();
            switch (definition.Kind)
            {
                case MissionKind.Convoy:
                    if (manager.Vehicles != null) manager.Vehicles.SpawnConvoy();
                    SetMarker(definition.Target + Vector3.up * 2f);
                    break;
                case MissionKind.Defence:
                case MissionKind.Boss:
                    SpawnMissionEnemies(definition);
                    SetMarker(definition.Target + Vector3.up * 2f);
                    break;
                case MissionKind.Race:
                    SetMarker(definition.Checkpoints[0] + Vector3.up * 2f);
                    break;
                case MissionKind.PoliceEscape:
                    if (manager.Police != null)
                    {
                        manager.Police.CommitCrime(3);
                        Stage = manager.Police.WantedLevel >= 3 ? 1 : 0;
                    }
                    SetMarker(definition.Target + Vector3.up * 2f);
                    break;
                case MissionKind.VehicleDelivery:
                case MissionKind.AircraftDelivery:
                    ProvideMissionVehicle(manager, definition);
                    SetMarker(definition.Target + Vector3.up * 2f);
                    break;
                default:
                    SetMarker(CurrentTarget + Vector3.up * 2f);
                    break;
            }
            if (manager.UI != null) manager.UI.ShowToast("Mission started: " + definition.Title);
            manager.RefreshHUD();
            return true;
        }

        private void ProvideMissionVehicle(GameManager manager, MissionDefinition definition)
        {
            if (manager == null || manager.Vehicles == null || string.IsNullOrEmpty(definition.RequiredVehicle)) return;
            VehicleDefinition vehicleDefinition = VehicleCatalog.Get(definition.RequiredVehicle);
            PlayerController player = manager.Player;
            if (vehicleDefinition == null || player == null)
            {
                if (manager.UI != null) manager.UI.ShowToast("The required mission vehicle is unavailable.");
                return;
            }
            Vector3 position = player.transform.position + player.transform.right * 5f + player.transform.forward * 5f + Vector3.up * 0.5f;
            VehicleController spawned = manager.Vehicles.SpawnRaw(definition.RequiredVehicle, position);
            if (spawned != null && manager.UI != null)
                manager.UI.ShowToast(vehicleDefinition.DisplayName + " provided for this mission.");
        }

        private void SpawnMissionEnemies(MissionDefinition definition)
        {
            int count = Mathf.Max(1, definition.RequiredKills);
            for (int i = 0; i < count; i++)
            {
                Vector3 position = definition.Target + new Vector3((i - (count - 1) * 0.5f) * 5f, 1f, 8f + i * 3f);
                NPCController enemy = NPCController.Create(NPCRole.Boss, "Rival " + (i + 1), position);
                if (enemy != null) missionEnemies.Add(enemy);
            }
        }

        public void InteractNearby(PlayerController player)
        {
            if (!IsActive || player == null) return;
            GameManager manager = GameManager.Instance;
            if (ActiveDefinition.Kind == MissionKind.Deliver && ActiveDefinition.RequiresPickup && Stage == 0 && FlatDistance(player.transform.position, ActiveDefinition.Pickup) <= ActiveDefinition.Radius + 2f)
            {
                Stage = 1;
                SetMarker(ActiveDefinition.Target + Vector3.up * 2f);
                ObjectiveText = "Pickup collected. Deliver to the gold marker.";
                return;
            }
            if ((ActiveDefinition.Kind == MissionKind.Interact || ActiveDefinition.Kind == MissionKind.Rescue || ActiveDefinition.Kind == MissionKind.Treasure) && FlatDistance(player.transform.position, ActiveDefinition.Target) <= ActiveDefinition.Radius + 2f)
            {
                CompleteActive();
                return;
            }
            if (manager != null && manager.UI != null) manager.UI.ShowToast("Move to the active gold objective marker.");
        }

        public void OnEnemyKilled(NPCController npc)
        {
            if (!IsActive || npc == null || !missionEnemies.Contains(npc)) return;
            if (ActiveDefinition.Kind != MissionKind.Defence && ActiveDefinition.Kind != MissionKind.Boss) return;
            KillProgress++;
            ObjectiveText = "Defeated " + KillProgress + "/" + ActiveDefinition.RequiredKills;
            if (KillProgress >= ActiveDefinition.RequiredKills) CompleteActive();
        }

        private Vector3 CurrentTarget => Stage == 0 && ActiveDefinition != null && ActiveDefinition.RequiresPickup ? ActiveDefinition.Pickup : ActiveDefinition != null ? ActiveDefinition.Target : Vector3.zero;

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private void SetMarker(Vector3 position)
        {
            if (marker == null)
            {
                GameObject markerObject = UnityObjectFactory.Cube("Mission objective", position, new Vector3(1.1f, 1.1f, 1.1f), UnityObjectFactory.CreateMaterial("Mission gold", GameConstants.Gold, 0.5f, 0.2f, true));
                marker = markerObject.AddComponent<MissionObjectiveMarker>();
                marker.MissionSystem = this;
                marker.InteractionLabel = "Mission objective — press Interact";
            }
            marker.SetPosition(position);
            marker.gameObject.SetActive(true);
        }

        private void CompleteActive()
        {
            if (!IsActive) return;
            MissionDefinition completed = ActiveDefinition;
            ActiveDefinition = null;
            Stage = 0;
            CleanupMarker();
            GameManager manager = GameManager.Instance;
            if (manager != null && manager.Save != null)
            {
                manager.Save.AddMoney(Mathf.RoundToInt(completed.Reward));
                manager.Save.CompleteMission(completed.Id);
                if (!string.IsNullOrEmpty(completed.RewardVehicle) && VehicleCatalog.Get(completed.RewardVehicle) != null)
                    manager.Save.UnlockVehicle(completed.RewardVehicle);
                manager.Save.Save();
            }
            ObjectiveText = "Mission complete: " + completed.Title + "  +$" + completed.Reward;
            if (manager != null && manager.UI != null) manager.UI.ShowMissionComplete(completed);
            if (manager != null) manager.RefreshHUD();
        }

        public void FailActive(string reason)
        {
            if (!IsActive) return;
            ActiveDefinition = null;
            Stage = 0;
            CleanupMarker();
            ObjectiveText = "Mission failed: " + reason;
            GameManager manager = GameManager.Instance;
            if (manager != null && manager.UI != null) manager.UI.ShowToast(ObjectiveText);
            if (manager != null) manager.RefreshHUD();
        }

        public void CancelActive() => FailActive("Mission cancelled.");

        private void CleanupMarker()
        {
            if (marker != null) Destroy(marker.gameObject);
            marker = null;
            foreach (NPCController enemy in missionEnemies)
                if (enemy != null) Destroy(enemy.gameObject);
            missionEnemies.Clear();
        }

        public string GetMissionState(string id)
        {
            if (IsActive && ActiveDefinition.Id == id) return "ACTIVE";
            GameManager manager = GameManager.Instance;
            if (manager != null && manager.Save != null && manager.Save.Data.completedMissions != null && manager.Save.Data.completedMissions.Contains(id)) return "COMPLETED";
            return "AVAILABLE";
        }
    }
}
