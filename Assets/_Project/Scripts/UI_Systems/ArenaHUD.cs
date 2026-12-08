using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WindyHills.Gameplay;

namespace WindyHills.Systems
{
    public class ArenaHUD : MonoBehaviour
    {
        [Header("Sistem Referansları")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private HealthSystem playerHealth;
        [SerializeField] private HealthSystem enemyHealth;

        [Header("UI Elemanları")]
        [SerializeField] private Slider playerHealthSlider;
        [SerializeField] private Slider enemyHealthSlider;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text statusBannerText;
        [SerializeField] private TMP_Text aiTelemetryText;

        private Coroutine _bannerCoroutine;

        private void OnEnable()
        {
            if (playerHealth != null) playerHealth.OnHealthChanged += UpdatePlayerHealth;
            if (enemyHealth != null) enemyHealth.OnHealthChanged += UpdateEnemyHealth;

            if (gameManager != null)
            {
                gameManager.OnScoreChanged += UpdateScore;
                gameManager.OnStatusMessage += ShowStatusBanner;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.OnHealthChanged -= UpdatePlayerHealth;
            if (enemyHealth != null) enemyHealth.OnHealthChanged -= UpdateEnemyHealth;

            if (gameManager != null)
            {
                gameManager.OnScoreChanged -= UpdateScore;
                gameManager.OnStatusMessage -= ShowStatusBanner;
            }
        }

        private void Start()
        {
            if (playerHealth != null) UpdatePlayerHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            if (enemyHealth != null) UpdateEnemyHealth(enemyHealth.CurrentHealth, enemyHealth.MaxHealth);
            UpdateAITelemetry(1.0f, "Test Modu");
        }

        private void UpdatePlayerHealth(float current, float max)
        {
            if (playerHealthSlider != null && max > 0f)
                playerHealthSlider.value = current / max;
        }

        private void UpdateEnemyHealth(float current, float max)
        {
            if (enemyHealthSlider != null && max > 0f)
                enemyHealthSlider.value = current / max;
        }

        private void UpdateScore(int playerWins, int enemyWins)
        {
            if (scoreText != null)
                scoreText.text = $"{playerWins}  -  {enemyWins}";
        }

        private void ShowStatusBanner(string message)
        {
            if (statusBannerText == null) return;

            if (_bannerCoroutine != null) StopCoroutine(_bannerCoroutine);
            _bannerCoroutine = StartCoroutine(BannerRoutine(message));
        }

        private IEnumerator BannerRoutine(string message)
        {
            statusBannerText.text = message;
            statusBannerText.gameObject.SetActive(true);
            yield return new WaitForSeconds(1.5f);
            statusBannerText.gameObject.SetActive(false);
        }

        // Üye 2'nin yapay zekâsı bağlandığında anlık olarak burayı güncelleyecek
        public void UpdateAITelemetry(float epsilon, string modeLabel)
        {
            if (aiTelemetryText != null)
                aiTelemetryText.text = $"AI: {modeLabel} | ε: {epsilon:F2}";
        }
    }
}