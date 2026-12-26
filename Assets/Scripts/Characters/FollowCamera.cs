using UnityEngine;
using RoyalSheru.Core;

namespace RoyalSheru.Characters
{
    public class FollowCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = 8f;
        public float Yaw;
        public float Pitch = 22f;
        public float Sensitivity = 0.12f;
        private Camera cameraComponent;

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
            if (cameraComponent == null) cameraComponent = gameObject.AddComponent<Camera>();
            cameraComponent.fieldOfView = 62f;
            cameraComponent.useOcclusionCulling = true;
            cameraComponent.nearClipPlane = 0.1f;
            cameraComponent.farClipPlane = 600f;
        }

        public void SetTarget(Transform target)
        {
            Target = target;
        }

        public Vector3 ForwardFlat
        {
            get
            {
                float radians = Yaw * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians)).normalized;
            }
        }

        private void LateUpdate()
        {
            if (Target == null) return;
            GameManager manager = GameManager.Instance;
            bool canLook = manager == null || (manager.GameStarted && !manager.IsPaused && (manager.Player == null || manager.Player.ControlsEnabled));
            float mouseX = canLook ? Input.GetAxis("Mouse X") : 0f;
            float mouseY = canLook ? Input.GetAxis("Mouse Y") : 0f;
            float touchX = canLook ? InputBridge.CameraDelta.x : 0f;
            float touchY = canLook ? InputBridge.CameraDelta.y : 0f;
            InputBridge.CameraDelta = Vector2.zero;
            Yaw += mouseX * Sensitivity * 8f + touchX * Sensitivity;
            Pitch = Mathf.Clamp(Pitch - mouseY * Sensitivity * 3f - touchY * Sensitivity, 5f, 65f);
            float yaw = Yaw * Mathf.Deg2Rad;
            float pitch = Pitch * Mathf.Deg2Rad;
            Vector3 focus = Target.position + Vector3.up * 1.5f;
            Vector3 offset = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), -Mathf.Cos(yaw) * Mathf.Cos(pitch)) * Distance;
            Vector3 desired = focus + offset;
            if (cameraComponent != null)
            {
                int cameraMask = ~((1 << GameConstants.VehicleLayer) | (1 << GameConstants.PlayerLayer));
                if (Physics.Raycast(focus, desired - focus, out RaycastHit hit, Distance + 1f, cameraMask))
                    desired = focus + (desired - focus).normalized * Mathf.Max(1.5f, hit.distance - 0.35f);
            }
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-Time.deltaTime * 12f));
            transform.LookAt(focus);
        }
    }
}
