using UnityEngine;

namespace RoyalSheru.Utils
{
    public class PoolableEffect : MonoBehaviour
    {
        public float life;

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) EffectPool.Release(gameObject);
        }
    }
}
