
using UnityEngine;

public class EnemyAIEnvironment : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerHealth playerHealth;

    [SerializeField] private EnemyController enemyController;
    [SerializeField] private EnemySensor enemySensor;
    [SerializeField] private EnemyMovement enemyMovement;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private EnemyAttackController enemyAttack;

    [Header("Normalization")]
    [SerializeField, Min(0.01f)] private float maxEnemySpeed = 12f;
    [SerializeField, Min(0.01f)] private float maxPlayerSpeed = 8f;
    [SerializeField, Min(0.01f)] private float maxJumpSpeed = 14f;

    [Header("Reward")]
    [SerializeField, Min(0f)] private float stepPenalty = 0.001f;

    private Rigidbody2D playerRb;
    private Rigidbody2D enemyRb;

    private EnemyAIAction currentAction;

    private int previousPlayerHealth;
    private int previousEnemyHealth;

    private bool terminalRewardCollected;

    public bool DidEnemyWin =>
    playerHealth != null && playerHealth.IsDead;

    public bool DidEnemyLose =>
        enemyHealth != null && enemyHealth.IsDead;
    public EnemyAIAction CurrentAction => currentAction;

    public bool IsAttackBusy =>
        enemyAttack != null && enemyAttack.IsBusy;

    public bool IsEpisodeDone =>
        playerHealth != null &&
        enemyHealth != null &&
        (playerHealth.IsDead || enemyHealth.IsDead);

    // INITIALIZATION

    private void Awake()
    {
        if (playerController == null && player != null)
            playerController = player.GetComponent<PlayerController>();

        if (playerHealth == null && player != null)
            playerHealth = player.GetComponent<PlayerHealth>();

        if (enemyController == null)
            enemyController = GetComponent<EnemyController>();

        if (enemySensor == null)
            enemySensor = GetComponent<EnemySensor>();

        if (enemyMovement == null)
            enemyMovement = GetComponent<EnemyMovement>();

        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();

        if (enemyAttack == null)
            enemyAttack = GetComponent<EnemyAttackController>();

        if (playerController != null)
            playerRb = playerController.GetComponent<Rigidbody2D>();

        if (enemyController != null)
            enemyRb = enemyController.GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (enemyController != null)
            enemyController.SetExternalControl(true);
    }

    private void Start()
    {
        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        ResetRewardTracking();
    }

    private void OnDisable()
    {
        if (enemyController != null)
            enemyController.SetExternalControl(false);
    }

    private bool ValidateReferences()
    {
        bool valid =
            player != null &&
            playerController != null &&
            playerHealth != null &&
            enemyController != null &&
            enemySensor != null &&
            enemyMovement != null &&
            enemyHealth != null &&
            enemyAttack != null &&
            playerRb != null &&
            enemyRb != null;

        if (!valid)
            Debug.LogError(
                "EnemyAIEnvironment: Missing references. Check the Inspector."
            );

        return valid;
    }

    // STATE

    public float[] GetObservation()
    {
        if (IsEpisodeDone)
            return null;

        if (player == null ||
            playerRb == null ||
            enemyRb == null ||
            enemySensor == null ||
            enemyMovement == null ||
            enemyController == null ||
            playerController == null ||
            playerHealth == null ||
            enemyHealth == null)
        {
            Debug.LogError("EnemyAIEnvironment: Cannot create observation.");
            return null;
        }

        return EnemyAIState.Create(
            enemyController.transform,
            player,
            enemyRb,
            playerRb,
            enemyHealth.CurrentHealth,
            enemyHealth.MaxHealth,
            playerHealth.CurrentHealth,
            playerHealth.MaxHealth,
            Mathf.Max(0.01f, enemySensor.DetectionRange),
            Mathf.Max(0.01f, maxEnemySpeed),
            Mathf.Max(0.01f, maxPlayerSpeed),
            Mathf.Max(0.01f, maxJumpSpeed),
            playerController.IsGrounded,
            enemyMovement.FacingDirection
        );
    }

    // ACTION

    public void ExecuteAction(EnemyAIAction action)
    {
        if (IsEpisodeDone || enemyAttack == null || enemyAttack.IsBusy)
            return;

        currentAction = action;

        switch (action)
        {
            case EnemyAIAction.Approach:
            case EnemyAIAction.Retreat:
            case EnemyAIAction.MaintainDistance:
                break;

            case EnemyAIAction.MeleeSlash:
                enemyAttack.TryMeleeSlash();
                break;

            case EnemyAIAction.Projectile:
                enemyAttack.TryProjectile();
                break;

            case EnemyAIAction.GroundSlam:
                enemyAttack.TryGroundSlam();
                break;

            case EnemyAIAction.DashAttack:
                enemyAttack.TryDashAttack();
                break;
        }
    }

    private void FixedUpdate()
    {
        if (IsEpisodeDone ||
            enemyAttack == null ||
            enemyAttack.IsBusy ||
            enemyMovement == null ||
            player == null)
        {
            return;
        }

        switch (currentAction)
        {
            case EnemyAIAction.Approach:
                enemyMovement.MoveTowards(player);
                break;

            case EnemyAIAction.Retreat:
                enemyMovement.MoveAwayFrom(player);
                break;

            case EnemyAIAction.MaintainDistance:
                enemyMovement.Stop();
                break;
        }
    }

    // REWARD

    public float CollectReward()
    {
        if (playerHealth == null || enemyHealth == null)
            return 0f;

        if (IsEpisodeDone && terminalRewardCollected)
            return 0f;

        float reward = EnemyAIReward.Calculate(
            previousPlayerHealth,
            playerHealth.CurrentHealth,
            previousEnemyHealth,
            enemyHealth.CurrentHealth,
            playerHealth.IsDead,
            enemyHealth.IsDead
        );

        if (IsEpisodeDone)
        {
            terminalRewardCollected = true;
        }
        else
        {
            reward -= stepPenalty;
        }

        UpdateRewardBaseline();

        return reward;
    }

    // REWARD TRACKING

    public void ResetRewardTracking()
    {
        if (playerHealth == null || enemyHealth == null)
        {
            Debug.LogError(
                "EnemyAIEnvironment: Cannot reset reward tracking. Health references are missing."
            );
            return;
        }

        terminalRewardCollected = false;

        UpdateRewardBaseline();
    }

    private void UpdateRewardBaseline()
    {
        previousPlayerHealth = playerHealth.CurrentHealth;
        previousEnemyHealth = enemyHealth.CurrentHealth;
    }
}
