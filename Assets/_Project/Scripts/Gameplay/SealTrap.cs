using System.Collections;
using UnityEngine;

namespace WindyHills.Gameplay
{
    public class SealTrap : MonoBehaviour
    {
        [SerializeField] private float fuseTime = 1.5f;
        [SerializeField] private float explosionRadius = 2.2f;
        [SerializeField] private float damage = 25f;

        private GameObject _owner;

        public void Initialize(GameObject owner)
        {
            _owner = owner;
            StartCoroutine(DetonateRoutine());
        }

        private IEnumerator DetonateRoutine()
        {
            yield return new WaitForSeconds(fuseTime);

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explosionRadius);
            foreach (var hit in hits)
            {
                if (hit.gameObject == _owner) continue;
                if (hit.TryGetComponent<HealthSystem>(out var targetHealth))
                {
                    targetHealth.TakeDamage(damage);
                }
            }

            // Üye 1 ileride buraya patlama VFX prefab'ı ekleyecek
            Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, explosionRadius);
        }
    }
}