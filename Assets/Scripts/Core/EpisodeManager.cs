using System.Collections;
using UnityEngine;

public class EpisodeManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CombatManager combatManager;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private EnemyDQNTrainer trainer;

    [Header("Spawn Points")]
    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private Transform enemySpawnPoint;

    [Header("Episode Settings")]
    [SerializeField, Min(0f)]
    private float restartDelay = 1f;

    private Rigidbody2D playerRb;
    private Rigidbody2D enemyRb;

    private bool isRestarting;

    private void Awake()
    {
        if (combatManager == null ||
            playerHealth == null ||
            enemyHealth == null ||
            trainer == null ||
            playerSpawnPoint == null ||
            enemySpawnPoint == null)
        {
            Debug.LogError(
                "EpisodeManager: Missing references!"
            );

            enabled = false;
            return;
        }

        playerRb = playerHealth.GetComponent<Rigidbody2D>();
        enemyRb = enemyHealth.GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (combatManager != null)
            combatManager.GameStateChanged += OnGameStateChanged;
    }

    private void Start()
    {
        // CombatManager Start() daha önce çalışmış olabilir.
        if (combatManager != null &&
            combatManager.CurrentGameState != GameState.Playing)
        {
            OnGameStateChanged(combatManager.CurrentGameState);
        }
    }

    private void OnDisable()
    {
        if (combatManager != null)
            combatManager.GameStateChanged -= OnGameStateChanged;

        StopAllCoroutines();
        isRestarting = false;
    }

    private void OnGameStateChanged(GameState newState)
    {
        if (newState == GameState.Playing || isRestarting)
            return;

        StartCoroutine(RestartEpisodeRoutine());
    }

    private IEnumerator RestartEpisodeRoutine()
    {
        isRestarting = true;

        Debug.Log("EpisodeManager: Preparing next episode...");

        // Oyun durdurulmuş olsa bile gerçek zamanlı bekler.
        yield return new WaitForSecondsRealtime(restartDelay);

        // Önce ölüm durumundaki son ödül ve deneyim kaydedilir.
        trainer.CompleteCurrentEpisode();

        // Sağlıkları yenile.
        playerHealth.ResetHealth();
        enemyHealth.ResetHealth();

        // Karakterleri farklı spawn noktalarına taşı.
        ResetCharacter(
            playerRb,
            playerSpawnPoint
        );

        ResetCharacter(
            enemyRb,
            enemySpawnPoint
        );

        Physics2D.SyncTransforms();

        // Oyunu yeniden aktif hale getir.
        combatManager.ResetForNextEpisode();

        // Aynı DQN Agent ve Replay Buffer ile yeni episode başlat.
        trainer.StartNextEpisode();

        Debug.Log("EpisodeManager: Next episode started.");

        isRestarting = false;
    }

    private void ResetCharacter(
        Rigidbody2D rb,
        Transform spawnPoint)
    {
        if (rb == null || spawnPoint == null)
            return;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        rb.position = spawnPoint.position;
        rb.rotation = spawnPoint.eulerAngles.z;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }
}