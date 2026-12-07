using UnityEngine;
using UnityEngine.Rendering.Universal;
using EchoesOfTheForgotten.Interfaces;
using System.Collections;

namespace EchoesOfTheForgotten.Environment
{
    /// <summary>
    /// Soul Lamp - Nguồn sáng bảo vệ thế giới.
    /// Khi được thắp sáng, tạo vùng an toàn, xua đuổi sinh vật bóng tối,
    /// và nạp lại đèn lồng của người chơi khi đứng gần.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class SoulLamp : MonoBehaviour, IInteractable
    {
        #region Serialized Fields

        [Header("=== CẤU HÌNH SOUL LAMP ===")]

        [Tooltip("Trạng thái ban đầu: đã thắp sáng hay chưa")]
        [SerializeField] private bool isLitOnStart = false;

        [Tooltip("Bán kính vùng an toàn khi đèn được thắp")]
        [SerializeField] private float safeZoneRadius = 5f;

        [Tooltip("Tốc độ nạp lại đèn lồng của người chơi (đơn vị/giây)")]
        [SerializeField] private float lanternRechargeRate = 10f;

        [Header("=== ÁNH SÁNG ===")]

        [Tooltip("Tham chiếu đến Light2D component")]
        [SerializeField] private Light2D lampLight;

        [Tooltip("Cường độ ánh sáng khi bật")]
        [SerializeField] private float litIntensity = 1.5f;

        [Tooltip("Thời gian chuyển đổi sáng/tắt (giây)")]
        [SerializeField] private float transitionDuration = 0.8f;

        [Tooltip("Màu ánh sáng khi bật")]
        [SerializeField] private Color litColor = new Color(1f, 0.85f, 0.5f, 1f);

        [Header("=== HIỆU ỨNG HẠT ===")]

        [Tooltip("Hệ thống hạt khi đèn được thắp sáng")]
        [SerializeField] private ParticleSystem litParticles;

        [Tooltip("Hệ thống hạt khi đèn tắt (âm u)")]
        [SerializeField] private ParticleSystem unlitParticles;

        [Header("=== ÂM THANH ===")]

        [Tooltip("Âm thanh khi thắp đèn")]
        [SerializeField] private AudioClip lightOnSound;

        [Tooltip("Âm thanh khi tắt đèn")]
        [SerializeField] private AudioClip lightOffSound;

        [Tooltip("Âm thanh môi trường khi đèn sáng")]
        [SerializeField] private AudioClip ambientHumSound;

        #endregion

        #region Private Fields

        /// <summary>Trạng thái hiện tại: sáng hoặc tắt.</summary>
        private bool isLit;

        /// <summary>Coroutine đang chạy cho hiệu ứng chuyển đổi.</summary>
        private Coroutine transitionCoroutine;

        /// <summary>Collider vùng an toàn.</summary>
        private CircleCollider2D safeZoneCollider;

        /// <summary>AudioSource để phát âm thanh.</summary>
        private AudioSource audioSource;

        /// <summary>Tag của player để nhận diện.</summary>
        private const string PlayerTag = "Player";

        #endregion

        #region IInteractable

        /// <inheritdoc/>
        public bool CanInteract => true;

        /// <inheritdoc/>
        public void Interact()
        {
            Toggle();
        }

        /// <inheritdoc/>
        public string GetInteractionPrompt()
        {
            return isLit ? "Tắt Soul Lamp" : "Thắp Soul Lamp";
        }

        #endregion

        #region Public Properties

        /// <summary>
        /// Trạng thái hiện tại của đèn: true = đang sáng.
        /// </summary>
        public bool IsLit => isLit;

        /// <summary>
        /// Bán kính vùng an toàn hiện tại.
        /// </summary>
        public float SafeZoneRadius => safeZoneRadius;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Lấy hoặc tạo các component cần thiết
            safeZoneCollider = GetComponent<CircleCollider2D>();
            safeZoneCollider.isTrigger = true;
            safeZoneCollider.radius = safeZoneRadius;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f; // 2D sound
            }

