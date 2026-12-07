using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EchoesOfTheForgotten.Interfaces;

namespace EchoesOfTheForgotten.Enemy
{
    /// <summary>
    /// Dữ liệu một pattern tấn công của boss.
    /// </summary>
    [Serializable]
    public class BossAttackPattern
    {
        [Tooltip("Tên pattern tấn công")]
        public string patternName;

        [Tooltip("Sát thương mỗi đòn trong pattern")]
        public float damage = 15f;

        [Tooltip("Thời gian hồi chiêu (giây)")]
        public float cooldown = 3f;

        [Tooltip("Phạm vi tấn công")]
        public float range = 3f;

        [Tooltip("Thời gian telegraph trước khi tấn công (giây)")]
        public float telegraphDuration = 0.5f;

        [Tooltip("Trọng số chọn pattern (cao hơn = hay được chọn hơn)")]
        [Min(1)] public int weight = 1;

        [Tooltip("Phase tối thiểu để sử dụng pattern này")]
        [Min(1)] public int minPhase = 1;

        [HideInInspector]
        public float currentCooldown;
    }

    /// <summary>
    /// Dữ liệu một phase của boss.
    /// </summary>
    [Serializable]
    public class BossPhase
    {
        [Tooltip("Tên phase")]
        public string phaseName;

        [Tooltip("Ngưỡng máu để chuyển sang phase này (% HP còn lại)")]
        [Range(0f, 1f)] public float healthThreshold = 1f;

        [Tooltip("Tốc độ di chuyển trong phase này")]
        public float moveSpeedMultiplier = 1f;

        [Tooltip("Hệ số sát thương trong phase này")]
        public float damageMultiplier = 1f;

        [Tooltip("Hệ số tốc độ tấn công (cooldown giảm)")]
        public float attackSpeedMultiplier = 1f;
    }

