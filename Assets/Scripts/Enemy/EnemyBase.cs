using System;
using System.Collections;
using UnityEngine;
using EchoesOfTheForgotten.Data;
using EchoesOfTheForgotten.Interfaces;

namespace EchoesOfTheForgotten.Enemy
{
    /// <summary>
    /// Các trạng thái hoạt động của enemy.
    /// </summary>
    public enum EnemyState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Hurt,
        Dead
    }

    /// <summary>
    /// Lớp cơ sở cho tất cả enemy trong game.
    /// Cung cấp: state machine, tuần tra waypoint, đuổi theo người chơi,
    /// nhận sát thương, chết, phát hiện địa hình, và lật sprite theo hướng di chuyển.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class EnemyBase : MonoBehaviour, IDamageable
    {
        #region Serialized Fields

        [Header("--- Dữ liệu Enemy ---")]
        [Tooltip("ScriptableObject chứa thông số enemy")]
        [SerializeField] protected EnemyData enemyData;

        [Header("--- Tuần tra ---")]
        [Tooltip("Danh sách waypoint để tuần tra")]
        [SerializeField] protected Transform[] patrolWaypoints;

        [Tooltip("Thời gian chờ tại mỗi waypoint (giây)")]
        [SerializeField] protected float waypointWaitTime = 1f;

        [Tooltip("Khoảng cách tối thiểu để coi là đã tới waypoint")]
        [SerializeField] protected float waypointReachDistance = 0.2f;

        [Header("--- Phát hiện địa hình ---")]
        [Tooltip("Transform dùng để kiểm tra mặt đất")]
        [SerializeField] protected Transform groundCheck;

        [Tooltip("Transform dùng để kiểm tra tường")]
        [SerializeField] protected Transform wallCheck;

        [Tooltip("Bán kính kiểm tra mặt đất")]
        [SerializeField] protected float groundCheckRadius = 0.2f;

        [Tooltip("Khoảng cách raycast kiểm tra tường")]
        [SerializeField] protected float wallCheckDistance = 0.5f;

        [Tooltip("Layer của mặt đất/tường")]
        [SerializeField] protected LayerMask groundLayer;

        [Header("--- Tham chiếu ---")]
        [Tooltip("Layer của người chơi")]
        [SerializeField] protected LayerMask playerLayer;

        #endregion

        #region Protected Fields

        /// <summary>Rigidbody2D component.</summary>
        protected Rigidbody2D rb;

        /// <summary>SpriteRenderer component.</summary>
        protected SpriteRenderer spriteRenderer;

        /// <summary>Animator component (tuỳ chọn).</summary>
        protected Animator animator;

        /// <summary>Trạng thái hiện tại.</summary>
        protected EnemyState currentState = EnemyState.Idle;

        /// <summary>Trạng thái trước đó.</summary>
        protected EnemyState previousState;

        /// <summary>Transform của người chơi (được cache).</summary>
        protected Transform playerTransform;

        /// <summary>Máu hiện tại.</summary>
        protected float currentHealth;

        /// <summary>Index waypoint hiện tại.</summary>
        protected int currentWaypointIndex;

        /// <summary>Hướng nhìn hiện tại (1 = phải, -1 = trái).</summary>
        protected int facingDirection = 1;

        /// <summary>Enemy có đang trên mặt đất không.</summary>
        protected bool isGrounded;

        /// <summary>Enemy có đang chạm tường không.</summary>
        protected bool isWallDetected;

        /// <summary>Thời gian cooldown tấn công còn lại.</summary>
        protected float attackCooldownTimer;

        /// <summary>Có thể hành động không (dùng để lock khi bị choáng).</summary>
        protected bool canAct = true;

        /// <summary>Coroutine chờ tại waypoint.</summary>
        protected Coroutine waitCoroutine;

        /// <summary>Đang chờ tại waypoint.</summary>
        protected bool isWaitingAtWaypoint;

        // Animator parameter hashes để tối ưu
        protected static readonly int AnimState = Animator.StringToHash("State");
        protected static readonly int AnimHurt = Animator.StringToHash("Hurt");
        protected static readonly int AnimDead = Animator.StringToHash("Dead");
        protected static readonly int AnimSpeed = Animator.StringToHash("Speed");

        #endregion

        #region IDamageable Implementation

        /// <summary>Máu hiện tại.</summary>
        public float CurrentHealth => currentHealth;

        /// <summary>Máu tối đa.</summary>
        public float MaxHealth => enemyData != null ? enemyData.MaxHealth : 100f;

        /// <summary>Enemy còn sống hay không.</summary>
        public bool IsAlive => currentHealth > 0f;

        #endregion

        #region Events

        /// <summary>Sự kiện khi enemy nhận sát thương. Params: (currentHealth, maxHealth).</summary>
        public event Action<float, float> OnHealthChanged;

        /// <summary>Sự kiện khi enemy chết.</summary>
        public event Action OnDeath;

        /// <summary>Sự kiện khi trạng thái thay đổi. Params: (oldState, newState).</summary>
        public event Action<EnemyState, EnemyState> OnStateChanged;

        #endregion

        #region Unity Lifecycle

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            animator = GetComponentInChildren<Animator>();
        }

        protected virtual void Start()
        {
            InitializeEnemy();
            FindPlayer();
        }

        protected virtual void Update()
        {
            if (!IsAlive) return;

            UpdateTimers();
            UpdateDetection();
            UpdateStateMachine();
            UpdateAnimator();
        }

        protected virtual void FixedUpdate()
        {
            if (!IsAlive) return;

            CheckGround();
            CheckWall();
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Khởi tạo thông số enemy từ EnemyData.
        /// </summary>
        protected virtual void InitializeEnemy()
        {
            if (enemyData == null)
            {
                Debug.LogWarning($"[EnemyBase] {gameObject.name}: Chưa gán EnemyData!", this);
                currentHealth = 100f;
                return;
            }

            currentHealth = enemyData.MaxHealth;
            currentWaypointIndex = 0;

            // Bắt đầu ở trạng thái Idle nếu không có waypoint, Patrol nếu có
            ChangeState(patrolWaypoints != null && patrolWaypoints.Length > 0
                ? EnemyState.Patrol
                : EnemyState.Idle);
        }

        /// <summary>
        /// Tìm Transform người chơi trong scene.
        /// </summary>
        protected virtual void FindPlayer()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }

        #endregion

        #region State Machine

        /// <summary>
        /// Cập nhật state machine mỗi frame.
        /// </summary>
        protected virtual void UpdateStateMachine()
        {
            if (!canAct) return;

            switch (currentState)
            {
                case EnemyState.Idle:
                    HandleIdleState();
                    break;
                case EnemyState.Patrol:
                    HandlePatrolState();
                    break;
                case EnemyState.Chase:
                    HandleChaseState();
                    break;
                case EnemyState.Attack:
                    HandleAttackState();
                    break;
                case EnemyState.Hurt:
                    // Xử lý bởi coroutine
                    break;
                case EnemyState.Dead:
                    // Không làm gì
                    break;
            }
        }

        /// <summary>
        /// Chuyển sang trạng thái mới.
        /// </summary>
        /// <param name="newState">Trạng thái mới.</param>
        public virtual void ChangeState(EnemyState newState)
        {
            if (currentState == newState) return;
            if (currentState == EnemyState.Dead) return; // Không thể thoát trạng thái Dead

            previousState = currentState;
            OnExitState(currentState);
            currentState = newState;
            OnEnterState(newState);
            OnStateChanged?.Invoke(previousState, currentState);
        }

        /// <summary>
        /// Xử lý khi vào trạng thái mới.
        /// </summary>
        protected virtual void OnEnterState(EnemyState state)
        {
            switch (state)
            {
                case EnemyState.Idle:
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    break;
                case EnemyState.Dead:
                    rb.linearVelocity = Vector2.zero;
                    canAct = false;
                    break;
            }
        }

        /// <summary>
        /// Xử lý khi thoát trạng thái cũ.
        /// </summary>
        protected virtual void OnExitState(EnemyState state)
        {
            if (state == EnemyState.Patrol && waitCoroutine != null)
            {
                StopCoroutine(waitCoroutine);
                waitCoroutine = null;
                isWaitingAtWaypoint = false;
            }
        }

        #endregion

        #region State Handlers

        /// <summary>
        /// Xử lý trạng thái Idle - đứng yên, kiểm tra phát hiện player.
        /// </summary>
        protected virtual void HandleIdleState()
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            if (DetectPlayer())
            {
                ChangeState(EnemyState.Chase);
            }
        }

        /// <summary>
        /// Xử lý trạng thái Patrol - di chuyển giữa các waypoint.
        /// </summary>
        protected virtual void HandlePatrolState()
        {
            if (DetectPlayer())
            {
                ChangeState(EnemyState.Chase);
                return;
            }

            if (patrolWaypoints == null || patrolWaypoints.Length == 0)
            {
                ChangeState(EnemyState.Idle);
                return;
            }

            if (isWaitingAtWaypoint) return;

            Transform target = patrolWaypoints[currentWaypointIndex];
            if (target == null) return;

            Vector2 direction = (target.position - transform.position).normalized;
            float distanceToWaypoint = Vector2.Distance(transform.position, target.position);

            if (distanceToWaypoint <= waypointReachDistance)
            {
                waitCoroutine = StartCoroutine(WaitAtWaypoint());
                return;
            }

            MoveInDirection(direction.x, GetMoveSpeed());
            FlipSprite(direction.x);
        }

        /// <summary>
        /// Xử lý trạng thái Chase - đuổi theo người chơi.
        /// </summary>
        protected virtual void HandleChaseState()
        {
            if (playerTransform == null)
            {
                ChangeState(EnemyState.Patrol);
                return;
            }

            float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

            // Mất dấu người chơi (ra ngoài 1.5x phạm vi phát hiện)
            if (distanceToPlayer > GetDetectionRange() * 1.5f)
            {
                ChangeState(patrolWaypoints != null && patrolWaypoints.Length > 0
                    ? EnemyState.Patrol
                    : EnemyState.Idle);
                return;
            }

            // Trong phạm vi tấn công
            if (distanceToPlayer <= GetAttackRange() && attackCooldownTimer <= 0f)
            {
                ChangeState(EnemyState.Attack);
                return;
            }

            // Di chuyển về phía người chơi
            float direction = Mathf.Sign(playerTransform.position.x - transform.position.x);
            MoveInDirection(direction, GetChaseSpeed());
            FlipSprite(direction);
        }

        /// <summary>
        /// Xử lý trạng thái Attack - tấn công người chơi.
        /// </summary>
        protected virtual void HandleAttackState()
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            PerformAttack();
            attackCooldownTimer = GetAttackCooldown();
            ChangeState(EnemyState.Chase);
        }

        #endregion

        #region Movement

        /// <summary>
        /// Di chuyển enemy theo hướng với tốc độ cho trước.
        /// </summary>
        /// <param name="directionX">Hướng di chuyển trục X (-1 hoặc 1).</param>
        /// <param name="speed">Tốc độ di chuyển.</param>
        protected virtual void MoveInDirection(float directionX, float speed)
        {
            rb.linearVelocity = new Vector2(directionX * speed, rb.linearVelocity.y);
        }

        /// <summary>
        /// Lật sprite theo hướng di chuyển.
        /// </summary>
        /// <param name="directionX">Hướng hiện tại.</param>
        protected virtual void FlipSprite(float directionX)
        {
            if (Mathf.Approximately(directionX, 0f)) return;

            int newDirection = directionX > 0f ? 1 : -1;
            if (newDirection != facingDirection)
            {
                facingDirection = newDirection;
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * facingDirection;
                transform.localScale = scale;
            }
        }

        #endregion

        #region Detection

        /// <summary>
        /// Cập nhật các phát hiện (gọi mỗi frame).
        /// </summary>
        protected virtual void UpdateDetection()
        {
            // Override trong subclass nếu cần phát hiện bổ sung
        }

        /// <summary>
        /// Kiểm tra xem người chơi có trong phạm vi phát hiện không.
        /// </summary>
        /// <returns>True nếu phát hiện người chơi.</returns>
        protected virtual bool DetectPlayer()
        {
            if (playerTransform == null) return false;

            float distance = Vector2.Distance(transform.position, playerTransform.position);
            if (distance > GetDetectionRange()) return false;

            // Kiểm tra line of sight
            Vector2 dirToPlayer = (playerTransform.position - transform.position).normalized;
            RaycastHit2D hit = Physics2D.Raycast(
                transform.position, dirToPlayer, GetDetectionRange(), groundLayer | playerLayer);

            return hit.collider != null && hit.collider.CompareTag("Player");
        }

        /// <summary>
        /// Kiểm tra mặt đất bên dưới enemy.
        /// </summary>
        protected virtual void CheckGround()
        {
            if (groundCheck == null) return;
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        }

        /// <summary>
        /// Kiểm tra tường phía trước enemy.
        /// </summary>
        protected virtual void CheckWall()
        {
            if (wallCheck == null) return;
            isWallDetected = Physics2D.Raycast(
                wallCheck.position, Vector2.right * facingDirection, wallCheckDistance, groundLayer);
        }

        #endregion

        #region Combat

        /// <summary>
        /// Nhận sát thương.
        /// </summary>
        /// <param name="damage">Lượng sát thương.</param>
        /// <param name="source">Nguồn gây sát thương.</param>
        public virtual void TakeDamage(float damage, GameObject source = null)
        {
            if (!IsAlive) return;

            currentHealth = Mathf.Max(0f, currentHealth - damage);
            OnHealthChanged?.Invoke(currentHealth, MaxHealth);

            if (currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                StartCoroutine(HurtRoutine());
            }
        }

        /// <summary>
        /// Hồi máu.
        /// </summary>
        /// <param name="amount">Lượng máu hồi.</param>
        public virtual void Heal(float amount)
        {
            if (!IsAlive) return;

            currentHealth = Mathf.Min(MaxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, MaxHealth);
        }

        /// <summary>
        /// Xử lý khi enemy chết.
        /// </summary>
        public virtual void Die()
        {
            ChangeState(EnemyState.Dead);
            OnDeath?.Invoke();

            // Tắt collider
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            // Animation chết, sau đó huỷ
            StartCoroutine(DeathRoutine());
        }

        /// <summary>
        /// Thực hiện đòn tấn công. Override trong subclass để tuỳ chỉnh.
        /// </summary>
        protected virtual void PerformAttack()
        {
            if (playerTransform == null) return;

            float distance = Vector2.Distance(transform.position, playerTransform.position);
            if (distance <= GetAttackRange())
            {
                var damageable = playerTransform.GetComponent<IDamageable>();
                damageable?.TakeDamage(GetAttackDamage(), gameObject);
            }
        }

        #endregion

        #region Coroutines

        /// <summary>
        /// Coroutine chờ tại waypoint trước khi đi tiếp.
        /// </summary>
        protected virtual IEnumerator WaitAtWaypoint()
        {
            isWaitingAtWaypoint = true;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            yield return new WaitForSeconds(waypointWaitTime);

            currentWaypointIndex = (currentWaypointIndex + 1) % patrolWaypoints.Length;
            isWaitingAtWaypoint = false;
            waitCoroutine = null;
        }

        /// <summary>
        /// Coroutine xử lý trạng thái bị choáng khi nhận sát thương.
        /// </summary>
        protected virtual IEnumerator HurtRoutine()
        {
            EnemyState stateBeforeHurt = currentState;
            ChangeState(EnemyState.Hurt);
            canAct = false;

            // Hiệu ứng nhấp nháy
            if (spriteRenderer != null)
            {
                Color originalColor = spriteRenderer.color;
                spriteRenderer.color = Color.red;
                yield return new WaitForSeconds(GetHurtDuration() * 0.5f);
                spriteRenderer.color = originalColor;
                yield return new WaitForSeconds(GetHurtDuration() * 0.5f);
            }
            else
            {
                yield return new WaitForSeconds(GetHurtDuration());
            }

            canAct = true;

            // Quay về trạng thái trước hoặc Chase nếu thấy player
            if (IsAlive)
            {
                ChangeState(DetectPlayer() ? EnemyState.Chase : stateBeforeHurt);
            }
        }

        /// <summary>
        /// Coroutine xử lý chuỗi chết (animation, hiệu ứng, huỷ object).
        /// </summary>
        protected virtual IEnumerator DeathRoutine()
        {
            // Hiệu ứng mờ dần
            if (spriteRenderer != null)
            {
                float fadeDuration = 1f;
                float elapsed = 0f;
                Color startColor = spriteRenderer.color;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                    spriteRenderer.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                    yield return null;
                }
            }

            yield return new WaitForSeconds(0.5f);
            Destroy(gameObject);
        }

        #endregion

        #region Timers

        /// <summary>
        /// Cập nhật các timer mỗi frame.
        /// </summary>
        protected virtual void UpdateTimers()
        {
            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer -= Time.deltaTime;
            }
        }

        #endregion

        #region Animator

        /// <summary>
        /// Cập nhật Animator parameters.
        /// </summary>
        protected virtual void UpdateAnimator()
        {
            if (animator == null) return;

            animator.SetInteger(AnimState, (int)currentState);
            animator.SetFloat(AnimSpeed, Mathf.Abs(rb.linearVelocity.x));
        }

        #endregion

        #region Data Accessors

        /// <summary>Lấy tốc độ di chuyển từ EnemyData.</summary>
        protected float GetMoveSpeed() => enemyData != null ? enemyData.MoveSpeed : 3f;
        /// <summary>Lấy tốc độ đuổi theo.</summary>
        protected float GetChaseSpeed() => enemyData != null ? enemyData.ChaseSpeed : 5f;
        /// <summary>Lấy phạm vi phát hiện.</summary>
        protected float GetDetectionRange() => enemyData != null ? enemyData.DetectionRange : 8f;
        /// <summary>Lấy phạm vi tấn công.</summary>
        protected float GetAttackRange() => enemyData != null ? enemyData.AttackRange : 1.5f;
        /// <summary>Lấy sát thương tấn công.</summary>
        protected float GetAttackDamage() => enemyData != null ? enemyData.AttackDamage : 10f;
        /// <summary>Lấy thời gian hồi chiêu tấn công.</summary>
        protected float GetAttackCooldown() => enemyData != null ? enemyData.AttackCooldown : 1.5f;
        /// <summary>Lấy thời gian bị choáng.</summary>
        protected float GetHurtDuration() => enemyData != null ? enemyData.HurtDuration : 0.3f;

        #endregion

        #region Gizmos

        protected virtual void OnDrawGizmosSelected()
        {
            // Phạm vi phát hiện
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, enemyData != null ? enemyData.DetectionRange : 8f);

            // Phạm vi tấn công
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, enemyData != null ? enemyData.AttackRange : 1.5f);

            // Ground check
            if (groundCheck != null)
            {
                Gizmos.color = isGrounded ? Color.green : Color.red;
                Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
            }

            // Wall check
            if (wallCheck != null)
            {
                Gizmos.color = isWallDetected ? Color.red : Color.cyan;
                Gizmos.DrawRay(wallCheck.position, Vector2.right * facingDirection * wallCheckDistance);
            }

            // Patrol waypoints
            if (patrolWaypoints != null)
            {
                Gizmos.color = Color.blue;
                for (int i = 0; i < patrolWaypoints.Length; i++)
                {
                    if (patrolWaypoints[i] == null) continue;
                    Gizmos.DrawSphere(patrolWaypoints[i].position, 0.15f);
                    if (i < patrolWaypoints.Length - 1 && patrolWaypoints[i + 1] != null)
                    {
                        Gizmos.DrawLine(patrolWaypoints[i].position, patrolWaypoints[i + 1].position);
                    }
                }
                // Nối waypoint cuối với waypoint đầu
                if (patrolWaypoints.Length > 1 &&
                    patrolWaypoints[0] != null &&
                    patrolWaypoints[patrolWaypoints.Length - 1] != null)
                {
                    Gizmos.DrawLine(
                        patrolWaypoints[patrolWaypoints.Length - 1].position,
                        patrolWaypoints[0].position);
                }
            }
        }

        #endregion
    }
}