            // Tìm Light2D nếu chưa gán
            if (lampLight == null)
            {
                lampLight = GetComponentInChildren<Light2D>();
            }
        }

        private void Start()
        {
            // Thiết lập trạng thái ban đầu ngay lập tức (không có hiệu ứng chuyển đổi)
            if (isLitOnStart)
            {
                SetLitStateImmediate(true);
            }
            else
            {
                SetLitStateImmediate(false);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!isLit) return;
            if (!other.CompareTag(PlayerTag)) return;

            // Nạp lại đèn lồng của người chơi khi đứng trong vùng an toàn
            RechargePlayerLantern(other.gameObject);
        }

        private void OnValidate()
        {
            // Cập nhật bán kính collider trong Editor
            var collider = GetComponent<CircleCollider2D>();
            if (collider != null)
            {
                collider.radius = safeZoneRadius;
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Chuyển đổi trạng thái đèn: sáng ↔ tắt.
        /// </summary>
        public void Toggle()
        {
            if (isLit)
            {
                TurnOff();
            }
            else
            {
                TurnOn();
            }
        }

        /// <summary>
        /// Bật đèn với hiệu ứng chuyển đổi.
        /// </summary>
        public void TurnOn()
        {
            if (isLit) return;
            isLit = true;

            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
            transitionCoroutine = StartCoroutine(TransitionToLit());

            PlaySound(lightOnSound);
            UpdateParticles();
            PlayAmbientHum();
        }

        /// <summary>
        /// Tắt đèn với hiệu ứng chuyển đổi.
        /// </summary>
        public void TurnOff()
        {
            if (!isLit) return;
            isLit = false;

            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
            transitionCoroutine = StartCoroutine(TransitionToUnlit());

            PlaySound(lightOffSound);
            UpdateParticles();
            StopAmbientHum();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Thiết lập trạng thái đèn ngay lập tức mà không có hiệu ứng chuyển đổi.
        /// Dùng cho khởi tạo ban đầu.
        /// </summary>
        private void SetLitStateImmediate(bool lit)
        {
            isLit = lit;

            if (lampLight != null)
            {
                lampLight.intensity = lit ? litIntensity : 0f;
                lampLight.color = litColor;
                lampLight.enabled = lit;
            }

            UpdateParticles();

            if (lit)
            {
                PlayAmbientHum();
            }
        }

        /// <summary>
        /// Coroutine chuyển đổi mượt mà sang trạng thái sáng.
        /// </summary>
        private IEnumerator TransitionToLit()
        {
            if (lampLight == null) yield break;

            lampLight.enabled = true;
            lampLight.color = litColor;
            float startIntensity = lampLight.intensity;
            float elapsed = 0f;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / transitionDuration;
                // Easing mượt mà
                t = t * t * (3f - 2f * t);
                lampLight.intensity = Mathf.Lerp(startIntensity, litIntensity, t);
                yield return null;
            }

            lampLight.intensity = litIntensity;
            transitionCoroutine = null;
        }

        /// <summary>
        /// Coroutine chuyển đổi mượt mà sang trạng thái tắt.
        /// </summary>
        private IEnumerator TransitionToUnlit()
        {
            if (lampLight == null) yield break;

            float startIntensity = lampLight.intensity;
            float elapsed = 0f;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / transitionDuration;
                t = t * t * (3f - 2f * t);
                lampLight.intensity = Mathf.Lerp(startIntensity, 0f, t);
                yield return null;
            }

            lampLight.intensity = 0f;
            lampLight.enabled = false;
            transitionCoroutine = null;
        }

        /// <summary>
        /// Cập nhật hệ thống hạt theo trạng thái đèn.
        /// </summary>
        private void UpdateParticles()
        {
            if (litParticles != null)
            {
                if (isLit && !litParticles.isPlaying) litParticles.Play();
                else if (!isLit && litParticles.isPlaying) litParticles.Stop();
            }

            if (unlitParticles != null)
            {
                if (!isLit && !unlitParticles.isPlaying) unlitParticles.Play();
                else if (isLit && unlitParticles.isPlaying) unlitParticles.Stop();
            }
        }

        /// <summary>
        /// Nạp lại năng lượng đèn lồng của người chơi.
        /// Gửi thông điệp đến component đèn lồng trên player.
        /// </summary>
        private void RechargePlayerLantern(GameObject player)
        {
            // Gửi message đến player để nạp lại đèn lồng
            // Sử dụng SendMessage để giảm coupling giữa các hệ thống
            var root = player.GetComponentInParent<Rigidbody2D>();
            var lantern = (root != null ? root.gameObject : player)
                .GetComponentInChildren<EchoesOfTheForgotten.Player.PlayerLantern>();
            if (lantern != null) lantern.AddEnergy(lanternRechargeRate * Time.deltaTime);
        }

        /// <summary>
        /// Phát âm thanh một lần.
        /// </summary>
        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        /// <summary>
        /// Phát âm thanh môi trường liên tục.
        /// </summary>
        private void PlayAmbientHum()
        {
            if (ambientHumSound != null && audioSource != null)
            {
                audioSource.clip = ambientHumSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }

        /// <summary>
        /// Dừng âm thanh môi trường.
        /// </summary>
        private void StopAmbientHum()
        {
            if (audioSource != null && audioSource.clip == ambientHumSound)
            {
                audioSource.Stop();
                audioSource.loop = false;
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            // Hiển thị vùng an toàn trong Editor
            Gizmos.color = isLit
                ? new Color(1f, 0.85f, 0.3f, 0.25f)
                : new Color(0.3f, 0.3f, 0.3f, 0.15f);
            Gizmos.DrawWireSphere(transform.position, safeZoneRadius);
        }

        #endregion
    }
}
