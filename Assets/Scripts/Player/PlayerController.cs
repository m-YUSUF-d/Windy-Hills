using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference jumpAction;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float acceleration = 60f;
    [SerializeField] private float deceleration = 80f;
    [SerializeField] private float airAcceleration = 45f;
    [SerializeField] private float airDeceleration = 30f;
    [SerializeField] private float jumpForce = 16.5f;

    [Header("Jump Feel")]
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField] private float cornerCorrectionDistance = 0.25f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.68f, 0.14f);
    [SerializeField] private LayerMask groundLayer;

    public bool IsGrounded => isGrounded;
    public bool CanMove { get; set; } = true;
    public float FacingDirection => spriteRenderer != null && spriteRenderer.flipX ? -1f : 1f;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;

    private Vector2 moveInput;
    private bool isGrounded;
    private float coyoteTimer;
    private float jumpBufferTimer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void OnEnable()
    {
        if (moveAction != null && moveAction.action != null)
        {
            moveAction.action.Enable();
        }

        if (jumpAction != null && jumpAction.action != null)
        {
            jumpAction.action.performed += OnJump;
            jumpAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (jumpAction != null && jumpAction.action != null)
        {
            jumpAction.action.performed -= OnJump;
            jumpAction.action.Disable();
        }

        moveInput = Vector2.zero;
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        jumpBufferTimer = jumpBufferTime;
    }

    private void Update()
    {
        // Continuously poll move input so held keys are never lost after landing, falling, or pause/reset
        if (moveAction != null && moveAction.action != null)
        {
            moveInput = moveAction.action.ReadValue<Vector2>();
        }
        else
        {
            moveInput = Vector2.zero;
        }

        if (jumpBufferTimer > 0f)
        {
            jumpBufferTimer -= Time.deltaTime;
        }
    }

    private void FixedUpdate()
    {
        UpdateGroundedState();

        if (isGrounded)
        {
            coyoteTimer = coyoteTime;
        }
        else if (coyoteTimer > 0f)
        {
            coyoteTimer -= Time.fixedDeltaTime;
        }

        HandleMovement();
        HandleJump();
        TryHeadCornerCorrection();
    }

    private void UpdateGroundedState()
    {
        if (groundCheck == null || rb.linearVelocity.y > 0.1f)
        {
            isGrounded = false;
            return;
        }

        Vector2 checkSize = groundCheckSize.x > 0.01f && groundCheckSize.y > 0.01f
            ? groundCheckSize
            : new Vector2(groundCheckRadius * 2f, groundCheckRadius);

        isGrounded = Physics2D.OverlapBox(
            groundCheck.position,
            checkSize,
            0f,
            groundLayer
        ) != null;
    }

    private void HandleMovement()
    {
        if (!CanMove)
            return;

        float targetSpeed = Mathf.Clamp(moveInput.x, -1f, 1f) * moveSpeed;

        bool hasInput = Mathf.Abs(targetSpeed) > 0.01f;
        float speedRate = isGrounded
            ? (hasInput ? acceleration : deceleration)
            : (hasInput ? airAcceleration : airDeceleration);

        float newSpeed = Mathf.MoveTowards(
            rb.linearVelocity.x,
            targetSpeed,
            speedRate * Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector2(
            newSpeed,
            rb.linearVelocity.y
        );

        if (spriteRenderer != null && Mathf.Abs(moveInput.x) > 0.01f)
        {
            spriteRenderer.flipX = moveInput.x < 0f;
        }
    }

    private void HandleJump()
    {
        if (jumpBufferTimer <= 0f || coyoteTimer <= 0f)
            return;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            jumpForce
        );

        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        isGrounded = false;
    }

    private void TryHeadCornerCorrection()
    {
        if (boxCollider == null || rb.linearVelocity.y <= 0.1f || cornerCorrectionDistance <= 0f)
            return;

        Bounds bounds = boxCollider.bounds;
        float castDist = 0.08f;
        Vector2 topCenter = new Vector2(bounds.center.x, bounds.max.y);
        Vector2 topLeft = new Vector2(bounds.min.x + 0.02f, bounds.max.y);
        Vector2 topRight = new Vector2(bounds.max.x - 0.02f, bounds.max.y);

        bool centerHit = Physics2D.Raycast(topCenter, Vector2.up, castDist, groundLayer);
        if (centerHit)
            return;

        bool leftHit = Physics2D.Raycast(topLeft, Vector2.up, castDist, groundLayer);
        bool rightHit = Physics2D.Raycast(topRight, Vector2.up, castDist, groundLayer);

        if (leftHit && !rightHit)
        {
            Vector2 innerLeft = new Vector2(bounds.min.x + cornerCorrectionDistance, bounds.max.y);
            if (!Physics2D.Raycast(innerLeft, Vector2.up, castDist, groundLayer))
            {
                rb.position += new Vector2(cornerCorrectionDistance * 0.5f, 0f);
            }
        }
        else if (rightHit && !leftHit)
        {
            Vector2 innerRight = new Vector2(bounds.max.x - cornerCorrectionDistance, bounds.max.y);
            if (!Physics2D.Raycast(innerRight, Vector2.up, castDist, groundLayer))
            {
                rb.position -= new Vector2(cornerCorrectionDistance * 0.5f, 0f);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.green;

        Vector2 checkSize = groundCheckSize.x > 0.01f && groundCheckSize.y > 0.01f
            ? groundCheckSize
            : new Vector2(groundCheckRadius * 2f, groundCheckRadius);

        Gizmos.DrawWireCube(groundCheck.position, checkSize);
    }
}
