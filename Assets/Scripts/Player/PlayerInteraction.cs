using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using EchoesOfTheForgotten.Interfaces;

namespace EchoesOfTheForgotten.Player
{
    /// <summary>
    /// Loại tương tác được hỗ trợ.
    /// </summary>
    public enum InteractionType
    {
        /// <summary>Tương tác mặc định (nói chuyện, đọc bảng...).</summary>
        Default,

        /// <summary>Nhặt vật phẩm.</summary>
        Pickup,

        /// <summary>Mở cửa, hòm, v.v.</summary>
        Open,

        /// <summary>Kích hoạt cơ quan (lever, button...).</summary>
        Activate,

        /// <summary>Đọc sách, cuộn giấy, v.v.</summary>
        Examine,

        /// <summary>Nói chuyện với NPC.</summary>
        Talk,

        /// <summary>Nạp năng lượng đèn tại soul lamp.</summary>
        Recharge
    }

    /// <summary>
    /// Hệ thống tương tác cho Lumi.
    /// Phát hiện các đối tượng IInteractable trong tầm bằng OverlapCircle,
    /// hiển thị prompt tương tác, và xử lý input tương tác.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        #region Serialized Fields

        [Header("=== PHÁT HIỆN ===")]
        [SerializeField, Tooltip("Bán kính phát hiện đối tượng tương tác")]
        private float _interactionRadius = 1.5f;

        [SerializeField, Tooltip("Layer của đối tượng tương tác")]
        private LayerMask _interactableLayer;

        [SerializeField, Tooltip("Tần suất kiểm tra đối tượng tương tác (giây)")]
        private float _checkInterval = 0.1f;

        [SerializeField, Tooltip("Điểm kiểm tra tương tác (mặc định: transform)")]
        private Transform _interactionPoint;

        [Header("=== INPUT ===")]
        [SerializeField, Tooltip("Input Action cho tương tác")]
        private InputActionReference _interactAction;

        [Header("=== PROMPT ===")]
        [SerializeField, Tooltip("GameObject chứa UI prompt tương tác")]
        private GameObject _interactionPromptUI;

        [SerializeField, Tooltip("TMPro text hiển thị nội dung prompt")]
        private TMPro.TextMeshProUGUI _promptText;

        [SerializeField, Tooltip("Offset hiển thị prompt so với đối tượng")]
        private Vector3 _promptOffset = new Vector3(0f, 1.5f, 0f);

        #endregion

        #region Events

        /// <summary>
        /// Sự kiện khi bắt đầu focus vào đối tượng tương tác. Tham số: IInteractable.
        /// </summary>
        public event Action<IInteractable> OnInteractableFocused;

        /// <summary>
        /// Sự kiện khi mất focus khỏi đối tượng. Tham số: IInteractable.
        /// </summary>
        public event Action<IInteractable> OnInteractableUnfocused;

        /// <summary>
        /// Sự kiện khi thực hiện tương tác thành công. Tham số: IInteractable.
        /// </summary>
        public event Action<IInteractable> OnInteracted;

        #endregion

        #region Public Properties

        /// <summary>Đối tượng tương tác gần nhất hiện tại.</summary>
        public IInteractable CurrentInteractable { get; private set; }

        /// <summary>Có đối tượng tương tác trong tầm không.</summary>
        public bool HasInteractable => _currentInteractableObject != null && CurrentInteractable != null;

        /// <summary>Cho phép tương tác không (tắt khi trong dialogue, cutscene...).</summary>
        public bool CanInteract { get; set; } = true;

        #endregion

        #region Private Fields

        private readonly Collider2D[] _overlapBuffer = new Collider2D[16];
        private float _checkTimer;
        private GameObject _currentInteractableObject;

        #endregion

        #region Unity Lifecycle

