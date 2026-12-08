using UnityEngine;

namespace WindyHills.Gameplay
{
    [RequireComponent(typeof(CharacterMotor2D))]
    public class CombatController : MonoBehaviour
    {
        [Header("Prefab Referansları (Placeholder)")]
        [SerializeField] private ShadowBoltProjectile shadowBoltPrefab;
        [SerializeField] private SealTrap sealTrapPrefab;
        [SerializeField] private Transform firePoint;

        [Header("Cooldown Süreleri (Saniye)")]
        [SerializeField] private float boltCooldown = 1.2f;
        [SerializeField] private float trapCooldown = 4.0f;
        [SerializeField] private float shockwaveCooldown = 3.0f;

        [Header("Şok Dalgası Ayarları")]
        [SerializeField] private float shockwaveRadius = 2.5f;
        [SerializeField] private float shockwaveDamage = 20f;
        [SerializeField] private float shockwaveKnockback = 10f;

        private CharacterMotor2D _motor;
        private float _boltReadyTime;
        private float _trapReadyTime;
        private float _shockwaveReadyTime;
        private float _attackStateUntil;

        public bool IsBoltReady => Time.time >= _boltReadyTime;
        public bool IsTrapReady => Time.time >= _trapReadyTime;
        public bool IsShockwaveReady => Time.time >= _shockwaveReadyTime;
        public bool IsAttacking => Time.time < _attackStateUntil;

        private void Awake()
        {
            _motor = GetComponent<CharacterMotor2D>();
        }

        public bool TryCastShadowBolt()
        {
            if (!IsBoltReady || shadowBoltPrefab == null) return false;

            _boltReadyTime = Time.time + boltCooldown;
            _attackStateUntil = Time.time + 0.25f;

            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            var bolt = Instantiate(shadowBoltPrefab, spawnPos, Quaternion.identity);
            bolt.Initialize(gameObject, _motor.FacingDirection);
            return true;
        }

        public bool TryPlaceSealTrap()
        {
            if (!IsTrapReady || sealTrapPrefab == null) return false;

            _trapReadyTime = Time.time + trapCooldown;
            _attackStateUntil = Time.time + 0.25f;

            var trap = Instantiate(sealTrapPrefab, transform.position, Quaternion.identity);
            trap.Initialize(gameObject);
            return true;
        }

        public bool TryTriggerShockwave()
        {
            if (!IsShockwaveReady) return false;

            _shockwaveReadyTime = Time.time + shockwaveCooldown;
            _attackStateUntil = Time.time + 0.3f;

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, shockwaveRadius);
            foreach (var hit in hits)
            {
                if (hit.gameObject == gameObject) continue;

                if (hit.TryGetComponent<HealthSystem>(out var targetHealth))
                {
                    targetHealth.TakeDamage(shockwaveDamage);
                }

                if (hit.TryGetComponent<Rigidbody2D>(out var targetRb))
                {
                    Vector2 pushDir = (hit.transform.position - transform.position).normalized;
                    pushDir.y = 0.35f;
                    targetRb.AddForce(pushDir.normalized * shockwaveKnockback, ForceMode2D.Impulse);
                }
            }

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, shockwaveRadius);
        }
    }
}