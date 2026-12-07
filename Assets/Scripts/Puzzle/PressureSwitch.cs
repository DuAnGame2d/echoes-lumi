using UnityEngine;
using UnityEngine.Events;
using EchoesOfTheForgotten.Interfaces;
using System.Collections.Generic;

namespace EchoesOfTheForgotten.Puzzle
{
    /// <summary>
    /// Công tắc áp suất - Kích hoạt khi người chơi hoặc vật thể đứng lên.
    /// Có thể yêu cầu vật thể cụ thể, chuyển đổi đối tượng liên kết (cửa, nền tảng),
    /// và cung cấp phản hồi hình ảnh/âm thanh.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PressureSwitch : MonoBehaviour, IInteractable
    {
        #region Serialized Fields

        [Header("=== CẤU HÌNH CÔNG TẮC ===")]

        [Tooltip("Chỉ số công tắc trong puzzle (dùng cho PuzzleManager)")]
        [SerializeField] private int switchIndex;
        [SerializeField] private bool interactionOnly;

        [Tooltip("Giữ trạng thái bật ngay cả khi không còn vật thể đè")]
        [SerializeField] private bool stayActivated = false;

        [Tooltip("Yêu cầu tag cụ thể để kích hoạt (để trống = bất kỳ)")]
        [SerializeField] private string requiredTag = "";

        [Tooltip("Trọng lượng tối thiểu để kích hoạt (0 = không yêu cầu)")]
        [SerializeField] private float requiredWeight = 0f;

        [Header("=== LIÊN KẾT ===")]

        [Tooltip("PuzzleManager quản lý công tắc này")]
        [SerializeField] private PuzzleManager puzzleManager;

        [Tooltip("Các đối tượng được bật khi công tắc kích hoạt")]
        [SerializeField] private GameObject[] objectsToActivate;

        [Tooltip("Các đối tượng bị tắt khi công tắc kích hoạt")]
        [SerializeField] private GameObject[] objectsToDeactivate;

        [Header("=== SỰ KIỆN ===")]

        [Tooltip("Sự kiện khi công tắc được bật")]
        [SerializeField] private UnityEvent onActivated;

        [Tooltip("Sự kiện khi công tắc bị tắt")]
        [SerializeField] private UnityEvent onDeactivated;

        [Header("=== HIỆU ỨNG THỊ GIÁC ===")]

        [Tooltip("Animator của công tắc")]
        [SerializeField] private Animator switchAnimator;

        [Tooltip("Tên parameter bool trong Animator")]
        [SerializeField] private string activatedParam = "IsActivated";

        [Tooltip("SpriteRenderer của công tắc")]
        [SerializeField] private SpriteRenderer switchSprite;

        [Tooltip("Sprite khi chưa kích hoạt")]
        [SerializeField] private Sprite inactiveSprite;

        [Tooltip("Sprite khi đã kích hoạt")]
        [SerializeField] private Sprite activeSprite;

        [Tooltip("Màu khi chưa kích hoạt")]
        [SerializeField] private Color inactiveColor = Color.gray;

        [Tooltip("Màu khi đã kích hoạt")]
        [SerializeField] private Color activeColor = Color.green;

        [Header("=== ÂM THANH ===")]

        [Tooltip("Âm thanh khi bật")]
        [SerializeField] private AudioClip activateSound;

        [Tooltip("Âm thanh khi tắt")]
        [SerializeField] private AudioClip deactivateSound;

        #endregion

        #region Private Fields

        /// <summary>Công tắc đang bật hay tắt.</summary>
        private bool isActivated;

        /// <summary>Danh sách các vật thể đang đè lên công tắc.</summary>
        private readonly HashSet<Collider2D> objectsOnSwitch = new HashSet<Collider2D>();

        /// <summary>AudioSource cho âm thanh.</summary>
        private AudioSource audioSource;

        /// <summary>Collider trigger của công tắc.</summary>
        private BoxCollider2D triggerCollider;

        #endregion

        #region IInteractable

        /// <inheritdoc/>
        public bool CanInteract => !isActivated || !stayActivated;

        /// <inheritdoc/>
        public void Interact()
        {
            if (isActivated && !stayActivated)
            {
                DeactivateSwitch();
            }
            else if (!isActivated)
            {
                ActivateSwitch();
            }
        }

        /// <inheritdoc/>
        public string GetInteractionPrompt()
        {
            return isActivated ? "Tắt công tắc" : "Bật công tắc";
        }

        #endregion

        #region Public Properties

        /// <summary>
        /// Công tắc đang bật hay không.
        /// </summary>
        public bool IsActivated => isActivated;

        /// <summary>
        /// Chỉ số công tắc trong puzzle.
        /// </summary>
        public int SwitchIndex => switchIndex;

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
        }

        private void Start()
        {
            UpdateVisuals();
        }

        private void OnEnable()
        {
            if (puzzleManager != null) puzzleManager.RegisterSwitch(this);
        }

