using UnityEngine;

namespace WindyHills.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class CharacterMotor2D : MonoBehaviour
    {
        [Header("Hareket Ayarları")]
        [SerializeField] private float moveSpeed = 7f;
        [SerializeField] private float jumpForce = 13f;

        [Header("Zemin Kontrolü")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private float groundCheckRadius = 0.2f;
        [SerializeField] private LayerMask groundLayer;

        [Header("Görsel & Animasyon (Üye 1 Alanı)")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Animator animator;

        private Rigidbody2D _rb;
        private float _moveInput;
        private bool _jumpRequested;

        public bool IsGrounded { get; private set; }
        public int FacingDirection { get; private set; } = 1; // 1: Sağ, -1: Sol

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.freezeRotation = true;
        }

        public void SetMoveInput(float direction)
        {
            _moveInput = Mathf.Clamp(direction, -1f, 1f);
            if (_moveInput > 0.05f) SetFacing(1);
            else if (_moveInput < -0.05f) SetFacing(-1);
        }

        public void RequestJump()
        {
            if (IsGrounded)
            {
                _jumpRequested = true;
            }
        }

        private void FixedUpdate()
        {
            CheckGround();

            // Unity 6'da linearVelocity kullanılır (eski sürümde hata verirse .velocity yap)
            Vector2 vel = _rb.linearVelocity;
            vel.x = _moveInput * moveSpeed;

            if (_jumpRequested && IsGrounded)
            {
                vel.y = jumpForce;
                _jumpRequested = false;
            }

            _rb.linearVelocity = vel;
            UpdateAnimator();
        }

        private void CheckGround()
        {
            if (groundCheck == null) return;
            IsGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        }

        private void SetFacing(int dir)
        {
            if (FacingDirection == dir) return;
            FacingDirection = dir;

            if (visualRoot != null)
            {
                Vector3 scale = visualRoot.localScale;
                scale.x = Mathf.Abs(scale.x) * dir;
                visualRoot.localScale = scale;
            }
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;
            animator.SetFloat("Speed", Mathf.Abs(_rb.linearVelocity.x));
            animator.SetBool("IsGrounded", IsGrounded);
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}