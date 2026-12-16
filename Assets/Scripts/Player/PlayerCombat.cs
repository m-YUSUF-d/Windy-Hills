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

    [Header("Hitbox")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private LayerMask enemyLayer;

    private PlayerController playerController;
    private SpriteRenderer spriteRenderer;
    private float attackOffset = 0.55f;
    private bool canAttack = true;
    private bool isAttacking;

    private Coroutine attackCoroutine;

    public bool IsAttacking => isAttacking;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (attackPoint != null)
        {
            float initialDist = ((Vector2)attackPoint.localPosition).magnitude;
            if (initialDist > 0.1f)
                attackOffset = initialDist;
        }
    }

    private void OnEnable()
    {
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
            StopCoroutine(attackCoroutine);

        isAttacking = false;
    }

    private void OnAttack(InputAction.CallbackContext context)
    {
        if (!canAttack || isAttacking)
            return;

        attackCoroutine = StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        canAttack = false;
        isAttacking = true;

        Vector2 aimDirection = GetAimDirection();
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
        Camera cam = Camera.main;
        if (Mouse.current != null && cam != null)
        {
            Vector2 screenPos = Mouse.current.position.ReadValue();
            Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
            Vector2 dir = (Vector2)worldPos - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.001f)
                return dir.normalized;
        }

        float facing = playerController != null ? playerController.FacingDirection : 1f;
        return Vector2.right * facing;
    }

    private void UpdateAttackDirection(Vector2 aimDirection)
    {
        if (spriteRenderer != null && Mathf.Abs(aimDirection.x) > 0.05f)
        {
            spriteRenderer.flipX = aimDirection.x < 0f;
        }

        if (attackPoint == null)
            return;

        attackPoint.localPosition = new Vector3(
            aimDirection.x * attackOffset,
            aimDirection.y * attackOffset,
            0f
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
