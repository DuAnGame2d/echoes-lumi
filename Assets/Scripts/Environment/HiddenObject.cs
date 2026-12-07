using UnityEngine;
using System.Collections;

namespace EchoesOfTheForgotten.Environment
{
    /// <summary>
    /// Phân loại đối tượng ẩn trong thế giới game.
    /// </summary>
    public enum HiddenObjectType
    {
        /// <summary>Nền tảng ẩn mà người chơi có thể đứng lên.</summary>
        Platform,
        /// <summary>Cửa ẩn dẫn đến khu vực bí mật.</summary>
        Door,
        /// <summary>Công tắc ẩn kích hoạt cơ chế puzzle.</summary>
        Switch,
        /// <summary>Mảnh ký ức kể câu chuyện.</summary>
        StoryFragment,
        /// <summary>Vật phẩm thu thập được.</summary>
        Collectible
    }

    /// <summary>
    /// Đối tượng ẩn - chỉ hiện ra khi người chơi sử dụng đèn lồng ở chế độ Memory Vision.
    /// Hỗ trợ hiệu ứng fade in/out mượt mà và nhiều loại đối tượng khác nhau.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class HiddenObject : MonoBehaviour
    {
        [SerializeField] private bool requiresSpecificLanternMode = true;
        [SerializeField] private EchoesOfTheForgotten.Player.LanternMode requiredLanternMode =
            EchoesOfTheForgotten.Player.LanternMode.MemoryVision;

        public bool CanReveal(EchoesOfTheForgotten.Player.LanternMode mode) =>
            !requiresSpecificLanternMode || mode == requiredLanternMode;

        #region Serialized Fields

        [Header("=== CẤU HÌNH ĐỐI TƯỢNG ẨN ===")]

        [Tooltip("Loại đối tượng ẩn")]
        [SerializeField] private HiddenObjectType objectType = HiddenObjectType.Platform;

        [Tooltip("Đối tượng luôn hiện sau khi được phát hiện lần đầu")]
        [SerializeField] private bool stayRevealedOnce = false;

        [Header("=== HIỆU ỨNG FADE ===")]

        [Tooltip("Thời gian hiệu ứng xuất hiện (giây)")]
        [SerializeField] private float fadeInDuration = 0.5f;

        [Tooltip("Thời gian hiệu ứng biến mất (giây)")]
        [SerializeField] private float fadeOutDuration = 0.8f;

        [Tooltip("Độ trong suốt tối đa khi hiện (0-1)")]
        [SerializeField, Range(0f, 1f)] private float maxAlpha = 1f;

        [Tooltip("Độ trong suốt khi ẩn (gợi ý nhẹ cho người chơi, 0 = hoàn toàn ẩn)")]
        [SerializeField, Range(0f, 0.3f)] private float hiddenAlpha = 0f;

        [Header("=== HIỆU ỨNG BỔ SUNG ===")]

        [Tooltip("Hệ thống hạt khi đối tượng xuất hiện")]
        [SerializeField] private ParticleSystem revealParticles;

        [Tooltip("Âm thanh khi đối tượng xuất hiện")]
        [SerializeField] private AudioClip revealSound;

        [Tooltip("Các collider cần bật/tắt theo trạng thái hiện/ẩn")]
        [SerializeField] private Collider2D[] linkedColliders;

        #endregion

        #region Private Fields

        /// <summary>SpriteRenderer để điều khiển độ trong suốt.</summary>
        private SpriteRenderer spriteRenderer;

        /// <summary>Đối tượng đang hiện hay ẩn.</summary>
        private bool isRevealed;

        /// <summary>Đối tượng đã từng được phát hiện chưa.</summary>
        private bool hasBeenRevealed;

        /// <summary>Coroutine hiệu ứng fade đang chạy.</summary>
        private Coroutine fadeCoroutine;

        /// <summary>AudioSource cho âm thanh.</summary>
        private AudioSource audioSource;

        /// <summary>Giá trị alpha hiện tại.</summary>
        private float currentAlpha;

        #endregion

        #region Public Properties

        /// <summary>
        /// Loại đối tượng ẩn.
        /// </summary>
        public HiddenObjectType ObjectType => objectType;

        /// <summary>
        /// Đối tượng đang được hiển thị hay không.
        /// </summary>
        public bool IsRevealed => isRevealed;

        /// <summary>
        /// Đối tượng đã từng được phát hiện hay chưa.
        /// </summary>
        public bool HasBeenRevealed => hasBeenRevealed;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            audioSource = GetComponent<AudioSource>();

            if (audioSource == null && revealSound != null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
        }

        private void Start()
        {
            // Thiết lập trạng thái ban đầu: ẩn
            SetAlphaImmediate(hiddenAlpha);
            SetCollidersActive(false);
            isRevealed = false;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Hiện đối tượng với hiệu ứng fade in.
        /// Được gọi khi đèn lồng ở chế độ Memory Vision chiếu vào.
        /// </summary>
        public void Reveal()
        {
            if (isRevealed) return;

            // Nếu đã phát hiện trước đó và cấu hình giữ nguyên thì bỏ qua
            if (hasBeenRevealed && stayRevealedOnce) return;

            isRevealed = true;
            hasBeenRevealed = true;

            // Bật collider ngay khi bắt đầu hiện
            SetCollidersActive(true);

            // Bắt đầu hiệu ứng fade in
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeTo(maxAlpha, fadeInDuration));

            // Hiệu ứng hạt và âm thanh
            if (revealParticles != null) revealParticles.Play();
            if (revealSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(revealSound);
            }
        }

        /// <summary>
        /// Ẩn đối tượng với hiệu ứng fade out.
        /// Được gọi khi đèn lồng không còn chiếu vào.
        /// </summary>
        public void Hide()
        {
            if (!isRevealed) return;

            // Nếu cấu hình giữ nguyên sau khi phát hiện thì không ẩn
            if (hasBeenRevealed && stayRevealedOnce) return;

            isRevealed = false;

            // Bắt đầu hiệu ứng fade out
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeOutAndDisableColliders());
        }

