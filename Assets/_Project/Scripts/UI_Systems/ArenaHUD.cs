using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WindyHills.Gameplay;

namespace WindyHills.Systems
{
    public class ArenaHUD : MonoBehaviour
    {
        [Header("Sistem Referansları")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private CombatManager combatManager;
        [SerializeField] private HealthSystem playerHealth;
        [SerializeField] private HealthSystem enemyHealth;
        [SerializeField] private PlayerHealth activePlayerHealth;
        [SerializeField] private EnemyHealth activeEnemyHealth;

        [Header("UI Elemanları")]
        [SerializeField] private Slider playerHealthSlider;
        [SerializeField] private Slider enemyHealthSlider;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text statusBannerText;
        [SerializeField] private TMP_Text aiTelemetryText;

        private Coroutine _bannerCoroutine;
        private int _playerScore;
        private int _enemyScore;

        private void Awake()
        {
            // If launched directly into Arena and NOT in fast training, start in MainMenu first
            FastBossTrainer fastTrainer = FindFirstObjectByType<FastBossTrainer>();
            bool inTraining = fastTrainer != null && fastTrainer.IsFastTrainingConfigured;
            if (!GameSessionConfig.HasStartedFromMenu && !inTraining)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("MainMenu");
                return;
            }

            if (activePlayerHealth == null)
                activePlayerHealth = FindFirstObjectByType<PlayerHealth>();

            if (activeEnemyHealth == null)
                activeEnemyHealth = FindFirstObjectByType<EnemyHealth>();

            if (combatManager == null)
                combatManager = FindFirstObjectByType<CombatManager>();

            ConfigureSlider(playerHealthSlider);
            ConfigureSlider(enemyHealthSlider);
        }

        private void ConfigureSlider(Slider slider)
        {
            if (slider == null) return;
            slider.interactable = false;
            slider.minValue = 0f;
            slider.maxValue = 1f;
        }

        private void OnEnable()
        {
            if (activePlayerHealth != null) activePlayerHealth.HealthChanged += UpdatePlayerHealthInt;
            else if (playerHealth != null) playerHealth.OnHealthChanged += UpdatePlayerHealth;

            if (activeEnemyHealth != null) activeEnemyHealth.HealthChanged += UpdateEnemyHealthInt;
            else if (enemyHealth != null) enemyHealth.OnHealthChanged += UpdateEnemyHealth;

            if (combatManager != null)
                combatManager.GameStateChanged += HandleCombatStateChanged;

            if (gameManager != null)
            {
                gameManager.OnScoreChanged += UpdateScore;
                gameManager.OnStatusMessage += ShowStatusBanner;
            }
        }

        private void OnDisable()
        {
            if (activePlayerHealth != null) activePlayerHealth.HealthChanged -= UpdatePlayerHealthInt;
            if (playerHealth != null) playerHealth.OnHealthChanged -= UpdatePlayerHealth;

            if (activeEnemyHealth != null) activeEnemyHealth.HealthChanged -= UpdateEnemyHealthInt;
            if (enemyHealth != null) enemyHealth.OnHealthChanged -= UpdateEnemyHealth;

            if (combatManager != null)
                combatManager.GameStateChanged -= HandleCombatStateChanged;

            if (gameManager != null)
            {
                gameManager.OnScoreChanged -= UpdateScore;
                gameManager.OnStatusMessage -= ShowStatusBanner;
            }
        }

        private void Start()
        {
            if (activePlayerHealth != null)
                UpdatePlayerHealthInt(activePlayerHealth.CurrentHealth, activePlayerHealth.MaxHealth);
            else if (playerHealth != null)
                UpdatePlayerHealth(playerHealth.CurrentHealth, playerHealth.MaxHealth);

            if (activeEnemyHealth != null)
                UpdateEnemyHealthInt(activeEnemyHealth.CurrentHealth, activeEnemyHealth.MaxHealth);
            else if (enemyHealth != null)
                UpdateEnemyHealth(enemyHealth.CurrentHealth, enemyHealth.MaxHealth);

            UpdateScore(_playerScore, _enemyScore);
            UpdateAITelemetry(1.0f, GameSessionConfig.SelectedMode.ToString());
        }

        private void HandleCombatStateChanged(GameState state)
        {
            if (state == GameState.Victory)
            {
                _playerScore++;
                UpdateScore(_playerScore, _enemyScore);
                ShowStatusBanner("KAZANDIN!");
            }
            else if (state == GameState.Defeat)
            {
                _enemyScore++;
                UpdateScore(_playerScore, _enemyScore);
                ShowStatusBanner("KAYBETTİN!");
            }
        }

        private void UpdatePlayerHealthInt(int current, int max)
        {
            UpdatePlayerHealth(current, max);
        }

        private void UpdateEnemyHealthInt(int current, int max)
        {
            UpdateEnemyHealth(current, max);
        }

        private void UpdatePlayerHealth(float current, float max)
        {
            if (playerHealthSlider != null && max > 0f)
                playerHealthSlider.value = Mathf.Clamp01(current / max);
        }

        private void UpdateEnemyHealth(float current, float max)
        {
            if (enemyHealthSlider != null && max > 0f)
                enemyHealthSlider.value = Mathf.Clamp01(current / max);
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
            yield return new WaitForSecondsRealtime(1.5f);
            statusBannerText.gameObject.SetActive(false);
        }

        public void UpdateAITelemetry(float epsilon, string modeLabel)
        {
            if (aiTelemetryText != null)
                aiTelemetryText.text = $"AI: {modeLabel} | ε: {epsilon:F2}";
        }
    }
}
