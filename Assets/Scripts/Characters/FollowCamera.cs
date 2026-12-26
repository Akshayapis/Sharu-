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
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");
            Yaw += (mouseX * Sensitivity * 8f + InputBridge.CameraDelta.x * Sensitivity) * (InputBridge.CameraDelta.x != 0f ? 1f : 1f);
            Pitch = Mathf.Clamp(Pitch - mouseY * Sensitivity * 3f - InputBridge.CameraDelta.y * Sensitivity, 5f, 65f);
            float yaw = Yaw * Mathf.Deg2Rad;
            float pitch = Pitch * Mathf.Deg2Rad;
            Vector3 focus = Target.position + Vector3.up * (Target == null ? 1f : 1.5f);
            Vector3 offset = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch), -Mathf.Cos(yaw) * Mathf.Cos(pitch)) * Distance;
            Vector3 desired = focus + offset;
            if (cameraComponent != null)
            {
                if (Physics.Raycast(focus, desired - focus, out RaycastHit hit, Distance + 1f, ~ (1 << GameConstants.VehicleLayer)))
                    desired = focus + (desired - focus).normalized * Mathf.Max(1.5f, hit.distance - 0.35f);
            }
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-Time.deltaTime * 12f));
            transform.LookAt(focus);
        }
    }
}
