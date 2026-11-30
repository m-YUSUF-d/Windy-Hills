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
    [SerializeField] private float attackRange = 0.7f;
    [SerializeField] private LayerMask enemyLayer;

    private PlayerController playerController;
    private bool canAttack = true;
    private bool isAttacking;

    private Coroutine attackCoroutine;

    public bool IsAttacking => isAttacking;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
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

        UpdateAttackDirection();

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

    private void UpdateAttackDirection()
    {
        if (attackPoint == null || playerController == null)
            return;

        Vector3 position = attackPoint.localPosition;

        position.x = Mathf.Abs(position.x) * playerController.FacingDirection;

        attackPoint.localPosition = position;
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
            IDamageable target =
                enemy.GetComponentInParent<IDamageable>();

            if (target == null || !damagedTargets.Add(target))
                continue;

            target.TakeDamage(damage, attackPoint.position);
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
