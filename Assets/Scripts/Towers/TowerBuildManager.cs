using System;
using UnityEngine;
using TowerDefense.Data;
using TowerDefense.ObstacleSystem;

namespace TowerDefense.Towers
{
    /// <summary>
    /// Coordinates tower placement strictly on cleared ClearableObstacle spots.
    /// Includes a modular cost-system hook (ICurrencyHandler) that can be enabled later
    /// and an event hook for plugging in a tower-selection UI menu in the future.
    /// </summary>
    public class TowerBuildManager : MonoBehaviour
    {
        public static TowerBuildManager Instance { get; private set; }

        [Header("Default Tower Configuration")]
        [Tooltip("Default tower built when clicking a cleared spot (used while there is only 1 tower type).")]
        [SerializeField] private TowerData defaultTowerData;

        [Tooltip("Base Tower prefab instantiated when TowerData does not specify a custom prefab.")]
        [SerializeField] private Tower defaultTowerPrefab;

        [Tooltip("Fallback projectile prefab injected into built towers when TowerData does not specify one.")]
        [SerializeField] private TowerProjectile defaultProjectilePrefab;

        [Tooltip("Optional parent transform to keep spawned towers organized in the Hierarchy.")]
        [SerializeField] private Transform towersContainer;

        [Header("Economy (Future Cost System)")]
        [Tooltip("When disabled, towers are free to build. Enable later to charge TowerData.BuildCost via ICurrencyHandler.")]
        [SerializeField] private bool enableBuildCost = false;

        private ICurrencyHandler _currencyHandler;

        /// <summary>
        /// Optional hook for a future tower selection UI.
        /// If any listener subscribes to this event, clicking a cleared spot delegates to the UI
        /// instead of immediately building defaultTowerData.
        /// </summary>
        public event Action<ClearableObstacle> OnBuildSpotSelected;

        /// <summary>Fired whenever a tower is successfully constructed on a cleared obstacle spot.</summary>
        public event Action<Tower, ClearableObstacle> OnTowerBuilt;

        /// <summary>Fired when build cost is enabled and the player lacks enough currency (towerData, requiredCost).</summary>
        public event Action<TowerData, int> OnInsufficientCurrency;

        public TowerData DefaultTowerData => defaultTowerData;
        public bool EnableBuildCost
        {
            get => enableBuildCost;
            set => enableBuildCost = value;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _currencyHandler = SimpleCurrencyManager.Instance != null
                ? SimpleCurrencyManager.Instance
                : FindFirstObjectByType<SimpleCurrencyManager>();
        }

        private void OnEnable()
        {
            ClearableObstacle.OnClearedSpotClicked += HandleClearedSpotClicked;
        }

        private void OnDisable()
        {
            ClearableObstacle.OnClearedSpotClicked -= HandleClearedSpotClicked;
        }

        /// <summary>
        /// Injects a custom currency handler implementation for the future cost system.
        /// </summary>
        public void SetCurrencyHandler(ICurrencyHandler handler)
        {
            _currencyHandler = handler;
        }

        private void HandleClearedSpotClicked(ClearableObstacle spot)
        {
            RequestBuildAtSpot(spot);
        }

        /// <summary>
        /// Entry point when the player selects a cleared obstacle spot to build on.
        /// </summary>
        public void RequestBuildAtSpot(ClearableObstacle spot)
        {
            if (!CanBuildAtSpot(spot)) return;

            if (OnBuildSpotSelected != null)
            {
                OnBuildSpotSelected.Invoke(spot);
                return;
            }

            TryBuildTower(spot, defaultTowerData);
        }

        /// <summary>
        /// Validates that the spot has already been cleared and does not already hold a tower.
        /// </summary>
        public bool CanBuildAtSpot(ClearableObstacle spot)
        {
            return spot != null
                && spot.CurrentState == ObstacleState.Cleared
                && !spot.HasBuiltTower;
        }

        /// <summary>
        /// Checks whether the player can afford the tower under the current cost policy.
        /// Always returns true while enableBuildCost is false or BuildCost is 0.
        /// </summary>
        public bool CanAfford(TowerData towerData)
        {
            if (!enableBuildCost || towerData == null || towerData.BuildCost <= 0)
            {
                return true;
            }

            ICurrencyHandler handler = ResolveCurrencyHandler();
            return handler != null && handler.HasCurrency(towerData.BuildCost);
        }

        /// <summary>
        /// Attempts to build the specified tower archetype on a cleared obstacle spot.
        /// </summary>
        public bool TryBuildTower(ClearableObstacle spot, TowerData towerData)
        {
            if (!CanBuildAtSpot(spot))
            {
                Debug.LogWarning("[TowerBuildManager] Cannot build here: spot must be cleared and unoccupied.");
                return false;
            }

            if (towerData == null)
            {
                Debug.LogWarning("[TowerBuildManager] Cannot build: TowerData is not assigned.");
                return false;
            }

            if (enableBuildCost && towerData.BuildCost > 0)
            {
                ICurrencyHandler handler = ResolveCurrencyHandler();
                if (handler == null || !handler.TrySpendCurrency(towerData.BuildCost))
                {
                    OnInsufficientCurrency?.Invoke(towerData, towerData.BuildCost);
                    Debug.Log($"[TowerBuildManager] Insufficient currency to build '{towerData.TowerName}' (cost: {towerData.BuildCost}).");
                    return false;
                }
            }

            Tower prefabToInstantiate = towerData.TowerPrefab != null
                ? towerData.TowerPrefab
                : defaultTowerPrefab;

            if (prefabToInstantiate == null)
            {
                Debug.LogError("[TowerBuildManager] No Tower prefab assigned on TowerData or TowerBuildManager!");
                return false;
            }

            Transform parent = towersContainer != null ? towersContainer : null;
            Tower towerInstance = Instantiate(prefabToInstantiate, spot.transform.position, Quaternion.identity, parent);
            towerInstance.name = $"{towerData.TowerName}_{spot.gameObject.name}";
            towerInstance.Initialize(towerData, defaultProjectilePrefab);

            spot.AssignBuiltTower(towerInstance.gameObject);
            OnTowerBuilt?.Invoke(towerInstance, spot);

            Debug.Log($"[TowerBuildManager] Built '{towerData.TowerName}' on cleared spot '{spot.gameObject.name}'.");
            return true;
        }

        private ICurrencyHandler ResolveCurrencyHandler()
        {
            if (_currencyHandler == null)
            {
                _currencyHandler = SimpleCurrencyManager.Instance != null
                    ? SimpleCurrencyManager.Instance
                    : FindFirstObjectByType<SimpleCurrencyManager>();
            }

            return _currencyHandler;
        }
    }
}
