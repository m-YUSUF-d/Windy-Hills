
using System.Collections;
using UnityEngine;

public class EpisodeManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CombatManager combatManager;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private EnemyDQNTrainer trainer;
    [SerializeField] private EnemyAttackController enemyAttackController;

    [Header("Spawn Points")]
    [SerializeField] private Transform playerSpawnPoint;
    [SerializeField] private Transform elevatedPlayerSpawnPoint;
    [SerializeField] private Transform enemySpawnPoint;

    [Header("Training Platform")]
    [SerializeField] private GameObject trainingPlatform;

    [SerializeField]
    private bool platformStartsActive = true;

    [SerializeField]
    private bool alternatePlatformEachEpisode = true;

    [SerializeField, Range(0f, 1f)]
    private float platformActiveProbability = 0.5f;

    [Header("Episode Settings")]
    [SerializeField, Min(0f)]
    private float restartDelay = 1f;

    private Rigidbody2D playerRb;
    private Rigidbody2D enemyRb;

    private bool isRestarting;
    private bool currentPlatformActive;

    public float RestartDelay => restartDelay;

    public void SetRestartDelay(float delay)
    {
        restartDelay = Mathf.Max(0f, delay);
    }

    public void ForceRestartEpisode()
    {
        if (!isRestarting && enabled && gameObject.activeInHierarchy)
        {
            StartCoroutine(RestartEpisodeRoutine());
        }
    }

    private void Awake()
    {
        if (combatManager == null ||
            playerHealth == null ||
            enemyHealth == null ||
            trainer == null ||
            playerSpawnPoint == null ||
            elevatedPlayerSpawnPoint == null ||
            enemySpawnPoint == null ||
            trainingPlatform == null)
        {
            Debug.LogError(
                "EpisodeManager: Missing references!"
            );

            enabled = false;
            return;
        }

        // EnemyAttackController otomatik bulma.
        if (enemyAttackController == null)
        {
            enemyAttackController =
                enemyHealth.GetComponent<EnemyAttackController>();
        }

        if (enemyAttackController == null)
        {
            Debug.LogError(
                "EpisodeManager: EnemyAttackController not found!"
            );

            enabled = false;
            return;
        }

        playerRb = playerHealth.GetComponent<Rigidbody2D>();
        enemyRb = enemyHealth.GetComponent<Rigidbody2D>();

        if (playerRb == null || enemyRb == null)
        {
            Debug.LogError(
                "EpisodeManager: Player or Enemy Rigidbody2D is missing!"
            );

            enabled = false;
            return;
        }

        currentPlatformActive = platformStartsActive;
    }

    private void OnEnable()
    {
        if (combatManager != null)
            combatManager.GameStateChanged += OnGameStateChanged;
    }

    private void Start()
    {
        ApplyPlatformState();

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

        // Oyun durdurulsa bile gerçek zamanlı bekle.
        yield return new WaitForSecondsRealtime(restartDelay);

        // Mevcut episode'un son ödülünü ve deneyimini kaydet.
        trainer.CompleteCurrentEpisode();

        // Devam eden saldırıları ve Dash hareketini iptal et.
        enemyAttackController.CancelCurrentAttack();

        // Sağlıkları yenile.
        playerHealth.ResetHealth();
        enemyHealth.ResetHealth();

        // Yeni episode için platform durumunu belirle.
        SelectNextPlatformState();

        // Platform durumunu uygula.
        ApplyPlatformState();

        // Platform durumuna göre Player spawn noktasını seç.
        Transform selectedPlayerSpawn = currentPlatformActive
            ? elevatedPlayerSpawnPoint
            : playerSpawnPoint;

        // Karakterleri yeni konumlarına taşı.
        ResetCharacter(
            playerRb,
            selectedPlayerSpawn
        );

        ResetCharacter(
            enemyRb,
            enemySpawnPoint
        );

        Physics2D.SyncTransforms();

        // Oyunu yeniden başlat.
        combatManager.ResetForNextEpisode();

        // Aynı DQN Agent ve Replay Buffer ile devam et.
        trainer.StartNextEpisode();

        Debug.Log(
            $"EpisodeManager: Next episode started. " +
            $"Platform Active: {currentPlatformActive}"
        );

        isRestarting = false;
    }

    private void SelectNextPlatformState()
    {
        if (alternatePlatformEachEpisode)
        {
            // Aktif -> Pasif -> Aktif -> Pasif
            currentPlatformActive = !currentPlatformActive;
        }
        else
        {
            // Rastgele aktif veya pasif.
            currentPlatformActive =
                Random.value < platformActiveProbability;
        }
    }

    private void ApplyPlatformState()
    {
        trainingPlatform.SetActive(currentPlatformActive);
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
