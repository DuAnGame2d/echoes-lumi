using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;

namespace EchoesOfTheForgotten.Player
{
    /// <summary>
    /// Chế độ chiếu sáng của đèn lồng huyền bí.
    /// </summary>
    public enum LanternMode
    {
        /// <summary>Chiếu sáng bình thường.</summary>
        Normal,

        /// <summary>Nhìn thấy ký ức quá khứ.</summary>
        MemoryVision,

        /// <summary>Nhìn thấy linh hồn.</summary>
        SpiritSight
    }

    /// <summary>
    /// Đèn lồng huyền bí của Lumi - cơ chế cốt lõi của trò chơi.
    /// Đèn tiêu hao năng lượng theo thời gian, có thể nạp lại tại đèn linh hồn (soul lamp).
    /// Khi bật, đèn hiển thị các vật thể ẩn (tag "HiddenByDarkness").
    /// Hỗ trợ 3 chế độ: Normal, Memory Vision, Spirit Sight.
    /// </summary>
    public class PlayerLantern : MonoBehaviour, EchoesOfTheForgotten.Environment.ILanternProvider
    {
        [Header("=== INPUT ===")]
        [SerializeField] private InputActionReference _toggleLanternAction;
        [SerializeField] private InputActionReference _cycleModeAction;

        private void OnEnable()
        {
            if (_toggleLanternAction != null)
            {
                _toggleLanternAction.action.performed += OnToggleInput;
                _toggleLanternAction.action.Enable();
            }
            if (_cycleModeAction != null)
            {
                _cycleModeAction.action.performed += OnCycleInput;
                _cycleModeAction.action.Enable();
            }
        }

        private void OnToggleInput(InputAction.CallbackContext context) { if (CanUseInput()) ToggleLantern(); }
        private void OnCycleInput(InputAction.CallbackContext context) { if (CanUseInput()) CycleMode(); }
        private bool CanUseInput() => EchoesOfTheForgotten.Gameplay.GameSession.Instance == null || EchoesOfTheForgotten.Gameplay.GameSession.Instance.Playing;

        #region Serialized Fields

        [Header("=== NĂNG LƯỢNG ===")]
        [SerializeField, Tooltip("Năng lượng tối đa của đèn")]
        private float _maxEnergy = 100f;

        [SerializeField, Tooltip("Năng lượng ban đầu")]
        private float _startingEnergy = 100f;

        [SerializeField, Tooltip("Tốc độ tiêu hao năng lượng mỗi giây (chế độ Normal)")]
        private float _normalDrainRate = 2f;

        [SerializeField, Tooltip("Tốc độ tiêu hao năng lượng mỗi giây (chế độ Memory Vision)")]
        private float _memoryVisionDrainRate = 5f;

        [SerializeField, Tooltip("Tốc độ tiêu hao năng lượng mỗi giây (chế độ Spirit Sight)")]
        private float _spiritSightDrainRate = 8f;

        [SerializeField, Tooltip("Tốc độ nạp lại năng lượng mỗi giây (tại soul lamp)")]
        private float _rechargeRate = 15f;

        [SerializeField, Tooltip("Năng lượng tối thiểu để bật đèn")]
        private float _minimumEnergyToActivate = 5f;

        [Header("=== ÁNH SÁNG ===")]
        [SerializeField, Tooltip("Light2D component chính")]
        private Light2D _mainLight;

        [SerializeField, Tooltip("Bán kính ánh sáng bên trong (Normal)")]
        private float _normalInnerRadius = 1.5f;

        [SerializeField, Tooltip("Bán kính ánh sáng bên ngoài (Normal)")]
        private float _normalOuterRadius = 4f;

        [SerializeField, Tooltip("Bán kính ánh sáng bên ngoài (Memory Vision)")]
        private float _memoryOuterRadius = 6f;

        [SerializeField, Tooltip("Bán kính ánh sáng bên ngoài (Spirit Sight)")]
        private float _spiritOuterRadius = 3.5f;

        [SerializeField, Tooltip("Cường độ sáng tối đa")]
        private float _maxIntensity = 1.2f;

        [SerializeField, Tooltip("Cường độ sáng khi năng lượng thấp")]
        private float _lowEnergyIntensity = 0.4f;

        [SerializeField, Tooltip("Ngưỡng năng lượng thấp (phần trăm)")]
        private float _lowEnergyThreshold = 0.2f;

