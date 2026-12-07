using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoesOfTheForgotten.Player
{
    /// <summary>
    /// Bộ điều khiển nhân vật 2D platformer cho Lumi.
    /// Hỗ trợ di chuyển ngang với gia tốc, nhảy với coyote time và jump buffering,
    /// trượt tường, nhảy tường, và cúi xuống.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CapsuleCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        #region Serialized Fields - Movement

        [Header("=== DI CHUYỂN ===")]
        [SerializeField, Tooltip("Tốc độ di chuyển tối đa")]
        private float _moveSpeed = 8f;

        [SerializeField, Tooltip("Gia tốc khi bắt đầu di chuyển")]
        private float _acceleration = 60f;

        [SerializeField, Tooltip("Giảm tốc khi dừng di chuyển")]
        private float _deceleration = 50f;

        [SerializeField, Tooltip("Hệ số giảm tốc trên không")]
        private float _airDecelerationMultiplier = 0.5f;

        [SerializeField, Tooltip("Tốc độ di chuyển khi cúi")]
        private float _crouchSpeedMultiplier = 0.4f;

        #endregion

        #region Serialized Fields - Jump

        [Header("=== NHẢY ===")]
        [SerializeField, Tooltip("Lực nhảy")]
        private float _jumpForce = 14f;

        [SerializeField, Tooltip("Hệ số trọng lực khi rơi xuống")]
        private float _fallGravityMultiplier = 2.5f;

        [SerializeField, Tooltip("Hệ số trọng lực khi nhả nút nhảy sớm")]
        private float _lowJumpGravityMultiplier = 4f;

        [SerializeField, Tooltip("Thời gian coyote time (giây) - cho phép nhảy sau khi rời mặt đất")]
        private float _coyoteTime = 0.12f;

        [SerializeField, Tooltip("Thời gian jump buffer (giây) - ghi nhận nhấn nhảy trước khi chạm đất")]
        private float _jumpBufferTime = 0.15f;

        [SerializeField, Tooltip("Số lần nhảy trên không tối đa (0 = chỉ nhảy trên mặt đất)")]
        private int _maxAirJumps = 0;

        #endregion

        #region Serialized Fields - Wall

        [Header("=== TƯỜNG ===")]
        [SerializeField, Tooltip("Tốc độ trượt tường")]
        private float _wallSlideSpeed = 2f;

        [SerializeField, Tooltip("Lực nhảy tường (X)")]
        private float _wallJumpForceX = 12f;

        [SerializeField, Tooltip("Lực nhảy tường (Y)")]
        private float _wallJumpForceY = 14f;

        [SerializeField, Tooltip("Thời gian khóa di chuyển sau khi nhảy tường")]
        private float _wallJumpLockTime = 0.15f;

        #endregion

        #region Serialized Fields - Ground Detection

        [Header("=== PHÁT HIỆN MẶT ĐẤT ===")]
        [SerializeField, Tooltip("Điểm kiểm tra mặt đất")]
        private Transform _groundCheckPoint;

        [SerializeField, Tooltip("Kích thước vùng kiểm tra mặt đất")]
        private Vector2 _groundCheckSize = new Vector2(0.8f, 0.1f);

        [SerializeField, Tooltip("Layer mặt đất")]
        private LayerMask _groundLayer;

        [Header("=== PHÁT HIỆN TƯỜNG ===")]
        [SerializeField, Tooltip("Điểm kiểm tra tường")]
        private Transform _wallCheckPoint;

        [SerializeField, Tooltip("Khoảng cách kiểm tra tường")]
        private float _wallCheckDistance = 0.3f;

        [SerializeField, Tooltip("Layer tường")]
        private LayerMask _wallLayer;

        #endregion

        #region Serialized Fields - Crouch

        [Header("=== CÚI ===")]
        [SerializeField, Tooltip("Điểm kiểm tra trần (khi đứng lên từ cúi)")]
        private Transform _ceilingCheckPoint;

        [SerializeField, Tooltip("Kích thước vùng kiểm tra trần")]
        private Vector2 _ceilingCheckSize = new Vector2(0.8f, 0.1f);

        [SerializeField, Tooltip("Chiều cao collider khi cúi")]
        private float _crouchColliderHeight = 0.8f;

        [SerializeField, Tooltip("Offset collider khi cúi")]
        private Vector2 _crouchColliderOffset = new Vector2(0f, -0.3f);

        #endregion

        #region Serialized Fields - Input

        [Header("=== INPUT ===")]
        [SerializeField, Tooltip("Input Action cho di chuyển")]
        private InputActionReference _moveAction;

        [SerializeField, Tooltip("Input Action cho nhảy")]
        private InputActionReference _jumpAction;

        [SerializeField, Tooltip("Input Action cho cúi")]
        private InputActionReference _crouchAction;

        #endregion

        #region Events

        /// <summary>
        /// Sự kiện khi trạng thái grounded thay đổi. Tham số: isGrounded.
        /// </summary>
        public event Action<bool> OnGroundedChanged;

        /// <summary>
        /// Sự kiện khi nhân vật nhảy.
        /// </summary>
        public event Action OnJumped;

        /// <summary>
        /// Sự kiện khi nhân vật chạm đất (landing).
        /// </summary>
        public event Action OnLanded;

        /// <summary>
        /// Sự kiện khi bắt đầu trượt tường.
        /// </summary>
        public event Action OnWallSlideStarted;

        /// <summary>
        /// Sự kiện khi kết thúc trượt tường.
        /// </summary>
        public event Action OnWallSlideEnded;

        #endregion

        #region Public Properties

        /// <summary>Nhân vật có đang trên mặt đất không.</summary>
        public bool IsGrounded => GroundCollider != null;
        public Collider2D GroundCollider { get; private set; }

        /// <summary>Nhân vật có đang trượt tường không.</summary>
        public bool IsWallSliding { get; private set; }

        /// <summary>Nhân vật có đang cúi không.</summary>
        public bool IsCrouching { get; private set; }

        /// <summary>Hướng nhìn hiện tại (1 = phải, -1 = trái).</summary>
        public int FacingDirection { get; private set; } = 1;

        /// <summary>Vận tốc hiện tại của nhân vật.</summary>
        public Vector2 Velocity => _rb.linearVelocity;

        /// <summary>Input di chuyển ngang hiện tại (-1 đến 1).</summary>
        public float MoveInput { get; private set; }

        /// <summary>Nhân vật có đang di chuyển ngang không.</summary>
        public bool IsMoving => Mathf.Abs(MoveInput) > 0.1f;

        /// <summary>Cho phép di chuyển hay không (dùng khi cutscene, dialogue...).</summary>
        public bool CanMove { get; set; } = true;

        #endregion

        #region Private Fields

        private Rigidbody2D _rb;
        private CapsuleCollider2D _capsuleCollider;

        // Trạng thái nhảy
        private float _coyoteTimeCounter;
        private float _jumpBufferCounter;
        private int _airJumpsRemaining;
        private bool _isJumping;
        private bool _jumpInputHeld;

        // Trạng thái tường
        private bool _isTouchingWall;
        private float _wallJumpLockCounter;

        // Lưu collider mặc định
        private float _defaultColliderHeight;
        private Vector2 _defaultColliderOffset;

        // Trọng lực mặc định
        private float _defaultGravityScale;

        // Trạng thái grounded trước đó
        private bool _wasGrounded;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _capsuleCollider = GetComponent<CapsuleCollider2D>();

            _defaultColliderHeight = _capsuleCollider.size.y;
            _defaultColliderOffset = _capsuleCollider.offset;
            _defaultGravityScale = _rb.gravityScale;
        }

        private void OnEnable()
        {
            if (_moveAction != null) _moveAction.action.Enable();
            if (_jumpAction != null)
            {
                _jumpAction.action.Enable();
                _jumpAction.action.started += OnJumpInputStarted;
                _jumpAction.action.canceled += OnJumpInputCanceled;
            }
            if (_crouchAction != null)
            {
                _crouchAction.action.Enable();
                _crouchAction.action.started += OnCrouchInputStarted;
                _crouchAction.action.canceled += OnCrouchInputCanceled;
            }
        }

        private void OnDisable()
        {
            if (_jumpAction != null)
            {
                _jumpAction.action.started -= OnJumpInputStarted;
                _jumpAction.action.canceled -= OnJumpInputCanceled;
            }
            if (_crouchAction != null)
            {
                _crouchAction.action.started -= OnCrouchInputStarted;
                _crouchAction.action.canceled -= OnCrouchInputCanceled;
            }
        }

        private void Update()
        {
            if (!CanMove) return;

            ReadMoveInput();
            CheckGrounded();
            CheckWall();
            UpdateTimers();
            HandleJumpBuffer();
            HandleWallSlide();
        }

        private void FixedUpdate()
        {
            if (!CanMove)
            {
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                return;
            }

            ApplyHorizontalMovement();
            ApplyGravityModifiers();
        }

        #endregion

        #region Input Handlers

        private void ReadMoveInput()
        {
            if (_moveAction != null)
            {
                MoveInput = _moveAction.action.ReadValue<Vector2>().x;
            }
        }

        private void OnJumpInputStarted(InputAction.CallbackContext ctx)
        {
            if (!CanMove) return;
            _jumpInputHeld = true;
            _jumpBufferCounter = _jumpBufferTime;
        }

        private void OnJumpInputCanceled(InputAction.CallbackContext ctx)
        {
            _jumpInputHeld = false;
        }

        private void OnCrouchInputStarted(InputAction.CallbackContext ctx)
        {
            if (CanMove && IsGrounded) StartCrouch();
        }

        private void OnCrouchInputCanceled(InputAction.CallbackContext ctx)
        {
            StopCrouch();
        }

        #endregion

        #region Ground & Wall Detection

        private void CheckGrounded()
        {
            bool wasGrounded = IsGrounded;

            if (_groundCheckPoint != null)
            {
                GroundCollider = Physics2D.OverlapBox(
                    _groundCheckPoint.position,
                    _groundCheckSize,
                    0f,
                    _groundLayer
                );
            }

            // Vừa chạm đất
            if (!wasGrounded && IsGrounded)
            {
                _airJumpsRemaining = _maxAirJumps;
                _isJumping = false;
                OnLanded?.Invoke();
                OnGroundedChanged?.Invoke(true);
            }
            // Vừa rời mặt đất
            else if (wasGrounded && !IsGrounded)
            {
                OnGroundedChanged?.Invoke(false);
            }
        }

        private void CheckWall()
        {
            if (_wallCheckPoint != null)
            {
                _isTouchingWall = Physics2D.Raycast(
                    _wallCheckPoint.position,
                    Vector2.right * FacingDirection,
                    _wallCheckDistance,
                    _wallLayer
                );
            }
        }

        #endregion

        #region Movement

        private void ApplyHorizontalMovement()
        {
            // Khi đang trong wall jump lock, không cho điều khiển
            if (_wallJumpLockCounter > 0f) return;

            float targetSpeed = MoveInput * _moveSpeed;

            // Giảm tốc khi cúi
            if (IsCrouching) targetSpeed *= _crouchSpeedMultiplier;

            float accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? _acceleration : _deceleration;

            // Giảm khả năng điều khiển trên không
            if (!IsGrounded) accelRate *= _airDecelerationMultiplier;

            _rb.linearVelocity = new Vector2(Mathf.MoveTowards(_rb.linearVelocity.x, targetSpeed, accelRate * Time.fixedDeltaTime), _rb.linearVelocity.y);

            // Cập nhật hướng nhìn
            if (MoveInput > 0.1f) FacingDirection = 1;
            else if (MoveInput < -0.1f) FacingDirection = -1;
        }

        #endregion

        #region Jump

        private void UpdateTimers()
        {
            // Coyote time
            if (IsGrounded && !_isJumping)
                _coyoteTimeCounter = _coyoteTime;
            else
                _coyoteTimeCounter -= Time.deltaTime;

            // Jump buffer
            if (_jumpBufferCounter > 0f)
                _jumpBufferCounter -= Time.deltaTime;

            // Wall jump lock
            if (_wallJumpLockCounter > 0f)
                _wallJumpLockCounter -= Time.deltaTime;
        }

        private void HandleJumpBuffer()
        {
            if (_jumpBufferCounter <= 0f) return;

            // Nhảy tường
            if (IsWallSliding)
            {
                PerformWallJump();
                _jumpBufferCounter = 0f;
                return;
            }

            // Nhảy trên mặt đất hoặc coyote time
            if (_coyoteTimeCounter > 0f)
            {
                PerformJump();
                _jumpBufferCounter = 0f;
                return;
            }

            // Nhảy trên không (double jump, v.v.)
            if (_airJumpsRemaining > 0)
            {
                PerformJump();
                _airJumpsRemaining--;
                _jumpBufferCounter = 0f;
            }
        }

        private void PerformJump()
        {
            _isJumping = true;
            _coyoteTimeCounter = 0f;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _jumpForce);
            OnJumped?.Invoke();
        }

        private void PerformWallJump()
        {
            _isJumping = true;
            IsWallSliding = false;
            _wallJumpLockCounter = _wallJumpLockTime;

            // Nhảy ra xa tường
            int wallJumpDirection = -FacingDirection;
            _rb.linearVelocity = new Vector2(wallJumpDirection * _wallJumpForceX, _wallJumpForceY);
            FacingDirection = wallJumpDirection;

            OnJumped?.Invoke();
        }

        private void ApplyGravityModifiers()
        {
            if (_rb.linearVelocity.y < 0f)
            {
                // Rơi nhanh hơn
                _rb.gravityScale = _defaultGravityScale * _fallGravityMultiplier;
            }
            else if (_rb.linearVelocity.y > 0f && !_jumpInputHeld)
            {
                // Nhả nút nhảy sớm => rơi nhanh hơn (short hop)
                _rb.gravityScale = _defaultGravityScale * _lowJumpGravityMultiplier;
            }
            else
            {
                _rb.gravityScale = _defaultGravityScale;
            }
        }

        #endregion

        #region Wall Slide

        private void HandleWallSlide()
        {
            bool wasWallSliding = IsWallSliding;

            // Điều kiện trượt tường: chạm tường, không trên mặt đất, đang rơi, đẩy vào tường
            IsWallSliding = _isTouchingWall
                            && !IsGrounded
                            && _rb.linearVelocity.y < 0f
                            && Mathf.Abs(MoveInput) > 0.1f;

            if (IsWallSliding)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -_wallSlideSpeed);
                _coyoteTimeCounter = _coyoteTime; // Cho phép nhảy tường dùng coyote time
            }

            if (!wasWallSliding && IsWallSliding) OnWallSlideStarted?.Invoke();
            else if (wasWallSliding && !IsWallSliding) OnWallSlideEnded?.Invoke();
        }

        #endregion

        #region Crouch

        private void StartCrouch()
        {
            IsCrouching = true;
            _capsuleCollider.size = new Vector2(_capsuleCollider.size.x, _crouchColliderHeight);
            _capsuleCollider.offset = _crouchColliderOffset;
        }

        private void StopCrouch()
        {
            if (!IsCrouching) return;

            // Kiểm tra trần trước khi đứng lên
            if (_ceilingCheckPoint != null)
            {
                bool ceilingAbove = Physics2D.OverlapBox(
                    _ceilingCheckPoint.position,
                    _ceilingCheckSize,
                    0f,
                    _groundLayer
                );

                if (ceilingAbove) return; // Không thể đứng lên
            }

            IsCrouching = false;
            _capsuleCollider.size = new Vector2(_capsuleCollider.size.x, _defaultColliderHeight);
            _capsuleCollider.offset = _defaultColliderOffset;
        }

        #endregion

        public void ResetMotion()
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.gravityScale = _defaultGravityScale;
            _jumpBufferCounter = _coyoteTimeCounter = _wallJumpLockCounter = 0f;
            _jumpInputHeld = _isJumping = IsWallSliding = false;
            MoveInput = 0f;
            GroundCollider = null;
            IsCrouching = false;
            _capsuleCollider.size = new Vector2(_capsuleCollider.size.x, _defaultColliderHeight);
            _capsuleCollider.offset = _defaultColliderOffset;
        }
        #region Debug

        private void OnDrawGizmosSelected()
        {
            // Vẽ vùng kiểm tra mặt đất
            if (_groundCheckPoint != null)
            {
                Gizmos.color = IsGrounded ? Color.green : Color.red;
                Gizmos.DrawWireCube(_groundCheckPoint.position, _groundCheckSize);
            }

            // Vẽ ray kiểm tra tường
            if (_wallCheckPoint != null)
            {
                Gizmos.color = _isTouchingWall ? Color.blue : Color.yellow;
                Gizmos.DrawRay(
                    _wallCheckPoint.position,
                    Vector3.right * FacingDirection * _wallCheckDistance
                );
            }

            // Vẽ vùng kiểm tra trần
            if (_ceilingCheckPoint != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(_ceilingCheckPoint.position, _ceilingCheckSize);
            }
        }

        #endregion
    }
}
