
using UnityEngine;
using UnityEngine.InputSystem;

public enum EnemyState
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

    public EnemyState CurrentState { get; private set; } = EnemyState.Idle;
    public bool IsExternallyControlled { get; private set; }

    public void SetExternalControl(bool value)
    {
        IsExternallyControlled = value;
    }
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
            ChangeState(EnemyState.Dead);
            return;
        }
        if (IsExternallyControlled)
            return;
        // Attack ve Recover sırasında normal karar verme durur.
        if (CurrentState == EnemyState.Attack ||
            CurrentState == EnemyState.Recover)
            return;

        if (!sensor.IsTargetInRange)
        {
            ChangeState(EnemyState.Idle);
            return;
        }

        movement.FaceTarget(sensor.Target);

        float distance = sensor.HorizontalDistance;

        if (distance > preferredDistance + distanceTolerance)
            ChangeState(EnemyState.Chase);
        else if (distance < preferredDistance - distanceTolerance)
            ChangeState(EnemyState.Retreat);
        else
            ChangeState(EnemyState.MaintainDistance);
    }

    private void FixedUpdate()
    {
        if (health.IsDead)
        {
            movement.Stop();
            return;
        }
        if (IsExternallyControlled)
            return;
        // Saldırı fiziğine müdahale etme.
        if (CurrentState == EnemyState.Attack ||
            CurrentState == EnemyState.Recover)
            return;

        switch (CurrentState)
        {
            case EnemyState.Chase:
                movement.MoveTowards(sensor.Target);
                break;

            case EnemyState.Retreat:
                movement.MoveAwayFrom(sensor.Target);
                break;

            default:
                movement.Stop();
                break;
        }
    }

    public void SetActionState(EnemyState newState)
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
        ChangeState(EnemyState.Idle);
    }

    private void ChangeState(EnemyState newState)
    {
        if (CurrentState == newState)
            return;

        CurrentState = newState;

        Debug.Log("Boss State: " + CurrentState);
    }
}