    /// <summary>
    /// Lớp cơ sở cho tất cả boss trong game.
    /// Hỗ trợ: nhiều phase, thanh máu, danh sách attack pattern,
    /// chuyển phase, chuỗi intro/death cinematic.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class BossBase : MonoBehaviour, IDamageable
    {
        #region Serialized Fields

        [Header("--- Thông số Boss ---")]
        [Tooltip("Tên hiển thị của boss")]
        [SerializeField] protected string bossName = "Boss";

        [Tooltip("Máu tối đa")]
        [SerializeField, Min(1f)] protected float maxHealth = 500f;

        [Tooltip("Tốc độ di chuyển cơ bản")]
        [SerializeField, Min(0f)] protected float baseMoveSpeed = 2f;

        [Header("--- Phase ---")]
        [Tooltip("Danh sách các phase của boss (theo thứ tự)")]
        [SerializeField] protected List<BossPhase> phases = new List<BossPhase>();

        [Header("--- Attack Patterns ---")]
        [Tooltip("Danh sách các pattern tấn công")]
        [SerializeField] protected List<BossAttackPattern> attackPatterns = new List<BossAttackPattern>();

        [Header("--- Tham chiếu UI ---")]
        [Tooltip("Canvas chứa thanh máu boss")]
        [SerializeField] protected GameObject healthBarCanvas;

        [Tooltip("Image fill cho thanh máu")]
        [SerializeField] protected UnityEngine.UI.Image healthBarFill;

        [Tooltip("Text hiển thị tên boss")]
        [SerializeField] protected TMPro.TextMeshProUGUI bossNameText;

        [Header("--- Cài đặt ---")]
        [Tooltip("Layer của người chơi")]
        [SerializeField] protected LayerMask playerLayer;

        [Tooltip("Phạm vi kích hoạt boss fight")]
        [SerializeField] protected float activationRange = 10f;

        [Tooltip("Boss có tự kích hoạt khi player đến gần không")]
        [SerializeField] protected bool autoActivate = true;

        #endregion

        #region Protected Fields

        /// <summary>Rigidbody2D component.</summary>
        protected Rigidbody2D rb;

        /// <summary>SpriteRenderer component.</summary>
        protected SpriteRenderer spriteRenderer;

        /// <summary>Animator component.</summary>
        protected Animator animator;

        /// <summary>Transform người chơi.</summary>
        protected Transform playerTransform;

        /// <summary>Máu hiện tại.</summary>
        protected float currentHealth;

        /// <summary>Phase hiện tại (0-indexed).</summary>
        protected int currentPhaseIndex;

        /// <summary>Boss fight đã bắt đầu chưa.</summary>
        protected bool isFightActive;

        /// <summary>Đang chuyển phase.</summary>
        protected bool isTransitioningPhase;

        /// <summary>Đang thực hiện tấn công.</summary>
        protected bool isAttacking;

        /// <summary>Đang trong intro sequence.</summary>
        protected bool isInIntro;

        /// <summary>Boss đã chết.</summary>
        protected bool isDead;

        /// <summary>Hướng nhìn (1 = phải, -1 = trái).</summary>
        protected int facingDirection = 1;

        // Animator hashes
        protected static readonly int AnimPhase = Animator.StringToHash("Phase");
        protected static readonly int AnimAttack = Animator.StringToHash("Attack");
        protected static readonly int AnimHurt = Animator.StringToHash("Hurt");
        protected static readonly int AnimDead = Animator.StringToHash("Dead");
        protected static readonly int AnimIntro = Animator.StringToHash("Intro");
        protected static readonly int AnimTransition = Animator.StringToHash("PhaseTransition");

        #endregion

        #region IDamageable Implementation

        /// <summary>Máu hiện tại.</summary>
        public float CurrentHealth => currentHealth;

        /// <summary>Máu tối đa.</summary>
        public float MaxHealth => maxHealth;

        /// <summary>Boss còn sống.</summary>
        public bool IsAlive => currentHealth > 0f;

        #endregion

        #region Events

        /// <summary>Sự kiện khi máu thay đổi. Params: (currentHP, maxHP).</summary>
        public event Action<float, float> OnHealthChanged;

        /// <summary>Sự kiện khi chuyển phase. Params: (oldPhase, newPhase).</summary>
        public event Action<int, int> OnPhaseChanged;

        /// <summary>Sự kiện khi boss chết.</summary>
        public event Action OnBossDeath;

        /// <summary>Sự kiện khi boss fight bắt đầu.</summary>
        public event Action OnFightStarted;

        /// <summary>Sự kiện khi boss fight kết thúc.</summary>
        public event Action OnFightEnded;

        #endregion

        #region Properties

        /// <summary>Phase hiện tại (0-indexed).</summary>
        public int CurrentPhaseIndex => currentPhaseIndex;

        /// <summary>Dữ liệu phase hiện tại.</summary>
        public BossPhase CurrentPhase =>
            phases != null && currentPhaseIndex < phases.Count ? phases[currentPhaseIndex] : null;

        /// <summary>Tỷ lệ máu còn lại (0-1).</summary>
        public float HealthRatio => maxHealth > 0f ? currentHealth / maxHealth : 0f;

        /// <summary>Boss fight đang active.</summary>
        public bool IsFightActive => isFightActive;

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
            currentHealth = maxHealth;
            currentPhaseIndex = 0;

            // Ẩn thanh máu ban đầu
            if (healthBarCanvas != null)
            {
                healthBarCanvas.SetActive(false);
            }

            FindPlayer();
            InitializeAttackPatterns();
        }

