using UnityEngine;
using TowerDefense.Towers;

namespace TowerDefense.Data
{
    /// <summary>
    /// ScriptableObject storing static configuration data for a tower archetype (Flyweight Pattern).
    /// Mirrors EnemyData so new towers can be created and tuned directly in the Unity Editor.
    /// </summary>
    [CreateAssetMenu(fileName = "NewTowerData", menuName = "Tower Defense/Tower Data")]
    public class TowerData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string towerName = "Basic Tower";
        [TextArea(2, 4)]
        [SerializeField] private string description = "Fires homing projectiles at the closest enemy in range.";
        [SerializeField] private Sprite sprite;
        [SerializeField] private Sprite icon;
        [SerializeField] private RuntimeAnimatorController animatorController;

        [Header("Combat Attributes")]
        [Tooltip("Damage dealt per projectile hit.")]
        [SerializeField] private float damage = 4f;

        [Tooltip("Detection and attack radius in world units.")]
        [SerializeField] private float range = 4f;

        [Tooltip("Time in seconds between shots.")]
        [SerializeField] private float fireInterval = 1f;

        [Tooltip("Movement speed of fired projectiles.")]
        [SerializeField] private float projectileSpeed = 14f;

        [Header("Projectile Visuals")]
        [SerializeField] private Sprite projectileSprite;
        [SerializeField] private Color projectileColor = Color.white;

        [Header("Economy (Future Cost System)")]
        [Tooltip("Currency cost to build this tower. Currently unused while cost enforcement is disabled on TowerBuildManager.")]
        [SerializeField] private int buildCost = 0;

        [Header("Prefab Overrides (Optional)")]
        [Tooltip("Optional custom Tower prefab for this archetype. If empty, TowerBuildManager uses its default base prefab.")]
        [SerializeField] private Tower towerPrefab;

        [Tooltip("Optional custom Projectile prefab for this archetype. If empty, Tower uses its default projectile prefab.")]
        [SerializeField] private TowerProjectile projectilePrefab;

        public string TowerName => towerName;
        public string Description => description;
        public Sprite Sprite => sprite;
        public Sprite Icon => icon != null ? icon : sprite;
        public RuntimeAnimatorController AnimatorController => animatorController;

        public float Damage => Mathf.Max(0f, damage);
        public float Range => Mathf.Max(0.1f, range);
        public float FireInterval => Mathf.Max(0.05f, fireInterval);
        public float ProjectileSpeed => Mathf.Max(0.1f, projectileSpeed);

        public Sprite ProjectileSprite => projectileSprite;
        public Color ProjectileColor => projectileColor;
        public int BuildCost => Mathf.Max(0, buildCost);

        public Tower TowerPrefab => towerPrefab;
        public TowerProjectile ProjectilePrefab => projectilePrefab;
    }
}
