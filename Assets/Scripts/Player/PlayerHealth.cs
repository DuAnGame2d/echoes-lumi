using System;
using System.Collections;
using UnityEngine;

namespace EchoesOfTheForgotten.Player
{
    /// <summary>
    /// Hệ thống máu và sát thương cho nhân vật Lumi.
    /// Hỗ trợ nhận sát thương với khung bất tử, hồi máu, chết,
    /// và phản hồi hình ảnh (nhấp nháy sprite khi bị đánh).
    /// </summary>
    public class PlayerHealth : MonoBehaviour, EchoesOfTheForgotten.Interfaces.IDamageable
    {
        #region Serialized Fields

        [Header("=== MÁU ===")]
        [SerializeField, Tooltip("Máu tối đa")]
        private int _maxHP = 5;

        [SerializeField, Tooltip("Máu hiện tại khi bắt đầu")]
        private int _startingHP = 5;

        [Header("=== BẤT TỬ ===")]
        [SerializeField, Tooltip("Thời gian bất tử sau khi nhận sát thương (giây)")]
        private float _invincibilityDuration = 1.5f;

        [SerializeField, Tooltip("Tần suất nhấp nháy khi bất tử (giây)")]
        private float _flashInterval = 0.1f;

        [Header("=== PHẢN HỒI HÌNH ẢNH ===")]
        [SerializeField, Tooltip("SpriteRenderer để nhấp nháy")]
        private SpriteRenderer _spriteRenderer;

        [SerializeField, Tooltip("Màu nhấp nháy khi nhận sát thương")]
        private Color _damageFlashColor = Color.red;

        [SerializeField, Tooltip("Lực đẩy lùi khi nhận sát thương")]
        private float _knockbackForce = 5f;

        [Header("=== ÂM THANH ===")]
        [SerializeField, Tooltip("AudioSource cho hiệu ứng âm thanh")]
        private AudioSource _audioSource;

        [SerializeField, Tooltip("Âm thanh khi nhận sát thương")]
        private AudioClip _hurtSound;

        [SerializeField, Tooltip("Âm thanh khi chết")]
        private AudioClip _deathSound;

        [SerializeField, Tooltip("Âm thanh khi hồi máu")]
        private AudioClip _healSound;

        #endregion

        #region Events

        /// <summary>
        /// Sự kiện khi máu thay đổi. Tham số: (currentHP, maxHP).
        /// </summary>
        public event Action<int, int> OnHealthChanged;

        /// <summary>
        /// Sự kiện khi nhận sát thương. Tham số: damageAmount.
        /// </summary>
        public event Action<int> OnDamageTaken;

        /// <summary>
        /// Sự kiện khi hồi máu. Tham số: healAmount.
        /// </summary>
        public event Action<int> OnHealed;

        /// <summary>
        /// Sự kiện khi nhân vật chết.
        /// </summary>
        public event Action OnDeath;

        /// <summary>
        /// Sự kiện khi nhân vật được hồi sinh.
        /// </summary>
        public event Action OnRevived;

        /// <summary>
        /// Sự kiện khi bắt đầu/kết thúc bất tử. Tham số: isInvincible.
        /// </summary>
        public event Action<bool> OnInvincibilityChanged;

        #endregion

        #region Public Properties

        /// <summary>Máu hiện tại.</summary>
        public int CurrentHP { get; private set; }

        /// <summary>Máu tối đa.</summary>
        public int MaxHP => _maxHP;

        /// <summary>Tỷ lệ máu hiện tại (0-1).</summary>
        public float HealthPercent => (float)CurrentHP / _maxHP;

        /// <summary>Nhân vật còn sống không.</summary>
        public bool IsAlive => CurrentHP > 0;

        /// <summary>Nhân vật đang bất tử không.</summary>
        public bool IsInvincible { get; private set; }

        /// <summary>Máu đã đầy chưa.</summary>
        public bool IsFullHealth => CurrentHP >= _maxHP;

        public float CurrentHealth => CurrentHP;
        public float MaxHealth => _maxHP;
        private float _pendingDamage;

        void EchoesOfTheForgotten.Interfaces.IDamageable.TakeDamage(float damage, GameObject source)
        {
            if (!IsAlive || IsInvincible || damage <= 0f || float.IsNaN(damage) || float.IsInfinity(damage)) return;
            _pendingDamage += damage;
            int wholeDamage = Mathf.FloorToInt(_pendingDamage);
            if (wholeDamage == 0) return;
            _pendingDamage -= wholeDamage;
            TakeDamage(wholeDamage, source != null ? (Vector2?)source.transform.position : null);
        }

        void EchoesOfTheForgotten.Interfaces.IDamageable.Heal(float amount)
        {
            if (amount > 0f && !float.IsNaN(amount) && !float.IsInfinity(amount))
                Heal(Mathf.FloorToInt(amount));
        }

        void EchoesOfTheForgotten.Interfaces.IDamageable.Die()
        {
            if (!IsAlive) return;
            CurrentHP = 0;
            OnHealthChanged?.Invoke(CurrentHP, _maxHP);
            Die();
        }

        #endregion

        #region Private Fields

        private Rigidbody2D _rb;
        private Coroutine _invincibilityCoroutine;
        private Color _originalColor;
        private bool _isDead;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();

            if (_spriteRenderer == null)
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (_spriteRenderer != null)
                _originalColor = _spriteRenderer.color;

            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();
        }

