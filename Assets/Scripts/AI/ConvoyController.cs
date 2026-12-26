using UnityEngine;
using RoyalSheru.Vehicles;

namespace RoyalSheru.AI
{
    public class ConvoyController : MonoBehaviour
    {
        public VehicleController Vehicle;
        public Transform Target;
        public Vector3 Offset = new Vector3(4f, 0f, -7f);

        private void Update()
        {
            if (Vehicle == null || Target == null || Vehicle.Driver != null) return;
            RoyalSheru.Core.GameManager manager = RoyalSheru.Core.GameManager.Instance;
            if (manager != null && (!manager.GameStarted || manager.IsPaused)) return;
            Vector3 destination = Target.position + Target.right * Offset.x + Target.forward * Offset.z;
            Vector3 direction = destination - Vehicle.transform.position;
            direction.y = 0f;
            float distance = direction.magnitude;
            if (distance > 0.1f) direction.Normalize(); else direction = Vehicle.transform.forward;
            float angle = Vector3.SignedAngle(Vehicle.transform.forward, direction, Vector3.up);
            float throttle = distance > 7f ? 1f : distance < 3f ? -0.2f : 0.25f;
            Vehicle.SetAIInput(throttle, Mathf.Clamp(angle / 40f, -1f, 1f), distance < 3f ? 1f : 0f);
        }
    }
}
