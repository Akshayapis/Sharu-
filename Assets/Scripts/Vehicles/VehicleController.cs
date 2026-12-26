using System.Collections.Generic;
using UnityEngine;
using RoyalSheru.Characters;
using RoyalSheru.Core;
using RoyalSheru.Utils;

namespace RoyalSheru.Vehicles
{
    /// <summary>Arcade mobile physics with wheel colliders for roads and a separate flight model for aircraft.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleController : MonoBehaviour
    {
        public VehicleDefinition Definition;
        public PlayerController Driver;
        public Transform VisualRoot;
        public Transform Rotor;
        public Material PaintMaterial;
        public bool LightsOn = true;
        public float Health = 100f;
        public float Throttle;
        public float Steering;
        public float Brake;
        public float Handbrake;
        public float Nitro;
        public float Vertical;
        public float Speed => rigidbody != null ? rigidbody.velocity.magnitude : 0f;
        public float ForwardSpeed => rigidbody != null ? Vector3.Dot(rigidbody.velocity, transform.forward) : 0f;
        public bool IsFlying => Definition != null && (Definition.Kind == VehicleKind.Helicopter || Definition.Kind == VehicleKind.Aircraft);

        private Rigidbody rigidbody;
        private readonly List<WheelCollider> wheels = new List<WheelCollider>();
        private readonly List<Transform> wheelVisuals = new List<Transform>();
        private readonly List<float> wheelSpinAngles = new List<float>();
        private readonly List<bool> frontWheels = new List<bool>();
        private Material brakeMaterial;
        private Light headlight;
        private Audio.AudioManager audio;
        private AudioSource engineSource;
        private float aiThrottle;
        private float aiSteering;
        private float aiBrake;
        private float aiHandbrake;
        private float aiVertical;
        private float lastCollisionTime = -10f;
        private bool built;

        public void Build()
        {
            if (built || Definition == null) return;
            built = true;
            rigidbody = GetComponent<Rigidbody>();
            if (rigidbody == null) rigidbody = gameObject.AddComponent<Rigidbody>();
            rigidbody.mass = IsFlying ? 900f : Definition.Kind == VehicleKind.SportsBike || Definition.Kind == VehicleKind.Superbike ? 240f : 1200f;
            rigidbody.drag = IsFlying ? 0.15f : 0.28f;
            rigidbody.angularDrag = 0.8f;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rigidbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rigidbody.centerOfMass = new Vector3(0f, 0.45f, 0f);
            VisualRoot = UnityObjectFactory.Empty("Vehicle art", Vector3.zero, transform).transform;
            if (IsFlying) BuildFlyingModel(); else BuildGroundModel();
            audio = FindObjectOfType<Audio.AudioManager>();
        }

        private void Start()
        {
            if (!built) Build();
            EnsureAudio();
        }

        private void BuildGroundModel()
        {
            bool bike = Definition.Kind == VehicleKind.SportsBike || Definition.Kind == VehicleKind.Superbike;
            bool police = Definition.Kind == VehicleKind.PoliceCar;
            bool racing = Definition.Kind == VehicleKind.RacingCar;
            bool suv = Definition.Kind == VehicleKind.SUV || Definition.Kind == VehicleKind.Jeep;
            PaintMaterial = UnityObjectFactory.CreateMaterial(Definition.Id + " paint", Definition.BodyColor, 0.65f, 0.28f);
            Material paint = PaintMaterial;
            Material dark = UnityObjectFactory.CreateMaterial(Definition.Id + " tires", new Color(0.025f, 0.025f, 0.03f), 0f, 0.8f);
            Material glass = UnityObjectFactory.CreateMaterial(Definition.Id + " glass", new Color(0.08f, 0.18f, 0.25f), 0.7f, 0.15f);
            Material chrome = UnityObjectFactory.CreateMaterial(Definition.Id + " chrome", new Color(0.8f, 0.82f, 0.85f), 0.9f, 0.18f);
            Material headlightMat = UnityObjectFactory.CreateMaterial(Definition.Id + " headlights", new Color(1f, 0.93f, 0.65f), 0.1f, 0.1f, true);
            brakeMaterial = UnityObjectFactory.CreateMaterial(Definition.Id + " brake lights", new Color(0.65f, 0.01f, 0.01f), 0.1f, 0.2f, true);
            float width = bike ? 0.42f : suv ? 2.05f : 1.75f;
            float length = bike ? 2.25f : racing ? 4.25f : suv ? 4.15f : 3.85f;
            float bodyHeight = bike ? 0.42f : suv ? 0.85f : 0.58f;
            float wheelRadius = bike ? 0.38f : suv ? 0.46f : 0.35f;
            float wheelX = bike ? 0f : width * 0.52f;
            float frontZ = length * 0.31f;
            float rearZ = -length * 0.31f;
            UnityObjectFactory.Cube("Main body", new Vector3(0f, 0.62f, 0f), new Vector3(width, bodyHeight, length), paint, VisualRoot);
            if (!bike)
            {
                UnityObjectFactory.Cube("Cabin", new Vector3(0f, 1.08f, -0.18f), new Vector3(width * 0.82f, 0.62f, length * 0.43f), glass, VisualRoot);
                UnityObjectFactory.Cube("Roof", new Vector3(0f, 1.42f, -0.18f), new Vector3(width * 0.86f, 0.10f, length * 0.40f), paint, VisualRoot);
                UnityObjectFactory.Cube("Front bumper", new Vector3(0f, 0.48f, length * 0.51f), new Vector3(width * 1.02f, 0.18f, 0.18f), chrome, VisualRoot);
                UnityObjectFactory.Cube("Rear bumper", new Vector3(0f, 0.48f, -length * 0.51f), new Vector3(width * 1.02f, 0.18f, 0.18f), chrome, VisualRoot);
                if (racing || Definition.Kind == VehicleKind.LuxuryCar)
                {
                    UnityObjectFactory.Cube("Rear wing", new Vector3(0f, 1.25f, -length * 0.43f), new Vector3(width * 0.95f, 0.09f, 0.42f), dark, VisualRoot);
                    UnityObjectFactory.Cube("Wing support L", new Vector3(-width * 0.35f, 0.98f, -length * 0.43f), new Vector3(0.08f, 0.5f, 0.10f), dark, VisualRoot);
                    UnityObjectFactory.Cube("Wing support R", new Vector3(width * 0.35f, 0.98f, -length * 0.43f), new Vector3(0.08f, 0.5f, 0.10f), dark, VisualRoot);
                }
            }
            else
            {
                UnityObjectFactory.Cylinder("Fuel tank", new Vector3(0f, 0.88f, -0.15f), new Vector3(0.48f, 0.65f, 0.48f), paint, VisualRoot);
                UnityObjectFactory.Cube("Seat", new Vector3(0f, 0.88f, -0.58f), new Vector3(0.42f, 0.18f, 0.55f), dark, VisualRoot);
                UnityObjectFactory.Cube("Handlebar", new Vector3(0f, 1.02f, 0.55f), new Vector3(0.85f, 0.07f, 0.07f), chrome, VisualRoot);
            }
            if (police)
            {
                UnityObjectFactory.Cube("Police light bar", new Vector3(0f, 1.55f, -0.15f), new Vector3(1.0f, 0.14f, 0.28f), UnityObjectFactory.CreateMaterial("Police blue", new Color(0.05f, 0.25f, 1f), 0.1f, 0.1f, true), VisualRoot);
                UnityObjectFactory.Cube("Police door stripe", new Vector3(0f, 0.72f, 0.02f), new Vector3(width + 0.03f, 0.18f, length * 0.55f), UnityObjectFactory.CreateMaterial("Police white", Color.white, 0.2f, 0.3f), VisualRoot);
            }
            float lightY = bike ? 0.78f : 0.72f;
            float lightX = bike ? 0f : width * 0.32f;
            if (bike)
            {
                UnityObjectFactory.Sphere("Headlight", new Vector3(0f, lightY, length * 0.49f), new Vector3(0.24f, 0.20f, 0.12f), headlightMat, VisualRoot);
            }
            else
            {
                UnityObjectFactory.Cube("Left headlight", new Vector3(-lightX, lightY, length * 0.505f), new Vector3(0.34f, 0.20f, 0.08f), headlightMat, VisualRoot);
                UnityObjectFactory.Cube("Right headlight", new Vector3(lightX, lightY, length * 0.505f), new Vector3(0.34f, 0.20f, 0.08f), headlightMat, VisualRoot);
                UnityObjectFactory.Cube("Left brake light", new Vector3(-lightX, lightY, -length * 0.505f), new Vector3(0.32f, 0.18f, 0.08f), brakeMaterial, VisualRoot);
                UnityObjectFactory.Cube("Right brake light", new Vector3(lightX, lightY, -length * 0.505f), new Vector3(0.32f, 0.18f, 0.08f), brakeMaterial, VisualRoot);
            }
            float wheelY = wheelRadius;
            if (bike)
            {
                CreateWheel(new Vector3(0f, wheelY, frontZ), wheelRadius, true);
                CreateWheel(new Vector3(0f, wheelY, rearZ), wheelRadius, false);
            }
            else
            {
                CreateWheel(new Vector3(-wheelX, wheelY, frontZ), wheelRadius, true);
                CreateWheel(new Vector3(wheelX, wheelY, frontZ), wheelRadius, true);
                CreateWheel(new Vector3(-wheelX, wheelY, rearZ), wheelRadius, false);
                CreateWheel(new Vector3(wheelX, wheelY, rearZ), wheelRadius, false);
            }
            BoxCollider bodyCollider = gameObject.AddComponent<BoxCollider>();
            bodyCollider.center = new Vector3(0f, 0.58f, 0f);
            bodyCollider.size = new Vector3(width, bodyHeight + 0.25f, length);
            GameObject headlightObject = UnityObjectFactory.Empty("Headlight", new Vector3(0f, 0.8f, length * 0.45f), VisualRoot);
            headlight = headlightObject.AddComponent<Light>();
            headlight.type = LightType.Spot;
            headlight.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            headlight.spotAngle = 42f;
            headlight.range = 28f;
            headlight.intensity = 2.2f;
            headlight.color = new Color(1f, 0.90f, 0.65f);
            headlight.enabled = LightsOn;
        }

        private void BuildFlyingModel()
        {
            PaintMaterial = UnityObjectFactory.CreateMaterial(Definition.Id + " paint", Definition.BodyColor, 0.55f, 0.25f);
            Material paint = PaintMaterial;
            Material dark = UnityObjectFactory.CreateMaterial(Definition.Id + " dark", new Color(0.03f, 0.035f, 0.045f), 0.3f, 0.4f);
            Material glass = UnityObjectFactory.CreateMaterial(Definition.Id + " glass", new Color(0.08f, 0.20f, 0.28f), 0.7f, 0.12f);
            Material rotorMat = UnityObjectFactory.CreateMaterial(Definition.Id + " rotor", new Color(0.12f, 0.12f, 0.14f), 0.7f, 0.2f);
            if (Definition.Kind == VehicleKind.Helicopter)
            {
                UnityObjectFactory.Sphere("Helicopter cabin", new Vector3(0f, 0.85f, 0.25f), new Vector3(1.65f, 1.35f, 2.5f), paint, VisualRoot);
                UnityObjectFactory.Sphere("Cockpit glass", new Vector3(0f, 1.0f, 1.35f), new Vector3(1.25f, 0.85f, 0.65f), glass, VisualRoot);
                UnityObjectFactory.Cube("Tail boom", new Vector3(0f, 0.85f, -2.25f), new Vector3(0.28f, 0.28f, 3.0f), paint, VisualRoot);
                UnityObjectFactory.Cube("Tail fin", new Vector3(0f, 1.25f, -3.55f), new Vector3(0.16f, 1.0f, 0.65f), paint, VisualRoot);
                UnityObjectFactory.Cube("Left skid", new Vector3(-0.75f, 0.05f, 0.1f), new Vector3(0.10f, 0.10f, 2.0f), dark, VisualRoot);
                UnityObjectFactory.Cube("Right skid", new Vector3(0.75f, 0.05f, 0.1f), new Vector3(0.10f, 0.10f, 2.0f), dark, VisualRoot);
                Rotor = UnityObjectFactory.Empty("Main rotor", new Vector3(0f, 1.75f, 0.1f), VisualRoot).transform;
                UnityObjectFactory.Cube("Rotor blade A", Vector3.zero, new Vector3(5.5f, 0.06f, 0.20f), rotorMat, Rotor);
                UnityObjectFactory.Cube("Rotor blade B", Vector3.zero, new Vector3(0.20f, 0.06f, 5.5f), rotorMat, Rotor);
                UnityObjectFactory.Cylinder("Rotor mast", new Vector3(0f, -0.12f, 0f), new Vector3(0.16f, 0.35f, 0.16f), dark, Rotor);
            }
            else
            {
                UnityObjectFactory.Capsule("Aircraft fuselage", new Vector3(0f, 0.8f, 0f), new Vector3(1.2f, 4.8f, 1.2f), paint, VisualRoot);
                UnityObjectFactory.Cube("Main wing", new Vector3(0f, 0.75f, 0.1f), new Vector3(8.5f, 0.14f, 1.45f), paint, VisualRoot);
                UnityObjectFactory.Cube("Tail wing", new Vector3(0f, 0.9f, -2.1f), new Vector3(3.0f, 0.12f, 0.75f), paint, VisualRoot);
                UnityObjectFactory.Cube("Tail fin", new Vector3(0f, 1.45f, -2.1f), new Vector3(0.15f, 1.25f, 0.8f), paint, VisualRoot);
                UnityObjectFactory.Sphere("Cockpit", new Vector3(0f, 1.15f, 1.25f), new Vector3(0.85f, 0.55f, 1.0f), glass, VisualRoot);
                Rotor = UnityObjectFactory.Empty("Propeller", new Vector3(0f, 0.8f, 2.45f), VisualRoot).transform;
                UnityObjectFactory.Cube("Propeller blade A", Vector3.zero, new Vector3(0.12f, 2.8f, 0.08f), rotorMat, Rotor);
                UnityObjectFactory.Cube("Propeller blade B", Vector3.zero, new Vector3(2.8f, 0.12f, 0.08f), rotorMat, Rotor);
            }
            BoxCollider collider = gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.8f, 0f);
            collider.size = Definition.Kind == VehicleKind.Helicopter ? new Vector3(2f, 1.8f, 5f) : new Vector3(3f, 1.5f, 5f);
        }

