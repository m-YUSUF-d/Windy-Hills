using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAttackController : MonoBehaviour
{
    public bool IsBusy => isBusy;
    public bool IsProjectileReady => projectilePrefab != null && Time.time >= nextProjectileTime;
    public bool IsSlamReady => Time.time >= nextSlamTime;
    public bool IsDashReady => Time.time >= nextDashTime;

    public bool SuppressVFX { get; set; }
    public float ArenaCenterX { get; set; }

    public bool IsActionAvailable(EnemyAIAction action)
    {
        switch (action)
        {
            case EnemyAIAction.Projectile: return IsProjectileReady;
            case EnemyAIAction.GroundSlam: return IsSlamReady;
            case EnemyAIAction.DashAttack: return IsDashReady;
            default: return true;
        }
    }

    public void ResetCooldowns()
    {
        nextProjectileTime = 0f;
        nextSlamTime = 0f;
        nextDashTime = 0f;
    }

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
    [SerializeField] private float dashWallStopPadding = 0.12f;

    [Header("Arena Safety Bounds")]
    [SerializeField] private float minArenaX = -9.8f;
    [SerializeField] private float maxArenaX = 9.8f;
    [SerializeField] private float minArenaY = -5.2f;
    [SerializeField] private float maxArenaY = 5.0f;

    [Header("Audio")]
    [Tooltip("Boş bırakılırsa aynı objedeki AudioSource kullanılır.")]
    [SerializeField] private AudioSource audioSource;

    [Header("Audio - Melee Slash")]
    [SerializeField] private AudioClip meleeSwingSfx;
    [SerializeField, Range(0f, 1f)] private float meleeSwingVolume = 1f;

    [Header("Audio - Projectile")]
    [SerializeField] private AudioClip projectileShootSfx;
    [SerializeField, Range(0f, 1f)] private float projectileShootVolume = 1f;

    [Header("Audio - Ground Slam")]
    [SerializeField] private AudioClip slamImpactSfx;
    [SerializeField, Range(0f, 1f)] private float slamImpactVolume = 1f;

    [Header("Audio - Dash Attack")]
    [SerializeField] private AudioClip dashStartSfx;
    [SerializeField, Range(0f, 1f)] private float dashStartVolume = 1f;
    [SerializeField] private AudioClip dashHitSfx;
    [SerializeField, Range(0f, 1f)] private float dashHitVolume = 1f;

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
    private LayerMask dashOriginalExcludeLayers;

    // Ground Slam & Dash visual telegraphs.
    private GameObject activeSlamTelegraph;
    private DashTelegraphVFX activeDashTelegraph;
    private SpriteRenderer enemySpriteRenderer;
    private Color originalSpriteColor = Color.white;
    private bool hasSavedSpriteColor;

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

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        enemySpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (enemySpriteRenderer != null)
        {
            originalSpriteColor = enemySpriteRenderer.color;
            hasSavedSpriteColor = true;
        }
    }

    private void OnDisable()
    {
        CancelCurrentAttack();
    }

    private void FixedUpdate()
    {
        EnforceArenaBounds();
    }

    private void EnforceArenaBounds()
    {
        if (rb == null)
            return;

        float minX = ArenaCenterX + minArenaX;
        float maxX = ArenaCenterX + maxArenaX;

        Vector2 pos = rb.position;
        bool outOfBounds = pos.x < minX - 0.5f ||
                           pos.x > maxX + 0.5f ||
                           pos.y < minArenaY - 0.8f ||
                           pos.y > maxArenaY + 0.8f;

        if (!outOfBounds)
            return;

        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minArenaY + 0.7f, maxArenaY);

        rb.position = pos;
        rb.linearVelocity = Vector2.zero;
    }

    // =========================================
    // AUDIO
    // =========================================

    /// <summary>
    /// Enemy üzerindeki AudioSource ile tek seferlik ses çalar.
    /// SuppressVFX açıksa (simülasyon / headless mod) ses de çalınmaz.
    /// </summary>
    private void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (SuppressVFX || clip == null || audioSource == null)
            return;

        audioSource.PlayOneShot(clip, volume);
    }

    // =========================================
    // 1. MELEE SLASH
    // =========================================

    public void TryMeleeSlash()
    {
        // Melee attack disabled for boss.
    }

    private IEnumerator MeleeSlashRoutine()
    {
        FaceTarget();

        yield return new WaitForSeconds(meleeTelegraph);

        PlaySfx(meleeSwingSfx, meleeSwingVolume);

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

    private IEnumerator WaitSimSeconds(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
        }
    }

    private IEnumerator ProjectileRoutine()
    {
        FaceTarget();

        yield return WaitSimSeconds(projectileTelegraph);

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

                // Mermi ateşlenme sesi.
                PlaySfx(projectileShootSfx, projectileShootVolume);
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

        Vector2 telegraphGround = GetGroundPointBelow(rb.position);
        if (!SuppressVFX)
            activeSlamTelegraph = GroundSlamVFX.CreateTelegraph(telegraphGround, slamRadius);

        try
        {
            // Telegraph: pulse warning color on boss & ground zone
            float telegraphElapsed = 0f;
            while (telegraphElapsed < slamTelegraph)
            {
                if (!SuppressVFX && enemySpriteRenderer != null)
                {
                    float pulse = Mathf.PingPong(telegraphElapsed * 10f, 1f);
                    enemySpriteRenderer.color = Color.Lerp(originalSpriteColor, new Color(1f, 0.75f, 0.15f, 1f), pulse);
                }

                UpdateSlamTelegraphPosition();
                telegraphElapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            if (enemySpriteRenderer != null && hasSavedSpriteColor)
                enemySpriteRenderer.color = new Color(1f, 0.45f, 0.1f, 1f);

            // Launch upward
            rb.linearVelocity = new Vector2(
                0f,
                slamJumpForce
            );

            yield return new WaitForFixedUpdate();

            // Wait until apex
            float riseElapsed = 0f;
            while (rb.linearVelocity.y > 0.1f && riseElapsed < 1.5f)
            {
                UpdateSlamTelegraphPosition();
                riseElapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            // Slam straight down
            float fallElapsed = 0f;
            bool landed = false;

            while (fallElapsed < 3f)
            {
                rb.linearVelocity = new Vector2(0f, -slamFallSpeed);
                UpdateSlamTelegraphPosition();

                if (IsFeetOnGround())
                {
                    landed = true;
                    break;
                }

                yield return new WaitForFixedUpdate();
                fallElapsed += Time.fixedDeltaTime;
            }

            rb.linearVelocity = Vector2.zero;

            if (!landed)
            {
                ClearSlamVisuals();
                yield return EndAttack();
                yield break;
            }

            Vector2 impactPoint = GetGroundPointBelow(rb.position);
            ClearSlamVisuals();

            // Yere çarpma sesi.
            PlaySfx(slamImpactSfx, slamImpactVolume);

            // Visual impact shockwave + debris
            if (!SuppressVFX)
                GroundSlamVFX.SpawnImpact(impactPoint, slamRadius);

            // Damage check across the visible shockwave zone (circle + low ground wave box)
            Collider2D[] circleHits = Physics2D.OverlapCircleAll(
                impactPoint,
                slamRadius,
                playerLayer
            );

            Collider2D[] waveHits = Physics2D.OverlapBoxAll(
                impactPoint + Vector2.up * 0.65f,
                new Vector2(slamRadius * 2f, 1.4f),
                0f,
                playerLayer
            );

            List<Collider2D> combinedHits = new List<Collider2D>(circleHits.Length + waveHits.Length);
            combinedHits.AddRange(circleHits);
            combinedHits.AddRange(waveHits);

            DamageTargets(combinedHits.ToArray(), slamDamage, impactPoint);
        }
        finally
        {
            ClearSlamVisuals();
        }

        yield return EndAttack();
    }
    private bool IsFeetOnGround()
    {
        if (bodyCollider != null)
        {
            Bounds b = bodyCollider.bounds;
            Vector2 footCenter = new Vector2(b.center.x, b.min.y - 0.04f);
            Vector2 footSize = new Vector2(Mathf.Max(0.2f, b.size.x - 0.1f), 0.14f);
            return Physics2D.OverlapBox(footCenter, footSize, 0f, groundLayer) != null;
        }

        return Physics2D.Raycast(
            transform.position,
            Vector2.down,
            groundCheckDistance,
            groundLayer
        );
    }

    private Vector2 GetGroundPointBelow(Vector2 origin)
    {
        float startY = bodyCollider != null ? bodyCollider.bounds.center.y : origin.y;
        RaycastHit2D hit = Physics2D.Raycast(
            new Vector2(origin.x, startY),
            Vector2.down,
            12f,
            groundLayer
        );

        if (hit.collider != null)
            return hit.point;

        float fallbackY = bodyCollider != null ? bodyCollider.bounds.min.y : origin.y - 0.65f;
        return new Vector2(origin.x, fallbackY);
    }

    private void UpdateSlamTelegraphPosition()
    {
        if (activeSlamTelegraph == null || rb == null)
            return;

        Vector2 groundPoint = GetGroundPointBelow(rb.position);
        activeSlamTelegraph.transform.position = new Vector3(groundPoint.x, groundPoint.y + 0.06f, 0f);
    }

    private void ClearSlamVisuals()
    {
        if (activeSlamTelegraph != null)
        {
            Destroy(activeSlamTelegraph);
            activeSlamTelegraph = null;
        }

        if (enemySpriteRenderer != null && hasSavedSpriteColor)
        {
            enemySpriteRenderer.color = originalSpriteColor;
        }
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

        Transform target = sensor.Target;

        if (target == null)
        {
            yield return EndAttack();
            yield break;
        }

        // Player yönünü telegraph başında kilitle ki oyuncu dash yönünü görüp kaçabilsin.
        Vector2 dashDirection =
            ((Vector2)target.position - rb.position).normalized;

        if (dashDirection.sqrMagnitude < 0.0001f)
        {
            dashDirection =
                Vector2.right * movement.FacingDirection;
        }

        float maxDashLength = dashSpeed * dashDuration;
        float previewLength = GetDashPreviewLength(rb.position, dashDirection, maxDashLength);
        if (!SuppressVFX)
            activeDashTelegraph = DashTelegraphVFX.Create(rb.position, dashDirection, previewLength);

        try
        {
            float telegraphElapsed = 0f;
            while (telegraphElapsed < dashTelegraph && !dashCancelled)
            {
                float progress = dashTelegraph > 0.001f ? telegraphElapsed / dashTelegraph : 1f;
                previewLength = GetDashPreviewLength(rb.position, dashDirection, maxDashLength);

                if (activeDashTelegraph != null)
                    activeDashTelegraph.UpdatePose(rb.position, dashDirection, previewLength, progress);

                if (!SuppressVFX && enemySpriteRenderer != null && hasSavedSpriteColor)
                {
                    float pulse = Mathf.PingPong(telegraphElapsed * 12f, 1f);
                    enemySpriteRenderer.color = Color.Lerp(originalSpriteColor, new Color(1f, 0.7f, 0.15f, 1f), pulse);
                }

                telegraphElapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
        }
        finally
        {
            ClearDashVisuals();
        }

        if (dashCancelled)
            yield break;

        // Mevcut fizik ayarlarını sakla.
        dashOriginalGravityScale = rb.gravityScale;
        dashOriginalExcludeLayers = bodyCollider.excludeLayers;

        dashActive = true;
        dashCancelled = false;

        // Dash sırasında sadece Player çarpışmasını yoksay; zemin ve duvarlarla çarpışma aktif kalsın.
        rb.gravityScale = 0f;
        bodyCollider.excludeLayers |= playerLayer;

        // Dash başlangıç (whoosh) sesi.
        PlaySfx(dashStartSfx, dashStartVolume);

        float elapsed = 0f;
        bool hasHit = false;

        try
        {
            while (elapsed < dashDuration && !dashCancelled)
            {
                // Duvar, zemin veya platforma çarpmadan önce dash'i güvenle durdur.
                if (IsObstacleAhead(dashDirection, dashSpeed * Time.fixedDeltaTime + dashWallStopPadding))
                {
                    rb.linearVelocity = Vector2.zero;
                    break;
                }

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
                    {
                        hasHit = true;

                        // Dash oyuncuya isabet etti.
                        PlaySfx(dashHitSfx, dashHitVolume);
                    }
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

    private bool IsObstacleAhead(Vector2 direction, float distance)
    {
        if (bodyCollider == null || groundLayer.value == 0)
            return false;

        Bounds bounds = bodyCollider.bounds;
        Vector2 boxSize = new Vector2(
            Mathf.Max(0.1f, bounds.size.x - 0.08f),
            Mathf.Max(0.1f, bounds.size.y - 0.08f)
        );

        RaycastHit2D hit = Physics2D.BoxCast(
            bounds.center,
            boxSize,
            0f,
            direction,
            distance,
            groundLayer
        );

        return hit.collider != null;
    }

    private float GetDashPreviewLength(Vector2 origin, Vector2 direction, float maxLength)
    {
        if (groundLayer.value == 0)
            return maxLength;

        RaycastHit2D hit = Physics2D.Raycast(origin, direction, maxLength, groundLayer);
        if (hit.collider != null)
            return Mathf.Max(0.8f, hit.distance - 0.35f);

        return maxLength;
    }

    private void ClearDashVisuals()
    {
        if (activeDashTelegraph != null)
        {
            Destroy(activeDashTelegraph.gameObject);
            activeDashTelegraph = null;
        }

        if (enemySpriteRenderer != null && hasSavedSpriteColor)
        {
            enemySpriteRenderer.color = originalSpriteColor;
        }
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
            bodyCollider.excludeLayers = dashOriginalExcludeLayers;

        dashActive = false;
    }

    // =========================================
    // CANCEL CURRENT ATTACK
    // =========================================

    public void CancelCurrentAttack()
    {
        // Dash'in devam etmesini engelle.
        dashCancelled = true;

        // Coroutine durdurulmadan önce fizik ve görsel ayarları geri yükle.
        RestoreDashPhysics();
        ClearSlamVisuals();
        ClearDashVisuals();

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

        yield return WaitSimSeconds(recoveryDuration);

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
        return DamageTargets(hits, damage, attackOrigin != null ? (Vector2)attackOrigin.position : (Vector2)transform.position);
    }

    private bool DamageTargets(Collider2D[] hits, int damage, Vector2 hitPoint)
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
                hitPoint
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