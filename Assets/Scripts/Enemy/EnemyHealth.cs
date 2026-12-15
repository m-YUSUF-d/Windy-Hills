using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 20;

    private int currentHealth;
    private Rigidbody2D rb;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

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
        if (IsDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        HealthChanged?.Invoke(currentHealth, maxHealth);

        Debug.Log($"Enemy Health: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0)
            Die();
    }

    private void Die()
    {
        IsDead = true;

        rb.linearVelocity = Vector2.zero;

        Debug.Log("Enemy Died!");

        Died?.Invoke();
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        IsDead = false;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        HealthChanged?.Invoke(currentHealth, maxHealth);
    }
}