        private void Start()
        {
            CurrentHP = Mathf.Clamp(_startingHP, 1, _maxHP);
            OnHealthChanged?.Invoke(CurrentHP, _maxHP);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Nhận sát thương từ một nguồn.
        /// </summary>
        /// <param name="damage">Lượng sát thương.</param>
        /// <param name="damageSource">Vị trí nguồn sát thương (để tính knockback).</param>
        public void TakeDamage(int damage, Vector2? damageSource = null)
        {
            if (!IsAlive || IsInvincible || damage <= 0) return;

            CurrentHP = Mathf.Max(0, CurrentHP - damage);
            OnDamageTaken?.Invoke(damage);
            OnHealthChanged?.Invoke(CurrentHP, _maxHP);

            PlaySound(_hurtSound);

            // Knockback
            if (damageSource.HasValue && _rb != null)
            {
                Vector2 knockbackDir = ((Vector2)transform.position - damageSource.Value).normalized;
                knockbackDir.y = Mathf.Max(knockbackDir.y, 0.3f); // Đẩy lên một chút
                _rb.linearVelocity = Vector2.zero;
                _rb.AddForce(knockbackDir * _knockbackForce, ForceMode2D.Impulse);
            }

            if (CurrentHP <= 0)
            {
                Die();
            }
            else
            {
                StartInvincibility();
            }
        }

        /// <summary>
        /// Hồi máu cho nhân vật.
        /// </summary>
        /// <param name="amount">Lượng máu hồi.</param>
        public void Heal(int amount)
        {
            if (!IsAlive || amount <= 0 || IsFullHealth) return;

            int previousHP = CurrentHP;
            CurrentHP = Mathf.Min(CurrentHP + amount, _maxHP);
            int actualHeal = CurrentHP - previousHP;

            if (actualHeal > 0)
            {
                OnHealed?.Invoke(actualHeal);
                OnHealthChanged?.Invoke(CurrentHP, _maxHP);
                PlaySound(_healSound);
            }
        }

        /// <summary>
        /// Khôi phục lượng HP đã lưu khi vào màn.
        /// </summary>
        public void RestoreSavedHP(int hp)
        {
            CurrentHP = Mathf.Clamp(hp, 1, _maxHP);
            OnHealthChanged?.Invoke(CurrentHP, _maxHP);
        }

        public void FullHeal()
        {
            Heal(_maxHP - CurrentHP);
        }

        /// <summary>
        /// Hồi sinh nhân vật tại vị trí chỉ định.
        /// </summary>
        /// <param name="respawnPosition">Vị trí hồi sinh.</param>
        /// <param name="hpAmount">Lượng máu khi hồi sinh (mặc định = max).</param>
        public void Revive(Vector2 respawnPosition, int hpAmount = -1)
        {
            if (IsAlive) return;

            _isDead = false;
            _pendingDamage = 0f;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            transform.position = respawnPosition;
            CurrentHP = (hpAmount > 0) ? Mathf.Min(hpAmount, _maxHP) : _maxHP;

            // Đặt lại trạng thái hình ảnh
            if (_spriteRenderer != null)
            {
                _spriteRenderer.enabled = true;
                _spriteRenderer.color = _originalColor;
            }

            gameObject.SetActive(true);

            OnHealthChanged?.Invoke(CurrentHP, _maxHP);
            OnRevived?.Invoke();

            StartInvincibility();
        }

        /// <summary>
        /// Tăng máu tối đa vĩnh viễn.
        /// </summary>
        /// <param name="amount">Lượng máu tối đa thêm.</param>
        /// <param name="healToFull">Có hồi đầy máu sau khi tăng không.</param>
        public void IncreaseMaxHP(int amount, bool healToFull = true)
        {
            _maxHP += amount;
            if (healToFull) CurrentHP = _maxHP;
            OnHealthChanged?.Invoke(CurrentHP, _maxHP);
        }

        /// <summary>
        /// Bật/tắt trạng thái bất tử thủ công.
        /// </summary>
        public void SetInvincible(bool invincible)
        {
            if (invincible && !IsInvincible)
            {
                IsInvincible = true;
                OnInvincibilityChanged?.Invoke(true);
            }
            else if (!invincible && IsInvincible)
            {
                IsInvincible = false;
                if (_spriteRenderer != null)
                    _spriteRenderer.color = _originalColor;
                OnInvincibilityChanged?.Invoke(false);
            }
        }

        #endregion

        #region Private Methods

        private void Die()
        {
            _isDead = true;
            PlaySound(_deathSound);

            // Dừng bất tử nếu đang chạy
            if (_invincibilityCoroutine != null)
            {
                StopCoroutine(_invincibilityCoroutine);
                _invincibilityCoroutine = null;
                IsInvincible = false;
            }

            OnDeath?.Invoke();
        }

        private void StartInvincibility()
        {
            if (_invincibilityCoroutine != null)
                StopCoroutine(_invincibilityCoroutine);

            _invincibilityCoroutine = StartCoroutine(InvincibilityCoroutine());
        }

        private IEnumerator InvincibilityCoroutine()
        {
            IsInvincible = true;
            OnInvincibilityChanged?.Invoke(true);

            float elapsed = 0f;
            bool flashOn = false;

            while (elapsed < _invincibilityDuration)
            {
                if (_spriteRenderer != null)
                {
                    flashOn = !flashOn;
                    _spriteRenderer.color = flashOn ? _damageFlashColor : _originalColor;
                }

                yield return new WaitForSeconds(_flashInterval);
                elapsed += _flashInterval;
            }

            // Khôi phục màu gốc
            if (_spriteRenderer != null)
                _spriteRenderer.color = _originalColor;

            IsInvincible = false;
            OnInvincibilityChanged?.Invoke(false);
            _invincibilityCoroutine = null;
        }

        private void PlaySound(AudioClip clip)
        {
            if (_audioSource != null && clip != null)
            {
                _audioSource.PlayOneShot(clip);
            }
        }

        #endregion
    }
}
