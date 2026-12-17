using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class PlayerCombat : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference attackAction;

    [Header("Attack Settings")]
    [SerializeField] private int damage = 1;
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private float attackDuration = 0.25f;
    [SerializeField] private float hitDelay = 0.1f;
    [Tooltip("Saldırı kilitliyken basılan tuşun bu süre boyunca hatırlanıp sıraya alınması.")]
    [SerializeField] private float attackBufferTime = 0.2f;

    [Header("Aim")]
    [Tooltip("Açıksa saldırı fare yönüne, kapalıysa karakterin baktığı yöne yapılır.")]
    [SerializeField] private bool useMouseAim = true;

    [Header("Hitbox")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private LayerMask enemyLayer;

    private PlayerController playerController;
    private SpriteRenderer spriteRenderer;
    private Camera cachedCamera;
    private float attackOffset = 0.55f;
    private bool canAttack = true;
    private bool isAttacking;
    private float bufferedUntil = -1f;
    private Vector2 currentAimDirection = Vector2.right;

    private Coroutine attackCoroutine;

    public bool IsAttacking => isAttacking;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (attackPoint != null)
        {
            // Dünya uzayında oyuncuya olan uzaklık (parent scale/flip'ten etkilenmez)
            float initialDist = ((Vector2)(attackPoint.position - transform.position)).magnitude;
            if (initialDist > 0.1f)
                attackOffset = initialDist;
        }
    }

    private void OnEnable()
    {
        canAttack = true;
        isAttacking = false;
        bufferedUntil = -1f;

        if (attackAction == null || attackAction.action == null)
            return;

        attackAction.action.performed += OnAttack;
        attackAction.action.Enable();
    }

    private void OnDisable()
    {
        if (attackAction != null && attackAction.action != null)
        {
            attackAction.action.performed -= OnAttack;
            attackAction.action.Disable();
        }

        if (attackCoroutine != null)
        {
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }

        // Coroutine yarıda kesilirse canAttack false kalıp saldırıyı sonsuza dek kilitlemesin
        isAttacking = false;
        canAttack = true;
        bufferedUntil = -1f;
    }

    private void Update()
    {
        // Saldırı kilitliyken basılan tuş, kilit açılır açılmaz çalışsın
        if (bufferedUntil > 0f && canAttack && !isAttacking)
        {
            if (Time.time <= bufferedUntil)
                StartAttack();

            bufferedUntil = -1f;
        }
    }

    private void LateUpdate()
    {
        // PlayerController (Update) sprite'ı hareket yönüne çevirip saldırı yönünü ezmesin diye
        // saldırı sürerken flip'i en son biz uyguluyoruz.
        if (isAttacking && spriteRenderer != null && Mathf.Abs(currentAimDirection.x) > 0.05f)
            spriteRenderer.flipX = currentAimDirection.x < 0f;
    }

    private void OnAttack(InputAction.CallbackContext context)
    {
        if (!canAttack || isAttacking)
        {
            bufferedUntil = Time.time + attackBufferTime;
            return;
        }

        StartAttack();
    }

    private void StartAttack()
    {
        attackCoroutine = StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        canAttack = false;
        isAttacking = true;

        Vector2 aimDirection = GetAimDirection();
        currentAimDirection = aimDirection;
        UpdateAttackDirection(aimDirection);

        if (attackPoint != null)
        {
            SlashVFX.Spawn(attackPoint.position, aimDirection, attackRange);
        }

        yield return new WaitForSeconds(hitDelay);

        PerformAttack();

        yield return new WaitForSeconds(
            Mathf.Max(0f, attackDuration - hitDelay)
        );

        isAttacking = false;

        yield return new WaitForSeconds(attackCooldown);

        canAttack = true;
        attackCoroutine = null;
    }

    private Vector2 GetAimDirection()
    {
        if (useMouseAim)
        {
            if (cachedCamera == null)
                cachedCamera = Camera.main;

            if (Mouse.current != null && cachedCamera != null)
            {
                Vector2 screenPos = Mouse.current.position.ReadValue();
                float depth = Mathf.Abs(cachedCamera.transform.position.z - transform.position.z);
                Vector3 worldPos = cachedCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
                Vector2 dir = (Vector2)worldPos - (Vector2)transform.position;
                if (dir.sqrMagnitude > 0.001f)
                    return dir.normalized;
            }
        }

        float facing = playerController != null ? playerController.FacingDirection : 1f;
        if (Mathf.Approximately(facing, 0f))
            facing = 1f;

        return Vector2.right * Mathf.Sign(facing);
    }

    private void UpdateAttackDirection(Vector2 aimDirection)
    {
        if (spriteRenderer != null && Mathf.Abs(aimDirection.x) > 0.05f)
        {
            spriteRenderer.flipX = aimDirection.x < 0f;
        }

        if (attackPoint == null)
            return;

        // localPosition yerine dünya konumu: parent'ın scale'i negatif (flip) olsa bile
        // hitbox doğru tarafa gelir.
        Vector3 center = transform.position;
        attackPoint.position = new Vector3(
            center.x + aimDirection.x * attackOffset,
            center.y + aimDirection.y * attackOffset,
            attackPoint.position.z
        );
    }

    private void PerformAttack()
    {
        if (attackPoint == null)
            return;

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(
            attackPoint.position,
            attackRange,
            enemyLayer
        );

        HashSet<IDamageable> damagedTargets = new HashSet<IDamageable>();

        foreach (Collider2D enemy in hitEnemies)
        {
            IDamageable target = enemy.GetComponentInParent<IDamageable>();

            if (target == null || !damagedTargets.Add(target))
                continue;

            target.TakeDamage(damage, attackPoint.position);
            SlashVFX.SpawnHitSparks(enemy.bounds.center);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
            return;

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            attackPoint.position,
            attackRange
        );
    }
}