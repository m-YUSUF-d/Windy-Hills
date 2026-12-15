using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 5;

    [Header("Damage Settings")]
    [SerializeField] private float invulnerabilityDuration = 1f;
    [SerializeField] private float knockbackForce = 5f;

    private int currentHealth;
    private bool isInvulnerable;
    private bool isDead;

    private Rigidbody2D rb;
    private Coroutine invulnerabilityCoroutine;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead => isDead;
    public bool IsInvulnerable => isInvulnerable;

    public event Action<int, int> HealthChanged;
    public event Action Died;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage, Vector2 hitPoint)
    {
        if (isDead || isInvulnerable || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        HealthChanged?.Invoke(currentHealth, maxHealth);
        Debug.Log(currentHealth);

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        ApplyKnockback(hitPoint);

        invulnerabilityCoroutine =
            StartCoroutine(InvulnerabilityRoutine());
    }

    private void ApplyKnockback(Vector2 hitPoint)
    {
        float direction = transform.position.x >= hitPoint.x
            ? 1f
            : -1f;

        rb.linearVelocity = Vector2.zero;

        rb.AddForce(
            new Vector2(direction, 0.5f) * knockbackForce,
            ForceMode2D.Impulse
        );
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

        if (invulnerabilityCoroutine != null)
        {
            StopCoroutine(invulnerabilityCoroutine);
            invulnerabilityCoroutine = null;
        }

        rb.linearVelocity = Vector2.zero;

        Debug.Log("Player Died!");

        Died?.Invoke();
    }

    public void Heal(int amount)
    {
        if (isDead || amount <= 0)
            return;

        int previousHealth = currentHealth;

        currentHealth = Mathf.Min(
            currentHealth + amount,
            maxHealth
        );

        if (currentHealth != previousHealth)
            HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void ResetHealth()
    {
        if (invulnerabilityCoroutine != null)
        {
            StopCoroutine(invulnerabilityCoroutine);
            invulnerabilityCoroutine = null;
        }

        currentHealth = maxHealth;
        isDead = false;
        isInvulnerable = false;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        HealthChanged?.Invoke(currentHealth, maxHealth);
    }
}