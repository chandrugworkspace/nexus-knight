using System.Collections.Generic;
using UnityEngine;

namespace NexusKnight.Weapons
{
    /// <summary>
    /// Lightweight object pool for projectiles to eliminate Instantiate/Destroy GC spikes
    /// on <2GB RAM mobile and low-end devices.
    /// </summary>
    public class ProjectilePool : MonoBehaviour
    {
        private static ProjectilePool _instance;
        private readonly Dictionary<Projectile, Queue<Projectile>> _pools = new Dictionary<Projectile, Queue<Projectile>>();

        public static ProjectilePool Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<ProjectilePool>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("ProjectilePool");
                        _instance = go.AddComponent<ProjectilePool>();
                    }
                }
                return _instance;
            }
        }

        public Projectile Get(Projectile prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            if (!_pools.TryGetValue(prefab, out Queue<Projectile> queue))
            {
                queue = new Queue<Projectile>();
                _pools[prefab] = queue;
            }

            while (queue.Count > 0)
            {
                Projectile pooled = queue.Dequeue();
                if (pooled != null)
                {
                    pooled.transform.SetPositionAndRotation(position, rotation);
                    pooled.gameObject.SetActive(true);
                    return pooled;
                }
            }

            Projectile created = Instantiate(prefab, position, rotation);
            created.SetPoolPrefab(prefab);
            return created;
        }

        public void Return(Projectile prefabKey, Projectile proj)
        {
            if (proj == null) return;
            if (prefabKey == null)
            {
                Destroy(proj.gameObject);
                return;
            }

            if (!_pools.TryGetValue(prefabKey, out Queue<Projectile> queue))
            {
                queue = new Queue<Projectile>();
                _pools[prefabKey] = queue;
            }

            if (queue.Count >= 160)
            {
                Destroy(proj.gameObject);
                return;
            }

            proj.gameObject.SetActive(false);
            queue.Enqueue(proj);
        }
    }
}
