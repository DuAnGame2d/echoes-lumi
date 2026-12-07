using System.Collections;
using UnityEngine;

namespace EchoesOfTheForgotten.Enemy
{
    /// <summary>
    /// Enemy bay kiểu sóng sin - tấn công bổ nhào từ trên cao.
    /// Bị đèn lồng làm chậm. Không cần kiểm tra mặt đất.
    /// </summary>
    public class FlyingShadow : EnemyBase
    {
        #region Serialized Fields

        [Header("--- Cài đặt Bay ---")]
        [Tooltip("Biên độ sóng sin (độ cao dao động)")]
        [SerializeField] private float waveAmplitude = 1.5f;

        [Tooltip("Tần số sóng sin (tốc độ dao động)")]
        [SerializeField] private float waveFrequency = 2f;

        [Tooltip("Tốc độ bay ngang")]
        [SerializeField] private float flySpeed = 3f;

        [Tooltip("Độ cao bay mặc định so với mặt đất")]
        [SerializeField] private float defaultFlyHeight = 4f;

        [Header("--- Tấn công bổ nhào ---")]
        [Tooltip("Tốc độ bổ nhào xuống")]
        [SerializeField] private float diveSpeed = 12f;

        [Tooltip("Khoảng cách kích hoạt bổ nhào")]
        [SerializeField] private float diveRange = 4f;

        [Tooltip("Thời gian hồi phục sau bổ nhào (giây)")]
        [SerializeField] private float diveRecoveryTime = 1.5f;

        [Tooltip("Thời gian bay lên lại sau bổ nhào (giây)")]
        [SerializeField] private float riseTime = 1f;

        [Header("--- Ảnh hưởng ánh sáng ---")]
        [Tooltip("Hệ số giảm tốc khi bị đèn lồng chiếu")]
        [SerializeField, Range(0f, 1f)] private float lanternSlowFactor = 0.4f;

        [Tooltip("Phạm vi ảnh hưởng của đèn lồng")]
        [SerializeField, Min(0f)] private float lanternAffectRange = 6f;

        #endregion

        #region Private Fields

        /// <summary>Bộ đếm thời gian cho sóng sin.</summary>
        private float waveTimer;

        /// <summary>Vị trí gốc Y để tính sóng sin.</summary>
        private float baseYPosition;

        /// <summary>Đang thực hiện bổ nhào.</summary>
        private bool isDiving;

        /// <summary>Đang hồi phục sau bổ nhào.</summary>
        private bool isRecovering;

        /// <summary>Hệ số tốc độ hiện tại (bị ảnh hưởng bởi đèn lồng).</summary>
        private float currentSpeedMultiplier = 1f;

        /// <summary>Hướng bay hiện tại.</summary>
        private float flyDirection = 1f;

        /// <summary>Vị trí mục tiêu bổ nhào.</summary>
        private Vector2 diveTarget;

        #endregion

        #region Unity Lifecycle

        protected override void Awake()
        {
            base.Awake();

            // Cấu hình Rigidbody2D cho enemy bay
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
        }

        protected override void Start()
        {
            baseYPosition = transform.position.y;

            // Gọi base nhưng skip ground detection setup
            InitializeEnemy();
            FindPlayer();
        }

        protected override void Update()
        {
            if (!IsAlive) return;

            UpdateTimers();
            UpdateLanternEffect();
            UpdateFlyingStateMachine();
            UpdateAnimator();
        }

        protected override void FixedUpdate()
        {
            // Không cần kiểm tra mặt đất cho enemy bay
        }

        #endregion

        #region Flying State Machine

        /// <summary>
        /// State machine riêng cho enemy bay - thay thế UpdateStateMachine của base.
        /// </summary>
        private void UpdateFlyingStateMachine()
        {
            if (!canAct || isDiving || isRecovering) return;

            switch (currentState)
            {
                case EnemyState.Idle:
                    HandleFlyingIdle();
                    break;
                case EnemyState.Patrol:
                    HandleFlyingPatrol();
                    break;
                case EnemyState.Chase:
                    HandleFlyingChase();
                    break;
                case EnemyState.Attack:
                    HandleDiveAttack();
                    break;
                case EnemyState.Hurt:
                    break;
                case EnemyState.Dead:
                    break;
            }
        }

        /// <summary>
        /// Bay lơ lửng tại chỗ theo sóng sin.
        /// </summary>
        private void HandleFlyingIdle()
        {
            ApplySineWaveMovement(0f);

            if (DetectPlayer())
            {
                ChangeState(EnemyState.Chase);
            }
        }

        /// <summary>
        /// Bay tuần tra theo đường sóng sin.
        /// </summary>
        private void HandleFlyingPatrol()
        {
            if (DetectPlayer())
            {
                ChangeState(EnemyState.Chase);
                return;
            }

            // Bay theo waypoints hoặc qua lại
            if (patrolWaypoints != null && patrolWaypoints.Length > 0)
            {
                FlyTowardsWaypoint();
            }
            else
            {
                FlyBackAndForth();
            }

            ApplySineWaveMovement(flyDirection);
        }

