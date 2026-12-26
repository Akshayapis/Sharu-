using System.Collections.Generic;
using UnityEngine;

namespace RoyalSheru.Utils
{
    /// <summary>Reuses short-lived collision particle objects and materials.</summary>
    public static class EffectPool
    {
        private static readonly Queue<GameObject> Available = new Queue<GameObject>();

        public static void Spawn(Vector3 position, Color color, int count)
        {
            count = Mathf.Max(0, count);
            GameObject effect = null;
            while (Available.Count > 0 && effect == null) effect = Available.Dequeue();
            if (effect == null)
            {
                effect = new GameObject("Pooled collision particles");
                ParticleSystem particles = effect.AddComponent<ParticleSystem>();
                ParticleSystem.MainModule main = particles.main;
                main.playOnAwake = false;
                main.loop = false;
                ParticleSystem.EmissionModule emission = particles.emission;
                emission.enabled = false;
                effect.AddComponent<PoolableEffect>();
            }
            effect.transform.position = position;
            effect.SetActive(true);
            ParticleSystem particleSystem = effect.GetComponent<ParticleSystem>();
            if (particleSystem == null) return;
            particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particleSystem.main;
            main.duration = 0.65f;
            main.startLifetime = 0.55f;
            main.startSize = 0.16f;
            main.startColor = new ParticleSystem.MinMaxGradient(color);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = particleSystem.emission;
            emission.enabled = false;

            ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Material material = renderer.sharedMaterial;
                if (material == null) material = UnityObjectFactory.CreateMaterial("Pooled impact", color, 0f, 0.4f, true);
                // A missing shader must not turn a cosmetic effect into a NullReferenceException.
                if (material != null)
                {
                    UnityObjectFactory.SetMaterialColor(material, color);
                    if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * 1.5f);
                    renderer.sharedMaterial = material;
                }
            }

            PoolableEffect lifetime = effect.GetComponent<PoolableEffect>();
            if (lifetime == null) lifetime = effect.AddComponent<PoolableEffect>();
            lifetime.life = 0.9f;
            if (count > 0 && renderer != null && renderer.sharedMaterial != null)
                particleSystem.Emit(count);
        }

        public static void Release(GameObject effect)
        {
            if (effect == null || !effect.activeSelf) return;
            effect.SetActive(false);
            Available.Enqueue(effect);
        }
    }
}