        private void OnDisable()
        {
            DeactivateSwitch();
            objectsOnSwitch.Clear();
            if (puzzleManager != null) puzzleManager.UnregisterSwitch(this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (interactionOnly || !IsValidActivator(other)) return;

            objectsOnSwitch.Add(other);

            if (!isActivated)
            {
                ActivateSwitch();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            objectsOnSwitch.Remove(other);

            // Tắt khi không còn vật thể đè (trừ khi stayActivated)
            if (isActivated && !stayActivated && objectsOnSwitch.Count == 0)
            {
                DeactivateSwitch();
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Buộc kích hoạt công tắc (dùng cho script hoặc debug).
        /// </summary>
        public void ForceActivate()
        {
            ActivateSwitch();
        }

        /// <summary>
        /// Buộc hủy kích hoạt công tắc.
        /// </summary>
        public void ForceDeactivate()
        {
            DeactivateSwitch();
        }

        /// <summary>
        /// Reset công tắc về trạng thái ban đầu.
        /// </summary>
        public void ResetSwitch()
        {
            isActivated = false;
            objectsOnSwitch.Clear();
            UpdateVisuals();
            SetLinkedObjects(false);
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Kích hoạt công tắc.
        /// </summary>
        private void ActivateSwitch()
        {
            if (isActivated) return;

            isActivated = true;
            UpdateVisuals();
            SetLinkedObjects(true);
            PlaySound(activateSound);

            // Thông báo PuzzleManager
            if (puzzleManager != null)
            {
                puzzleManager.RegisterSwitchActivated(switchIndex);
            }

            // Kích hoạt UnityEvent
            onActivated?.Invoke();

            Debug.Log($"[PressureSwitch] Bật: công tắc {switchIndex}");
        }

        /// <summary>
        /// Hủy kích hoạt công tắc.
        /// </summary>
        private void DeactivateSwitch()
        {
            if (!isActivated) return;

            isActivated = false;
            UpdateVisuals();
            SetLinkedObjects(false);
            PlaySound(deactivateSound);

            // Thông báo PuzzleManager
            if (puzzleManager != null)
            {
                puzzleManager.RegisterSwitchDeactivated(switchIndex);
            }

            // Kích hoạt UnityEvent
            onDeactivated?.Invoke();

            Debug.Log($"[PressureSwitch] Tắt: công tắc {switchIndex}");
        }

        /// <summary>
        /// Kiểm tra vật thể có hợp lệ để kích hoạt công tắc không.
        /// </summary>
        private bool IsValidActivator(Collider2D other)
        {
            // Kiểm tra tag yêu cầu
            if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag))
            {
                return false;
            }

            // Kiểm tra trọng lượng yêu cầu
            if (requiredWeight > 0f)
            {
                var rb = other.attachedRigidbody;
                if (rb == null || rb.mass < requiredWeight)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Cập nhật hiển thị của công tắc.
        /// </summary>
        private void UpdateVisuals()
        {
            // Cập nhật sprite
            if (switchSprite != null)
            {
                if (isActivated && activeSprite != null)
                {
                    switchSprite.sprite = activeSprite;
                }
                else if (!isActivated && inactiveSprite != null)
                {
                    switchSprite.sprite = inactiveSprite;
                }

                switchSprite.color = isActivated ? activeColor : inactiveColor;
            }

            // Cập nhật animator
            if (switchAnimator != null)
            {
                switchAnimator.SetBool(activatedParam, isActivated);
            }
        }

        /// <summary>
        /// Bật/tắt các đối tượng liên kết.
        /// </summary>
        private void SetLinkedObjects(bool activated)
        {
            if (objectsToActivate != null)
            {
                for (int i = 0; i < objectsToActivate.Length; i++)
                {
                    if (objectsToActivate[i] != null)
                    {
                        objectsToActivate[i].SetActive(activated);
                    }
                }
            }

            if (objectsToDeactivate != null)
            {
                for (int i = 0; i < objectsToDeactivate.Length; i++)
                {
                    if (objectsToDeactivate[i] != null)
                    {
                        objectsToDeactivate[i].SetActive(!activated);
                    }
                }
            }
        }

        /// <summary>
        /// Phát âm thanh.
        /// </summary>
        private void PlaySound(AudioClip clip)
        {
            if (clip != null && audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmos()
        {
            Gizmos.color = isActivated
                ? new Color(0f, 1f, 0f, 0.4f)
                : new Color(1f, 0.5f, 0f, 0.4f);

            var collider = GetComponent<BoxCollider2D>();
            if (collider != null)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(collider.offset, collider.size);
            }

            // Vẽ đường nối đến đối tượng liên kết
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color(1f, 1f, 0f, 0.5f);

            if (objectsToActivate != null)
            {
                foreach (var obj in objectsToActivate)
                {
                    if (obj != null)
                    {
                        Gizmos.DrawLine(transform.position, obj.transform.position);
                    }
                }
            }

            if (objectsToDeactivate != null)
            {
                foreach (var obj in objectsToDeactivate)
                {
                    if (obj != null)
                    {
                        Gizmos.DrawLine(transform.position, obj.transform.position);
                    }
                }
            }
        }

        #endregion
    }
}
