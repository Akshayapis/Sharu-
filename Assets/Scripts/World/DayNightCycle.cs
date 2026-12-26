using UnityEngine;
using RoyalSheru.Core;

namespace RoyalSheru.World
{
    public class DayNightCycle : MonoBehaviour
    {
        public Light Sun;
        public float TimeOfDay = 8f;
        public float CycleSpeed = 0.035f;
        public WeatherKind Weather = WeatherKind.Clear;
        private GameObject rain;
        private ParticleSystem rainParticles;
        private Audio.AudioManager audio;

        private void Awake()
        {
            if (Sun == null)
            {
                GameObject sunObject = new GameObject("Royal sun");
                Sun = sunObject.AddComponent<Light>();
                Sun.type = LightType.Directional;
                Sun.shadows = LightShadows.Soft;
            }
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.65f, 0.72f, 0.82f);
            RenderSettings.fogDensity = 0.002f;
            audio = FindObjectOfType<Audio.AudioManager>();
            CreateRain();
        }

        private void Update()
        {
            GameManager manager = GameManager.Instance;
            if (manager != null && (!manager.GameStarted || manager.IsPaused)) return;
            TimeOfDay = (TimeOfDay + Time.deltaTime * CycleSpeed) % 24f;
            float angle = (TimeOfDay / 24f) * 360f - 90f;
            Sun.transform.rotation = Quaternion.Euler(angle, 35f, 0f);
            float daylight = Mathf.Clamp01(Mathf.Sin((TimeOfDay - 6f) / 12f * Mathf.PI));
            Sun.intensity = 0.15f + daylight * 1.25f;
            Sun.color = Color.Lerp(new Color(1f, 0.45f, 0.22f), Color.white, daylight);
            RenderSettings.ambientIntensity = 0.18f + daylight * 0.35f;
            RenderSettings.fog = Weather == WeatherKind.Fog || daylight < 0.15f;
            RenderSettings.fogDensity = Weather == WeatherKind.Fog ? 0.018f : 0.002f;
            ApplyRainState();
        }

        public void SetWeather(WeatherKind weather)
        {
            Weather = weather;
            ApplyRainState();
        }

        private void ApplyRainState()
        {
            bool raining = Weather == WeatherKind.Rain;
            if (rain != null) rain.SetActive(raining);
            if (raining && rainParticles != null && !rainParticles.isPlaying) rainParticles.Play();
            if (audio != null) audio.SetRain(raining);
        }

        private void CreateRain()
        {
            rain = new GameObject("Rain particles");
            rainParticles = rain.AddComponent<ParticleSystem>();
            // Particle duration is writable only while playback is stopped.
            rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = rainParticles.main;
            main.playOnAwake = false;
            main.duration = 2f;
            main.loop = true;
            main.startLifetime = 1.4f;
            main.startSpeed = 18f;
            main.startSize = 0.035f;
            main.startColor = new Color(0.55f, 0.72f, 1f, 0.65f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = rainParticles.emission;
            emission.rateOverTime = 180f;
            ParticleSystem.ShapeModule shape = rainParticles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(100f, 1f, 100f);
            ParticleSystem.VelocityOverLifetimeModule velocity = rainParticles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = 0f;
            velocity.y = -18f;
            velocity.z = 0f;
            rain.transform.position = Vector3.up * 35f;
            rain.SetActive(false);
        }
    }
}
