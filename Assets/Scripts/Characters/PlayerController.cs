using UnityEngine;
using RoyalSheru.AI;
using RoyalSheru.Core;
using RoyalSheru.Save;
using RoyalSheru.Vehicles;

namespace RoyalSheru.Characters
{
    /// <summary>Third-person lion controller with keyboard and touch input, combat and vehicle ownership.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public LionRig Rig;
        public CharacterAnimator Animator;
        public FollowCamera CameraRig;
        public VehicleController CurrentVehicle { get; private set; }
        public bool IsInVehicle => CurrentVehicle != null;
        public float Health = 100f;
        public WeaponKind Weapon = WeaponKind.RoyalBaton;
        public bool ControlsEnabled = true;
        private CharacterController characterController;
        private float verticalVelocity;
        private float footstepTimer;
        private float attackTimer;
        private float interactTimer;
        private bool initialized;

        public void Initialize(FollowCamera cameraRig)
        {
            CameraRig = cameraRig;
            Rig = GetComponentInChildren<LionRig>();
            Animator = GetComponentInChildren<CharacterAnimator>();
            characterController = GetComponent<CharacterController>();
            if (characterController == null) characterController = gameObject.AddComponent<CharacterController>();
            characterController.radius = 0.42f;
            characterController.height = 2.65f;
            characterController.center = new Vector3(0f, 1.32f, 0f);
            characterController.stepOffset = 0.45f;
            if (CameraRig != null) CameraRig.SetTarget(transform);
            if (Rig != null && RoyalSheru.Core.GameManager.Instance != null)
                Rig.ApplyAppearance(RoyalSheru.Core.GameManager.Instance.Save.Data.appearance);
            initialized = true;
        }

        private void Update()
        {
            if (!initialized || !ControlsEnabled) return;
            if (IsInVehicle)
            {
                if (Input.GetKeyDown(KeyCode.F) || InputBridge.InteractRequested) ExitVehicle();
                InputBridge.InteractRequested = false;
                return;
            }
            Vector2 input = InputBridge.Move;
            float keyboardX = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float keyboardY = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            if (Mathf.Abs(keyboardX) + Mathf.Abs(keyboardY) > 0.01f) input = new Vector2(keyboardX, keyboardY);
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 forward = CameraRig != null ? CameraRig.ForwardFlat : Vector3.forward;
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);
            Vector3 direction = forward * input.y + right * input.x;
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            bool running = Input.GetKey(KeyCode.LeftShift) || InputBridge.Run;
            float moveSpeed = running ? 7.2f : 3.8f;
            if (attackTimer > 0f || interactTimer > 0f) moveSpeed *= 0.35f;
            if (characterController.isGrounded)
            {
                verticalVelocity = -2f;
                if (Input.GetKeyDown(KeyCode.Space) || InputBridge.JumpRequested)
                {
                    verticalVelocity = 7.5f;
                    InputBridge.JumpRequested = false;
                }
            }
            verticalVelocity -= 20f * Time.deltaTime;
            characterController.Move((direction * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
            if (direction.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 12f);
            }
            float planarSpeed = direction.magnitude * moveSpeed;
            if (Animator != null) Animator.UpdateAnimation(planarSpeed, characterController.isGrounded, false, attackTimer > 0f, interactTimer > 0f);
            footstepTimer -= Time.deltaTime;
            if (planarSpeed > 0.2f && characterController.isGrounded && footstepTimer <= 0f)
            {
                footstepTimer = running ? 0.25f : 0.42f;
                if (RoyalSheru.Core.GameManager.Instance != null) RoyalSheru.Core.GameManager.Instance.Audio.PlayFootstep();
            }
            attackTimer = Mathf.Max(0f, attackTimer - Time.deltaTime);
            interactTimer = Mathf.Max(0f, interactTimer - Time.deltaTime);
            if (Input.GetKeyDown(KeyCode.Q) || InputBridge.AttackRequested) Attack();
            if (Input.GetKeyDown(KeyCode.E) || InputBridge.InteractRequested) TryInteract();
            if (Input.GetKeyDown(KeyCode.F)) TryInteract();
            if (Input.GetKeyDown(KeyCode.P) && RoyalSheru.Core.GameManager.Instance != null) RoyalSheru.Core.GameManager.Instance.TogglePhone();
            if (Input.GetKeyDown(KeyCode.Escape) && RoyalSheru.Core.GameManager.Instance != null) RoyalSheru.Core.GameManager.Instance.TogglePause();
            InputBridge.JumpRequested = false;
            InputBridge.InteractRequested = false;
            InputBridge.AttackRequested = false;
            if (transform.position.y < -15f) Respawn();
        }

