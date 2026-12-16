using UnityEngine;

[RequireComponent(typeof(Animator))]
public class EnemyAnimation : MonoBehaviour
{
    private static readonly int IsMovingHash = Animator.StringToHash("isMoving");

    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private float moveThreshold = 0.1f;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();
    }

    private void Update()
    {
        if (animator == null || rb == null)
            return;

        bool isDead = enemyHealth != null && enemyHealth.IsDead;
        bool isMoving = !isDead && Mathf.Abs(rb.linearVelocity.x) > moveThreshold;

        animator.SetBool(IsMovingHash, isMoving);
    }
}
