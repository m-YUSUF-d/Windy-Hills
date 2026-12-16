using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private float maxTravelDistance = 22f;

    private Rigidbody2D rb;
    private int damage;
    private LayerMask targetLayer;
    private Vector2 spawnPosition;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 direction, float speed, int projectileDamage, LayerMask layer)
    {
        damage = projectileDamage;
        targetLayer = layer;
        spawnPosition = rb.position;

        rb.linearVelocity = direction.normalized * speed;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Destroy(gameObject, lifetime);
    }

    private void FixedUpdate()
    {
        if (rb != null && Vector2.Distance(spawnPosition, rb.position) >= maxTravelDistance)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            IDamageable target = other.GetComponentInParent<IDamageable>();

            if (target != null) target.TakeDamage(damage, transform.position);

            Destroy(gameObject);
        }
    }
}