        private void CreateWheel(Vector3 position, float radius, bool front)
        {
            GameObject wheelObject = UnityObjectFactory.Empty("Wheel", position, transform);
            WheelCollider wheel = wheelObject.AddComponent<WheelCollider>();
            wheel.radius = radius;
            wheel.suspensionDistance = 0.28f;
            wheel.center = Vector3.zero;
            JointSpring spring = wheel.suspensionSpring;
            spring.spring = 35000f;
            spring.damper = 3500f;
            wheel.suspensionSpring = spring;
            wheel.forwardFriction = new WheelFrictionCurve { stiffness = 1.8f, extremumSlip = 2.5f, extremumValue = 20000f, asymptoteSlip = 3.5f, asymptoteValue = 10000f };
            wheel.sidewaysFriction = new WheelFrictionCurve { stiffness = 2.2f, extremumSlip = 2.2f, extremumValue = 22000f, asymptoteSlip = 3.5f, asymptoteValue = 11000f };
            wheels.Add(wheel);
            frontWheels.Add(front);
            wheelSpinAngles.Add(0f);
            Material tire = UnityObjectFactory.CreateMaterial("Tire " + wheels.Count, new Color(0.025f, 0.025f, 0.03f), 0f, 0.8f);
            Material rim = UnityObjectFactory.CreateMaterial("Rim " + wheels.Count, new Color(0.75f, 0.75f, 0.78f), 0.85f, 0.2f);
            GameObject visual = UnityObjectFactory.Cylinder("Wheel art", Vector3.zero, new Vector3(radius * 2f, 0.24f, radius * 2f), tire, wheelObject.transform);
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            UnityObjectFactory.Cylinder("Rim art", Vector3.zero, new Vector3(radius * 1.15f, 0.26f, radius * 1.15f), rim, visual.transform);
            wheelVisuals.Add(visual.transform);
        }

