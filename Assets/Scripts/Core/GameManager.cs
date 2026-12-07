using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoesOfTheForgotten.Core
{
    /// <summary>
    /// Trạng thái của game, dùng để quản lý luồng chơi chính.
    /// </summary>
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Dialogue,
        Cutscene,
        GameOver
    }

    /// <summary>
    /// Singleton quản lý toàn bộ trạng thái game, tiến trình chơi,
    /// và chuyển cảnh với hiệu ứng fade.
    /// Tồn tại xuyên suốt các scene (DontDestroyOnLoad).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        #region Singleton

        private static GameManager _instance;

        /// <summary>
        /// Truy cập instance duy nhất của GameManager.
        /// </summary>
        public static GameManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<GameManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[GameManager]");
                        _instance = go.AddComponent<GameManager>();
                    }
                }
                return _instance;
            }
        }

        #endregion

        #region Events

        /// <summary>
        /// Sự kiện được gọi khi trạng thái game thay đổi.
        /// Tham số: (trạng thái cũ, trạng thái mới).
        /// </summary>
        public event Action<GameState, GameState> OnGameStateChanged;

        /// <summary>
        /// Sự kiện khi người chơi thu thập một ký ức (memory).
        /// </summary>
        public event Action<string> OnMemoryCollected;

        /// <summary>
        /// Sự kiện khi một khu vực mới được mở khóa.
        /// </summary>
        public event Action<string> OnAreaUnlocked;

        #endregion

        #region Serialized Fields

        [Header("=== Cấu hình chuyển cảnh ===")]
        [SerializeField, Tooltip("Thời gian fade in/out (giây)")]
        private float _fadeDuration = 0.5f;

        [SerializeField, Tooltip("Màu fade")]
        private Color _fadeColor = Color.black;

        [Header("=== Cấu hình tiến trình ===")]
        [SerializeField, Tooltip("Danh sách ID ký ức đã thu thập (debug)")]
        private List<string> _debugCollectedMemories = new List<string>();

        #endregion

        #region Properties

        /// <summary>
        /// Trạng thái hiện tại của game.
        /// </summary>
        public GameState CurrentState { get; private set; } = GameState.MainMenu;

        /// <summary>
        /// Trạng thái trước đó của game (dùng để quay lại, ví dụ thoát pause).
        /// </summary>
        public GameState PreviousState { get; private set; } = GameState.MainMenu;

        /// <summary>
        /// Game có đang tạm dừng không.
        /// </summary>
        public bool IsPaused => CurrentState == GameState.Paused;

        /// <summary>
        /// Game có đang trong trạng thái chơi chính không.
        /// </summary>
        public bool IsPlaying => CurrentState == GameState.Playing;

        /// <summary>
        /// Tập hợp các ID ký ức đã thu thập.
        /// </summary>
        public HashSet<string> CollectedMemories { get; private set; } = new HashSet<string>();

        /// <summary>
        /// Tập hợp các khu vực đã mở khóa.
        /// </summary>
        public HashSet<string> UnlockedAreas { get; private set; } = new HashSet<string>();

        /// <summary>
        /// Cờ đánh dấu đang chuyển cảnh, tránh chuyển chồng chéo.
        /// </summary>
        public bool IsTransitioning { get; private set; }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeFadeCanvas();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        #endregion

        #region Game State

        /// <summary>
        /// Chuyển sang trạng thái game mới.
        /// Tự động xử lý TimeScale khi pause/unpause.
        /// </summary>
        /// <param name="newState">Trạng thái mới.</param>
        public void SetGameState(GameState newState)
        {
            if (CurrentState == newState) return;

            PreviousState = CurrentState;
            CurrentState = newState;

            // Xử lý TimeScale
            switch (newState)
            {
                case GameState.Paused:
                    Time.timeScale = 0f;
                    break;
                case GameState.Playing:
                    Time.timeScale = 1f;
                    break;
                case GameState.GameOver:
                    Time.timeScale = 0f;
                    break;
                default:
                    Time.timeScale = 1f;
                    break;
            }

            OnGameStateChanged?.Invoke(PreviousState, newState);
            EventManager.TriggerEvent("GameStateChanged", newState);

            Debug.Log($"[GameManager] Trạng thái: {PreviousState} → {newState}");
        }

        /// <summary>
        /// Bật/tắt tạm dừng game.
        /// </summary>
        public void TogglePause()
        {
            if (CurrentState == GameState.Paused)
            {
                SetGameState(PreviousState != GameState.Paused ? PreviousState : GameState.Playing);
            }
            else if (CurrentState == GameState.Playing)
            {
                SetGameState(GameState.Paused);
            }
        }

        /// <summary>
        /// Chuyển sang trạng thái GameOver.
        /// </summary>
        public void GameOver()
        {
            SetGameState(GameState.GameOver);
        }

        /// <summary>
        /// Tiếp tục chơi từ trạng thái hiện tại (reset TimeScale).
        /// </summary>
        public void ResumeGame()
        {
            SetGameState(GameState.Playing);
        }

        #endregion

        #region Progress Tracking

        /// <summary>
        /// Thu thập một ký ức. Nếu đã có thì bỏ qua.
        /// </summary>
        /// <param name="memoryId">ID duy nhất của ký ức.</param>
        /// <returns>True nếu đây là ký ức mới.</returns>
        public bool CollectMemory(string memoryId)
        {
            if (string.IsNullOrEmpty(memoryId)) return false;

            if (CollectedMemories.Add(memoryId))
            {
                _debugCollectedMemories.Add(memoryId);
                OnMemoryCollected?.Invoke(memoryId);
                EventManager.TriggerEvent("MemoryCollected", memoryId);
                Debug.Log($"[GameManager] Thu thập ký ức: {memoryId} (Tổng: {CollectedMemories.Count})");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Kiểm tra xem ký ức đã được thu thập chưa.
        /// </summary>
        /// <param name="memoryId">ID ký ức cần kiểm tra.</param>
        public bool HasMemory(string memoryId)
        {
            return CollectedMemories.Contains(memoryId);
        }

        /// <summary>
        /// Mở khóa một khu vực mới.
        /// </summary>
        /// <param name="areaId">ID khu vực.</param>
        /// <returns>True nếu đây là khu vực mới được mở.</returns>
        public bool UnlockArea(string areaId)
        {
            if (string.IsNullOrEmpty(areaId)) return false;

            if (UnlockedAreas.Add(areaId))
            {
                OnAreaUnlocked?.Invoke(areaId);
                EventManager.TriggerEvent("AreaUnlocked", areaId);
                Debug.Log($"[GameManager] Mở khóa khu vực: {areaId}");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Kiểm tra xem khu vực đã được mở khóa chưa.
        /// </summary>
        /// <param name="areaId">ID khu vực.</param>
        public bool IsAreaUnlocked(string areaId)
        {
            return UnlockedAreas.Contains(areaId);
        }

        /// <summary>
        /// Đặt lại toàn bộ tiến trình (new game).
        /// </summary>
        public void ResetProgress()
        {
            CollectedMemories.Clear();
            UnlockedAreas.Clear();
            _debugCollectedMemories.Clear();
            Debug.Log("[GameManager] Đã reset toàn bộ tiến trình.");
        }

        /// <summary>
        /// Nạp tiến trình từ dữ liệu save.
        /// </summary>
        /// <param name="memories">Danh sách ký ức đã thu thập.</param>
        /// <param name="areas">Danh sách khu vực đã mở khóa.</param>
        public void LoadProgress(IEnumerable<string> memories, IEnumerable<string> areas)
        {
            CollectedMemories = new HashSet<string>(memories ?? Array.Empty<string>());
            UnlockedAreas = new HashSet<string>(areas ?? Array.Empty<string>());
            _debugCollectedMemories = new List<string>(CollectedMemories);
        }

        #endregion

        #region Scene Transition

        /// <summary>
        /// Chuyển scene với hiệu ứng fade.
        /// </summary>
        /// <param name="sceneName">Tên scene đích.</param>
        /// <param name="onComplete">Callback khi chuyển xong (tuỳ chọn).</param>
        public void TransitionToScene(string sceneName, Action onComplete = null)
        {
            if (IsTransitioning)
            {
                Debug.LogWarning("[GameManager] Đang chuyển cảnh, bỏ qua yêu cầu mới.");
                return;
            }

            StartCoroutine(TransitionCoroutine(sceneName, onComplete));
        }

        /// <summary>
        /// Coroutine thực hiện chuyển cảnh với fade out → load → fade in.
        /// </summary>
        private IEnumerator TransitionCoroutine(string sceneName, Action onComplete)
        {
            IsTransitioning = true;

            // Fade out
            yield return StartCoroutine(FadeCoroutine(0f, 1f));

            // Load scene
            var asyncOp = SceneManager.LoadSceneAsync(sceneName);
            if (asyncOp != null)
            {
                while (!asyncOp.isDone)
                {
                    yield return null;
                }
            }

            // Fade in
            yield return StartCoroutine(FadeCoroutine(1f, 0f));

            IsTransitioning = false;
            onComplete?.Invoke();
        }

        #endregion

        #region Fade System

        private CanvasGroup _fadeCanvasGroup;
        private Canvas _fadeCanvas;

        /// <summary>
        /// Tạo Canvas dùng cho hiệu ứng fade, nếu chưa tồn tại.
        /// </summary>
        private void InitializeFadeCanvas()
        {
            // Tạo Canvas con cho fade
            var fadeGO = new GameObject("FadeCanvas");
            fadeGO.transform.SetParent(transform);

            _fadeCanvas = fadeGO.AddComponent<Canvas>();
            _fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _fadeCanvas.sortingOrder = 9999; // Luôn hiển thị trên cùng

            fadeGO.AddComponent<UnityEngine.UI.CanvasScaler>();

            _fadeCanvasGroup = fadeGO.AddComponent<CanvasGroup>();
            _fadeCanvasGroup.alpha = 0f;
            _fadeCanvasGroup.blocksRaycasts = false;
            _fadeCanvasGroup.interactable = false;

            // Tạo panel tối phủ toàn màn hình
            var panelGO = new GameObject("FadePanel");
            panelGO.transform.SetParent(fadeGO.transform, false);

            var image = panelGO.AddComponent<UnityEngine.UI.Image>();
            image.color = _fadeColor;
            image.raycastTarget = false;

            var rect = panelGO.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Coroutine thực hiện fade từ alpha bắt đầu đến alpha kết thúc.
        /// </summary>
        /// <param name="from">Giá trị alpha bắt đầu (0-1).</param>
        /// <param name="to">Giá trị alpha kết thúc (0-1).</param>
        private IEnumerator FadeCoroutine(float from, float to)
        {
            if (_fadeCanvasGroup == null) yield break;

            _fadeCanvasGroup.blocksRaycasts = true;
            float elapsed = 0f;

            while (elapsed < _fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / _fadeDuration);
                _fadeCanvasGroup.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }

            _fadeCanvasGroup.alpha = to;
            _fadeCanvasGroup.blocksRaycasts = to > 0.5f;
        }

        /// <summary>
        /// Thực hiện fade out (tối dần) rồi gọi callback.
        /// </summary>
        public void FadeOut(Action onComplete = null)
        {
            StartCoroutine(FadeOutCoroutine(onComplete));
        }

        /// <summary>
        /// Thực hiện fade in (sáng dần) rồi gọi callback.
        /// </summary>
        public void FadeIn(Action onComplete = null)
        {
            StartCoroutine(FadeInCoroutine(onComplete));
        }

        private IEnumerator FadeOutCoroutine(Action onComplete)
        {
            yield return StartCoroutine(FadeCoroutine(0f, 1f));
            onComplete?.Invoke();
        }

        private IEnumerator FadeInCoroutine(Action onComplete)
        {
            yield return StartCoroutine(FadeCoroutine(1f, 0f));
            onComplete?.Invoke();
        }

        #endregion
    }
}