        /// <summary>
        /// Đuổi theo người chơi từ trên cao.
        /// </summary>
        private void HandleFlyingChase()
        {
            if (playerTransform == null)
            {
                ChangeState(EnemyState.Patrol);
                return;
            }

            float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

            // Mất dấu
            if (distanceToPlayer > GetDetectionRange() * 1.5f)
            {
                ChangeState(EnemyState.Patrol);
                return;
            }

            // Trong phạm vi bổ nhào
            if (distanceToPlayer <= diveRange && attackCooldownTimer <= 0f &&
                transform.position.y > playerTransform.position.y)
            {
                ChangeState(EnemyState.Attack);
                return;
            }

            // Bay theo người chơi (giữ trên cao)
            float directionX = Mathf.Sign(playerTransform.position.x - transform.position.x);
            float targetY = playerTransform.position.y + defaultFlyHeight;

            Vector2 moveDir = new Vector2(
                directionX * GetChaseSpeed() * currentSpeedMultiplier,
                (targetY - transform.position.y) * 2f
            );

            rb.linearVelocity = moveDir;
            FlipSprite(directionX);
        }

        /// <summary>
        /// Kích hoạt tấn công bổ nhào xuống người chơi.
        /// </summary>
        private void HandleDiveAttack()
        {
            if (playerTransform == null)
            {
                ChangeState(EnemyState.Chase);
                return;
            }

            diveTarget = playerTransform.position;
            StartCoroutine(DiveAttackRoutine());
        }

        #endregion

        #region Flying Movement

        /// <summary>
        /// Áp dụng chuyển động sóng sin cho trục Y.
        /// </summary>
        /// <param name="horizontalDirection">Hướng di chuyển ngang.</param>
        private void ApplySineWaveMovement(float horizontalDirection)
        {
            waveTimer += Time.deltaTime * waveFrequency * currentSpeedMultiplier;

            float sineOffset = Mathf.Sin(waveTimer) * waveAmplitude;
            float targetY = baseYPosition + sineOffset;

            float velocityX = horizontalDirection * flySpeed * currentSpeedMultiplier;
            float velocityY = (targetY - transform.position.y) * 3f;

            rb.linearVelocity = new Vector2(velocityX, velocityY);

            if (!Mathf.Approximately(horizontalDirection, 0f))
            {
                FlipSprite(horizontalDirection);
            }
        }

        /// <summary>
        /// Bay tới waypoint hiện tại.
        /// </summary>
        private void FlyTowardsWaypoint()
        {
            if (patrolWaypoints == null || patrolWaypoints.Length == 0) return;

            Transform target = patrolWaypoints[currentWaypointIndex];
            if (target == null) return;

            float distance = Vector2.Distance(transform.position, target.position);

            if (distance <= waypointReachDistance)
            {
                currentWaypointIndex = (currentWaypointIndex + 1) % patrolWaypoints.Length;
                return;
            }

            flyDirection = Mathf.Sign(target.position.x - transform.position.x);

            // Cập nhật baseY theo waypoint
            baseYPosition = Mathf.MoveTowards(baseYPosition, target.position.y, Time.deltaTime * flySpeed);
        }

        /// <summary>
        /// Bay qua lại khi không có waypoint.
        /// </summary>
        private void FlyBackAndForth()
        {
            // Đổi hướng khi phát hiện tường (dùng raycast ngang)
            RaycastHit2D hit = Physics2D.Raycast(
                transform.position, Vector2.right * flyDirection, 2f, groundLayer);

            if (hit.collider != null)
            {
                flyDirection *= -1f;
            }
        }

        #endregion

        #region Lantern Effect

        /// <summary>
        /// Cập nhật hiệu ứng bị đèn lồng làm chậm.
        /// </summary>
        private void UpdateLanternEffect()
        {
            GameObject lantern = GameObject.FindGameObjectWithTag("Lantern");
            if (lantern == null)
            {
                currentSpeedMultiplier = 1f;
                return;
            }

            float distance = Vector2.Distance(transform.position, lantern.transform.position);

            if (distance <= lanternAffectRange)
            {
                float influence = 1f - (distance / lanternAffectRange);
                currentSpeedMultiplier = Mathf.Lerp(1f, lanternSlowFactor, influence);

                // Hiệu ứng visual: tối hơn khi bị ảnh hưởng
                if (spriteRenderer != null)
                {
                    float brightness = Mathf.Lerp(1f, 0.5f, influence);
                    spriteRenderer.color = new Color(brightness, brightness, brightness, spriteRenderer.color.a);
                }
            }
            else
            {
                currentSpeedMultiplier = 1f;

                if (spriteRenderer != null)
                {
                    Color c = spriteRenderer.color;
                    spriteRenderer.color = new Color(
                        Mathf.MoveTowards(c.r, 1f, Time.deltaTime * 2f),
                        Mathf.MoveTowards(c.g, 1f, Time.deltaTime * 2f),
                        Mathf.MoveTowards(c.b, 1f, Time.deltaTime * 2f),
                        c.a);
                }
            }
        }

