using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using TowerDefense.Core;
using TowerDefense.Data;
using TowerDefense.Path;

namespace TowerDefense.Enemies
{
    /// <summary>
    /// Main enemy runtime entity.
    /// Uses static configuration from EnemyData (ScriptableObject) and manages mutable runtime state.
    /// Supports Unity's native Object Pooling for high-performance memory reuse.
    /// </summary>
    [RequireComponent(typeof(EnemyMovement))]
    [DisallowMultipleComponent]
    public class Enemy : MonoBehaviour
    {
        private static readonly List<Enemy> activeEnemies = new List<Enemy>();
        public static IReadOnlyList<Enemy> ActiveEnemies => activeEnemies;

        [Header("Base Data (ScriptableObject)")]
        [SerializeField] private EnemyData data;

        [Header("Components")]
        [SerializeField] private EnemyMovement movement;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;

        [Header("Death Animation")]
        public string enemyType;
        [SerializeField] private string deathStateTag = "IsDead";
        [SerializeField] private float deathFallbackTimeout = 3f;

        // Runtime state
        private float currentHealth;
        private bool isDead = false;
        private IObjectPool<Enemy> parentPool;
        private Collider2D cachedCollider;
        private Coroutine deathCoroutine;

        // High-performance C# native events (Zero GC allocation compared to UnityEvent)
        public event Action<float, float> OnHealthChanged; // (currentHealth, maxHealth)
        public event Action<Enemy> OnEnemyDeath;
        public event Action<Enemy> OnEnemyReachedGoal;

        public EnemyData Data => data;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => data != null ? data.MaxHealth : 10f;
        public int DamageToBase => data != null ? data.DamageToBase : 1;
        public int RewardCoins => data != null ? data.RewardCoins : 0;
        public EnemyMovement Movement => movement;
        public bool IsDead => isDead;

        private void Awake()
        {
            if (movement == null)
                movement = GetComponent<EnemyMovement>();

            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            cachedCollider = GetComponentInChildren<Collider2D>();
        }

        private void OnEnable()
        {
            if (!activeEnemies.Contains(this))
            {
                activeEnemies.Add(this);
            }

            if (movement != null)
            {
                movement.OnReachedDestination += HandleGoalReached;
            }
        }

        private void OnDisable()
        {
            activeEnemies.Remove(this);

            if (movement != null)
            {
                movement.OnReachedDestination -= HandleGoalReached;
            }

            if (deathCoroutine != null)
            {
                StopCoroutine(deathCoroutine);
                deathCoroutine = null;
            }
        }

        /// <summary>
        /// Assigns the object pool that manages this enemy instance.
        /// </summary>
        public void SetPool(IObjectPool<Enemy> pool)
        {
            parentPool = pool;
        }

        /// <summary>
        /// Applies the ScriptableObject data and resets runtime attributes.
        /// </summary>
        public void ApplyData(EnemyData enemyData)
        {
            data = enemyData;
            if (data == null) return;

            if (deathCoroutine != null)
            {
                StopCoroutine(deathCoroutine);
                deathCoroutine = null;
            }

            currentHealth = data.MaxHealth;
            isDead = false;

            if (cachedCollider != null)
            {
                cachedCollider.enabled = true;
            }

            if (movement != null)
            {
                movement.SetBaseSpeed(data.MoveSpeed);
            }

            if (spriteRenderer != null && data.Sprite != null)
            {
                spriteRenderer.sprite = data.Sprite;
            }

            if (animator != null)
            {
                if (data.AnimatorController != null)
                {
                    animator.runtimeAnimatorController = data.AnimatorController;
                }

                if (animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                {
                    animator.Rebind();
                    animator.Update(0f);
                }
            }

            OnHealthChanged?.Invoke(currentHealth, MaxHealth);
        }

        /// <summary>
        /// Initializes the enemy with data, route, and sets active.
        /// </summary>
        public void Initialize(EnemyData enemyData, PathRoute path)
        {
            ApplyData(enemyData);

            if (movement != null)
            {
                movement.SetPath(path);
            }
        }

        /// <summary>
        /// Initializes the enemy with route using serialized EnemyData.
        /// </summary>
        public void Initialize(PathRoute path)
        {
            if (data != null)
            {
                ApplyData(data);
            }

            if (movement != null)
            {
                movement.SetPath(path);
            }
        }

        /// <summary>
        /// Applies damage from towers or projectiles.
        /// </summary>
        public void TakeDamage(float damage)
        {
            if (isDead) return;

            currentHealth = Mathf.Max(0f, currentHealth - damage);
            OnHealthChanged?.Invoke(currentHealth, MaxHealth);

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        /// <summary>
        /// Called when the enemy is defeated. Plays death animation if available, then releases to pool or destroys.
        /// </summary>
        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;

            if (movement != null)
            {
                movement.SetMovementActive(false);
            }

            if (cachedCollider != null)
            {
                cachedCollider.enabled = false;
            }

            string deathStateName = string.IsNullOrEmpty(enemyType) ? string.Empty : enemyType + "_Death";
            int deathStateHash = string.IsNullOrEmpty(deathStateName) ? 0 : Animator.StringToHash(deathStateName);

            bool canPlayDeathAnim = animator != null
                && animator.isActiveAndEnabled
                && animator.runtimeAnimatorController != null
                && !string.IsNullOrEmpty(deathStateName)
                && animator.HasState(0, deathStateHash);

            if (canPlayDeathAnim)
            {
                animator.Play(deathStateHash, 0, 0f);
                deathCoroutine = StartCoroutine(WaitForDeathAnimation());
            }
            else
            {
                CompleteDeath();
            }
        }

        private IEnumerator WaitForDeathAnimation()
        {
            // Wait one frame so the Animator enters the played death state
            yield return null;

            float elapsed = 0f;
            while (animator != null && !animator.GetCurrentAnimatorStateInfo(0).IsTag(deathStateTag))
            {
                elapsed += Time.deltaTime;
                if (elapsed >= deathFallbackTimeout)
                {
                    Debug.LogWarning($"[Enemy] Death animation on '{gameObject.name}' did not reach tag '{deathStateTag}' within {deathFallbackTimeout}s. Releasing enemy.");
                    break;
                }
                yield return null;
            }

            deathCoroutine = null;
            CompleteDeath();
        }

        private void CompleteDeath()
        {
            OnEnemyDeath?.Invoke(this);
            ReleaseOrDestroy();
        }

        /// <summary>
        /// Called automatically when the enemy reaches the final waypoint.
        /// </summary>
        protected virtual void HandleGoalReached()
        {
            if (isDead) return;
            isDead = true;

            if (PlayerBase.Instance != null)
            {
                PlayerBase.Instance.TakeDamage(DamageToBase);
            }
            else
            {
                Debug.LogWarning("[Enemy] Enemy reached goal, but no PlayerBase instance was found in scene.");
            }

            OnEnemyReachedGoal?.Invoke(this);
            ReleaseOrDestroy();
        }

        /// <summary>
        /// Releases the GameObject back to the ObjectPool for recycling, or destroys it if not pooled.
        /// </summary>
        private void ReleaseOrDestroy()
        {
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
