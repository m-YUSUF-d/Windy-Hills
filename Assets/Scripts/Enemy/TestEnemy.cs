using UnityEngine;

public class TestEnemy : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private int health = 5;

    [Header("Contact Damage")]
    [SerializeField] private int contactDamage = 1;
    [SerializeField] private float damageCooldown = 1f;

    private float nextDamageTime;

    public void TakeDamage(int damage, Vector2 hitPoint)
    {
        health -= damage;

        Debug.Log("Enemy Health: " + health);

        if (health <= 0)
        {
            Destroy(gameObject);
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        if (Time.time < nextDamageTime)
            return;

        PlayerHealth playerHealth = collision.gameObject.GetComponent<PlayerHealth>();

        if (playerHealth == null)
            return;

        playerHealth.TakeDamage(
            contactDamage,
            transform.position
        );

        nextDamageTime = Time.time + damageCooldown;

        Debug.Log("Enemy damaged Player!");
    }
}
