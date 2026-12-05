using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float acceleration = 30f;
    [SerializeField] private float deceleration = 40f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Rigidbody2D rb;

    public int FacingDirection { get; private set; } = 1;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    public void MoveTowards(Transform target)
    {
        if (target == null)
        {
            Stop();
            return;
        }

        float difference = target.position.x - transform.position.x;

        if (Mathf.Abs(difference) < 0.02f)
        {
            Stop();
            return;
        }

        Move(Mathf.Sign(difference));
    }

    public void MoveAwayFrom(Transform target)
    {
        if (target == null)
        {
            Stop();
            return;
        }

        float difference = transform.position.x - target.position.x;

        float direction = Mathf.Abs(difference) < 0.02f
            ? -FacingDirection
            : Mathf.Sign(difference);

        Move(direction);
    }

    private void Move(float direction)
    {
        SetFacingDirection(direction);

        float targetVelocity = direction * moveSpeed;

        ApplyHorizontalVelocity(targetVelocity, acceleration);
    }

    public void FaceTarget(Transform target)
    {
        if (target == null)
            return;

        float difference = target.position.x - transform.position.x;

        if (Mathf.Abs(difference) > 0.02f)
            SetFacingDirection(Mathf.Sign(difference));
    }

    private void SetFacingDirection(float direction)
    {
        if (Mathf.Abs(direction) < 0.01f)
            return;

        FacingDirection = direction > 0 ? 1 : -1;

        if (spriteRenderer != null)
            spriteRenderer.flipX = FacingDirection < 0;
    }

    public void Stop()
    {
        ApplyHorizontalVelocity(0f, deceleration);
    }

    private void ApplyHorizontalVelocity(float targetVelocity, float rate)
    {
        float newVelocity = Mathf.MoveTowards(
            rb.linearVelocity.x,
            targetVelocity,
            rate * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector2(
            newVelocity,
            rb.linearVelocity.y
        );
    }
}
