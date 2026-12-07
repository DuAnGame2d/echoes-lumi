using UnityEngine;
using EchoesOfTheForgotten.Interfaces;

namespace EchoesOfTheForgotten.Environment
{
    /// <summary>
    /// Vùng bóng tối - Gây sát thương liên tục cho người chơi nếu đèn lồng tắt.
    /// Tạo hiệu ứng tối che phủ và sinh ra các hạt bóng tối.
    /// Người chơi an toàn nếu giữ đèn lồng bật.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class DarkZone : MonoBehaviour
    {
        #region Serialized Fields

        [Header("=== SÁT THƯƠNG ===")]

        [Tooltip("Sát thương mỗi giây khi đèn lồng tắt")]
        [SerializeField] private float damagePerSecond = 5f;

        [Tooltip("Thời gian chờ trước khi bắt đầu gây sát thương (giây)")]
        [SerializeField] private float damageDelay = 0.5f;

        [Header("=== HIỆU ỨNG THỊ GIÁC ===")]

        [Tooltip("Sprite overlay tối để tạo hiệu ứng vùng tối")]
        [SerializeField] private SpriteRenderer darknessOverlay;

        [Tooltip("Màu vùng tối")]
        [SerializeField] private Color darknessColor = new Color(0f, 0f, 0.05f, 0.85f);

        [Tooltip("Cường độ dao động hiệu ứng tối")]
        [SerializeField] private float pulseIntensity = 0.1f;

        [Tooltip("Tốc độ dao động")]
        [SerializeField] private float pulseSpeed = 2f;

        [Header("=== HIỆU ỨNG HẠT ===")]

        [Tooltip("Hệ thống hạt bóng tối")]
        [SerializeField] private ParticleSystem shadowParticles;

        [Tooltip("Tốc độ phát hạt khi người chơi trong vùng")]
        [SerializeField] private float particleEmissionRate = 20f;

        [Header("=== ÂM THANH ===")]

        [Tooltip("Âm thanh môi trường vùng tối")]
        [SerializeField] private AudioClip ambientDarkSound;

        [Tooltip("Âm thanh cảnh báo khi người chơi vào vùng tối không có đèn")]
        [SerializeField] private AudioClip warningSound;

        #endregion

        #region Private Fields

        /// <summary>Người chơi đang trong vùng tối hay không.</summary>
        private bool isPlayerInside;

        /// <summary>Thời gian người chơi đã ở trong vùng tối (tính delay).</summary>
        private float timeInZone;

        /// <summary>Tham chiếu đến Transform của người chơi.</summary>
        private Transform playerTransform;

        /// <summary>Tham chiếu đến IDamageable của người chơi.</summary>
        private IDamageable playerDamageable;

        /// <summary>AudioSource cho âm thanh.</summary>
        private AudioSource audioSource;

        /// <summary>Collider của vùng tối.</summary>
        private BoxCollider2D zoneCollider;

        /// <summary>Tốc độ phát hạt ban đầu.</summary>
        private float baseEmissionRate;

        /// <summary>Tag của player.</summary>
        private const string PlayerTag = "Player";

        /// <summary>Tên method kiểm tra đèn lồng trên player.</summary>
        private const string LanternCheckMethod = "IsLanternOn";

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            zoneCollider = GetComponent<BoxCollider2D>();
            zoneCollider.isTrigger = true;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
                audioSource.loop = true;
            }

