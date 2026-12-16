using System.Collections;
using UnityEngine;

public class DamageFlash : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private EnemyHealth enemyHealth;

    [Header("Flash Settings")]
    [SerializeField] private Color flashColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private float flashDuration = 0.12f;

    [Header("Invulnerability Blink (Player)")]
    [SerializeField] private bool blinkWhileInvulnerable = true;
    [SerializeField] private float blinkInterval = 0.08f;
    [SerializeField, Range(0.1f, 1f)] private float blinkAlpha = 0.35f;

    private Color originalColor = Color.white;
    private int lastKnownHealth;
    private Coroutine flashRoutine;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    private void OnEnable()
    {
        if (playerHealth != null)
        {
            lastKnownHealth = playerHealth.CurrentHealth;
            playerHealth.HealthChanged += OnHealthChanged;
        }
        else if (enemyHealth != null)
        {
            lastKnownHealth = enemyHealth.CurrentHealth;
            enemyHealth.HealthChanged += OnHealthChanged;
        }
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.HealthChanged -= OnHealthChanged;

        if (enemyHealth != null)
            enemyHealth.HealthChanged -= OnHealthChanged;

        ResetVisual();
    }

    private void OnHealthChanged(int currentHealth, int maxHealth)
    {
        bool tookDamage = currentHealth < lastKnownHealth;
        lastKnownHealth = currentHealth;

        if (tookDamage && currentHealth > 0)
        {
            TriggerFlash();
        }
        else if (currentHealth >= maxHealth || currentHealth <= 0)
        {
            ResetVisual();
        }
    }

    public void TriggerFlash()
    {
        if (spriteRenderer == null)
            return;

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(FlashCoroutine());
    }

    private IEnumerator FlashCoroutine()
    {
        spriteRenderer.color = flashColor;
        yield return new WaitForSeconds(flashDuration);

        if (blinkWhileInvulnerable && playerHealth != null)
        {
            bool dim = true;
            while (playerHealth.IsInvulnerable && !playerHealth.IsDead)
            {
                Color c = originalColor;
                c.a = dim ? blinkAlpha : originalColor.a;
                spriteRenderer.color = c;
                dim = !dim;
                yield return new WaitForSeconds(blinkInterval);
            }
        }

        spriteRenderer.color = originalColor;
        flashRoutine = null;
    }

    private void ResetVisual()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }
}
