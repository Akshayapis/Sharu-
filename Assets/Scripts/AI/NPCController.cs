using UnityEngine;
using RoyalSheru.Characters;
using RoyalSheru.Core;
using RoyalSheru.Utils;

namespace RoyalSheru.AI
{
    public enum NPCRole
    {
        Civilian,
        Bodyguard,
        Chhotu,
        Police,
        Boss
    }

    /// <summary>Shared character AI for civilians, followers, bodyguards, officers and mission bosses.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class NPCController : MonoBehaviour
    {
        public NPCRole Role = NPCRole.Civilian;
        public bool IsPolice => Role == NPCRole.Police;
        public bool IsAlive = true;
        public bool isPlayer;
        public float Health = 100f;
        public Transform FollowTarget;
        public Vector3 Home;
        private CharacterController controller;
        private LionRig rig;
        private CharacterAnimator animator;
        private Vector3 wanderTarget;
        private float wanderTimer;
        private float attackTimer;
        private float groundedVelocity;

        public static NPCController Create(NPCRole role, string name, Vector3 position, Transform followTarget = null)
        {
            Color fur = role == NPCRole.Chhotu ? new Color(0.95f, 0.90f, 0.76f) : role == NPCRole.Police ? new Color(0.32f, 0.25f, 0.18f) : new Color(0.72f, 0.58f, 0.40f);
            Color suit = role == NPCRole.Bodyguard || role == NPCRole.Police ? new Color(0.025f, 0.03f, 0.045f) : role == NPCRole.Boss ? new Color(0.30f, 0.01f, 0.03f) : role == NPCRole.Chhotu ? GameConstants.Gold : new Color(0.12f, 0.25f, 0.42f);
            float scale = role == NPCRole.Chhotu ? 0.72f : role == NPCRole.Boss ? 1.18f : 1f;
            GameObject root = LionFactory.CreateLion(name, fur, suit, role != NPCRole.Civilian, scale);
            root.transform.position = position;
            NPCController npc = root.AddComponent<NPCController>();
            npc.Role = role;
            npc.Initialize(followTarget);
            if (role == NPCRole.Police)
            {
                Transform head = npc.rig != null && npc.rig.Head != null ? npc.rig.Head : root.transform;
                UnityObjectFactory.Cube("Police cap", new Vector3(0f, 0.48f, 0f), new Vector3(0.72f, 0.18f, 0.65f), UnityObjectFactory.CreateMaterial("Cap", new Color(0.025f, 0.04f, 0.10f), 0.2f, 0.4f), head);
            }
            return npc;
        }

        private void Initialize(Transform followTarget)
        {
            controller = GetComponent<CharacterController>();
            controller.radius = 0.40f * transform.localScale.x;
            controller.height = 2.65f * transform.localScale.x;
            controller.center = new Vector3(0f, 1.32f * transform.localScale.x, 0f);
            rig = GetComponent<LionRig>();
            animator = GetComponent<CharacterAnimator>();
            FollowTarget = followTarget;
            Home = transform.position;
            wanderTarget = Home + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
        }

        private void Update()
        {
            if (!IsAlive || controller == null) return;
            GameManager manager = GameManager.Instance;
            if (manager != null && (!manager.GameStarted || manager.IsPaused)) return;
            attackTimer -= Time.deltaTime;
            groundedVelocity -= 20f * Time.deltaTime;
            if (controller.isGrounded) groundedVelocity = -2f;
            Vector3 destination = wanderTarget;
            float speed = Role == NPCRole.Civilian ? 1.5f : 2.8f;
            bool shouldMove = true;
            if (Role == NPCRole.Police && RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.Player != null)
            {
                PlayerController player = RoyalSheru.Core.GameManager.Instance.Player;
                if (RoyalSheru.Core.GameManager.Instance.Police != null && RoyalSheru.Core.GameManager.Instance.Police.WantedLevel > 0)
                {
                    destination = player.transform.position;
                    speed = 4.2f;
                    if (Vector3.Distance(transform.position, destination) < 2.2f && attackTimer <= 0f)
                    {
                        attackTimer = 1.2f;
                        player.TakeDamage(5f);
                    }
                }
                else if (Vector3.Distance(transform.position, Home) > 12f) destination = Home;
                else shouldMove = PickWanderDestination();
            }
            else if (Role == NPCRole.Boss && RoyalSheru.Core.GameManager.Instance != null && RoyalSheru.Core.GameManager.Instance.Player != null)
            {
                PlayerController player = RoyalSheru.Core.GameManager.Instance.Player;
                destination = player.transform.position;
                speed = 4.4f;
                if (Vector3.Distance(transform.position, destination) < 2.3f && attackTimer <= 0f)
                {
                    attackTimer = 1.0f;
                    player.TakeDamage(8f);
                }
            }
            else if (FollowTarget != null)
            {
                Vector3 targetPosition = FollowTarget.position;
                if (Role == NPCRole.Bodyguard)
                {
                    NPCController nearestPolice = FindNearestPolice(14f);
                    if (nearestPolice != null)
                    {
                        destination = nearestPolice.transform.position;
                        speed = 4.5f;
                        if (Vector3.Distance(transform.position, destination) < 2.4f && attackTimer <= 0f)
                        {
                            attackTimer = 0.8f;
                            nearestPolice.TakeDamage(12f, transform.position);
                        }
                    }
                    else destination = targetPosition + transform.right * 2f;
                }
                else destination = targetPosition + transform.right * (Role == NPCRole.Chhotu ? 2f : 3f);
                if (Vector3.Distance(transform.position, destination) < 2.5f) shouldMove = false;
            }
            else shouldMove = PickWanderDestination();
            if (shouldMove)
            {
                Vector3 direction = FlatDirection(transform.position, destination);
                if (direction.sqrMagnitude > 0.01f && Vector3.Distance(transform.position, destination) > 1.2f)
                {
                    controller.Move((direction * speed + Vector3.up * groundedVelocity) * Time.deltaTime);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 8f);
                }
            }
            else controller.Move(Vector3.up * groundedVelocity * Time.deltaTime);
            if (animator != null) animator.UpdateAnimation(shouldMove ? speed : 0f, controller.isGrounded);
            if (transform.position.y < -15f) transform.position = Home + Vector3.up * 2f;
        }

