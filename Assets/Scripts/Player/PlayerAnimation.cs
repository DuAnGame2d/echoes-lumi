using UnityEngine;

namespace EchoesOfTheForgotten.Player
{
    /// <summary>
    /// Bộ điều khiển animation cho nhân vật Lumi.
    /// Tự động thiết lập các tham số animation dựa trên trạng thái player,
    /// xử lý lật sprite, hiệu ứng bụi khi tiếp đất, và trail khi dash.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAnimation : MonoBehaviour
    {
        #region Animator Parameter Hashes

        // Sử dụng hash thay vì string để tối ưu hiệu suất
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimVelocityY = Animator.StringToHash("VelocityY");
        private static readonly int AnimIsGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int AnimIsJumping = Animator.StringToHash("IsJumping");
        private static readonly int AnimIsFalling = Animator.StringToHash("IsFalling");
        private static readonly int AnimIsWallSliding = Animator.StringToHash("IsWallSliding");
        private static readonly int AnimIsCrouching = Animator.StringToHash("IsCrouching");
        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");
        private static readonly int AnimIsDashing = Animator.StringToHash("IsDashing");
        private static readonly int AnimJumpTrigger = Animator.StringToHash("Jump");
        private static readonly int AnimLandTrigger = Animator.StringToHash("Land");
        private static readonly int AnimHurtTrigger = Animator.StringToHash("Hurt");
        private static readonly int AnimDeathTrigger = Animator.StringToHash("Death");
        private static readonly int AnimLanternOn = Animator.StringToHash("LanternOn");

        #endregion

        #region Serialized Fields

        [Header("=== COMPONENTS ===")]
        [SerializeField, Tooltip("Animator component")]
        private Animator _animator;

        [SerializeField, Tooltip("SpriteRenderer để lật sprite")]
        private SpriteRenderer _spriteRenderer;

        [Header("=== HIỆU ỨNG BỤI ===")]
        [SerializeField, Tooltip("Particle System cho bụi khi tiếp đất")]
        private ParticleSystem _landingDustParticles;

        [SerializeField, Tooltip("Particle System cho bụi khi chạy")]
        private ParticleSystem _runDustParticles;

        [SerializeField, Tooltip("Particle System cho bụi khi nhảy tường")]
        private ParticleSystem _wallSlideDustParticles;

        [SerializeField, Tooltip("Ngưỡng vận tốc Y để phát bụi khi tiếp đất")]
        private float _landingDustVelocityThreshold = -5f;

        [Header("=== TRAIL ===")]
        [SerializeField, Tooltip("TrailRenderer cho hiệu ứng trail khi dash")]
        private TrailRenderer _dashTrail;

        [SerializeField, Tooltip("Thời gian trail hiển thị khi dash")]
        private float _dashTrailTime = 0.3f;

        [Header("=== LẬT SPRITE ===")]
        [SerializeField, Tooltip("Sử dụng flipX thay vì scale để lật sprite")]
        private bool _useFlipX = true;

        [SerializeField, Tooltip("Tốc độ tối thiểu để lật sprite")]
        private float _flipThreshold = 0.1f;

        [Header("=== SQUASH & STRETCH ===")]
        [SerializeField, Tooltip("Bật hiệu ứng squash & stretch")]
        private bool _enableSquashStretch = true;

        [SerializeField, Tooltip("Transform để áp dụng squash & stretch (thường là sprite child)")]
        private Transform _visualTransform;

        [SerializeField, Tooltip("Mức squash khi tiếp đất")]
        private Vector2 _landSquash = new Vector2(1.2f, 0.8f);

        [SerializeField, Tooltip("Mức stretch khi nhảy")]
        private Vector2 _jumpStretch = new Vector2(0.85f, 1.15f);

        [SerializeField, Tooltip("Tốc độ phục hồi squash/stretch")]
        private float _squashStretchRecoverySpeed = 8f;

        #endregion

        #region Private Fields

        private PlayerController _controller;
        private PlayerHealth _health;
        private PlayerLantern _lantern;

        private Vector3 _defaultVisualScale;
        private Vector3 _targetVisualScale;
        private float _lastVelocityY;
        private bool _isDashing;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _health = GetComponent<PlayerHealth>();
            _lantern = GetComponent<PlayerLantern>();

            if (_animator == null)
                _animator = GetComponentInChildren<Animator>();

            if (_spriteRenderer == null)
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (_visualTransform != null)
                _defaultVisualScale = _visualTransform.localScale;
            else
                _defaultVisualScale = Vector3.one;

            _targetVisualScale = _defaultVisualScale;

            // Tắt trail mặc định
            if (_dashTrail != null)
                _dashTrail.emitting = false;
        }

