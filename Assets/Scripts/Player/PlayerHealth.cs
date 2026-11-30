
using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 5;

    [Header("Damage Settings")]
    [SerializeField] private float invulnerabilityDuration = 1f;
    [SerializeField] private float knockbackForce = 5f;
    [SerializeField] private float knockbackGravityDuration = 0.2f;

    private int currentHealth;
    private bool isInvulnerable;
    private bool isDead;

    private Rigidbody2D rb;
    private PlayerController playerController;

    private float originalGravityScale;

    private Coroutine invulnerabilityCoroutine;
    private Coroutine knockbackCoroutine;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;
    public bool IsInvulnerable => isInvulnerable;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerController = GetComponent<PlayerController>();

        originalGravityScale = rb.gravityScale;
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage, Vector2 hitPoint)
    {
        if (isDead || isInvulnerable || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        ApplyKnockback(hitPoint);

        if (invulnerabilityCoroutine != null)
            StopCoroutine(invulnerabilityCoroutine);

        invulnerabilityCoroutine =
            StartCoroutine(InvulnerabilityRoutine());
    }

    private void ApplyKnockback(Vector2 hitPoint)
    {
        float direction = transform.position.x >= hitPoint.x
            ? 1f
            : -1f;

        if (knockbackCoroutine != null)
            StopCoroutine(knockbackCoroutine);

        // Oyuncu kontrolünü kapat.
        if (playerController != null)
            playerController.CanMove = false;

        // Gravity geçici olarak kapat.
        originalGravityScale = rb.gravityScale;
        rb.gravityScale = 0f;

        // Mevcut hareketi sıfırla.
        rb.linearVelocity = Vector2.zero;

        // Yalnızca yatay knockback.
        rb.AddForce(
            new Vector2(direction * knockbackForce, 0f),
            ForceMode2D.Impulse
        );

        knockbackCoroutine =
            StartCoroutine(RestoreMovementAndGravity());
    }

    private IEnumerator RestoreMovementAndGravity()
    {
        yield return new WaitForSeconds(knockbackGravityDuration);

        rb.gravityScale = originalGravityScale;

        if (playerController != null && !isDead)
            playerController.CanMove = true;

        knockbackCoroutine = null;
    }

    private IEnumerator InvulnerabilityRoutine()
    {
        isInvulnerable = true;

        yield return new WaitForSeconds(invulnerabilityDuration);

        isInvulnerable = false;
        invulnerabilityCoroutine = null;
    }

    private void Die()
    {
        isDead = true;
        isInvulnerable = true;

        if (knockbackCoroutine != null)
        {
            StopCoroutine(knockbackCoroutine);
            knockbackCoroutine = null;
        }

        rb.gravityScale = originalGravityScale;
        rb.linearVelocity = Vector2.zero;

        if (playerController != null)
            playerController.CanMove = false;

        Debug.Log("Player Died!");
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0)
            return;

        currentHealth = Mathf.Min(
            currentHealth + amount,
            maxHealth
        );
    }
}