        public void TryInteract()
        {
            if (IsInVehicle)
            {
                ExitVehicle();
                return;
            }
            Interactable nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (Interactable item in FindObjectsOfType<Interactable>())
            {
                if (item == null || !item.isActiveAndEnabled) continue;
                float distance = Vector3.Distance(transform.position, item.transform.position);
                if (distance <= item.InteractionRadius && distance < nearestDistance)
                {
                    nearest = item;
                    nearestDistance = distance;
                }
            }
            if (nearest != null)
            {
                interactTimer = 0.5f;
                nearest.Interact(this);
                if (RoyalSheru.Core.GameManager.Instance != null) RoyalSheru.Core.GameManager.Instance.Audio.PlayUI();
                return;
            }
            if (RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.Missions != null)
                RoyalSheru.Core.GameManager.Instance.Missions.InteractNearby(this);
        }

        public void EnterVehicle(VehicleController vehicle)
        {
            if (vehicle == null || IsInVehicle) return;
            CurrentVehicle = vehicle;
            vehicle.Driver = this;
            vehicle.SetAIInput(0f, 0f, 0f);
            if (Rig != null && Rig.VisualRoot != null) Rig.VisualRoot.gameObject.SetActive(false);
            if (characterController != null) characterController.enabled = false;
            transform.position = vehicle.transform.position + Vector3.up * 0.5f;
            if (CameraRig != null) CameraRig.SetTarget(vehicle.transform);
            if (RoyalSheru.Core.GameManager.Instance != null) RoyalSheru.Core.GameManager.Instance.OnVehicleChanged(vehicle);
        }

        public void ExitVehicle()
        {
            if (CurrentVehicle == null) return;
            VehicleController vehicle = CurrentVehicle;
            vehicle.Driver = null;
            vehicle.SetAIInput(0f, 0f, 1f);
            Vector3 exitPosition = vehicle.transform.position + vehicle.transform.right * 2.8f + Vector3.up * 1.2f;
            transform.position = exitPosition;
            CurrentVehicle = null;
            if (characterController != null) characterController.enabled = true;
            if (Rig != null && Rig.VisualRoot != null) Rig.VisualRoot.gameObject.SetActive(true);
            if (CameraRig != null) CameraRig.SetTarget(transform);
            if (RoyalSheru.Core.GameManager.Instance != null) RoyalSheru.Core.GameManager.Instance.OnVehicleChanged(null);
        }

        public void Attack()
        {
            if (IsInVehicle || attackTimer > 0f) return;
            attackTimer = 0.45f;
            if (Rig != null && Rig.RightArm != null) Rig.RightArm.localRotation = Quaternion.Euler(-110f, 0f, -20f);
            if (RoyalSheru.Core.GameManager.Instance != null) RoyalSheru.Core.GameManager.Instance.Audio.PlayLion();
            float damage = Weapon == WeaponKind.GoldChain ? 18f : Weapon == WeaponKind.Taser ? 32f : 25f;
            NPCController nearest = null;
            float distance = 4f;
            foreach (NPCController npc in FindObjectsOfType<NPCController>())
            {
                if (npc == null || !npc.IsAlive || npc.isPlayer || npc.transform == transform) continue;
                float npcDistance = Vector3.Distance(transform.position, npc.transform.position);
                if (npcDistance < distance)
                {
                    nearest = npc;
                    distance = npcDistance;
                }
            }
            if (nearest != null)
            {
                nearest.TakeDamage(damage, transform.position);
                if (nearest.IsPolice && RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.Police != null)
                    RoyalSheru.Core.GameManager.Instance.Police.CommitCrime(1);
            }
        }

        public void TakeDamage(float amount)
        {
            if (IsInVehicle && CurrentVehicle != null)
            {
                CurrentVehicle.ApplyDamage(amount * 0.5f);
                return;
            }
            Health = Mathf.Max(0f, Health - amount);
            if (Health <= 0f) Respawn();
        }

        public void Heal(float amount)
        {
            Health = Mathf.Min(100f, Health + amount);
        }

        public void Respawn()
        {
            if (IsInVehicle) ExitVehicle();
            Health = 100f;
            transform.position = RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.World != null
                ? RoyalSheru.Core.GameManager.Instance.World.PlayerSpawn
                : new Vector3(0f, 2f, 18f);
            verticalVelocity = 0f;
            if (RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.Police != null)
                RoyalSheru.Core.GameManager.Instance.Police.OnPlayerRespawn();
            if (RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.Missions != null)
                RoyalSheru.Core.GameManager.Instance.Missions.FailActive("Royal Sheru was rescued and returned to the palace road.");
        }

        public void SetWeapon(WeaponKind weapon)
        {
            Weapon = weapon;
            if (RoyalSheru.Core.GameManager.Instance != null) RoyalSheru.Core.GameManager.Instance.Save.Data.weapon = weapon.ToString();
        }

        public void Customize(string appearance)
        {
            if (Rig != null) Rig.ApplyAppearance(appearance);
            if (RoyalSheru.Core.GameManager.Instance != null)
            {
                RoyalSheru.Core.GameManager.Instance.Save.Data.appearance = appearance;
                RoyalSheru.Core.GameManager.Instance.Save.Save();
            }
        }
    }
}
