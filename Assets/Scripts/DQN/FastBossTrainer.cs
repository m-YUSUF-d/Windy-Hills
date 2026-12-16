using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using WindyHills.Gameplay;
using WindyHills.Systems;

public class FastBossTrainer : MonoBehaviour
{
    private enum BotStyle
    {
        Aggressive,
        HitAndRun,
        PlatformHopper,
        Cautious
    }

    private class BotState
    {
        public float attackTimer;
        public float jumpTimer;
        public float retreatTimer;
        public float dodgeDecisionTimer;
        public bool willDodgeCurrentAttack;
        public BotStyle style = BotStyle.Aggressive;
    }

    private class ParallelWorker
    {
        public GameObject root;
        public float centerX;
        public GameObject trainingPlatform;
        public bool platformActive;

        public Rigidbody2D playerRb;
        public PlayerController playerController;
        public PlayerHealth playerHealth;

        public Rigidbody2D enemyRb;
        public EnemyHealth enemyHealth;
        public EnemyAttackController enemyAttack;
        public EnemyAIEnvironment environment;

        public BotState bot = new BotState();
        public float[] previousState;
        public int previousAction;
        public bool hasPendingAction;
        public float decisionTimer;
        public float episodeTimer;
        public float episodeReward;
    }

    [Header("Fast Training Mode")]
    [SerializeField] private bool enableFastTraining = false;
    [SerializeField, Range(1f, 50f)] private float trainingTimeScale = 15f;
    [SerializeField, Min(0f)] private float fastRestartDelay = 0.02f;
    [SerializeField, Min(5f)] private float maxEpisodeDuration = 60f;
    [SerializeField, Min(0)] private int targetEpisodes = 0; // 0 = unlimited
    [SerializeField] private bool showTrainingHUD = true;

    [Header("Parallel & Headless Training (Inspector Controlled)")]
    [SerializeField, Range(1, 64)] private int parallelArenaCount = 16;
    [SerializeField, Min(26f)] private float parallelArenaSpacing = 35f;
    [SerializeField] private bool disableWorkerVisuals = true;
    [SerializeField] private bool disableAllRendering = false;
    [SerializeField] private bool unlockFramerateForTraining = true;

    [Header("Sparring Bot (Human-Like Player During Fast Training)")]
    [SerializeField] private bool controlPlayerBot = true;
    [SerializeField] private float botMoveSpeed = 6.2f;
    [SerializeField] private float botJumpForce = 16.5f;
    [SerializeField] private float botAttackRange = 1.4f;
    [SerializeField] private float botAttackCooldown = 0.85f;
    [SerializeField] private int botAttackDamage = 1;
    [SerializeField, Range(0f, 1f)] private float botDodgeChance = 0.35f;

    [Header("References (Auto-Found If Empty)")]
    [SerializeField] private CombatManager combatManager;
    [SerializeField] private EpisodeManager episodeManager;
    [SerializeField] private EnemyDQNTrainer mainTrainer;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private EnemyAttackController enemyAttack;

    private Rigidbody2D playerRb;
    private SpriteRenderer playerSprite;
    private Transform enemyTransform;
    private ArenaTilemapPopulator arenaGridTemplate;
    private PauseMenuController pauseMenu;
    private Camera mainCamera;
    private bool isRenderingDisabled;

    private readonly List<ParallelWorker> workers = new List<ParallelWorker>();
    private readonly BotState mainBot = new BotState();

    private bool isFastTrainingActive;
    private float originalRestartDelay = 1f;
    private float originalMaxDeltaTime = 0.33333334f;
    private int originalVSyncCount;
    private int originalTargetFrameRate;
    private float episodeTimer;

    private int sessionEpisodes;
    private int bossWins;
    private int bossLosses;
    private int timeouts;
    private float sessionStartRealtime;