        protected virtual void Update()
        {
            if (isDead) return;

            if (!isFightActive)
            {
                CheckActivation();
                return;
            }

            if (isInIntro || isTransitioningPhase) return;

            UpdateAttackCooldowns();
            UpdateBossBehavior();
            UpdateHealthBar();
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Tìm Transform người chơi.
        /// </summary>
        protected virtual void FindPlayer()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTransform = player.transform;
            }
        }

        /// <summary>
        /// Khởi tạo cooldown cho tất cả attack patterns.
        /// </summary>
        protected virtual void InitializeAttackPatterns()
        {
            foreach (var pattern in attackPatterns)
            {
                pattern.currentCooldown = 0f;
            }
        }

        #endregion

        #region Activation

        /// <summary>
        /// Kiểm tra xem người chơi có trong phạm vi kích hoạt không.
        /// </summary>
        protected virtual void CheckActivation()
        {
            if (!autoActivate || playerTransform == null) return;

            float distance = Vector2.Distance(transform.position, playerTransform.position);
            if (distance <= activationRange)
            {
                StartBossFight();
            }
        }

        /// <summary>
        /// Bắt đầu boss fight. Có thể gọi từ bên ngoài (trigger, cutscene).
        /// </summary>
        public virtual void StartBossFight()
        {
            if (isFightActive) return;

            isFightActive = true;
            StartCoroutine(IntroSequence());
        }

        #endregion

        #region Intro & Death Sequences

        /// <summary>
        /// Chuỗi intro khi boss fight bắt đầu.
        /// Override để tuỳ chỉnh cinematic intro.
        /// </summary>
        protected virtual IEnumerator IntroSequence()
        {
            isInIntro = true;

            // Hiện thanh máu với animation
            if (healthBarCanvas != null)
            {
                healthBarCanvas.SetActive(true);
            }

            if (bossNameText != null)
            {
                bossNameText.text = bossName;
            }

            // Animation intro
            if (animator != null)
            {
                animator.SetTrigger(AnimIntro);
            }

            // Chờ intro hoàn tất
            yield return new WaitForSeconds(2f);

            isInIntro = false;
            OnFightStarted?.Invoke();
        }

        /// <summary>
        /// Chuỗi chết khi boss bị hạ.
        /// Override để tuỳ chỉnh cinematic death.
        /// </summary>
        protected virtual IEnumerator DeathSequence()
        {
            isDead = true;
            rb.linearVelocity = Vector2.zero;

            // Animation chết
            if (animator != null)
            {
                animator.SetTrigger(AnimDead);
            }

            // Hiệu ứng rung camera
            // Nếu có CameraShake component, gọi ở đây

            // Chờ animation chết
            yield return new WaitForSeconds(1f);

            // Nhấp nháy
            if (spriteRenderer != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    spriteRenderer.enabled = false;
                    yield return new WaitForSeconds(0.15f);
                    spriteRenderer.enabled = true;
                    yield return new WaitForSeconds(0.15f);
                }
            }

            // Mờ dần
            if (spriteRenderer != null)
            {
                float fadeDuration = 1.5f;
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

            // Ẩn thanh máu
            if (healthBarCanvas != null)
            {
                healthBarCanvas.SetActive(false);
            }

            OnFightEnded?.Invoke();
            OnBossDeath?.Invoke();

            yield return new WaitForSeconds(1f);

            Destroy(gameObject);
        }

        #endregion

        #region Phase System

        /// <summary>
        /// Kiểm tra và chuyển phase dựa trên tỷ lệ máu.
        /// </summary>
        protected virtual void CheckPhaseTransition()
        {
            if (phases == null || phases.Count == 0) return;

            for (int i = phases.Count - 1; i > currentPhaseIndex; i--)
            {
                if (HealthRatio <= phases[i].healthThreshold)
                {
                    TransitionToPhase(i);
                    return;
                }
            }
        }

        /// <summary>
        /// Chuyển sang phase mới.
        /// </summary>
        /// <param name="newPhaseIndex">Index phase mới.</param>
        protected virtual void TransitionToPhase(int newPhaseIndex)
        {
            if (newPhaseIndex == currentPhaseIndex || isTransitioningPhase) return;

            StartCoroutine(PhaseTransitionRoutine(newPhaseIndex));
        }

        /// <summary>
        /// Coroutine xử lý chuyển phase (có thể thêm hiệu ứng, tạm dừng tấn công).
        /// </summary>
        protected virtual IEnumerator PhaseTransitionRoutine(int newPhaseIndex)
        {
            isTransitioningPhase = true;
            int oldPhase = currentPhaseIndex;

            // Dừng mọi hành động
            rb.linearVelocity = Vector2.zero;
            isAttacking = false;

            // Animation chuyển phase
            if (animator != null)
            {
                animator.SetTrigger(AnimTransition);
                animator.SetInteger(AnimPhase, newPhaseIndex);
            }

            // Hiệu ứng chuyển phase (VD: rung, sáng lên)
            yield return new WaitForSeconds(1.5f);

            currentPhaseIndex = newPhaseIndex;
            OnPhaseChanged?.Invoke(oldPhase, newPhaseIndex);

            // Áp dụng thông số phase mới
            ApplyPhaseModifiers();

            isTransitioningPhase = false;
        }

        /// <summary>
        /// Áp dụng các modifier từ phase hiện tại.
        /// Override để thêm logic tuỳ chỉnh.
        /// </summary>
        protected virtual void ApplyPhaseModifiers()
        {
            // Subclass override để thêm hiệu ứng cụ thể cho từng phase
        }

        #endregion

        #region Combat

        /// <summary>
        /// Nhận sát thương.
        /// </summary>
        public virtual void TakeDamage(float damage, GameObject source = null)
        {
            if (!IsAlive || !isFightActive || isInIntro) return;

            currentHealth = Mathf.Max(0f, currentHealth - damage);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (animator != null)
            {
                animator.SetTrigger(AnimHurt);
            }

            if (currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                CheckPhaseTransition();
            }
        }

        /// <summary>
        /// Hồi máu.
        /// </summary>
        public virtual void Heal(float amount)
        {
            if (!IsAlive) return;

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        /// <summary>
        /// Boss chết.
        /// </summary>
        public virtual void Die()
        {
            StartCoroutine(DeathSequence());
        }

        /// <summary>
        /// Cập nhật cooldown cho tất cả attack patterns.
        /// </summary>
        protected virtual void UpdateAttackCooldowns()
        {
            BossPhase phase = CurrentPhase;
            float attackSpeedMul = phase != null ? phase.attackSpeedMultiplier : 1f;

            foreach (var pattern in attackPatterns)
            {
                if (pattern.currentCooldown > 0f)
                {
                    pattern.currentCooldown -= Time.deltaTime * attackSpeedMul;
                }
            }
        }

        /// <summary>
        /// Chọn attack pattern khả dụng (dựa trên cooldown, phase, trọng số).
        /// </summary>
        /// <returns>Pattern được chọn, hoặc null nếu không có pattern nào sẵn sàng.</returns>
        protected virtual BossAttackPattern SelectAttackPattern()
        {
            int currentPhaseNum = currentPhaseIndex + 1;
            List<BossAttackPattern> available = new List<BossAttackPattern>();
            int totalWeight = 0;

            foreach (var pattern in attackPatterns)
            {
                if (pattern.currentCooldown <= 0f && pattern.minPhase <= currentPhaseNum)
                {
                    // Kiểm tra phạm vi
                    if (playerTransform != null)
                    {
                        float dist = Vector2.Distance(transform.position, playerTransform.position);
                        if (dist <= pattern.range)
                        {
                            available.Add(pattern);
                            totalWeight += pattern.weight;
                        }
                    }
                }
            }

            if (available.Count == 0) return null;

            // Chọn ngẫu nhiên theo trọng số
            int roll = UnityEngine.Random.Range(0, totalWeight);
            int cumulative = 0;

            foreach (var pattern in available)
            {
                cumulative += pattern.weight;
                if (roll < cumulative)
                {
                    return pattern;
                }
            }

            return available[available.Count - 1];
        }

        /// <summary>
        /// Thực hiện attack pattern. Override trong subclass để tuỳ chỉnh.
        /// </summary>
        /// <param name="pattern">Pattern được chọn.</param>
        protected virtual IEnumerator ExecuteAttackPattern(BossAttackPattern pattern)
        {
            isAttacking = true;

            BossPhase phase = CurrentPhase;
            float damageMul = phase != null ? phase.damageMultiplier : 1f;

            // Telegraph (cảnh báo trước khi tấn công)
            yield return new WaitForSeconds(pattern.telegraphDuration);

            // Animation tấn công
            if (animator != null)
            {
                animator.SetTrigger(AnimAttack);
            }

            // Gây sát thương
            if (playerTransform != null)
            {
                float dist = Vector2.Distance(transform.position, playerTransform.position);
                if (dist <= pattern.range)
                {
                    var damageable = playerTransform.GetComponent<IDamageable>();
                    damageable?.TakeDamage(pattern.damage * damageMul, gameObject);
                }
            }

            // Set cooldown
            pattern.currentCooldown = pattern.cooldown;

            yield return new WaitForSeconds(0.5f);

            isAttacking = false;
        }

        #endregion

        #region Behavior

        /// <summary>
        /// Logic hành vi chính của boss mỗi frame.
        /// Override để tuỳ chỉnh AI boss cụ thể.
        /// </summary>
        protected virtual void UpdateBossBehavior()
        {
            if (isAttacking) return;

            if (playerTransform == null)
            {
                FindPlayer();
                return;
            }

            // Hướng về phía player
            float dirToPlayer = Mathf.Sign(playerTransform.position.x - transform.position.x);
            FlipSprite(dirToPlayer);

            // Thử tấn công
            BossAttackPattern pattern = SelectAttackPattern();
            if (pattern != null)
            {
                StartCoroutine(ExecuteAttackPattern(pattern));
                return;
            }

            // Di chuyển về phía player nếu không tấn công được
            MoveTowardsPlayer();
        }

        /// <summary>
        /// Di chuyển boss về phía người chơi.
        /// </summary>
        protected virtual void MoveTowardsPlayer()
        {
            if (playerTransform == null) return;

            BossPhase phase = CurrentPhase;
            float speedMul = phase != null ? phase.moveSpeedMultiplier : 1f;

            float direction = Mathf.Sign(playerTransform.position.x - transform.position.x);
            rb.linearVelocity = new Vector2(direction * baseMoveSpeed * speedMul, rb.linearVelocity.y);
        }

        /// <summary>
        /// Lật sprite boss theo hướng.
        /// </summary>
        protected virtual void FlipSprite(float directionX)
        {
            if (Mathf.Approximately(directionX, 0f)) return;

            int newDir = directionX > 0f ? 1 : -1;
            if (newDir != facingDirection)
            {
                facingDirection = newDir;
                Vector3 scale = transform.localScale;
                scale.x = Mathf.Abs(scale.x) * facingDirection;
                transform.localScale = scale;
            }
        }

        #endregion

        #region Health Bar

        /// <summary>
        /// Cập nhật thanh máu UI.
        /// </summary>
        protected virtual void UpdateHealthBar()
        {
            if (healthBarFill != null)
            {
                healthBarFill.fillAmount = Mathf.Lerp(
                    healthBarFill.fillAmount, HealthRatio, Time.deltaTime * 5f);
            }
        }

        #endregion

        #region Gizmos

        protected virtual void OnDrawGizmosSelected()
        {
            // Phạm vi kích hoạt
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, activationRange);

            // Phạm vi tấn công cho mỗi pattern
            if (attackPatterns != null)
            {
                Color[] patternColors = { Color.red, Color.yellow, Color.cyan, Color.green };
                for (int i = 0; i < attackPatterns.Count; i++)
                {
                    Gizmos.color = patternColors[i % patternColors.Length];
                    Gizmos.DrawWireSphere(transform.position, attackPatterns[i].range);
                }
            }
        }

        #endregion
    }
}
