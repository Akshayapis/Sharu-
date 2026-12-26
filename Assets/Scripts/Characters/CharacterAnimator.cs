using UnityEngine;

namespace RoyalSheru.Characters
{
    /// <summary>Procedural locomotion and action animation; no external animation dependency.</summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public LionRig Rig;
        public string CurrentState = "Idle";
        private float phase;

        private void Awake()
        {
            if (Rig == null) Rig = GetComponent<LionRig>();
        }

        public void UpdateAnimation(float speed, bool grounded, bool driving = false, bool attacking = false, bool interacting = false)
        {
            if (Rig == null) return;
            phase += Time.deltaTime * (2.5f + speed * 2.2f);
            CurrentState = driving ? "Driving" : attacking ? "Fighting" : interacting ? "Interacting" : !grounded ? "Jumping" : speed > 5f ? "Running" : speed > 0.15f ? "Walking" : "Idle";
            float swing = Mathf.Sin(phase) * Mathf.Clamp(speed / 5f, 0f, 1f) * 0.75f;
            if (Rig.LeftArm != null) Rig.LeftArm.localRotation = Quaternion.Euler(driving ? -65f : attacking ? -80f : -swing * 55f, 0f, 0f);
            if (Rig.RightArm != null) Rig.RightArm.localRotation = Quaternion.Euler(driving ? -65f : attacking ? -110f : swing * 55f, 0f, attacking ? -20f : 0f);
            if (Rig.LeftLeg != null) Rig.LeftLeg.localRotation = Quaternion.Euler(driving ? -55f : grounded ? swing * 65f : -25f, 0f, 0f);
            if (Rig.RightLeg != null) Rig.RightLeg.localRotation = Quaternion.Euler(driving ? -55f : grounded ? -swing * 65f : 25f, 0f, 0f);
            if (Rig.Tail != null) Rig.Tail.localRotation = Quaternion.Euler(10f, Mathf.Sin(phase * 0.7f) * 18f, 0f);
            if (Rig.Head != null) Rig.Head.localRotation = Quaternion.Euler(driving ? 8f : Mathf.Sin(phase * 0.45f) * 2f, 0f, 0f);
            if (Rig.VisualRoot != null)
            {
                float bob = grounded && speed > 0.15f ? Mathf.Abs(Mathf.Sin(phase)) * 0.055f : 0f;
                Rig.VisualRoot.localPosition = new Vector3(0f, bob, 0f);
            }
        }
    }
}
