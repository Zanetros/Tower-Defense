using UnityEngine;
using UnityEngine.Pool;
using TowerDefense.Enemies;

namespace TowerDefense.Towers
{
    /// <summary>
    /// Homing projectile fired by a Tower towards an active Enemy instance.
    /// Deals damage directly through Enemy.TakeDamage and supports optional ObjectPool reuse.
    /// </summary>
    public class TowerProjectile : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Flight Settings")]
        [SerializeField] private float hitRadius = 0.2f;
        [SerializeField] private float maxLifetime = 4f;

        private Enemy target;
        private float damage;
        private float speed;
        private float elapsedLifetime;
        private bool isActive;
        private IObjectPool<TowerProjectile> parentPool;

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        public void SetPool(IObjectPool<TowerProjectile> pool)
        {
            parentPool = pool;
        }

        /// <summary>
        /// Configures the projectile's target, damage, speed, and optional visual overrides.
        /// </summary>
        public void Initialize(
            Enemy targetEnemy,
            float damageAmount,
            float moveSpeed,
            Sprite spriteOverride = null,
            Color? colorOverride = null)
        {
            target = targetEnemy;
            damage = damageAmount;
            speed = Mathf.Max(0.1f, moveSpeed);
            elapsedLifetime = 0f;
            isActive = true;

            if (spriteRenderer != null)
            {
                if (spriteOverride != null)
                {
                    spriteRenderer.sprite = spriteOverride;
                }

                if (colorOverride.HasValue)
                {
                    spriteRenderer.color = colorOverride.Value;
                }
            }

            if (target == null || target.IsDead || !target.gameObject.activeInHierarchy)
            {
                ReleaseOrDestroy();
            }
        }

        private void Update()
        {
            if (!isActive) return;

            elapsedLifetime += Time.deltaTime;
            if (elapsedLifetime >= maxLifetime)
            {
                ReleaseOrDestroy();
                return;
            }

            if (target == null || target.IsDead || !target.gameObject.activeInHierarchy)
            {
                ReleaseOrDestroy();
                return;
            }

            Vector3 targetPos = target.transform.position;
            Vector3 toTarget = targetPos - transform.position;
            toTarget.z = 0f;

            float distance = toTarget.magnitude;
            float step = speed * Time.deltaTime;

            if (distance <= step || distance <= hitRadius)
            {
                target.TakeDamage(damage);
                ReleaseOrDestroy();
                return;
            }

            Vector3 direction = toTarget / distance;
            transform.position += direction * step;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void ReleaseOrDestroy()
        {
            if (!isActive) return;
            isActive = false;
            target = null;

            if (parentPool != null)
            {
                parentPool.Release(this);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
