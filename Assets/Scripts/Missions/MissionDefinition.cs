using System;
using UnityEngine;

namespace RoyalSheru.Missions
{
    public enum MissionKind
    {
        Reach,
        Deliver,
        Interact,
        Rescue,
        Convoy,
        Defence,
        Race,
        PoliceEscape,
        Treasure,
        Boss,
        VehicleDelivery,
        AircraftDelivery
    }

    [Serializable]
    public class MissionDefinition
    {
        public string Id;
        public string Title;
        public string Description;
        public MissionKind Kind;
        public Vector3 Target;
        public Vector3 Pickup;
        public Vector3[] Checkpoints = new Vector3[0];
        public float Reward;
        public float TimeLimit;
        public float Radius = 5f;
        public int RequiredKills;
        public string RequiredVehicle;
        public string RewardVehicle;
        public bool RequiresPickup;

        public MissionDefinition(string id, string title, string description, MissionKind kind, Vector3 target, float reward, float timeLimit = 0f)
        {
            Id = id;
            Title = title;
            Description = description;
            Kind = kind;
            Target = target;
            Reward = reward;
            TimeLimit = timeLimit;
        }
    }
}