        [SerializeField, Tooltip("Tốc độ thay đổi bán kính ánh sáng")]
        private float _radiusLerpSpeed = 3f;

        [Header("=== MÀU SẮC ===")]
        [SerializeField, Tooltip("Màu đèn chế độ Normal")]
        private Color _normalColor = new Color(1f, 0.9f, 0.6f, 1f);

        [SerializeField, Tooltip("Màu đèn chế độ Memory Vision")]
        private Color _memoryVisionColor = new Color(0.5f, 0.7f, 1f, 1f);

        [SerializeField, Tooltip("Màu đèn chế độ Spirit Sight")]
        private Color _spiritSightColor = new Color(0.7f, 1f, 0.7f, 1f);

        [Header("=== PHÁT HIỆN VẬT ẨN ===")]
        [SerializeField, Tooltip("Bán kính phát hiện vật ẩn")]
        private float _revealRadius = 5f;

        [SerializeField, Tooltip("Layer của vật ẩn")]
        private LayerMask _hiddenObjectLayer;

        [SerializeField, Tooltip("Tag của vật ẩn bởi bóng tối")]
        private string _hiddenByDarknessTag = "HiddenByDarkness";

        [SerializeField, Tooltip("Tần suất kiểm tra vật ẩn (giây)")]
        private float _revealCheckInterval = 0.2f;

        [Header("=== HIỆU ỨNG ===")]
        [SerializeField, Tooltip("Biên độ nhấp nháy đèn")]
        private float _flickerAmplitude = 0.05f;

        [SerializeField, Tooltip("Tốc độ nhấp nháy")]
        private float _flickerSpeed = 8f;

        [Header("=== ÂM THANH ===")]
        [SerializeField, Tooltip("AudioSource")]
        private AudioSource _audioSource;

        [SerializeField, Tooltip("Âm thanh bật đèn")]
        private AudioClip _toggleOnSound;

        [SerializeField, Tooltip("Âm thanh tắt đèn")]
        private AudioClip _toggleOffSound;

        [SerializeField, Tooltip("Âm thanh chuyển chế độ")]
        private AudioClip _modeSwitchSound;

        [SerializeField, Tooltip("Âm thanh hết năng lượng")]
        private AudioClip _outOfEnergySound;

        #endregion

        #region Events

        /// <summary>
        /// Sự kiện khi đèn bật/tắt. Tham số: isActive.
        /// </summary>
        public event Action<bool> OnLanternToggled;

        /// <summary>
        /// Sự kiện khi năng lượng thay đổi. Tham số: (currentEnergy, maxEnergy).
        /// </summary>
        public event Action<float, float> OnEnergyChanged;

        /// <summary>
        /// Sự kiện khi đèn hết năng lượng và tự động tắt.
        /// </summary>
        public event Action OnEnergyDepleted;

        /// <summary>
        /// Sự kiện khi chuyển chế độ đèn. Tham số: newMode.
        /// </summary>
        public event Action<LanternMode> OnModeChanged;

        /// <summary>
        /// Sự kiện khi phát hiện vật ẩn. Tham số: GameObject được phát hiện.
        /// </summary>
        public event Action<GameObject> OnHiddenObjectRevealed;

        /// <summary>
        /// Sự kiện khi vật ẩn ra khỏi tầm. Tham số: GameObject bị ẩn lại.
        /// </summary>
        public event Action<GameObject> OnHiddenObjectConcealed;

        /// <summary>
        /// Sự kiện khi năng lượng xuống mức thấp.
        /// </summary>
        public event Action OnLowEnergy;

        #endregion

        #region Public Properties

        /// <summary>Đèn có đang bật không.</summary>
        public bool IsActive { get; private set; }
        public bool IsLanternActive => isActiveAndEnabled && IsActive;

        /// <summary>Năng lượng hiện tại.</summary>
        public float CurrentEnergy { get; private set; }

        /// <summary>Năng lượng tối đa.</summary>
        public float MaxEnergy => _maxEnergy;

        /// <summary>Tỷ lệ năng lượng (0-1).</summary>
        public float EnergyPercent => CurrentEnergy / _maxEnergy;

        /// <summary>Chế độ đèn hiện tại.</summary>
        public LanternMode CurrentMode { get; private set; } = LanternMode.Normal;

