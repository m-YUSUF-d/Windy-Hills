using UnityEngine;

namespace WindyHills.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class ShadowBoltProjectile : MonoBehaviour
    {
        [SerializeField] private float speed = 14f;
        [SerializeField] private float damage = 15f;
        [SerializeField] private float lifetime = 2.5f;

        private GameObject _owner;
        private Rigidbody2D _rb;

        public void Initialize(GameObject owner, int direction)
        {
            _owner = owner;
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.linearVelocity = new Vector2(direction * speed, 0f);
            Destroy(gameObject, lifetime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject == _owner) return;

            if (other.TryGetComponent<HealthSystem>(out var targetHealth))
            {
                targetHealth.TakeDamage(damage);
                Destroy(gameObject);
                return;
            }

            // Zemin veya duvara çarparsa yok ol (Layer adı Ground ise)
            if (other.gameObject.layer == LayerMask.NameToLayer("Ground"))
            {
                Destroy(gameObject);
            }
        }
    }
}