    public bool IsFastTrainingConfigured =>
        enableFastTraining || GameSessionConfig.SelectedMode == AITrainingMode.FastParallelTraining;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        if (combatManager != null)
            combatManager.GameStateChanged += OnGameStateChanged;
    }

    private void Start()
    {
        ResolveReferences();

        if (episodeManager != null)
            originalRestartDelay = episodeManager.RestartDelay;

        if (GameSessionConfig.SelectedMode == AITrainingMode.FastParallelTraining)
        {
            if (GameSessionConfig.ParallelArenaCount > 0)
                parallelArenaCount = Mathf.Clamp(GameSessionConfig.ParallelArenaCount, 1, 64);

            if (GameSessionConfig.TrainingTimeScale > 0f)
                trainingTimeScale = Mathf.Clamp(GameSessionConfig.TrainingTimeScale, 1f, 50f);

            enableFastTraining = true;
        }

        if (enableFastTraining)
            SetFastTraining(true);
    }

    private void OnDisable()
    {
        if (combatManager != null)
            combatManager.GameStateChanged -= OnGameStateChanged;

        if (isFastTrainingActive)
            SetFastTraining(false);
    }

    private void ResolveReferences()
    {
        if (combatManager == null)
            combatManager = FindFirstObjectByType<CombatManager>();

        if (episodeManager == null)
            episodeManager = FindFirstObjectByType<EpisodeManager>();

        if (mainTrainer == null)
            mainTrainer = FindFirstObjectByType<EnemyDQNTrainer>();

        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        if (playerHealth == null && playerController != null)
            playerHealth = playerController.GetComponent<PlayerHealth>();

        if (enemyHealth == null)
            enemyHealth = FindFirstObjectByType<EnemyHealth>();

        if (enemyAttack == null && enemyHealth != null)
            enemyAttack = enemyHealth.GetComponent<EnemyAttackController>();

        if (arenaGridTemplate == null)
            arenaGridTemplate = FindFirstObjectByType<ArenaTilemapPopulator>();

        if (pauseMenu == null)
            pauseMenu = FindFirstObjectByType<PauseMenuController>();

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (playerController != null)
        {
            playerRb = playerController.GetComponent<Rigidbody2D>();
            playerSprite = playerController.GetComponentInChildren<SpriteRenderer>();
        }

        if (enemyHealth != null)
            enemyTransform = enemyHealth.transform;
    }

    private void Update()
    {
        HandleHotkeys();

        if (enableFastTraining != isFastTrainingActive)
            SetFastTraining(enableFastTraining);

        if (!isFastTrainingActive)
            return;

        if (pauseMenu != null && pauseMenu.IsPaused)
            return;

        if (combatManager != null && combatManager.CurrentGameState == GameState.Playing)
        {
            if (!Mathf.Approximately(Time.timeScale, trainingTimeScale))
                Time.timeScale = trainingTimeScale;
        }

        if (targetEpisodes > 0 && sessionEpisodes >= targetEpisodes)
        {
            Debug.Log($"[FastBossTrainer] Target of {targetEpisodes} episodes reached. Saving model and stopping.");
            SetFastTraining(false);
        }
    }

    private void FixedUpdate()
    {
        if (!isFastTrainingActive)
            return;

        if (pauseMenu != null && pauseMenu.IsPaused)
            return;

        if (combatManager != null && combatManager.CurrentGameState == GameState.Playing)
        {
            episodeTimer += Time.fixedDeltaTime;

            if (episodeTimer >= maxEpisodeDuration && episodeManager != null)
            {
                episodeTimer = 0f;
                timeouts++;
                sessionEpisodes++;
                episodeManager.ForceRestartEpisode();
            }
        }

        UpdateParallelWorkersDecision(Time.fixedDeltaTime);

        if (controlPlayerBot &&
            (combatManager == null || combatManager.CurrentGameState == GameState.Playing) &&
            playerRb != null && playerHealth != null && !playerHealth.IsDead &&
            enemyTransform != null && enemyHealth != null && !enemyHealth.IsDead)
        {
            UpdateSparringBot(
                playerRb,
                playerController,
                playerSprite,
                enemyTransform,
                enemyHealth,
                enemyAttack,
                0f,
                mainBot
            );
        }

        for (int i = 0; i < workers.Count; i++)
        {
            ParallelWorker w = workers[i];
            if (w == null || w.playerHealth == null || w.enemyHealth == null)
                continue;

            if (w.playerHealth.IsDead || w.enemyHealth.IsDead)
                continue;

            UpdateSparringBot(
                w.playerRb,
                w.playerController,
                null,
                w.enemyHealth.transform,
                w.enemyHealth,
                w.enemyAttack,
                w.centerX,
                w.bot
            );
        }
    }

    private void HandleHotkeys()
    {
        var kb = Keyboard.current;
        if (kb == null)
            return;

        if (kb.f1Key.wasPressedThisFrame)
        {
            enableFastTraining = !enableFastTraining;
            SetFastTraining(enableFastTraining);
        }

        if (!isFastTrainingActive)
            return;

        if (kb.f2Key.wasPressedThisFrame)
        {
            disableAllRendering = !disableAllRendering;
            ApplyRenderingState(disableAllRendering);
        }

        if (kb.rightBracketKey.wasPressedThisFrame)
        {
            trainingTimeScale = Mathf.Clamp(trainingTimeScale + 5f, 1f, 50f);
            Time.timeScale = trainingTimeScale;
        }
        else if (kb.leftBracketKey.wasPressedThisFrame)
        {
            trainingTimeScale = Mathf.Clamp(trainingTimeScale - 5f, 1f, 50f);
            Time.timeScale = trainingTimeScale;
        }
    }

    public void SetFastTraining(bool active)
    {
        enableFastTraining = active;
        isFastTrainingActive = active;

        if (active)
        {
            ResolveReferences();
            sessionEpisodes = 0;
            bossWins = 0;
            bossLosses = 0;
            timeouts = 0;
            episodeTimer = 0f;
            sessionStartRealtime = Time.realtimeSinceStartup;
            PickNextBotStyle(mainBot);

            Application.runInBackground = true;

            originalMaxDeltaTime = Time.maximumDeltaTime;
            Time.maximumDeltaTime = 1.0f;

            if (unlockFramerateForTraining)
            {
                originalVSyncCount = QualitySettings.vSyncCount;
                originalTargetFrameRate = Application.targetFrameRate;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }

            if (mainTrainer != null)
                mainTrainer.SetVerboseLogs(false);

            if (episodeManager != null)
                episodeManager.SetRestartDelay(fastRestartDelay);

            if (playerController != null && controlPlayerBot)
                playerController.CanMove = false;

            if (combatManager == null || combatManager.CurrentGameState == GameState.Playing)
                Time.timeScale = trainingTimeScale;

            SpawnParallelWorkers();

            if (disableAllRendering)
                ApplyRenderingState(true);

            Debug.Log(
                $"[FastBossTrainer] Enabled | Arenas: {parallelArenaCount} | " +
                $"Speed: {trainingTimeScale:F0}x | NoRender: {disableAllRendering} | Bot: {controlPlayerBot}"
            );
        }
        else
        {
            ApplyRenderingState(false);
            DestroyParallelWorkers();

            if (mainTrainer != null)
                mainTrainer.SaveModelNow();

            Time.timeScale = 1f;
            Time.maximumDeltaTime = originalMaxDeltaTime;

            if (unlockFramerateForTraining)
            {
                QualitySettings.vSyncCount = originalVSyncCount;
                Application.targetFrameRate = originalTargetFrameRate;
            }

            if (episodeManager != null)
                episodeManager.SetRestartDelay(originalRestartDelay);

            if (playerController != null)
                playerController.CanMove = true;

            Debug.Log(
                $"[FastBossTrainer] Disabled | Session Episodes: {sessionEpisodes} | " +
                $"Boss Wins: {bossWins} | Losses: {bossLosses}"
            );
        }
    }

    private void SpawnParallelWorkers()
    {
        DestroyParallelWorkers();

        if (parallelArenaCount <= 1 || arenaGridTemplate == null || playerController == null || enemyHealth == null)
            return;

        for (int i = 1; i < parallelArenaCount; i++)
        {
            float centerX = i * parallelArenaSpacing;

            GameObject root = new GameObject($"ParallelArena_{i}");
            root.transform.position = new Vector3(centerX, 0f, 0f);

            // Clone ArenaGrid
            GameObject gridClone = Instantiate(arenaGridTemplate.gameObject, root.transform);
            gridClone.name = $"ArenaGrid_{i}";
            gridClone.transform.localPosition = new Vector3(-0.5f, -0.5f, 0f);

            Transform bgChild = gridClone.transform.Find("BackgroundTilemap");
            if (bgChild != null)
                Destroy(bgChild.gameObject);

            Transform trainPlatTransform = gridClone.transform.Find("TrainingPlatformTilemap");
            GameObject trainPlat = trainPlatTransform != null ? trainPlatTransform.gameObject : null;

            if (disableWorkerVisuals)
            {
                foreach (var r in gridClone.GetComponentsInChildren<Renderer>(true))
                    r.enabled = false;
            }

            // Clone Player
            GameObject pClone = Instantiate(playerController.gameObject, root.transform);
            pClone.name = $"Player_Worker_{i}";
            pClone.transform.position = new Vector3(centerX - 2.5f, -4f, 0f);

            PlayerController pCtrl = pClone.GetComponent<PlayerController>();
            if (pCtrl != null)
                pCtrl.CanMove = false;

            PlayerCombat pCombat = pClone.GetComponent<PlayerCombat>();
            if (pCombat != null)
                pCombat.enabled = false;

            if (disableWorkerVisuals)
                DisableVisualComponents(pClone);

            // Clone Enemy (remove EnemyDQNTrainer so it shares mainTrainer's single DQNAgent!)
            GameObject eClone = Instantiate(enemyHealth.gameObject, root.transform);
            eClone.name = $"Enemy_Worker_{i}";
            eClone.transform.position = new Vector3(centerX + 2f, -4f, 0f);

            EnemyDQNTrainer extraTrainer = eClone.GetComponent<EnemyDQNTrainer>();
            if (extraTrainer != null)
                Destroy(extraTrainer);

            EnemyAIEnvironment eEnv = eClone.GetComponent<EnemyAIEnvironment>();
            if (eEnv != null)
                eEnv.ConfigureReferences(pClone.transform, centerX);

            EnemyAttackController eAtk = eClone.GetComponent<EnemyAttackController>();
            if (eAtk != null)
            {
                eAtk.SuppressVFX = true;
                eAtk.ArenaCenterX = centerX;
            }

            if (disableWorkerVisuals)
                DisableVisualComponents(eClone);

            ParallelWorker worker = new ParallelWorker
            {
                root = root,
                centerX = centerX,
                trainingPlatform = trainPlat,
                platformActive = i % 2 == 0,
                playerRb = pClone.GetComponent<Rigidbody2D>(),
                playerController = pCtrl,
                playerHealth = pClone.GetComponent<PlayerHealth>(),
                enemyRb = eClone.GetComponent<Rigidbody2D>(),
                enemyHealth = eClone.GetComponent<EnemyHealth>(),
                enemyAttack = eAtk,
                environment = eEnv
            };

            ResetWorkerEpisode(worker, notifyTrainer: false);
            workers.Add(worker);
        }
    }

    private void DisableVisualComponents(GameObject obj)
    {
        foreach (var r in obj.GetComponentsInChildren<Renderer>(true))
            r.enabled = false;

        foreach (var a in obj.GetComponentsInChildren<Animator>(true))
            a.enabled = false;

        foreach (var f in obj.GetComponentsInChildren<DamageFlash>(true))
            f.enabled = false;
    }

    private void DestroyParallelWorkers()
    {
        for (int i = 0; i < workers.Count; i++)
        {
            if (workers[i] != null && workers[i].root != null)
                Destroy(workers[i].root);
        }
        workers.Clear();
    }

    private void UpdateParallelWorkersDecision(float dt)
    {
        if (mainTrainer == null || !mainTrainer.IsReady || workers.Count == 0)
            return;

        float interval = mainTrainer.DecisionInterval;

        for (int i = 0; i < workers.Count; i++)
        {
            ParallelWorker w = workers[i];
            if (w == null || w.environment == null)
                continue;

            w.episodeTimer += dt;

            bool timedOut = w.episodeTimer >= maxEpisodeDuration;
            if (w.environment.IsEpisodeDone || timedOut)
            {
                if (w.environment.DidEnemyWin) bossWins++;
                else if (w.environment.DidEnemyLose) bossLosses++;
                else timeouts++;

                sessionEpisodes++;
                ResetWorkerEpisode(w, notifyTrainer: true);
                continue;
            }

            if (w.environment.IsAttackBusy)
                continue;

            w.decisionTimer += dt;
            if (w.decisionTimer < interval)
                continue;

            w.decisionTimer -= interval;

            float[] nextState = w.environment.GetObservation();
            if (nextState == null)
            {
                ResetWorkerEpisode(w, notifyTrainer: true);
                continue;
            }

            if (w.hasPendingAction)
            {
                float reward = w.environment.CollectReward();
                w.episodeReward += reward;
                mainTrainer.StoreAndTrainFromWorker(
                    w.previousState,
                    w.previousAction,
                    reward,
                    nextState,
                    false
                );
            }

            bool[] validActions = w.environment.GetValidActions();
            int action = mainTrainer.SelectActionForWorker(nextState, validActions);
            if (action >= 0)
            {
                w.previousState = (float[])nextState.Clone();
                w.previousAction = action;
                w.hasPendingAction = true;
                w.environment.ExecuteAction((EnemyAIAction)action);
            }
        }
    }

    private void ResetWorkerEpisode(ParallelWorker w, bool notifyTrainer)
    {
        if (notifyTrainer && mainTrainer != null && mainTrainer.IsReady)
        {
            float finalReward = w.environment.CollectReward();
            w.episodeReward += finalReward;

            if (w.hasPendingAction)
            {
                mainTrainer.StoreAndTrainFromWorker(
                    w.previousState,
                    w.previousAction,
                    finalReward,
                    null,
                    true
                );
            }

            mainTrainer.NotifyWorkerEpisodeFinished(w.episodeReward);
        }

        if (w.enemyAttack != null)
        {
            w.enemyAttack.CancelCurrentAttack();
            w.enemyAttack.ResetCooldowns();
        }

        w.platformActive = !w.platformActive;
        if (w.trainingPlatform != null)
            w.trainingPlatform.SetActive(w.platformActive);

        if (w.playerHealth != null) w.playerHealth.ResetHealth();
        if (w.enemyHealth != null) w.enemyHealth.ResetHealth();

        Vector2 pSpawn = w.platformActive
            ? new Vector2(w.centerX - 3.5f, -0.25f)
            : new Vector2(w.centerX - 2.5f, -4f);
        Vector2 eSpawn = new Vector2(w.centerX + 2f, -4f);

        if (w.playerRb != null)
        {
            w.playerRb.linearVelocity = Vector2.zero;
            w.playerRb.position = pSpawn;
        }

        if (w.enemyRb != null)
        {
            w.enemyRb.linearVelocity = Vector2.zero;
            w.enemyRb.position = eSpawn;
        }

        w.hasPendingAction = false;
        w.previousState = null;
        w.previousAction = 0;
        w.decisionTimer = 0f;
        w.episodeTimer = 0f;
        w.episodeReward = 0f;
        w.bot.attackTimer = 0f;
        w.bot.jumpTimer = 0f;
        w.bot.retreatTimer = 0f;
        PickNextBotStyle(w.bot);

        if (w.environment != null)
            w.environment.ResetRewardTracking();
    }

    private void OnGameStateChanged(GameState newState)
    {
        if (!isFastTrainingActive)
            return;

        if (newState == GameState.Defeat)
        {
            bossWins++;
            sessionEpisodes++;
        }
        else if (newState == GameState.Victory)
        {
            bossLosses++;
            sessionEpisodes++;
        }
        else if (newState == GameState.Playing)
        {
            episodeTimer = 0f;
            mainBot.attackTimer = 0f;
            mainBot.jumpTimer = 0f;
            mainBot.retreatTimer = 0f;
            PickNextBotStyle(mainBot);

            if (targetEpisodes > 0 && sessionEpisodes >= targetEpisodes)
            {
                SetFastTraining(false);
                return;
            }

            Time.timeScale = trainingTimeScale;
        }
    }

    private void ApplyRenderingState(bool disableRender)
    {
        isRenderingDisabled = disableRender;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera != null)
            mainCamera.enabled = !disableRender;

        if (enemyAttack != null)
            enemyAttack.SuppressVFX = disableRender;
    }

    private void PickNextBotStyle(BotState bot)
    {
        bot.style = (BotStyle)Random.Range(0, 4);
        bot.dodgeDecisionTimer = 0f;
        bot.willDodgeCurrentAttack = false;
    }

    private void UpdateSparringBot(
        Rigidbody2D pRb,
        PlayerController pCtrl,
        SpriteRenderer pSprite,
        Transform eTransform,
        EnemyHealth eHealth,
        EnemyAttackController eAtk,
        float arenaCenterX,
        BotState bot)
    {
        float dt = Time.fixedDeltaTime;
        if (bot.attackTimer > 0f) bot.attackTimer -= dt;
        if (bot.jumpTimer > 0f) bot.jumpTimer -= dt;
        if (bot.retreatTimer > 0f) bot.retreatTimer -= dt;
        if (bot.dodgeDecisionTimer > 0f) bot.dodgeDecisionTimer -= dt;

        Vector2 toEnemy = (Vector2)eTransform.position - pRb.position;
        float horizDist = Mathf.Abs(toEnemy.x);
        float totalDist = toEnemy.magnitude;
        float dirToEnemy = horizDist > 0.05f ? Mathf.Sign(toEnemy.x) : 1f;

        float desiredDir = 0f;

        // Realistic human-like dodge: only dodges some attacks, not 100% frame-1 superhuman dodge
        if (eAtk != null && eAtk.IsBusy && totalDist < 3.0f)
        {
            if (bot.dodgeDecisionTimer <= 0f)
            {
                bot.willDodgeCurrentAttack = Random.value < botDodgeChance;
                bot.dodgeDecisionTimer = 0.6f;
            }

            if (bot.willDodgeCurrentAttack)
            {
                desiredDir = -dirToEnemy;
                if (pCtrl != null && pCtrl.IsGrounded && bot.jumpTimer <= 0f)
                    DoBotJump(pRb, bot);
            }
        }

        if (Mathf.Abs(desiredDir) < 0.01f)
        {
            if (bot.retreatTimer > 0f)
            {
                desiredDir = -dirToEnemy;
            }
            else
            {
                switch (bot.style)
                {
                    case BotStyle.Aggressive:
                        desiredDir = horizDist > 1.0f ? dirToEnemy : 0f;
                        break;

                    case BotStyle.HitAndRun:
                        desiredDir = horizDist > 1.4f ? dirToEnemy : -dirToEnemy * 0.7f;
                        break;

                    case BotStyle.PlatformHopper:
                        desiredDir = horizDist > 2.2f ? dirToEnemy * 0.8f : -dirToEnemy * 0.4f;
                        if (pCtrl != null && pCtrl.IsGrounded && bot.jumpTimer <= 0f && Random.value < 0.05f)
                            DoBotJump(pRb, bot);
                        break;

                    case BotStyle.Cautious:
                        // Moves slowly and sometimes pauses, giving boss clear openings to learn combos
                        desiredDir = horizDist > 3.5f ? dirToEnemy * 0.6f : (horizDist < 1.5f ? -dirToEnemy * 0.5f : 0f);
                        break;
                }
            }
        }

        float localX = pRb.position.x - arenaCenterX;
        if (localX < -8.8f && desiredDir < 0f) desiredDir = 1f;
        if (localX > 8.8f && desiredDir > 0f) desiredDir = -1f;

        pRb.linearVelocity = new Vector2(desiredDir * botMoveSpeed, pRb.linearVelocity.y);

        if (pSprite != null && Mathf.Abs(desiredDir) > 0.01f)
            pSprite.flipX = desiredDir < 0f;

        if (totalDist <= botAttackRange && botAttackTimerReady(bot))
        {
            eHealth.TakeDamage(botAttackDamage, pRb.position);
            bot.attackTimer = botAttackCooldown;

            if (bot.style == BotStyle.HitAndRun)
                bot.retreatTimer = 0.55f;
        }
    }

    private bool botAttackTimerReady(BotState bot) => bot.attackTimer <= 0f;

    private void DoBotJump(Rigidbody2D pRb, BotState bot)
    {
        pRb.linearVelocity = new Vector2(pRb.linearVelocity.x, botJumpForce);
        bot.jumpTimer = 0.9f;
    }

    private void OnGUI()
    {
        if (!showTrainingHUD || !isFastTrainingActive)
            return;

        float elapsed = Mathf.Max(0.1f, Time.realtimeSinceStartup - sessionStartRealtime);
        int decided = bossWins + bossLosses;
        float winRate = decided > 0 ? (bossWins * 100f / decided) : 0f;
        float epPerMin = sessionEpisodes / (elapsed / 60f);
        int activeArenas = 1 + workers.Count;
        float eps = mainTrainer != null ? mainTrainer.CurrentEpsilon : 0f;
        int mem = mainTrainer != null ? mainTrainer.MemoryCount : 0;

        GUILayout.BeginArea(new Rect(12, 68, 365, 265), GUI.skin.box);
        GUILayout.Label($"<b>PARALLEL BOSS TRAINING [ON]</b>  (F1: Toggle)");
        GUILayout.Label($"Arenas: {activeArenas}  |  Speed: {trainingTimeScale:F0}x  (~{activeArenas * trainingTimeScale:F0}x eff.)");
        GUILayout.Label($"Session Episodes: {sessionEpisodes}" + (targetEpisodes > 0 ? $" / {targetEpisodes}" : "") + $"  ({epPerMin:F1} ep/min)");
        GUILayout.Label($"Boss W/L: {bossWins} / {bossLosses} ({winRate:F1}%)  Timeouts: {timeouts}");
        GUILayout.Label($"Epsilon: {eps:F3}  |  Memory: {mem}  |  Render: {(isRenderingDisabled ? "OFF" : "ON")}");
        GUILayout.Label($"Controls: [ / ] Speed  |  F2: Render  |  Time: {elapsed:F0}s");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(isRenderingDisabled ? "Renderi Aç (F2)" : "Rendersiz Eğit (F2)"))
        {
            disableAllRendering = !disableAllRendering;
            ApplyRenderingState(disableAllRendering);
        }
        if (GUILayout.Button("Modeli Sıfırla (ε=1)"))
        {
            if (mainTrainer != null)
                mainTrainer.ResetModelAndEpsilon();
            sessionEpisodes = 0;
            bossWins = 0;
            bossLosses = 0;
            timeouts = 0;
            sessionStartRealtime = Time.realtimeSinceStartup;
        }
        GUILayout.EndHorizontal();
        if (GUILayout.Button("Kaydet ve Ana Menüye Dön"))
        {
            SetFastTraining(false);
            SceneManager.LoadScene("MainMenu");
        }
        GUILayout.EndArea();
    }
}