        private void EnsureAudio()
        {
            if (audio == null) audio = FindObjectOfType<Audio.AudioManager>();
            if (audio == null || engineSource != null) return;
            engineSource = audio.AttachLoop(IsFlying ? "Helicopter" : "Engine", transform.position, IsFlying ? 0.32f : 0.28f);
            engineSource.transform.SetParent(transform, false);
            engineSource.transform.localPosition = Vector3.zero;
        }

        private void Update()
        {
            if (!built) return;
            GameManager manager = GameManager.Instance;
            if (manager != null && (!manager.GameStarted || manager.IsPaused)) return;
            if (Driver != null) ReadPlayerInput(); else ReadAIInput();
            UpdateVisuals();
        }

        private void ReadPlayerInput()
        {
            if (Driver == null || !Driver.ControlsEnabled)
            {
                Throttle = 0f;
                Steering = 0f;
                Brake = 0f;
                Handbrake = 0f;
                Nitro = 0f;
                Vertical = 0f;
                return;
            }
            float keyboardThrottle = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f;
            float keyboardBrake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f;
            float keyboardSteer = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            Throttle = Mathf.Clamp01(keyboardThrottle + InputBridge.Throttle);
            Brake = Mathf.Clamp01(keyboardBrake + InputBridge.Brake);
            Steering = Mathf.Clamp(keyboardSteer + InputBridge.Steering, -1f, 1f);
            Handbrake = Input.GetKey(KeyCode.Space) || InputBridge.Handbrake > 0.5f ? 1f : 0f;
            Nitro = Input.GetKey(KeyCode.LeftShift) || InputBridge.Nitro > 0.5f ? 1f : 0f;
            Vertical = Mathf.Clamp((Input.GetKey(KeyCode.Space) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftControl) ? 1f : 0f) + InputBridge.Vertical, -1f, 1f);
            if (Input.GetKeyDown(KeyCode.H)) Horn();
            if (Input.GetKeyDown(KeyCode.L)) LightsOn = !LightsOn;
        }

        private void ReadAIInput()
        {
            Throttle = aiThrottle;
            Steering = aiSteering;
            Brake = aiBrake;
            Handbrake = aiHandbrake;
            Vertical = aiVertical;
            Nitro = 0f;
        }

        public void SetAIInput(float throttle, float steering, float brake = 0f, float vertical = 0f, float handbrake = 0f)
        {
            aiThrottle = Mathf.Clamp(throttle, -1f, 1f);
            aiSteering = Mathf.Clamp(steering, -1f, 1f);
            aiBrake = Mathf.Clamp01(brake);
            aiVertical = Mathf.Clamp(vertical, -1f, 1f);
            aiHandbrake = Mathf.Clamp01(handbrake);
        }

        private void FixedUpdate()
        {
            if (!built || rigidbody == null) return;
            GameManager manager = GameManager.Instance;
            if (manager != null && (!manager.GameStarted || manager.IsPaused)) return;
            if (IsFlying) FixedUpdateFlight(); else FixedUpdateGround();
            if (transform.position.y < -20f) transform.position = new Vector3(0f, 3f, 0f);
        }

        private void FixedUpdateGround()
        {
            float speed = ForwardSpeed;
            float topSpeed = Definition.TopSpeed * (Nitro > 0.5f ? 1.25f : 1f);
            float throttle = Throttle;
            if (Mathf.Abs(speed) < topSpeed || throttle < 0f)
            {
                float force = throttle * Definition.Acceleration * (Nitro > 0.5f ? 1.45f : 1f) * 1.25f;
                rigidbody.AddForce(transform.forward * force, ForceMode.Acceleration);
            }
            float brake = Mathf.Max(Brake, Handbrake);
            if (brake > 0.01f && rigidbody.velocity.sqrMagnitude > 0.05f)
            {
                rigidbody.AddForce(-rigidbody.velocity.normalized * brake * 32f, ForceMode.Acceleration);
            }
            float steerAuthority = Mathf.Clamp(Mathf.Abs(speed) / 7f, 0.12f, 1f);
            float direction = speed < -0.5f ? -1f : 1f;
            float angle = Steering * 72f * steerAuthority * direction * Time.fixedDeltaTime;
            rigidbody.MoveRotation(rigidbody.rotation * Quaternion.Euler(0f, angle, 0f));
            for (int i = 0; i < wheels.Count; i++)
            {
                wheels[i].motorTorque = throttle >= 0f ? throttle * Definition.Acceleration * 24f * (Nitro > 0.5f ? 1.4f : 1f) : 0f;
                wheels[i].brakeTorque = brake * 1800f;
                wheels[i].steerAngle = frontWheels[i] ? Steering * 28f : 0f;
            }
        }

        private void FixedUpdateFlight()
        {
            rigidbody.useGravity = false;
            float throttle = Throttle;
            if (Definition.Kind == VehicleKind.Aircraft && Mathf.Abs(throttle) < 0.01f && Brake < 0.01f) throttle = 0.25f;
            if (Brake > 0.01f) throttle = Mathf.Max(0f, throttle - Brake);
            Vector3 targetVelocity = transform.forward * throttle * Definition.TopSpeed + Vector3.up * Vertical * 12f;
            rigidbody.velocity = Vector3.Lerp(rigidbody.velocity, targetVelocity, Time.fixedDeltaTime * 1.8f);
            float angle = Steering * 55f * Time.fixedDeltaTime;
            rigidbody.MoveRotation(rigidbody.rotation * Quaternion.Euler(0f, angle, 0f));
            if (Vertical > 0.1f) rigidbody.AddForce(Vector3.up * 8f, ForceMode.Acceleration);
        }

        private void UpdateVisuals()
        {
            EnsureAudio();
            float speedRatio = Mathf.Clamp01(Speed / Mathf.Max(1f, Definition.TopSpeed));
            if (engineSource != null)
            {
                engineSource.pitch = Mathf.Clamp(0.65f + speedRatio * 1.65f + (Nitro > 0.5f ? 0.25f : 0f), 0.5f, 2.4f);
                engineSource.volume = Driver != null ? 0.30f : 0.16f;
            }
            if (Rotor != null) Rotor.Rotate(0f, (IsFlying ? 1400f : 0f) * Time.deltaTime, 0f);
            for (int i = 0; i < wheelVisuals.Count; i++)
            {
                if (wheelVisuals[i] == null) continue;
                wheelSpinAngles[i] += ForwardSpeed * Time.deltaTime * 170f;
                wheelVisuals[i].localRotation = Quaternion.Euler(wheelSpinAngles[i], frontWheels[i] ? Steering * 24f : 0f, 90f);
            }
            if (brakeMaterial != null && brakeMaterial.HasProperty("_EmissionColor")) brakeMaterial.SetColor("_EmissionColor", (Brake + Handbrake) * 0.5f > 0.1f ? Color.red * 2f : new Color(0.65f, 0.01f, 0.01f) * 0.4f);
            if (headlight != null) headlight.enabled = LightsOn;
        }

        public void SetPaintColor(Color color)
        {
            UnityObjectFactory.SetMaterialColor(PaintMaterial, color);
        }

        public void Horn()
        {
            if (audio != null) audio.PlayHorn(transform.position);
        }

        public void ApplyDamage(float amount)
        {
            Health = Mathf.Max(0f, Health - amount);
            if (Health <= 0f && Time.time - lastCollisionTime > 1f)
            {
                lastCollisionTime = Time.time;
                SpawnImpact(transform.position + Vector3.up, new Color(0.15f, 0.15f, 0.15f), 18);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (Time.time - lastCollisionTime < 0.6f) return;
            float impact = collision.relativeVelocity.magnitude;
            if (impact < 7f) return;
            lastCollisionTime = Time.time;
            ApplyDamage(impact * 0.7f);
            SpawnImpact(transform.position + Vector3.up * 0.5f, new Color(0.9f, 0.65f, 0.25f), 10);
        }

        public static void SpawnImpact(Vector3 position, Color color, int count)
        {
            EffectPool.Spawn(position, color, count);
        }
    }
}
