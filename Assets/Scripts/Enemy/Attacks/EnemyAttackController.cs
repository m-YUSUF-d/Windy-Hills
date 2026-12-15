
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAttackController : MonoBehaviour
{
    public bool IsBusy => isBusy;

    [Header("References")]
    [FormerlySerializedAs("bossController")]
    [SerializeField] private EnemyController enemyController;

    [SerializeField] private EnemySensor sensor;
    [SerializeField] private EnemyMovement movement;
    [SerializeField] private Transform attackOrigin;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Collider2D bodyCollider;

    private EnemyHealth enemyHealth;

    [Header("General")]
    [SerializeField] private float recoveryDuration = 0.5f;
    [SerializeField] private LayerMask playerLayer;

    [Header("Melee Slash")]
    [SerializeField] private int meleeDamage = 2;
    [SerializeField] private Vector2 meleeSize = new Vector2(1.5f, 1f);
    [SerializeField] private float meleeOffset = 0.8f;
    [SerializeField] private float meleeTelegraph = 0.4f;
    [SerializeField] private float meleeCooldown = 2f;

    [Header("Projectile")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private float projectileSpeed = 7f;
    [SerializeField] private float projectileCooldown = 3f;
    [SerializeField] private float projectileTelegraph = 0.5f;

    [Header("Ground Slam")]
    [SerializeField] private int slamDamage = 3;
    [SerializeField] private float slamJumpForce = 9f;
    [SerializeField] private float slamFallSpeed = 15f;
    [SerializeField] private float slamRadius = 2f;
    [SerializeField] private float slamTelegraph = 0.6f;
    [SerializeField] private float slamCooldown = 5f;
    [SerializeField] private float groundCheckDistance = 1.2f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Dash Attack")]
    [SerializeField] private int dashDamage = 2;
    [SerializeField] private float dashSpeed = 12f;
    [SerializeField] private float dashDuration = 0.35f;
    [SerializeField] private float dashCooldown = 3f;
    [SerializeField] private float dashTelegraph = 0.3f;
    [SerializeField] private float dashHitRadius = 0.6f;

    private bool isBusy;

    private float nextMeleeTime;
    private float nextProjectileTime;
    private float nextSlamTime;
    private float nextDashTime;

    private Coroutine activeRoutine;

    // Dash reset variables.
    private bool dashActive;
    private bool dashCancelled;

    private float dashOriginalGravityScale;
    private bool dashOriginalIsTrigger;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (bodyCollider == null)
            bodyCollider = GetComponent<Collider2D>();

        if (enemyController == null)
            enemyController = GetComponent<EnemyController>();

        if (enemyHealth == null)
            enemyHealth = GetComponent<EnemyHealth>();

        if (sensor == null)
            sensor = GetComponent<EnemySensor>();

        if (movement == null)
            movement = GetComponent<EnemyMovement>();
    }

    private void OnDisable()
    {
        CancelCurrentAttack();
    }

    // =========================================
    // 1. MELEE SLASH
    // =========================================

    public void TryMeleeSlash()
    {
        if (!CanAttack() || Time.time < nextMeleeTime)
            return;

        nextMeleeTime = Time.time + meleeCooldown;

        StartAttack(MeleeSlashRoutine());
    }

    private IEnumerator MeleeSlashRoutine()
    {
        FaceTarget();

        yield return new WaitForSeconds(meleeTelegraph);

        Vector2 center =
            (Vector2)attackOrigin.position +
            Vector2.right * movement.FacingDirection * meleeOffset;

        Collider2D[] hits = Physics2D.OverlapBoxAll(
            center,
            meleeSize,
            0f,
            playerLayer
        );

        DamageTargets(hits, meleeDamage);

        yield return EndAttack();
    }

    // =========================================
    // 2. PROJECTILE
    // =========================================

    public void TryProjectile()
    {
        if (!CanAttack() || Time.time < nextProjectileTime)
            return;

        if (projectilePrefab == null)
            return;

        nextProjectileTime = Time.time + projectileCooldown;

        StartAttack(ProjectileRoutine());
    }

    private IEnumerator ProjectileRoutine()
    {
        FaceTarget();

        yield return new WaitForSeconds(projectileTelegraph);

        if (sensor.Target != null)
        {
            Vector2 direction =
                ((Vector2)sensor.Target.position -
                 (Vector2)attackOrigin.position).normalized;

            GameObject projectile = Instantiate(
                projectilePrefab,
                attackOrigin.position,
                Quaternion.identity
            );

            EnemyProjectile projectileScript =
                projectile.GetComponent<EnemyProjectile>();

            if (projectileScript != null)
            {
                projectileScript.Launch(
                    direction,
                    projectileSpeed,
                    1,
                    playerLayer
                );
            }
            else
            {
                Destroy(projectile);

                Debug.LogWarning(
                    "Projectile prefab has no EnemyProjectile!"
                );
            }
        }

        yield return EndAttack();
    }

    // =========================================
    // 3. GROUND SLAM
    // =========================================

    public void TryGroundSlam()
    {
        if (!CanAttack() || Time.time < nextSlamTime)
            return;

        nextSlamTime = Time.time + slamCooldown;

        StartAttack(GroundSlamRoutine());
    }

    private IEnumerator GroundSlamRoutine()
    {
        FaceTarget();

        yield return new WaitForSeconds(slamTelegraph);

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            slamJumpForce
        );

        // Enemy yükselirken bekle.
        while (rb.linearVelocity.y > 0.1f)
            yield return new WaitForFixedUpdate();

        // Aşağı doğru güçlü şekilde düş.
        rb.linearVelocity = new Vector2(
            0f,
            -slamFallSpeed
        );

        // Zemine temas edene kadar bekle.
        float elapsed = 0f;
        bool grounded = false;

        while (elapsed < 3f)
        {
            grounded = Physics2D.Raycast(
                transform.position,
                Vector2.down,
                groundCheckDistance,
                groundLayer
            );

            if (grounded)
                break;

            yield return new WaitForFixedUpdate();

            elapsed += Time.fixedDeltaTime;
        }

        if (!grounded)
        {
            rb.linearVelocity = Vector2.zero;

            yield return EndAttack();
            yield break;
        }

        rb.linearVelocity = Vector2.zero;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            slamRadius,
            playerLayer
        );

        DamageTargets(hits, slamDamage);

        yield return EndAttack();
    }

    // =========================================
    // 4. DASH ATTACK
    // =========================================

    public void TryDashAttack()
    {
        if (!CanAttack() || Time.time < nextDashTime)
            return;

        nextDashTime = Time.time + dashCooldown;

        StartAttack(DashAttackRoutine());
    }

    private IEnumerator DashAttackRoutine()
    {
        FaceTarget();

        yield return new WaitForSeconds(dashTelegraph);

        Transform target = sensor.Target;

        if (target == null)
        {
            yield return EndAttack();
            yield break;
        }

        // Player yönünü hesapla.
        Vector2 dashDirection =
            ((Vector2)target.position - rb.position).normalized;

        if (dashDirection.sqrMagnitude < 0.0001f)
        {
            dashDirection =
                Vector2.right * movement.FacingDirection;
        }

        // Mevcut fizik ayarlarını sakla.
        dashOriginalGravityScale = rb.gravityScale;
        dashOriginalIsTrigger = bodyCollider.isTrigger;

        dashActive = true;
        dashCancelled = false;

        // Dash sırasında fizik ayarlarını değiştir.
        rb.gravityScale = 0f;
        bodyCollider.isTrigger = true;

        float elapsed = 0f;
        bool hasHit = false;

        try
        {
            while (elapsed < dashDuration && !dashCancelled)
            {
                // Player yönünde hareket.
                rb.linearVelocity = dashDirection * dashSpeed;

                if (!hasHit)
                {
                    Collider2D[] hits = Physics2D.OverlapCircleAll(
                        attackOrigin.position,
                        dashHitRadius,
                        playerLayer
                    );

                    if (DamageTargets(hits, dashDamage))
                        hasHit = true;
                }

                elapsed += Time.fixedDeltaTime;

                yield return new WaitForFixedUpdate();
            }
        }
        finally
        {
            // Dash bittiğinde veya coroutine sonlandığında
            // eski fizik ayarlarını geri yükle.
            RestoreDashPhysics();

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
        }

        if (dashCancelled)
            yield break;

        yield return EndAttack();
    }

    // =========================================
    // DASH PHYSICS RESET
    // =========================================

    private void RestoreDashPhysics()
    {
        if (!dashActive)
            return;

        if (rb != null)
            rb.gravityScale = dashOriginalGravityScale;

        if (bodyCollider != null)
            bodyCollider.isTrigger = dashOriginalIsTrigger;

        dashActive = false;
    }

    // =========================================
    // CANCEL CURRENT ATTACK
    // =========================================

    public void CancelCurrentAttack()
    {
        // Dash'in devam etmesini engelle.
        dashCancelled = true;

        // Coroutine durdurulmadan önce fizik ayarlarını geri yükle.
        RestoreDashPhysics();

        // Bütün saldırı coroutine'lerini durdur.
        StopAllCoroutines();

        activeRoutine = null;
        isBusy = false;

        // Fizik hareketini temizle.
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        Debug.Log(
            "EnemyAttackController: Current attack cancelled."
        );
    }

    // =========================================
    // COMMON METHODS
    // =========================================

    private bool CanAttack()
    {
        return !isBusy &&
               enemyController != null &&
               enemyHealth != null &&
               !enemyHealth.IsDead &&
               sensor != null &&
               sensor.IsTargetInRange &&
               attackOrigin != null &&
               movement != null &&
               rb != null &&
               bodyCollider != null;
    }

    private void StartAttack(IEnumerator routine)
    {
        isBusy = true;
        dashCancelled = false;

        enemyController.SetActionState(EnemyState.Attack);

        activeRoutine = StartCoroutine(routine);
    }

    private IEnumerator EndAttack()
    {
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );

        enemyController.SetActionState(EnemyState.Recover);

        yield return new WaitForSeconds(recoveryDuration);

        isBusy = false;
        activeRoutine = null;

        enemyController.ResumeDecision();
    }

    private void FaceTarget()
    {
        if (sensor != null &&
            sensor.Target != null &&
            movement != null)
        {
            movement.FaceTarget(sensor.Target);
        }
    }

    private bool DamageTargets(Collider2D[] hits, int damage)
    {
        bool damaged = false;

        HashSet<IDamageable> damagedTargets =
            new HashSet<IDamageable>();

        foreach (Collider2D hit in hits)
        {
            if (hit == null)
                continue;

            IDamageable target =
                hit.GetComponentInParent<IDamageable>();

            if (target == null || !damagedTargets.Add(target))
                continue;

            target.TakeDamage(
                damage,
                attackOrigin.position
            );

            damaged = true;
        }

        return damaged;
    }

    // =========================================
    // DEBUG TEST METHODS
    // =========================================

    [ContextMenu("Debug/1 - Melee Slash")]
    private void DebugMelee()
    {
        TryMeleeSlash();
    }

    [ContextMenu("Debug/2 - Projectile")]
    private void DebugProjectile()
    {
        TryProjectile();
    }

    [ContextMenu("Debug/3 - Ground Slam")]
    private void DebugSlam()
    {
        TryGroundSlam();
    }

    [ContextMenu("Debug/4 - Dash Attack")]
    private void DebugDash()
    {
        TryDashAttack();
    }

    // =========================================
    // GIZMOS
    // =========================================

    private void OnDrawGizmosSelected()
    {
        if (attackOrigin == null)
            return;

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            attackOrigin.position,
            dashHitRadius
        );

        if (movement != null)
        {
            Vector3 center =
                attackOrigin.position +
                Vector3.right * movement.FacingDirection * meleeOffset;

            Gizmos.DrawWireCube(
                center,
                meleeSize
            );
        }

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            slamRadius
        );
    }
}
