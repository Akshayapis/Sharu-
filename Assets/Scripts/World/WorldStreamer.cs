using UnityEngine;

namespace RoyalSheru.World
{
    /// <summary>Distance-based visual streaming; gameplay objects and colliders remain active.</summary>
    public class WorldStreamer : MonoBehaviour
    {
        public WorldBuilder World;
        public Transform Target;
        public float RenderDistance = 300f;
        private float timer;

        public void Initialize(WorldBuilder world, Transform target)
        {
            World = world;
            Target = target;
            timer = 0f;
        }

        private void Update()
        {
            if (World == null || Target == null) return;
            RoyalSheru.Core.GameManager manager = RoyalSheru.Core.GameManager.Instance;
            if (manager != null && (!manager.GameStarted || manager.IsPaused)) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = 0.5f;
            foreach (GameObject item in World.StreamingObjects)
            {
                if (item == null) continue;
                bool visible = Vector3.Distance(item.transform.position, Target.position) <= RenderDistance;
                // Mountains have physics colliders. Toggle only their visuals, never the root object.
                Renderer[] renderers = item.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                    if (renderers[i] != null) renderers[i].enabled = visible;
            }
        }
    }
}
