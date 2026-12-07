using UnityEngine;
using System;
using System.Collections.Generic;

namespace EchoesOfTheForgotten.Puzzle
{
    /// <summary>
    /// Phân loại puzzle trong game.
    /// </summary>
    public enum PuzzleType
    {
        /// <summary>Puzzle dựa trên công tắc (bật/tắt theo thứ tự).</summary>
        Switch,
        /// <summary>Puzzle dựa trên ánh sáng (hướng tia sáng bằng gương).</summary>
        Light,
        /// <summary>Puzzle dựa trên trí nhớ (ghi nhớ trình tự).</summary>
        Memory
    }

    /// <summary>
    /// Trạng thái của puzzle.
    /// </summary>
    public enum PuzzleState
    {
        /// <summary>Puzzle chưa bắt đầu.</summary>
        Inactive,
        /// <summary>Puzzle đang được giải.</summary>
        InProgress,
        /// <summary>Puzzle đã được giải.</summary>
        Solved,
        /// <summary>Puzzle thất bại, cần reset.</summary>
        Failed
    }

    /// <summary>
    /// Quản lý hệ thống puzzle - Theo dõi trạng thái, thứ tự công tắc,
    /// xác nhận giải pháp, và kích hoạt phần thưởng.
    /// </summary>
    public class PuzzleManager : MonoBehaviour
    {
        #region Serialized Fields

        [Header("=== CẤU HÌNH PUZZLE ===")]

        [Tooltip("ID duy nhất của puzzle")]
        [SerializeField] private string puzzleId;

        [Tooltip("Loại puzzle")]
        [SerializeField] private PuzzleType puzzleType = PuzzleType.Switch;

        [Tooltip("Puzzle có thể giải lại sau khi hoàn thành không")]
        [SerializeField] private bool isReplayable = false;

        [Tooltip("Tự động reset khi thất bại")]
        [SerializeField] private bool autoResetOnFail = true;

        [Tooltip("Thời gian chờ trước khi auto-reset (giây)")]
        [SerializeField] private float autoResetDelay = 2f;

        [Header("=== CÔNG TẮC (SWITCH PUZZLE) ===")]

        [Tooltip("Thứ tự đúng để kích hoạt công tắc (theo chỉ số)")]
        [SerializeField] private int[] correctSwitchOrder;

        [Tooltip("Tất cả công tắc phải bật cùng lúc (không cần thứ tự)")]
        [SerializeField] private bool requireSimultaneous = false;

        [Header("=== PHẦN THƯỞNG ===")]

        [Tooltip("Các đối tượng được kích hoạt khi puzzle hoàn thành")]
        [SerializeField] private GameObject[] rewardObjects;

        [Tooltip("Các đối tượng bị hủy kích hoạt khi puzzle hoàn thành (ví dụ: cửa rào)")]
        [SerializeField] private GameObject[] objectsToDisable;

        [Header("=== ÂM THANH ===")]

        [Tooltip("Âm thanh khi puzzle được giải")]
        [SerializeField] private AudioClip solvedSound;

        [Tooltip("Âm thanh khi puzzle thất bại")]
        [SerializeField] private AudioClip failedSound;

        [Tooltip("Âm thanh khi tiến hành đúng một bước")]
        [SerializeField] private AudioClip correctStepSound;

        [Header("=== HIỆU ỨNG ===")]

        [Tooltip("Hệ thống hạt khi puzzle hoàn thành")]
        [SerializeField] private ParticleSystem solvedParticles;

        #endregion

        #region Private Fields

        /// <summary>Trạng thái hiện tại của puzzle.</summary>
        private PuzzleState currentState = PuzzleState.Inactive;

        /// <summary>Danh sách thứ tự công tắc mà người chơi đã kích hoạt.</summary>
        private readonly List<int> playerSwitchOrder = new List<int>();

        /// <summary>Tổng số công tắc đang bật.</summary>
        private int activeSwitchCount;
        private readonly HashSet<int> activeSwitches = new HashSet<int>();