        /// <summary>
        /// Buộc hiện/ẩn ngay lập tức mà không có hiệu ứng fade.
        /// </summary>
        /// <param name="revealed">True để hiện, false để ẩn.</param>
        public void SetRevealedImmediate(bool revealed)
        {
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);

            isRevealed = revealed;
            if (revealed) hasBeenRevealed = true;

            float targetAlpha = revealed ? maxAlpha : hiddenAlpha;
            SetAlphaImmediate(targetAlpha);
            SetCollidersActive(revealed);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Coroutine fade alpha đến giá trị mục tiêu.
        /// </summary>
        private IEnumerator FadeTo(float targetAlpha, float duration)
        {
            float startAlpha = currentAlpha;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Smoothstep easing
                t = t * t * (3f - 2f * t);

                currentAlpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                ApplyAlpha(currentAlpha);
                yield return null;
            }

            currentAlpha = targetAlpha;
            ApplyAlpha(currentAlpha);
            fadeCoroutine = null;
        }

        /// <summary>
        /// Fade out rồi tắt collider khi hoàn tất.
        /// </summary>
        private IEnumerator FadeOutAndDisableColliders()
        {
            yield return FadeTo(hiddenAlpha, fadeOutDuration);
            SetCollidersActive(false);
        }

        /// <summary>
        /// Áp dụng giá trị alpha lên SpriteRenderer.
        /// </summary>
        private void ApplyAlpha(float alpha)
        {
            if (spriteRenderer == null) return;

            Color color = spriteRenderer.color;
            color.a = alpha;
            spriteRenderer.color = color;
        }

        /// <summary>
        /// Thiết lập alpha ngay lập tức.
        /// </summary>
        private void SetAlphaImmediate(float alpha)
        {
            currentAlpha = alpha;
            ApplyAlpha(alpha);
        }

        /// <summary>
        /// Bật/tắt các collider liên kết.
        /// Nếu không có collider nào được gán, sử dụng collider trên chính đối tượng.
        /// </summary>
        private void SetCollidersActive(bool active)
        {
            if (linkedColliders != null && linkedColliders.Length > 0)
            {
                for (int i = 0; i < linkedColliders.Length; i++)
                {
                    if (linkedColliders[i] != null)
                    {
                        linkedColliders[i].enabled = active;
                    }
                }
            }
            else
            {
                // Fallback: dùng collider trên chính GameObject
                var col = GetComponent<Collider2D>();
                if (col != null) col.enabled = active;
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmos()
        {
            // Hiển thị biểu tượng trong Editor để dễ nhận diện
            Color gizmoColor = objectType switch
            {
                HiddenObjectType.Platform => new Color(0.2f, 0.6f, 1f, 0.5f),
                HiddenObjectType.Door => new Color(0.8f, 0.4f, 0.1f, 0.5f),
                HiddenObjectType.Switch => new Color(1f, 1f, 0.2f, 0.5f),
                HiddenObjectType.StoryFragment => new Color(0.8f, 0.2f, 0.8f, 0.5f),
                HiddenObjectType.Collectible => new Color(0.2f, 1f, 0.2f, 0.5f),
                _ => new Color(1f, 1f, 1f, 0.5f)
            };

            Gizmos.color = gizmoColor;
            Gizmos.DrawWireCube(transform.position, Vector3.one * 0.5f);
        }

        #endregion
    }
}
