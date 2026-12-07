using UnityEngine;
using System;

namespace EchoesOfTheForgotten.Environment
{
    /// <summary>
    /// Hệ thống checkpoint - Lưu tiến trình người chơi.
    /// Kích hoạt khi người chơi chạm vào, cung cấp điểm hồi sinh
    /// và phản hồi trực quan (animation, particles).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class Checkpoint : MonoBehaviour
    {
        #region Serialized Fields

        [Header("=== CẤU HÌNH CHECKPOINT ===")]

        [Tooltip("ID duy nhất của checkpoint (tự động tạo nếu để trống)")]
        [SerializeField] private string checkpointId;

        [Tooltip("Vị trí hồi sinh (nếu khác vị trí checkpoint)")]
        [SerializeField] private Transform respawnPoint;

        [Tooltip("Chỉ kích hoạt một lần (không thể tắt sau khi kích hoạt)")]
        [SerializeField] private bool activateOnce = true;

        [Header("=== HIỆU ỨNG THỊ GIÁC ===")]

        [Tooltip("Animator để phát animation kích hoạt")]
        [SerializeField] private Animator checkpointAnimator;

        [Tooltip("Tên trigger trong Animator khi kích hoạt")]
        [SerializeField] private string activateTrigger = "Activate";

        [Tooltip("Tên trigger trong Animator khi hủy kích hoạt")]
        [SerializeField] private string deactivateTrigger = "Deactivate";

        [Tooltip("Hệ thống hạt khi kích hoạt checkpoint")]
        [SerializeField] private ParticleSystem activateParticles;

        [Tooltip("Hệ thống hạt liên tục khi checkpoint đang hoạt động")]
        [SerializeField] private ParticleSystem activeParticles;

        [Tooltip("SpriteRenderer để đổi màu/sprite khi kích hoạt")]
        [SerializeField] private SpriteRenderer checkpointSprite;

        [Tooltip("Màu khi chưa kích hoạt")]
        [SerializeField] private Color inactiveColor = new Color(0.4f, 0.4f, 0.4f, 1f);

        [Tooltip("Màu khi đã kích hoạt")]
        [SerializeField] private Color activeColor = new Color(0.3f, 0.9f, 1f, 1f);

        [Header("=== ÂM THANH ===")]

        [Tooltip("Âm thanh khi kích hoạt checkpoint")]
        [SerializeField] private AudioClip activateSound;

        #endregion

        #region Private Fields

        /// <summary>Checkpoint đã được kích hoạt hay chưa.</summary>
        private bool isActivated;

        /// <summary>AudioSource cho âm thanh.</summary>
        private AudioSource audioSource;

        /// <summary>Collider trigger.</summary>
        private BoxCollider2D triggerCollider;

        /// <summary>Tag của player.</summary>
        private const string PlayerTag = "Player";

        #endregion

        #region Events

        /// <summary>
        /// Sự kiện khi checkpoint được kích hoạt.
        /// Tham số: checkpoint instance.
        /// </summary>
        public static event Action<Checkpoint> OnCheckpointActivated;

        #endregion

        #region Public Properties

        /// <summary>
        /// ID duy nhất của checkpoint.
        /// </summary>
        public string CheckpointId => checkpointId;

        /// <summary>
        /// Checkpoint đã được kích hoạt hay chưa.
        /// </summary>
        public bool IsActivated => isActivated;

        /// <summary>
        /// Vị trí hồi sinh của checkpoint.
        /// </summary>
        public Vector3 RespawnPosition =>
            respawnPoint != null ? respawnPoint.position : transform.position;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            triggerCollider = GetComponent<BoxCollider2D>();
            triggerCollider.isTrigger = true;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }

            // Tạo ID tự động nếu chưa có
            if (string.IsNullOrEmpty(checkpointId))
            {
                checkpointId = $"checkpoint_{gameObject.name}_{transform.position.x:F0}_{transform.position.y:F0}";
            }
        }

        private void Start()
        {
            // Thiết lập trạng thái ban đầu: chưa kích hoạt
            SetVisualState(isActivated);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag(PlayerTag)) return;
            if (isActivated && activateOnce) return;

            Activate(other.gameObject);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Kích hoạt checkpoint.
        /// </summary>
        /// <param name="player">GameObject của người chơi (có thể null).</param>
        public void Activate(GameObject player = null)
        {
            if (isActivated && activateOnce) return;

            isActivated = true;

            // Lưu tiến trình
            SaveProgress(player);

            // Hiệu ứng thị giác
            SetVisualState(true);
            PlayActivationEffects();

            // Phát âm thanh
            if (activateSound != null && audioSource != null)
            {
                audioSource.PlayOneShot(activateSound);
            }

            // Thông báo hệ thống
            OnCheckpointActivated?.Invoke(this);

            Debug.Log($"[Checkpoint] Kích hoạt: {checkpointId} tại {RespawnPosition}");
        }

        /// <summary>
        /// Hủy kích hoạt checkpoint.
        /// </summary>
        public void RestoreActivated(bool active)
        {
            isActivated = active;
            SetVisualState(active);
        }
        public void Deactivate()
        {
            if (!isActivated) return;
            if (activateOnce) return; // Không thể hủy kích hoạt checkpoint một lần

            isActivated = false;
            SetVisualState(false);

            if (checkpointAnimator != null && !string.IsNullOrEmpty(deactivateTrigger))
            {
                checkpointAnimator.SetTrigger(deactivateTrigger);
            }

            if (activeParticles != null && activeParticles.isPlaying)
            {
                activeParticles.Stop();
            }
        }

        /// <summary>
        /// Lấy dữ liệu checkpoint để lưu.
        /// </summary>
        /// <returns>Dữ liệu checkpoint dạng struct.</returns>
        public CheckpointData GetCheckpointData()
        {
            return new CheckpointData
            {
                CheckpointId = checkpointId,
                RespawnPosition = RespawnPosition,
                IsActivated = isActivated
            };
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Lưu tiến trình người chơi tại checkpoint.
        /// </summary>
        private void SaveProgress(GameObject player)
        {
            if (EchoesOfTheForgotten.Gameplay.GameSession.Instance != null)
            {
                EchoesOfTheForgotten.Gameplay.GameSession.Instance.ReachCheckpoint(this);
                return;
            }
            var manager = EchoesOfTheForgotten.Core.GameManager.Instance;
            var data = new EchoesOfTheForgotten.Core.SaveData();
            data.CurrentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            data.CollectedMemories = new System.Collections.Generic.List<string>(manager.CollectedMemories);
            data.UnlockedAreas = new System.Collections.Generic.List<string>(manager.UnlockedAreas);
            data.SetPlayerPosition(RespawnPosition);
            EchoesOfTheForgotten.Core.SaveSystem.AutoSave(data);
        }

        /// <summary>
        /// Phát hiệu ứng kích hoạt.
        /// </summary>
        private void PlayActivationEffects()
        {
            // Hiệu ứng hạt kích hoạt (burst)
            if (activateParticles != null)
            {
                activateParticles.Play();
            }

            // Hiệu ứng hạt liên tục
            if (activeParticles != null && !activeParticles.isPlaying)
            {
                activeParticles.Play();
            }

            // Animation kích hoạt
            if (checkpointAnimator != null && !string.IsNullOrEmpty(activateTrigger))
            {
                checkpointAnimator.SetTrigger(activateTrigger);
            }
        }

        /// <summary>
        /// Cập nhật trạng thái hiển thị của checkpoint.
        /// </summary>
        private void SetVisualState(bool activated)
        {
            if (checkpointSprite != null)
            {
                checkpointSprite.color = activated ? activeColor : inactiveColor;
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmos()
        {
            // Hiển thị vị trí checkpoint
            Gizmos.color = isActivated
                ? new Color(0.3f, 0.9f, 1f, 0.6f)
                : new Color(0.5f, 0.5f, 0.5f, 0.4f);

            Gizmos.DrawWireCube(transform.position, Vector3.one);

            // Hiển thị vị trí hồi sinh nếu khác vị trí checkpoint
            if (respawnPoint != null && respawnPoint.position != transform.position)
            {
                Gizmos.color = new Color(0f, 1f, 0.5f, 0.6f);
                Gizmos.DrawWireSphere(respawnPoint.position, 0.3f);
                Gizmos.DrawLine(transform.position, respawnPoint.position);
            }
        }

        #endregion
    }

    /// <summary>
    /// Dữ liệu checkpoint để lưu trữ và tải lại.
    /// </summary>
    [System.Serializable]
    public struct CheckpointData
    {
        /// <summary>ID duy nhất của checkpoint.</summary>
        public string CheckpointId;

        /// <summary>Vị trí hồi sinh.</summary>
        public Vector3 RespawnPosition;

        /// <summary>Đã kích hoạt hay chưa.</summary>
        public bool IsActivated;
    }
}