            // Lưu emission rate ban đầu
            if (shadowParticles != null)
            {
                var emission = shadowParticles.emission;
                baseEmissionRate = emission.rateOverTime.constant;
            }
        }

        private void Start()
        {
            // Thiết lập overlay tối
            if (darknessOverlay != null)
            {
                darknessOverlay.color = darknessColor;
            }

            // Phát âm thanh môi trường
            if (ambientDarkSound != null && audioSource != null)
            {
                audioSource.clip = ambientDarkSound;
                audioSource.Play();
            }
        }

        private void Update()
        {
            // Hiệu ứng dao động overlay tối
            UpdateDarknessOverlay();

            if (!isPlayerInside) return;

            // Kiểm tra đèn lồng của người chơi
            bool isLanternOn = CheckPlayerLantern();

            if (isLanternOn)
            {
                // Đèn lồng bật = an toàn, reset timer
                timeInZone = 0f;
                SetParticleIntensity(baseEmissionRate);
                return;
            }

            // Đèn lồng tắt = nguy hiểm
            timeInZone += Time.deltaTime;
            SetParticleIntensity(particleEmissionRate);

            // Gây sát thương sau delay
            if (timeInZone >= damageDelay)
            {
                ApplyDamage();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag(PlayerTag)) return;

            isPlayerInside = true;
            playerTransform = other.transform;
            playerDamageable = other.GetComponent<IDamageable>();
            timeInZone = 0f;

            // Tăng cường hiệu ứng hạt
            if (shadowParticles != null && !shadowParticles.isPlaying)
            {
                shadowParticles.Play();
            }

            // Phát âm thanh cảnh báo nếu đèn lồng tắt
            if (!CheckPlayerLantern() && warningSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(warningSound);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag(PlayerTag)) return;

            isPlayerInside = false;
            playerTransform = null;
            playerDamageable = null;
            timeInZone = 0f;

            // Giảm hiệu ứng hạt về bình thường
            SetParticleIntensity(baseEmissionRate);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Thiết lập cường độ sát thương mới.
        /// </summary>
        /// <param name="newDamagePerSecond">Sát thương mỗi giây.</param>
        public void SetDamageRate(float newDamagePerSecond)
        {
            damagePerSecond = Mathf.Max(0f, newDamagePerSecond);
        }

        /// <summary>
        /// Vô hiệu hóa vùng tối (ví dụ khi Soul Lamp được thắp).
        /// </summary>
        public void Deactivate()
        {
            enabled = false;
            if (darknessOverlay != null) darknessOverlay.enabled = false;
            if (shadowParticles != null) shadowParticles.Stop();
            if (audioSource != null) audioSource.Stop();
            if (zoneCollider != null) zoneCollider.enabled = false;
        }

        /// <summary>
        /// Kích hoạt lại vùng tối.
        /// </summary>
        public void Activate()
        {
            enabled = true;
            if (darknessOverlay != null) darknessOverlay.enabled = true;
            if (zoneCollider != null) zoneCollider.enabled = true;

            if (ambientDarkSound != null && audioSource != null)
            {
                audioSource.clip = ambientDarkSound;
                audioSource.Play();
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Gây sát thương cho người chơi.
        /// </summary>
        private void ApplyDamage()
        {
            if (playerDamageable != null)
            {
                playerDamageable.TakeDamage(damagePerSecond * Time.deltaTime);
            }
        }

        /// <summary>
        /// Kiểm tra đèn lồng của người chơi có đang bật hay không.
        /// Sử dụng SendMessage để giảm coupling.
        /// </summary>
        /// <returns>True nếu đèn lồng đang bật.</returns>
        private bool CheckPlayerLantern()
        {
            if (playerTransform == null) return false;

            // Thử lấy thông tin từ component đèn lồng trên player
            // Mặc định giả sử đèn tắt nếu không tìm thấy component
            // Người chơi cần có method public bool IsLanternOn()
            // Sử dụng reflection-free approach: component cụ thể
            var lanternComponent = playerTransform.GetComponentInChildren<ILanternProvider>();
            if (lanternComponent != null)
            {
                return lanternComponent.IsLanternActive;
            }

            // Fallback: giả sử đèn lồng tắt (gây sát thương)
            return false;
        }

        /// <summary>
        /// Cập nhật hiệu ứng dao động overlay tối.
        /// </summary>
        private void UpdateDarknessOverlay()
        {
            if (darknessOverlay == null) return;

            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseIntensity;
            Color currentColor = darknessColor;
            currentColor.a = Mathf.Clamp01(darknessColor.a * pulse);
            darknessOverlay.color = currentColor;
        }

        /// <summary>
        /// Thiết lập cường độ phát hạt bóng tối.
        /// </summary>
        private void SetParticleIntensity(float rate)
        {
            if (shadowParticles == null) return;

            var emission = shadowParticles.emission;
            emission.rateOverTime = rate;
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.1f, 0f, 0.2f, 0.3f);

            var collider = GetComponent<BoxCollider2D>();
            if (collider != null)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(collider.offset, collider.size);
                Gizmos.DrawWireCube(collider.offset, collider.size);
            }
        }

        #endregion
    }

    /// <summary>
    /// Interface cho component đèn lồng để DarkZone có thể kiểm tra trạng thái.
    /// Được implement bởi PlayerLantern hoặc component tương tự.
    /// </summary>
    public interface ILanternProvider
    {
        /// <summary>
        /// Đèn lồng đang bật hay không.
        /// </summary>
        bool IsLanternActive { get; }
    }
}
