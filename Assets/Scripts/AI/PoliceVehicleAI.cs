using UnityEngine;
using RoyalSheru.Characters;
using RoyalSheru.Vehicles;

namespace RoyalSheru.AI
{
    public class PoliceVehicleAI : MonoBehaviour
    {
        public VehicleController Vehicle;
        public PoliceSystem Police;
        public Vector3 PatrolPoint;
        private float sirenTimer;

        private void Update()
        {
            if (Vehicle == null || Police == null || Vehicle.Driver != null) return;
            Transform player = RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.Player != null
                ? RoyalSheru.Core.GameManager.Instance.Player.transform : null;
            bool chasing = Police.WantedLevel > 0 && player != null;
            Vector3 target = chasing ? player.position : PatrolPoint;
            if (Vehicle.IsFlying && chasing) target += Vector3.up * 18f;
            Vector3 direction = target - Vehicle.transform.position;
            direction.y = 0f;
            float distance = direction.magnitude;
            if (distance > 0.1f) direction.Normalize(); else direction = Vehicle.transform.forward;
            float angle = Vector3.SignedAngle(Vehicle.transform.forward, direction, Vector3.up);
            float steering = Mathf.Clamp(angle / 45f, -1f, 1f);
            float throttle = distance > (Vehicle.IsFlying ? 12f : 7f) ? 1f : distance < 4f ? -0.25f : 0.15f;
            float brake = distance < 3f && !Vehicle.IsFlying ? 1f : 0f;
            float vertical = Vehicle.IsFlying && chasing ? Mathf.Clamp((target.y - Vehicle.transform.position.y) * 0.15f, -1f, 1f) : 0f;
            Vehicle.SetAIInput(throttle, steering, brake, vertical);
            sirenTimer -= Time.deltaTime;
            if (chasing && sirenTimer <= 0f && RoyalSheru.Core.GameManager.Instance != null)
            {
                sirenTimer = 2.5f;
                RoyalSheru.Core.GameManager.Instance.Audio.PlaySiren(Vehicle.transform.position);
            }
            if (chasing && distance < 4f && player != null && !Vehicle.IsFlying)
            {
                PlayerController playerController = player.GetComponent<PlayerController>();
                if (playerController != null) playerController.TakeDamage(8f * Time.deltaTime);
            }
        }
    }
}