        #endregion

        #region Coroutines

        /// <summary>
        /// Coroutine tấn công bổ nhào: lao xuống → gây sát thương → bay lên lại.
        /// </summary>
        private IEnumerator DiveAttackRoutine()
        {
            isDiving = true;

            // Tạm dừng trước khi bổ nhào (telegraph)
            rb.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(0.3f);

            // Bổ nhào xuống mục tiêu
            float diveDuration = 0f;
            float maxDiveDuration = 2f;

            while (diveDuration < maxDiveDuration)
            {
                Vector2 diveDirection = (diveTarget - (Vector2)transform.position).normalized;
                rb.linearVelocity = diveDirection * diveSpeed * currentSpeedMultiplier;

                // Kiểm tra va chạm player
                if (playerTransform != null)
                {
                    float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
                    if (distToPlayer <= GetAttackRange())
                    {
                        PerformAttack();
                        break;
                    }
                }

                // Kiểm tra chạm đất/tường
                RaycastHit2D groundHit = Physics2D.Raycast(
                    transform.position, Vector2.down, 0.3f, groundLayer);
                if (groundHit.collider != null)
                {
                    break;
                }

                diveDuration += Time.deltaTime;
                yield return null;
            }

            // Hồi phục - bay lên lại
            isDiving = false;
            isRecovering = true;
            attackCooldownTimer = GetAttackCooldown();

            yield return StartCoroutine(RiseAfterDive());

            isRecovering = false;
            ChangeState(EnemyState.Chase);
        }

        /// <summary>
        /// Bay lên lại độ cao mặc định sau khi bổ nhào.
        /// </summary>
        private IEnumerator RiseAfterDive()
        {
            float targetY = baseYPosition;
            float elapsed = 0f;
            float startY = transform.position.y;

            while (elapsed < riseTime)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / riseTime;
                t = t * t * (3f - 2f * t); // Smoothstep

                float newY = Mathf.Lerp(startY, targetY, t);
                rb.linearVelocity = new Vector2(0f, (newY - transform.position.y) / Time.deltaTime);

                yield return null;
            }

            rb.linearVelocity = Vector2.zero;
        }

        /// <summary>
        /// Override DeathRoutine - enemy bay rơi xuống khi chết.
        /// </summary>
        protected override IEnumerator DeathRoutine()
        {
            // Bật lại gravity để rơi tự nhiên
            rb.gravityScale = 2f;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.3f, 0f);

            // Xoay khi rơi
            float rotateSpeed = 360f;
            float fadeDuration = 2f;
            float elapsed = 0f;

            if (spriteRenderer != null)
            {
                Color startColor = spriteRenderer.color;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;

                    // Xoay
                    transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);

                    // Mờ dần
                    float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                    spriteRenderer.color = new Color(startColor.r, startColor.g, startColor.b, alpha);

                    yield return null;
                }
            }
            else
            {
                yield return new WaitForSeconds(fadeDuration);
            }

            Destroy(gameObject);
        }

        #endregion

        #region Detection Overrides

        /// <summary>
        /// Override phát hiện player - enemy bay kiểm tra 360 độ.
        /// </summary>
        protected override bool DetectPlayer()
        {
            if (playerTransform == null) return false;

            float distance = Vector2.Distance(transform.position, playerTransform.position);
            return distance <= GetDetectionRange();
        }

        #endregion

        #region Gizmos

        protected override void OnDrawGizmosSelected()
        {
            // Phạm vi phát hiện
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, enemyData != null ? enemyData.DetectionRange : 8f);

            // Phạm vi bổ nhào
            Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, diveRange);

            // Phạm vi đèn lồng ảnh hưởng
            Gizmos.color = new Color(1f, 1f, 0f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, lanternAffectRange);

            // Đường sóng sin minh hoạ
            Gizmos.color = Color.cyan;
            Vector3 prevPos = transform.position;
            for (int i = 1; i <= 30; i++)
            {
                float t = i * 0.2f;
                float x = transform.position.x + t * flyDirection;
                float y = transform.position.y + Mathf.Sin(waveTimer + t * waveFrequency) * waveAmplitude;
                Vector3 nextPos = new Vector3(x, y, 0f);
                Gizmos.DrawLine(prevPos, nextPos);
                prevPos = nextPos;
            }

            // Patrol waypoints
            if (patrolWaypoints != null)
            {
                Gizmos.color = Color.blue;
                foreach (var wp in patrolWaypoints)
                {
                    if (wp != null)
                        Gizmos.DrawSphere(wp.position, 0.2f);
                }
            }
        }

        #endregion
    }
}