        /// <summary>Tổng số công tắc được quản lý.</summary>
        private int totalSwitchCount;
        private readonly HashSet<PressureSwitch> switches = new HashSet<PressureSwitch>();

        public void RegisterSwitch(PressureSwitch pressureSwitch)
        {
            if (pressureSwitch != null) switches.Add(pressureSwitch);
            totalSwitchCount = switches.Count;
        }

        public void UnregisterSwitch(PressureSwitch pressureSwitch)
        {
            switches.Remove(pressureSwitch);
            totalSwitchCount = switches.Count;
        }

        /// <summary>AudioSource cho âm thanh.</summary>
        private AudioSource audioSource;

        #endregion

        #region Events

        /// <summary>
        /// Sự kiện khi puzzle được giải xong.
        /// Tham số: puzzle ID.
        /// </summary>
        public event Action<string> OnPuzzleSolved;

        /// <summary>
        /// Sự kiện khi puzzle thất bại.
        /// Tham số: puzzle ID.
        /// </summary>
        public event Action<string> OnPuzzleFailed;

        /// <summary>
        /// Sự kiện khi puzzle được reset.
        /// Tham số: puzzle ID.
        /// </summary>
        public event Action<string> OnPuzzleReset;

        /// <summary>
        /// Sự kiện khi trạng thái puzzle thay đổi.
        /// Tham số: (puzzle ID, trạng thái mới).
        /// </summary>
        public event Action<string, PuzzleState> OnStateChanged;

        #endregion

        #region Public Properties

        /// <summary>
        /// ID của puzzle.
        /// </summary>
        public string PuzzleId => puzzleId;

        /// <summary>
        /// Loại puzzle.
        /// </summary>
        public PuzzleType Type => puzzleType;

        /// <summary>
        /// Trạng thái hiện tại.
        /// </summary>
        public PuzzleState CurrentState => currentState;

        /// <summary>
        /// Puzzle đã được giải hay chưa.
        /// </summary>
        public bool IsSolved => currentState == PuzzleState.Solved;

        /// <summary>
        /// Tiến trình hiện tại (0-1).
        /// </summary>
        public float Progress
        {
            get
            {
                if (correctSwitchOrder == null || correctSwitchOrder.Length == 0)
                    return 0f;
                return (float)playerSwitchOrder.Count / correctSwitchOrder.Length;
            }
        }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }

            if (string.IsNullOrEmpty(puzzleId))
            {
                puzzleId = $"puzzle_{gameObject.name}_{GetEntityId()}";
            }
        }

        private void Start()
        {
            // Ẩn phần thưởng ban đầu
            SetRewardObjectsActive(false);
        }

        #endregion

        #region Public Methods - Quản lý trạng thái

        /// <summary>
        /// Bắt đầu puzzle.
        /// </summary>
        public void StartPuzzle()
        {
            if (currentState == PuzzleState.Solved && !isReplayable) return;
            CancelInvoke(nameof(ResetPuzzle));

            SetState(PuzzleState.InProgress);
            playerSwitchOrder.Clear();
            SetRewardObjectsActive(false);
            activeSwitchCount = 0;
            activeSwitches.Clear();

            Debug.Log($"[PuzzleManager] Bắt đầu puzzle: {puzzleId} (Loại: {puzzleType})");
        }

        /// <summary>
        /// Reset puzzle về trạng thái ban đầu.
        /// </summary>
        public void ResetPuzzle()
        {
            CancelInvoke(nameof(ResetPuzzle));
            playerSwitchOrder.Clear();
            activeSwitchCount = 0;
            activeSwitches.Clear();
            foreach (var pressureSwitch in switches)
                if (pressureSwitch != null) pressureSwitch.ResetSwitch();

            SetState(PuzzleState.Inactive);
            SetRewardObjectsActive(false);

            OnPuzzleReset?.Invoke(puzzleId);

            Debug.Log($"[PuzzleManager] Reset puzzle: {puzzleId}");
        }

        /// <summary>
        /// Buộc puzzle thành trạng thái đã giải (dùng cho debug hoặc loading save).
        /// </summary>
        public void ForceComplete()
        {
            CompletePuzzle();
        }

        #endregion

        #region Public Methods - Tương tác Switch

        /// <summary>
        /// Đăng ký một công tắc được kích hoạt.
        /// Dùng cho Switch Puzzle.
        /// </summary>
        /// <param name="switchIndex">Chỉ số của công tắc (bắt đầu từ 0).</param>
        public void RegisterSwitchActivated(int switchIndex)
        {
            if (currentState == PuzzleState.Solved && !isReplayable) return;
            if (currentState == PuzzleState.Failed) return;
            if (currentState == PuzzleState.Solved && isReplayable && !requireSimultaneous)
                StartPuzzle();

            // Tự động bắt đầu nếu chưa
            if (currentState == PuzzleState.Inactive)
            {
                StartPuzzle();
            }

            if (!activeSwitches.Add(switchIndex)) return;
            activeSwitchCount = activeSwitches.Count;
            playerSwitchOrder.Add(switchIndex);

            PlaySound(correctStepSound);

            Debug.Log($"[PuzzleManager] Công tắc {switchIndex} được kích hoạt. " +
                     $"Tiến trình: {playerSwitchOrder.Count}/{correctSwitchOrder?.Length ?? 0}");

            // Kiểm tra giải pháp
            ValidateSolution();
        }

        /// <summary>
        /// Đăng ký một công tắc được hủy kích hoạt.
        /// </summary>
        /// <param name="switchIndex">Chỉ số của công tắc.</param>
        public void RegisterSwitchDeactivated(int switchIndex)
        {
            activeSwitches.Remove(switchIndex);
            activeSwitchCount = activeSwitches.Count;

            if (requireSimultaneous)
            {
                if (currentState == PuzzleState.Solved && isReplayable)
                {
                    SetState(PuzzleState.InProgress);
                    SetRewardObjectsActive(false);
                }
                // Với chế độ đồng thời, cần kiểm tra lại
                ValidateSolution();
            }
        }

        /// <summary>
        /// Thiết lập tổng số công tắc trong puzzle.
        /// </summary>
        /// <param name="count">Số lượng công tắc.</param>
        public void SetTotalSwitchCount(int count)
        {
            totalSwitchCount = count;
        }

        #endregion

        #region Public Methods - Tương tác Light Puzzle

        /// <summary>
        /// Thông báo rằng tia sáng đã chạm đích.
        /// Dùng cho Light Puzzle.
        /// </summary>
        public void NotifyLightBeamComplete()
        {
            if (currentState == PuzzleState.Solved && !isReplayable) return;
            if (puzzleType != PuzzleType.Light) return;

            CompletePuzzle();
        }

        /// <summary>
        /// Thông báo rằng tia sáng mất kết nối với đích.
        /// </summary>
        public void NotifyLightBeamBroken()
        {
            if (currentState != PuzzleState.Solved) return;
            if (!isReplayable) return;

            // Chỉ reset nếu puzzle có thể giải lại
            SetState(PuzzleState.InProgress);
            SetRewardObjectsActive(false);
        }

        #endregion

        #region Public Methods - Memory Puzzle

        /// <summary>
        /// Kiểm tra chuỗi trí nhớ của người chơi.
        /// Dùng cho Memory Puzzle.
        /// </summary>
        /// <param name="playerSequence">Chuỗi mà người chơi đã nhập.</param>
        /// <param name="correctSequence">Chuỗi đúng.</param>
        /// <returns>True nếu đúng.</returns>
        public bool ValidateMemorySequence(int[] playerSequence, int[] correctSequence)
        {
            if (playerSequence == null || correctSequence == null) return false;
            if (playerSequence.Length != correctSequence.Length) return false;

            for (int i = 0; i < playerSequence.Length; i++)
            {
                if (playerSequence[i] != correctSequence[i])
                {
                    FailPuzzle();
                    return false;
                }
            }

            CompletePuzzle();
            return true;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Kiểm tra xem người chơi đã giải đúng puzzle chưa.
        /// </summary>
        private void ValidateSolution()
        {
            switch (puzzleType)
            {
                case PuzzleType.Switch:
                    ValidateSwitchPuzzle();
                    break;

                case PuzzleType.Light:
                    // Light puzzle được kiểm tra từ LightBeamPuzzle
                    break;

                case PuzzleType.Memory:
                    // Memory puzzle được kiểm tra từ ValidateMemorySequence
                    break;
            }
        }

        /// <summary>
        /// Kiểm tra giải pháp cho Switch Puzzle.
        /// </summary>
        private void ValidateSwitchPuzzle()
        {
            if (requireSimultaneous)
            {
                // Chế độ đồng thời: tất cả công tắc phải bật
                if (activeSwitchCount >= totalSwitchCount && totalSwitchCount > 0)
                {
                    CompletePuzzle();
                }
                return;
            }

            // Chế độ thứ tự: kiểm tra thứ tự kích hoạt
            if (correctSwitchOrder == null || correctSwitchOrder.Length == 0) return;

            int currentIndex = playerSwitchOrder.Count - 1;
            if (currentIndex < 0) return;
            if (currentIndex >= correctSwitchOrder.Length)
            {
                FailPuzzle();
                return;
            }

            // Kiểm tra bước hiện tại có đúng không
            if (playerSwitchOrder[currentIndex] != correctSwitchOrder[currentIndex])
            {
                // Sai thứ tự
                FailPuzzle();
                return;
            }

            // Kiểm tra đã hoàn thành chưa
            if (playerSwitchOrder.Count == correctSwitchOrder.Length)
            {
                CompletePuzzle();
            }
        }

        /// <summary>
        /// Hoàn thành puzzle.
        /// </summary>
        private void CompletePuzzle()
        {
            if (currentState == PuzzleState.Solved) return;
            CancelInvoke(nameof(ResetPuzzle));
            SetState(PuzzleState.Solved);
            SetRewardObjectsActive(true);

            // Hiệu ứng
            PlaySound(solvedSound);
            if (solvedParticles != null) solvedParticles.Play();

            OnPuzzleSolved?.Invoke(puzzleId);

            Debug.Log($"[PuzzleManager] ★ Puzzle đã giải: {puzzleId}!");
        }

        /// <summary>
        /// Puzzle thất bại.
        /// </summary>
        private void FailPuzzle()
        {
            SetState(PuzzleState.Failed);
            PlaySound(failedSound);

            OnPuzzleFailed?.Invoke(puzzleId);

            Debug.Log($"[PuzzleManager] ✗ Puzzle thất bại: {puzzleId}");

            // Auto-reset nếu được cấu hình
            if (autoResetOnFail)
            {
                Invoke(nameof(ResetPuzzle), autoResetDelay);
            }
        }

        /// <summary>
        /// Thiết lập trạng thái mới.
        /// </summary>
        private void SetState(PuzzleState newState)
        {
            if (currentState == newState) return;

            currentState = newState;
            OnStateChanged?.Invoke(puzzleId, newState);
        }

        /// <summary>
        /// Bật/tắt đối tượng phần thưởng.
        /// </summary>
        private void SetRewardObjectsActive(bool active)
        {
            if (rewardObjects != null)
            {
                for (int i = 0; i < rewardObjects.Length; i++)
                {
                    if (rewardObjects[i] != null)
                    {
                        rewardObjects[i].SetActive(active);
                    }
                }
            }

            if (objectsToDisable != null)
            {
                for (int i = 0; i < objectsToDisable.Length; i++)
                {
                    if (objectsToDisable[i] != null)
                    {
                        objectsToDisable[i].SetActive(!active);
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
    }
}