        private void OnEnable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.Enable();
                _interactAction.action.started += OnInteractInput;
            }
        }

        private void OnDisable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.started -= OnInteractInput;
            }

            ClearCurrentInteractable();
        }

        private void Update()
        {
            _checkTimer -= Time.deltaTime;
            if (_checkTimer <= 0f)
            {
                _checkTimer = _checkInterval;
                ScanForInteractables();
            }

            UpdatePromptPosition();
        }

        #endregion

        #region Input

        private void OnInteractInput(InputAction.CallbackContext ctx)
        {
            if (!CanInteract) return;

            TryInteract();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Cố gắng tương tác với đối tượng gần nhất.
        /// </summary>
        /// <returns>True nếu tương tác thành công.</returns>
        public bool TryInteract()
        {
            if (!CanInteract || _currentInteractableObject == null || CurrentInteractable == null) return false;
            if (!CurrentInteractable.CanInteract) return false;

            CurrentInteractable.Interact();
            OnInteracted?.Invoke(CurrentInteractable);
            return true;
        }

        /// <summary>
        /// Buộc quét lại đối tượng tương tác ngay lập tức.
        /// </summary>
        public void ForceRescan()
        {
            ScanForInteractables();
        }

        #endregion

        #region Private Methods

        private void ScanForInteractables()
        {
            Vector3 checkPos = _interactionPoint != null
                ? _interactionPoint.position
                : transform.position;

            int count = Physics2D.OverlapCircle(
                checkPos, _interactionRadius,
                new ContactFilter2D { useLayerMask = true, layerMask = _interactableLayer, useTriggers = Physics2D.queriesHitTriggers },
                _overlapBuffer
            );

            IInteractable closest = null;
            GameObject closestObj = null;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var interactable = _overlapBuffer[i].GetComponentInParent<IInteractable>();
                if (interactable == null || !interactable.CanInteract) continue;

                float dist = Vector2.Distance(checkPos, _overlapBuffer[i].transform.position);
                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closest = interactable;
                    closestObj = ((Component)interactable).gameObject;
                }
            }

            // Đối tượng thay đổi
            if (closest != CurrentInteractable)
            {
                ClearCurrentInteractable();

                if (closest != null)
                {
                    SetCurrentInteractable(closest, closestObj);
                }
            }
            // Đối tượng hiện tại không còn tương tác được
            else if (CurrentInteractable != null && !CurrentInteractable.CanInteract)
            {
                ClearCurrentInteractable();
            }
        }

        private void SetCurrentInteractable(IInteractable interactable, GameObject obj)
        {
            CurrentInteractable = interactable;
            _currentInteractableObject = obj;

            OnInteractableFocused?.Invoke(interactable);

            ShowPrompt(interactable.GetInteractionPrompt());
        }

        private void ClearCurrentInteractable()
        {
            if (_currentInteractableObject != null && CurrentInteractable != null)
            {

                OnInteractableUnfocused?.Invoke(CurrentInteractable);
            }

            CurrentInteractable = null;
            _currentInteractableObject = null;
            HidePrompt();
        }

        private void ShowPrompt(string text)
        {
            if (_interactionPromptUI != null)
                _interactionPromptUI.SetActive(true);

            if (_promptText != null)
                _promptText.text = text;
        }

        private void HidePrompt()
        {
            if (_interactionPromptUI != null)
                _interactionPromptUI.SetActive(false);
        }

        private void UpdatePromptPosition()
        {
            if (_interactionPromptUI == null || _currentInteractableObject == null) return;

            // Di chuyển prompt UI theo đối tượng tương tác
            var rectTransform = _interactionPromptUI.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                Vector3 worldPos = _currentInteractableObject.transform.position + _promptOffset;
                if (Camera.main != null)
                {
                    Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);
                    rectTransform.position = screenPos;
                }
            }
        }

        #endregion

        #region Debug

        private void OnDrawGizmosSelected()
        {
            Vector3 checkPos = _interactionPoint != null
                ? _interactionPoint.position
                : transform.position;

            Gizmos.color = HasInteractable ? Color.green : Color.white;
            Gizmos.DrawWireSphere(checkPos, _interactionRadius);
        }

        #endregion
    }
}
