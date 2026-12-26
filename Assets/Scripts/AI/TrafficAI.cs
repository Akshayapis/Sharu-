using UnityEngine;
using RoyalSheru.Vehicles;
using RoyalSheru.World;

namespace RoyalSheru.AI
{
    public class TrafficAI : MonoBehaviour
    {
        public VehicleController Vehicle;
        public WorldBuilder World;
        public Vector3 Destination;
        private float decisionTimer;

        private void Update()
        {
            if (Vehicle == null || World == null || Vehicle.Driver != null || World.RoadNodes.Count == 0) return;
            RoyalSheru.Core.GameManager manager = RoyalSheru.Core.GameManager.Instance;
            if (manager != null && (!manager.GameStarted || manager.IsPaused)) return;
            decisionTimer -= Time.deltaTime;
            if (decisionTimer <= 0f || Vector3.Distance(Vehicle.transform.position, Destination) < 5f || World.RoadNodes.Count == 0)
            {
                decisionTimer = Random.Range(5f, 10f);
                Destination = World.RoadNodes[Random.Range(0, World.RoadNodes.Count)];
            }
            Vector3 direction = Destination - Vehicle.transform.position;
            direction.y = 0f;
            float distance = direction.magnitude;
            if (distance > 0.1f) direction.Normalize(); else direction = Vehicle.transform.forward;
            float angle = Vector3.SignedAngle(Vehicle.transform.forward, direction, Vector3.up);
            Vehicle.SetAIInput(distance > 5f ? 0.55f : 0f, Mathf.Clamp(angle / 50f, -1f, 1f), distance < 4f ? 1f : 0f);
            if (Vector3.Distance(Vehicle.transform.position, RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.Player != null ? RoyalSheru.Core.GameManager.Instance.Player.transform.position : Vector3.zero) > 280f)
            {
                Destination = World.RoadNodes[Random.Range(0, World.RoadNodes.Count)];
                Vehicle.transform.position = Destination + Vector3.up * 1f;
            }
        }
    }
}