        private bool PickWanderDestination()
        {
            wanderTimer -= Time.deltaTime;
            if (wanderTimer <= 0f || Vector3.Distance(transform.position, wanderTarget) < 1.5f)
            {
                wanderTimer = Random.Range(3f, 7f);
                wanderTarget = Home + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
            }
            return true;
        }

        private NPCController FindNearestPolice(float radius)
        {
            NPCController nearest = null;
            float best = radius;
            foreach (NPCController npc in FindObjectsOfType<NPCController>())
            {
                if (!npc.IsPolice || !npc.IsAlive) continue;
                float distance = Vector3.Distance(transform.position, npc.transform.position);
                if (distance < best) { best = distance; nearest = npc; }
            }
            return nearest;
        }

        private static Vector3 FlatDirection(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            direction.y = 0f;
            return direction.sqrMagnitude < 0.001f ? Vector3.zero : direction.normalized;
        }

        public void TakeDamage(float amount, Vector3 from)
        {
            if (!IsAlive) return;
            Health -= amount;
            transform.position += FlatDirection(from, transform.position) * 0.25f;
            if (Health <= 0f)
            {
                IsAlive = false;
                if (rig != null && rig.VisualRoot != null) rig.VisualRoot.gameObject.SetActive(false);
                if (controller != null) controller.enabled = false;
                RoyalSheru.Core.GameManager manager = RoyalSheru.Core.GameManager.Instance;
                if (manager != null && manager.Save != null)
                {
                    manager.Save.AddMoney(Role == NPCRole.Boss ? 2500 : 100);
                    if (manager.Missions != null) manager.Missions.OnEnemyKilled(this);
                    if (manager.Police != null) manager.Police.OnNpcKilled(this);
                }
            }
        }
    }
}
