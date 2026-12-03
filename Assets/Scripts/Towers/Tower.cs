using System;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Data;
using TowerDefense.Enemies;

namespace TowerDefense.Towers
{
    /// <summary>
    /// Base runtime Tower entity configured by a TowerData ScriptableObject.
    /// Automatically acquires active enemies within range and fires homing projectiles.
    /// </summary>
    [DisallowMultipleComponent]
    public class Tower : MonoBehaviour
    {
        [Header("Base Data (ScriptableObject)")]
        [SerializeField] private TowerData data;

        [Header("Components")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform firePoint;

        [Header("Projectiles")]
        [SerializeField] private TowerProjectile defaultProjectilePrefab;

        [Header("Animation")]
        [Tooltip("Optional Animator trigger name invoked when firing (only used if the controller defines it).")]
        [SerializeField] private string attackTriggerName = "Attack";

        private float fireCooldown;
        private int attackTriggerHash;
        private bool hasAttackTrigger;

        public event Action<Tower> OnTowerInitialized;
        public event Action<Tower, Enemy> OnAttack;

        public TowerData Data => data;
        public float Range => data != null ? data.Range : 3f;
        public float Damage => data != null ? data.Damage : 1f;
        public float FireInterval => data != null ? data.FireInterval : 1f;

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            attackTriggerHash = Animator.StringToHash(attackTriggerName);
        }

        private void Start()
        {
            if (data != null)
            {
                ApplyData(data);
            }
        }

        /// <summary>
        /// Initializes the tower with its ScriptableObject archetype and an optional fallback projectile prefab.
        /// </summary>
        public void Initialize(TowerData towerData, TowerProjectile fallbackProjectilePrefab = null)
        {
            if (fallbackProjectilePrefab != null && defaultProjectilePrefab == null)
            {
                defaultProjectilePrefab = fallbackProjectilePrefab;
            }

            ApplyData(towerData);
            OnTowerInitialized?.Invoke(this);
        }

        /// <summary>
        /// Applies visuals, animator controller, and resets combat state from TowerData.
        /// </summary>
        public void ApplyData(TowerData towerData)
        {
            data = towerData;
            if (data == null) return;

            fireCooldown = 0f;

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

                CacheAnimatorParameters();
            }
        }

        private void Update()
        {
            if (data == null) return;

            if (fireCooldown > 0f)
            {
                fireCooldown -= Time.deltaTime;
            }

            if (fireCooldown <= 0f)
            {
                Enemy target = FindClosestEnemyInRange();
                if (target != null)
                {
                    FireAt(target);
                    fireCooldown = data.FireInterval;
                }
            }
        }

        private Enemy FindClosestEnemyInRange()
        {
            IReadOnlyList<Enemy> enemies = Enemy.ActiveEnemies;
            if (enemies == null || enemies.Count == 0) return null;

            float rangeSq = data.Range * data.Range;
            float bestDistSq = float.MaxValue;
            Enemy closest = null;
            Vector3 myPos = transform.position;

            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy candidate = enemies[i];
                if (candidate == null || candidate.IsDead || !candidate.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector3 delta = candidate.transform.position - myPos;
                delta.z = 0f;
                float distSq = delta.sqrMagnitude;

                if (distSq <= rangeSq && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    closest = candidate;
                }
            }

            return closest;
        }

        private void FireAt(Enemy target)
        {
            TowerProjectile prefabToSpawn = data.ProjectilePrefab != null
                ? data.ProjectilePrefab
                : defaultProjectilePrefab;

            if (prefabToSpawn == null)
            {
                Debug.LogWarning($"[Tower] '{gameObject.name}' has no Projectile prefab assigned!", this);
                return;
            }

            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            TowerProjectile projectile = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity);
            projectile.Initialize(
                target,
                data.Damage,
                data.ProjectileSpeed,
                data.ProjectileSprite,
                data.ProjectileColor
            );

            if (hasAttackTrigger && animator != null && animator.isActiveAndEnabled)
            {
                animator.SetTrigger(attackTriggerHash);
            }

            OnAttack?.Invoke(this, target);
        }

        private void CacheAnimatorParameters()
        {
            hasAttackTrigger = false;
            if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(attackTriggerName))
            {
                return;
            }

            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.type == AnimatorControllerParameterType.Trigger && param.nameHash == attackTriggerHash)
                {
                    hasAttackTrigger = true;
                    break;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, Range);
        }
    }
}
