
using UnityEngine;
using UnityEngine.InputSystem;

public enum BossState
{
    Idle,
    Chase,
    Retreat,
    MaintainDistance,
    Attack,
    Recover,
    Dead
}

[RequireComponent(typeof(EnemySensor))]
[RequireComponent(typeof(EnemyMovement))]
[RequireComponent(typeof(EnemyHealth))]
public class EnemyController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemySensor sensor;
    [SerializeField] private EnemyMovement movement;
    [SerializeField] private EnemyHealth health;

    [Header("Combat Positioning")]
    [SerializeField] private float preferredDistance = 2.5f;
    [SerializeField] private float distanceTolerance = 0.3f;

    public BossState CurrentState { get; private set; }
        = BossState.Idle;

    private void Awake()
    {
        if (sensor == null)
            sensor = GetComponent<EnemySensor>();

        if (movement == null)
            movement = GetComponent<EnemyMovement>();

        if (health == null)
            health = GetComponent<EnemyHealth>();
    }

    private void Update()
    {
        if (health.IsDead)
        {
            ChangeState(BossState.Dead);
            return;
        }

        // Attack ve Recover sırasında normal karar verme durur.
        if (CurrentState == BossState.Attack ||
            CurrentState == BossState.Recover)
            return;

        if (!sensor.IsTargetInRange)
        {
            ChangeState(BossState.Idle);
            return;
        }

        movement.FaceTarget(sensor.Target);

        float distance = sensor.HorizontalDistance;

        if (distance > preferredDistance + distanceTolerance)
            ChangeState(BossState.Chase);
        else if (distance < preferredDistance - distanceTolerance)
            ChangeState(BossState.Retreat);
        else
            ChangeState(BossState.MaintainDistance);
    }

    private void FixedUpdate()
    {
        if (health.IsDead)
        {
            movement.Stop();
            return;
        }

        // Saldırı fiziğine müdahale etme.
        if (CurrentState == BossState.Attack ||
            CurrentState == BossState.Recover)
            return;

        switch (CurrentState)
        {
            case BossState.Chase:
                movement.MoveTowards(sensor.Target);
                break;

            case BossState.Retreat:
                movement.MoveAwayFrom(sensor.Target);
                break;

            default:
                movement.Stop();
                break;
        }
    }

    public void SetActionState(BossState newState)
    {
        if (health.IsDead)
            return;

        ChangeState(newState);
    }

    public void ResumeDecision()
    {
        if (health.IsDead)
            return;

        // Update bir sonraki frame'de normal kararı verecek.
        ChangeState(BossState.Idle);
    }

    private void ChangeState(BossState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;

        Debug.Log("Boss State: " + CurrentState);
    }
}