        /// <summary>Đèn có đang được nạp năng lượng không.</summary>
        public bool IsRecharging { get; private set; }

        /// <summary>Năng lượng có ở mức thấp không.</summary>
        public bool IsLowEnergy => EnergyPercent <= _lowEnergyThreshold;

        #endregion

        #region Private Fields

        private readonly HashSet<GameObject> _currentlyRevealedObjects = new();
        private readonly Collider2D[] _revealBuffer = new Collider2D[32];
        private float _revealCheckTimer;
        private float _targetOuterRadius;
        private float _targetIntensity;
        private bool _wasLowEnergy;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();
        }

        private void Start()
        {
            CurrentEnergy = Mathf.Clamp(_startingEnergy, 0f, _maxEnergy);

            if (_mainLight != null)
            {
                _mainLight.enabled = false;
            }

            OnEnergyChanged?.Invoke(CurrentEnergy, _maxEnergy);
        }

        private void OnDisable()
        {
            if (_toggleLanternAction != null)
                _toggleLanternAction.action.performed -= OnToggleInput;
            if (_cycleModeAction != null)
                _cycleModeAction.action.performed -= OnCycleInput;
            DeactivateLantern();
            StopRecharging();
        }

        private void Update()
        {
            if (IsActive)
            {
                DrainEnergy();
                UpdateLightVisuals();
                UpdateRevealCheck();
            }

            if (IsRecharging || !IsActive)
            {
                RechargeEnergy();
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Bật hoặc tắt đèn lồng.
        /// </summary>
        public void ToggleLantern()
        {
            if (IsActive)
            {
                DeactivateLantern();
            }
            else
            {
                ActivateLantern();
            }
        }

        /// <summary>
        /// Bật đèn lồng.
        /// </summary>
        /// <returns>True nếu bật thành công.</returns>
        public bool ActivateLantern()
        {
            if (IsActive) return true;

            if (CurrentEnergy < _minimumEnergyToActivate)
            {
                PlaySound(_outOfEnergySound);
                return false;
            }

            IsActive = true;

            if (_mainLight != null)
            {
                _mainLight.enabled = true;
                ApplyModeSettings();
            }

            PlaySound(_toggleOnSound);
            OnLanternToggled?.Invoke(true);
            return true;
        }

        /// <summary>
        /// Tắt đèn lồng.
        /// </summary>
        public void DeactivateLantern()
        {
            if (!IsActive) return;

            IsActive = false;

            if (_mainLight != null)
                _mainLight.enabled = false;

            ConcealAllRevealedObjects();
            PlaySound(_toggleOffSound);
            OnLanternToggled?.Invoke(false);
        }

        /// <summary>
        /// Chuyển chế độ đèn.
        /// </summary>
        /// <param name="mode">Chế độ mới.</param>
        public void SetMode(LanternMode mode)
        {
            if (CurrentMode == mode) return;

            CurrentMode = mode;
            _revealCheckTimer = 0f;
            ApplyModeSettings();
            PlaySound(_modeSwitchSound);
            OnModeChanged?.Invoke(mode);
        }

        /// <summary>
        /// Chuyển sang chế độ tiếp theo (xoay vòng).
        /// </summary>
        public void CycleMode()
        {
            int nextMode = ((int)CurrentMode + 1) % Enum.GetValues(typeof(LanternMode)).Length;
            SetMode((LanternMode)nextMode);
        }

        /// <summary>
        /// Bắt đầu nạp năng lượng (khi ở gần soul lamp).
        /// </summary>
        public void StartRecharging()
        {
            IsRecharging = true;
        }

        /// <summary>
        /// Ngừng nạp năng lượng.
        /// </summary>
        public void StopRecharging()
        {
            IsRecharging = false;
        }

        /// <summary>
        /// Nạp năng lượng tức thì.
        /// </summary>
        /// <param name="amount">Lượng năng lượng nạp.</param>
        public void AddEnergy(float amount)
        {
            if (amount <= 0f) return;

            CurrentEnergy = Mathf.Min(CurrentEnergy + amount, _maxEnergy);
            OnEnergyChanged?.Invoke(CurrentEnergy, _maxEnergy);
        }

        /// <summary>
        /// Nạp đầy năng lượng.
        /// </summary>
        public void FullRecharge()
        {
            CurrentEnergy = _maxEnergy;
            OnEnergyChanged?.Invoke(CurrentEnergy, _maxEnergy);
        }

        #endregion

        #region Private Methods - Energy

        private void DrainEnergy()
        {
            float drainRate = CurrentMode switch
            {
                LanternMode.Normal => _normalDrainRate,
                LanternMode.MemoryVision => _memoryVisionDrainRate,
                LanternMode.SpiritSight => _spiritSightDrainRate,
                _ => _normalDrainRate,
            };

            ConsumeEnergy(drainRate * Time.deltaTime);
        }

        public void ConsumeEnergy(float amount)
        {
            if (!IsActive || amount <= 0f) return;

            CurrentEnergy = Mathf.Max(0f, CurrentEnergy - amount);
            OnEnergyChanged?.Invoke(CurrentEnergy, _maxEnergy);

            // Cảnh báo năng lượng thấp
            if (IsLowEnergy && !_wasLowEnergy)
            {
                _wasLowEnergy = true;
                OnLowEnergy?.Invoke();
            }
            else if (!IsLowEnergy)
            {
                _wasLowEnergy = false;
            }

            // Hết năng lượng => tắt đèn
            if (CurrentEnergy <= 0f)
            {
                DeactivateLantern();
                OnEnergyDepleted?.Invoke();
            }
        }

        private void RechargeEnergy()
        {
            if (CurrentEnergy >= _maxEnergy) return;

            CurrentEnergy = Mathf.Min(CurrentEnergy + _rechargeRate * Time.deltaTime, _maxEnergy);
            OnEnergyChanged?.Invoke(CurrentEnergy, _maxEnergy);
        }

        #endregion

        #region Private Methods - Light Visuals

        private void ApplyModeSettings()
        {
            if (_mainLight == null) return;

            switch (CurrentMode)
            {
                case LanternMode.Normal:
                    _mainLight.color = _normalColor;
                    _targetOuterRadius = _normalOuterRadius;
                    break;

                case LanternMode.MemoryVision:
                    _mainLight.color = _memoryVisionColor;
                    _targetOuterRadius = _memoryOuterRadius;
                    break;

                case LanternMode.SpiritSight:
                    _mainLight.color = _spiritSightColor;
                    _targetOuterRadius = _spiritOuterRadius;
                    break;
            }
        }

        private void UpdateLightVisuals()
        {
            if (_mainLight == null) return;

            // Cường độ dựa trên năng lượng
            _targetIntensity = EnergyPercent > _lowEnergyThreshold
                ? _maxIntensity
                : Mathf.Lerp(_lowEnergyIntensity, _maxIntensity, EnergyPercent / _lowEnergyThreshold);

            // Nhấp nháy tự nhiên
            float flicker = Mathf.Sin(Time.time * _flickerSpeed) * _flickerAmplitude;
            _mainLight.intensity = _targetIntensity + flicker;

            // Lerp bán kính mượt mà
            _mainLight.pointLightInnerRadius = Mathf.Lerp(
                _mainLight.pointLightInnerRadius,
                _normalInnerRadius,
                Time.deltaTime * _radiusLerpSpeed
            );

            _mainLight.pointLightOuterRadius = Mathf.Lerp(
                _mainLight.pointLightOuterRadius,
                _targetOuterRadius,
                Time.deltaTime * _radiusLerpSpeed
            );

            // Khi năng lượng thấp, ánh sáng nhấp nháy nhiều hơn
            if (IsLowEnergy)
            {
                float intenseLowFlicker = Mathf.Sin(Time.time * _flickerSpeed * 3f) * _flickerAmplitude * 4f;
                _mainLight.intensity += intenseLowFlicker;
            }
        }

        #endregion

        #region Private Methods - Reveal Hidden Objects

        private void UpdateRevealCheck()
        {
            _revealCheckTimer -= Time.deltaTime;
            if (_revealCheckTimer > 0f) return;

            _revealCheckTimer = _revealCheckInterval;
            CheckForHiddenObjects();
        }

        private void CheckForHiddenObjects()
        {
            // Tìm tất cả collider trong tầm
            int count = Physics2D.OverlapCircle(
                transform.position, _revealRadius,
                new ContactFilter2D { useLayerMask = true, layerMask = _hiddenObjectLayer, useTriggers = Physics2D.queriesHitTriggers },
                _revealBuffer
            );

            var objectsInRange = new HashSet<GameObject>();

            // HiddenObject tắt collider khi ẩn, nên cần tìm component độc lập với physics.
            foreach (var hidden in FindObjectsByType<EchoesOfTheForgotten.Environment.HiddenObject>())
            {
                if (!hidden.isActiveAndEnabled || !hidden.CanReveal(CurrentMode)) continue;
                if ((_hiddenObjectLayer.value & (1 << hidden.gameObject.layer)) == 0) continue;
                if ((hidden.transform.position - transform.position).sqrMagnitude > _revealRadius * _revealRadius) continue;
                objectsInRange.Add(hidden.gameObject);
                if (_currentlyRevealedObjects.Add(hidden.gameObject))
                {
                    hidden.Reveal();
                    OnHiddenObjectRevealed?.Invoke(hidden.gameObject);
                }
            }

            for (int i = 0; i < count; i++)
            {
                GameObject obj = _revealBuffer[i].gameObject;
                if (obj.GetComponentInParent<EchoesOfTheForgotten.Environment.HiddenObject>() != null) continue;
                if (obj.tag != _hiddenByDarknessTag && obj.tag != "MemoryFragment" && obj.tag != "SpiritEntity") continue;

                // Kiểm tra chế độ phù hợp
                if (!ShouldRevealInCurrentMode(obj)) continue;
                objectsInRange.Add(obj);

                if (_currentlyRevealedObjects.Add(obj))
                {
                    RevealObject(obj);
                    OnHiddenObjectRevealed?.Invoke(obj);
                }
            }

            // Ẩn lại các vật thể ra khỏi tầm
            var toRemove = new List<GameObject>();
            foreach (var obj in _currentlyRevealedObjects)
            {
                if (obj == null || !objectsInRange.Contains(obj))
                {
                    toRemove.Add(obj);
                }
            }

            foreach (var obj in toRemove)
            {
                _currentlyRevealedObjects.Remove(obj);
                if (obj != null)
                {
                    ConcealObject(obj);
                    OnHiddenObjectConcealed?.Invoke(obj);
                }
            }
        }

        private bool ShouldRevealInCurrentMode(GameObject obj)
        {
            // Mọi chế độ đều hiển thị "HiddenByDarkness".
            // Có thể mở rộng bằng cách kiểm tra thêm component hoặc tag riêng.
            // Ví dụ: "MemoryFragment" chỉ hiện ở MemoryVision, "SpiritEntity" chỉ hiện ở SpiritSight.
            if (obj.tag == "MemoryFragment" && CurrentMode != LanternMode.MemoryVision)
                return false;

            if (obj.tag == "SpiritEntity" && CurrentMode != LanternMode.SpiritSight)
                return false;

            return true;
        }

        private void RevealObject(GameObject obj)
        {
            var renderers = obj.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in renderers)
            {
                sr.enabled = true;
            }

            var colliders = obj.GetComponentsInChildren<Collider2D>(true);
            foreach (var col in colliders)
            {
                col.enabled = true;
            }
        }

        private void ConcealObject(GameObject obj)
        {
            var hidden = obj.GetComponent<EchoesOfTheForgotten.Environment.HiddenObject>();
            if (hidden != null)
            {
                hidden.Hide();
                return;
            }
            var renderers = obj.GetComponentsInChildren<SpriteRenderer>();
            foreach (var sr in renderers)
            {
                sr.enabled = false;
            }

            // Giữ collider để các đối tượng cũ vẫn có thể được phát hiện lần sau.
        }

        private void ConcealAllRevealedObjects()
        {
            foreach (var obj in _currentlyRevealedObjects)
            {
                if (obj != null)
                {
                    ConcealObject(obj);
                    OnHiddenObjectConcealed?.Invoke(obj);
                }
            }
            _currentlyRevealedObjects.Clear();
        }

        #endregion

        #region Private Methods - Audio

        private void PlaySound(AudioClip clip)
        {
            if (_audioSource != null && clip != null)
            {
                _audioSource.PlayOneShot(clip);
            }
        }

        #endregion

        #region Debug

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsActive ? Color.yellow : Color.gray;
            Gizmos.DrawWireSphere(transform.position, _revealRadius);
        }

        #endregion
    }
}
