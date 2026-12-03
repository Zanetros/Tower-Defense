using TMPro;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.UI
{
    /// <summary>
    /// Displays only the current numeric health of the PlayerBase on a TextMeshPro UI element.
    /// Automatically updates whenever PlayerBase.OnHealthChanged fires.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class BaseHealthUI : MonoBehaviour
    {
        [SerializeField] private PlayerBase playerBase;
        [SerializeField] private TMP_Text healthText;

        private bool isSubscribed = false;

        private void Awake()
        {
            if (healthText == null)
            {
                healthText = GetComponent<TMP_Text>();
            }
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (isSubscribed) return;

            if (playerBase == null)
            {
                playerBase = PlayerBase.Instance != null
                    ? PlayerBase.Instance
                    : FindFirstObjectByType<PlayerBase>();
            }

            if (playerBase == null) return;

            playerBase.OnHealthChanged += HandleHealthChanged;
            isSubscribed = true;

            HandleHealthChanged(playerBase.CurrentHealth, playerBase.MaxHealth);
        }

        private void Unsubscribe()
        {
            if (!isSubscribed || playerBase == null) return;

            playerBase.OnHealthChanged -= HandleHealthChanged;
            isSubscribed = false;
        }

        private void HandleHealthChanged(int currentHealth, int maxHealth)
        {
            if (healthText != null)
            {
                healthText.text = currentHealth.ToString();
            }
        }
    }
}
