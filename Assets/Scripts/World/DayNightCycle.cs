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
            TimeOfDay = (TimeOfDay + Time.deltaTime * CycleSpeed) % 24f;
            float angle = (TimeOfDay / 24f) * 360f - 90f;
            Sun.transform.rotation = Quaternion.Euler(angle, 35f, 0f);
            float daylight = Mathf.Clamp01(Mathf.Sin((TimeOfDay - 6f) / 12f * Mathf.PI));
            Sun.intensity = 0.15f + daylight * 1.25f;
            Sun.color = Color.Lerp(new Color(1f, 0.45f, 0.22f), Color.white, daylight);
            RenderSettings.ambientIntensity = 0.18f + daylight * 0.35f;
            RenderSettings.fog = Weather == WeatherKind.Fog || daylight < 0.15f;
            RenderSettings.fogDensity = Weather == WeatherKind.Fog ? 0.018f : 0.002f;
            if (rain != null) rain.SetActive(Weather == WeatherKind.Rain);
            if (audio != null) audio.SetRain(Weather == WeatherKind.Rain);
        }

        public void SetWeather(WeatherKind weather)
        {
            Weather = weather;
            if (audio != null) audio.SetRain(weather == WeatherKind.Rain);
        }

        private void CreateRain()
        {
            rain = new GameObject("Rain particles");
            ParticleSystem particles = rain.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.duration = 2f;
            main.loop = true;
            main.startLifetime = 1.4f;
            main.startSpeed = 18f;
            main.startSize = 0.035f;
            main.startColor = new Color(0.55f, 0.72f, 1f, 0.65f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 180f;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(100f, 1f, 100f);
            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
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
