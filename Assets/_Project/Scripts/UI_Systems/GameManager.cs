using System;
using System.Collections;
using UnityEngine;
using WindyHills.Gameplay;

namespace WindyHills.Systems
{
    public class GameManager : MonoBehaviour
    {
        [Header("Karakter Referansları")]
        [SerializeField] private HealthSystem playerHealth;
        [SerializeField] private HealthSystem enemyHealth;

        [Header("Başlangıç Noktaları (Boş bırakılırsa ilk konumları kullanılır)")]
        [SerializeField] private Transform playerSpawnPoint;
        [SerializeField] private Transform enemySpawnPoint;

        [Header("Maç Ayarları")]
        [SerializeField] private int winsToFinishMatch = 3;
        [SerializeField] private float roundResetDelay = 2f;

        private Vector3 _defaultPlayerPos;
        private Vector3 _defaultEnemyPos;
        private bool _isRoundTransitioning;

        public int CurrentRound { get; private set; } = 1;
        public int PlayerWins { get; private set; }
        public int EnemyWins { get; private set; }

        public event Action<int> OnRoundStarted;
        public event Action<int, int> OnScoreChanged; // (playerWins, enemyWins)
        public event Action<string> OnStatusMessage;
        public event Action<bool> OnMatchEnded;       // true: Oyuncu kazandı

        private void Awake()
        {
            if (playerHealth != null) _defaultPlayerPos = playerHealth.transform.position;
            if (enemyHealth != null) _defaultEnemyPos = enemyHealth.transform.position;
        }

        private void OnEnable()
        {
            if (playerHealth != null) playerHealth.OnDied += HandlePlayerDied;
            if (enemyHealth != null) enemyHealth.OnDied += HandleEnemyDied;
        }

        private void OnDisable()
        {
            if (playerHealth != null) playerHealth.OnDied -= HandlePlayerDied;
            if (enemyHealth != null) enemyHealth.OnDied -= HandleEnemyDied;
        }

        private void Start()
        {
            OnScoreChanged?.Invoke(PlayerWins, EnemyWins);
            StartRound();
        }

        private void HandlePlayerDied()
        {
            if (_isRoundTransitioning) return;
            EnemyWins++;
            StartCoroutine(RoundEndRoutine(playerWonRound: false));
        }

        private void HandleEnemyDied()
        {
            if (_isRoundTransitioning) return;
            PlayerWins++;
            StartCoroutine(RoundEndRoutine(playerWonRound: true));
        }

        private IEnumerator RoundEndRoutine(bool playerWonRound)
        {
            _isRoundTransitioning = true;
            OnScoreChanged?.Invoke(PlayerWins, EnemyWins);

            string winnerText = playerWonRound ? "TURU KAZANDIN" : "YANKI TURU ALDI";
            OnStatusMessage?.Invoke(winnerText);

            yield return new WaitForSeconds(roundResetDelay);

            if (PlayerWins >= winsToFinishMatch || EnemyWins >= winsToFinishMatch)
            {
                bool playerWonMatch = PlayerWins >= winsToFinishMatch;
                OnStatusMessage?.Invoke(playerWonMatch ? "BÜTÜNLEŞME TAMAMLANDI" : "MAÇ BİTTİ");
                OnMatchEnded?.Invoke(playerWonMatch);
                yield break;
            }

            CurrentRound++;
            StartRound();
            _isRoundTransitioning = false;
        }

        public void StartRound()
        {
            ClearActiveHazards();

            Vector3 pSpawn = playerSpawnPoint != null ? playerSpawnPoint.position : _defaultPlayerPos;
            Vector3 eSpawn = enemySpawnPoint != null ? enemySpawnPoint.position : _defaultEnemyPos;

            ResetCharacter(playerHealth, pSpawn);
            ResetCharacter(enemyHealth, eSpawn);

            OnRoundStarted?.Invoke(CurrentRound);
            OnStatusMessage?.Invoke($"TUR {CurrentRound}");
        }

        private void ResetCharacter(HealthSystem health, Vector3 spawnPos)
        {
            if (health == null) return;

            health.transform.position = spawnPos;
            if (health.TryGetComponent<Rigidbody2D>(out var rb))
            {
                rb.linearVelocity = Vector2.zero;
            }
            health.ResetHealth();
        }

        private void ClearActiveHazards()
        {
            foreach (var bolt in FindObjectsByType<ShadowBoltProjectile>(FindObjectsSortMode.None))
            {
                Destroy(bolt.gameObject);
            }

            foreach (var trap in FindObjectsByType<SealTrap>(FindObjectsSortMode.None))
            {
                Destroy(trap.gameObject);
            }
        }
    }
}