        private void OnEnable()
        {
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }

        private void Update()
        {
            if (_animator == null) return;

            UpdateAnimatorParameters();
            UpdateSpriteFlip();
            UpdateRunDust();
            UpdateSquashStretch();
        }

        #endregion

        #region Event Subscriptions

        private void SubscribeToEvents()
        {
            if (_controller != null)
            {
                _controller.OnJumped += HandleJump;
                _controller.OnLanded += HandleLanding;
                _controller.OnWallSlideStarted += HandleWallSlideStarted;
                _controller.OnWallSlideEnded += HandleWallSlideEnded;
            }

            if (_health != null)
            {
                _health.OnDamageTaken += HandleDamageTaken;
                _health.OnDeath += HandleDeath;
            }

            if (_lantern != null)
            {
                _lantern.OnLanternToggled += HandleLanternToggled;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (_controller != null)
            {
                _controller.OnJumped -= HandleJump;
                _controller.OnLanded -= HandleLanding;
                _controller.OnWallSlideStarted -= HandleWallSlideStarted;
                _controller.OnWallSlideEnded -= HandleWallSlideEnded;
            }

            if (_health != null)
            {
                _health.OnDamageTaken -= HandleDamageTaken;
                _health.OnDeath -= HandleDeath;
            }

            if (_lantern != null)
            {
                _lantern.OnLanternToggled -= HandleLanternToggled;
            }
        }

        #endregion

        #region Animator Parameters

        private void UpdateAnimatorParameters()
        {
            Vector2 velocity = _controller.Velocity;

            // Thiết lập các tham số cơ bản
            _animator.SetFloat(AnimSpeed, Mathf.Abs(velocity.x));
            _animator.SetFloat(AnimVelocityY, velocity.y);
            _animator.SetBool(AnimIsGrounded, _controller.IsGrounded);
            _animator.SetBool(AnimIsMoving, _controller.IsMoving);
            _animator.SetBool(AnimIsWallSliding, _controller.IsWallSliding);
            _animator.SetBool(AnimIsCrouching, _controller.IsCrouching);
            _animator.SetBool(AnimIsDashing, _isDashing);

            // Trạng thái nhảy và rơi
            bool isRising = !_controller.IsGrounded && velocity.y > 0.1f;
            bool isFalling = !_controller.IsGrounded && velocity.y < -0.1f;
            _animator.SetBool(AnimIsJumping, isRising);
            _animator.SetBool(AnimIsFalling, isFalling);

            _lastVelocityY = velocity.y;
        }

        #endregion

        #region Sprite Flip

        private void UpdateSpriteFlip()
        {
            if (_spriteRenderer == null) return;

            int facing = _controller.FacingDirection;

            if (_useFlipX)
            {
                _spriteRenderer.flipX = facing < 0;
            }
            else
            {
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * facing;
                transform.localScale = scale;
            }
        }

        #endregion

        #region Event Handlers

        private void HandleJump()
        {
            if (_animator != null)
                _animator.SetTrigger(AnimJumpTrigger);

            // Stretch khi nhảy
            if (_enableSquashStretch)
                ApplySquashStretch(_jumpStretch);
        }

        private void HandleLanding()
        {
            if (_animator != null)
                _animator.SetTrigger(AnimLandTrigger);

            // Bụi khi tiếp đất
            if (_lastVelocityY < _landingDustVelocityThreshold)
            {
                PlayParticles(_landingDustParticles);
            }

            // Squash khi tiếp đất
            if (_enableSquashStretch)
                ApplySquashStretch(_landSquash);
        }

        private void HandleWallSlideStarted()
        {
            if (_wallSlideDustParticles != null)
                _wallSlideDustParticles.Play();
        }

        private void HandleWallSlideEnded()
        {
            if (_wallSlideDustParticles != null)
                _wallSlideDustParticles.Stop();
        }

        private void HandleDamageTaken(int damage)
        {
            if (_animator != null)
                _animator.SetTrigger(AnimHurtTrigger);
        }

        private void HandleDeath()
        {
            if (_animator != null)
                _animator.SetTrigger(AnimDeathTrigger);
        }

        private void HandleLanternToggled(bool isOn)
        {
            if (_animator != null)
                _animator.SetBool(AnimLanternOn, isOn);
        }

        #endregion

        #region Dust Particles

        private void UpdateRunDust()
        {
            if (_runDustParticles == null) return;

            bool shouldEmit = _controller.IsGrounded && _controller.IsMoving;
            var emission = _runDustParticles.emission;
            emission.enabled = shouldEmit;

            if (shouldEmit && !_runDustParticles.isPlaying)
                _runDustParticles.Play();
            else if (!shouldEmit && _runDustParticles.isPlaying)
                _runDustParticles.Stop();
        }

        private void PlayParticles(ParticleSystem particles)
        {
            if (particles != null)
            {
                particles.Stop();
                particles.Play();
            }
        }

        #endregion

        #region Dash Trail

        /// <summary>
        /// Bắt đầu hiệu ứng trail khi dash.
        /// Gọi từ hệ thống dash (nếu có).
        /// </summary>
        public void StartDashTrail()
        {
            _isDashing = true;

            if (_dashTrail != null)
            {
                _dashTrail.Clear();
                _dashTrail.emitting = true;
            }
        }

        /// <summary>
        /// Kết thúc hiệu ứng trail dash.
        /// </summary>
        public void StopDashTrail()
        {
            _isDashing = false;

            if (_dashTrail != null)
            {
                _dashTrail.emitting = false;
            }
        }

        #endregion

        #region Squash & Stretch

        private void ApplySquashStretch(Vector2 scale)
        {
            if (!_enableSquashStretch || _visualTransform == null) return;

            _targetVisualScale = new Vector3(
                _defaultVisualScale.x * scale.x,
                _defaultVisualScale.y * scale.y,
                _defaultVisualScale.z
            );
        }

        private void UpdateSquashStretch()
        {
            if (!_enableSquashStretch || _visualTransform == null) return;

            // Lerp về scale mặc định
            _targetVisualScale = Vector3.Lerp(
                _targetVisualScale,
                _defaultVisualScale,
                Time.deltaTime * _squashStretchRecoverySpeed
            );

            _visualTransform.localScale = Vector3.Lerp(
                _visualTransform.localScale,
                _targetVisualScale,
                Time.deltaTime * _squashStretchRecoverySpeed * 2f
            );
        }

        #endregion

        #region Public Utility

        /// <summary>
        /// Kích hoạt animation trigger tùy chỉnh.
        /// </summary>
        /// <param name="triggerName">Tên trigger.</param>
        public void PlayTrigger(string triggerName)
        {
            if (_animator != null)
                _animator.SetTrigger(triggerName);
        }

        /// <summary>
        /// Kích hoạt animation trigger tùy chỉnh bằng hash.
        /// </summary>
        /// <param name="triggerHash">Hash của trigger.</param>
        public void PlayTrigger(int triggerHash)
        {
            if (_animator != null)
                _animator.SetTrigger(triggerHash);
        }

        /// <summary>
        /// Tạm dừng animation.
        /// </summary>
        /// <param name="paused">True để tạm dừng.</param>
        public void SetPaused(bool paused)
        {
            if (_animator != null)
                _animator.speed = paused ? 0f : 1f;
        }

        #endregion
    }
}
