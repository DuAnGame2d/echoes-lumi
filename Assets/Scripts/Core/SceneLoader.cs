using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoesOfTheForgotten.Core
{
    /// <summary>
    /// Hệ thống tải scene nâng cao: tải bất đồng bộ (async) với thanh tiến trình,
    /// màn hình loading, và hiệu ứng fade chuyển cảnh.
    /// Hoạt động phối hợp với GameManager cho fade transitions.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        #region Singleton

        private static SceneLoader _instance;

        /// <summary>
        /// Truy cập instance duy nhất của SceneLoader.
        /// </summary>
        public static SceneLoader Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<SceneLoader>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[SceneLoader]");
                        _instance = go.AddComponent<SceneLoader>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        #endregion

        #region Events

        /// <summary>
        /// Sự kiện cập nhật tiến trình tải (0.0 → 1.0).
        /// </summary>
        public event Action<float> OnLoadProgress;

        /// <summary>
        /// Sự kiện khi bắt đầu tải scene mới.
        /// Tham số: tên scene đang tải.
        /// </summary>
        public event Action<string> OnLoadStarted;

        /// <summary>
        /// Sự kiện khi tải scene hoàn tất.
        /// Tham số: tên scene đã tải.
        /// </summary>
        public event Action<string> OnLoadCompleted;

        #endregion

        #region Serialized Fields

        [Header("=== Cấu hình Loading ===")]
        [SerializeField, Tooltip("Tên scene Loading Screen (để trống nếu không dùng)")]
        private string _loadingSceneName = "LoadingScreen";

        [SerializeField, Tooltip("Thời gian hiển thị loading tối thiểu (giây)")]
        private float _minimumLoadingTime = 1f;

        [SerializeField, Tooltip("Thời gian fade in/out (giây)")]
        private float _fadeDuration = 0.5f;

        [SerializeField, Tooltip("Đợi người chơi nhấn phím sau khi load xong")]
        private bool _waitForInput;

        [SerializeField, Tooltip("Phím để tiếp tục sau loading")]
        private KeyCode _continueKey = KeyCode.Space;

        #endregion

        #region Properties

        /// <summary>
        /// Scene đang tải hiện tại (null nếu không đang tải).
        /// </summary>
        public string CurrentlyLoadingScene { get; private set; }

        /// <summary>
        /// Tiến trình tải hiện tại (0.0 → 1.0).
        /// </summary>
        public float CurrentProgress { get; private set; }

        /// <summary>
        /// Có đang trong quá trình tải scene không.
        /// </summary>
        public bool IsLoading { get; private set; }

        /// <summary>
        /// Tên scene hiện tại.
        /// </summary>
        public string ActiveSceneName => SceneManager.GetActiveScene().name;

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
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        #endregion

        #region Public Methods - Tải Scene

        /// <summary>
        /// Tải scene trực tiếp với hiệu ứng fade (không qua loading screen).
        /// Phù hợp cho scene nhỏ, chuyển cảnh nhanh.
        /// </summary>
        /// <param name="sceneName">Tên scene cần tải.</param>
        /// <param name="onComplete">Callback khi hoàn tất (tuỳ chọn).</param>
        public void LoadScene(string sceneName, Action onComplete = null)
        {
            if (IsLoading)
            {
                Debug.LogWarning("[SceneLoader] Đang tải scene khác, bỏ qua.");
                return;
            }

            StartCoroutine(LoadSceneDirectCoroutine(sceneName, onComplete));
        }

        /// <summary>
        /// Tải scene qua loading screen với thanh tiến trình.
        /// Phù hợp cho scene lớn cần thời gian load.
        /// </summary>
        /// <param name="sceneName">Tên scene đích.</param>
        /// <param name="onComplete">Callback khi hoàn tất (tuỳ chọn).</param>
        public void LoadSceneWithLoadingScreen(string sceneName, Action onComplete = null)
        {
            if (IsLoading)
            {
                Debug.LogWarning("[SceneLoader] Đang tải scene khác, bỏ qua.");
                return;
            }

            StartCoroutine(LoadSceneWithLoadingCoroutine(sceneName, onComplete));
        }

        /// <summary>
        /// Tải scene theo build index.
        /// </summary>
        /// <param name="buildIndex">Index trong Build Settings.</param>
        /// <param name="useLoadingScreen">Có dùng loading screen không.</param>
        public void LoadSceneByIndex(int buildIndex, bool useLoadingScreen = false)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(buildIndex);
            if (string.IsNullOrEmpty(scenePath))
            {
                Debug.LogError($"[SceneLoader] Không tìm thấy scene với build index: {buildIndex}");
                return;
            }

            // Lấy tên scene từ đường dẫn
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);

            if (useLoadingScreen)
                LoadSceneWithLoadingScreen(sceneName);
            else
                LoadScene(sceneName);
        }

        /// <summary>
        /// Tải lại scene hiện tại.
        /// </summary>
        /// <param name="useLoadingScreen">Có dùng loading screen không.</param>
        public void ReloadCurrentScene(bool useLoadingScreen = false)
        {
            string currentScene = ActiveSceneName;

            if (useLoadingScreen)
                LoadSceneWithLoadingScreen(currentScene);
            else
                LoadScene(currentScene);
        }

        /// <summary>
        /// Tải thêm scene (additive) - không thay thế scene hiện tại.
        /// </summary>
        /// <param name="sceneName">Tên scene cần tải thêm.</param>
        /// <param name="onComplete">Callback khi hoàn tất.</param>
        public void LoadSceneAdditive(string sceneName, Action onComplete = null)
        {
            StartCoroutine(LoadAdditiveCoroutine(sceneName, onComplete));
        }

        /// <summary>
        /// Gỡ bỏ scene đã tải additive.
        /// </summary>
        /// <param name="sceneName">Tên scene cần gỡ.</param>
        /// <param name="onComplete">Callback khi hoàn tất.</param>
        public void UnloadScene(string sceneName, Action onComplete = null)
        {
            StartCoroutine(UnloadSceneCoroutine(sceneName, onComplete));
        }

        #endregion

        #region Coroutines - Tải trực tiếp

        /// <summary>
        /// Coroutine tải scene trực tiếp: fade out → load async → fade in.
        /// </summary>
        private IEnumerator LoadSceneDirectCoroutine(string sceneName, Action onComplete)
        {
            IsLoading = true;
            CurrentlyLoadingScene = sceneName;
            CurrentProgress = 0f;

            OnLoadStarted?.Invoke(sceneName);
            EventManager.TriggerEvent("SceneLoadStarted", sceneName);

            // Fade out
            yield return StartCoroutine(FadeOut());

            // Tải scene async
            var asyncOp = SceneManager.LoadSceneAsync(sceneName);
            if (asyncOp == null)
            {
                Debug.LogError($"[SceneLoader] Không thể tải scene: {sceneName}");
                IsLoading = false;
                yield return StartCoroutine(FadeIn());
                yield break;
            }

            asyncOp.allowSceneActivation = true;

            while (!asyncOp.isDone)
            {
                // Chuyển đổi progress: Unity trả về 0-0.9, ta map thành 0-1
                CurrentProgress = Mathf.Clamp01(asyncOp.progress / 0.9f);
                OnLoadProgress?.Invoke(CurrentProgress);
                yield return null;
            }

            CurrentProgress = 1f;
            OnLoadProgress?.Invoke(1f);

            // Fade in
            yield return StartCoroutine(FadeIn());

            CompleteLoading(sceneName, onComplete);
        }

        #endregion

        #region Coroutines - Loading Screen

        /// <summary>
        /// Coroutine tải scene qua loading screen:
        /// fade out → loading scene → load target async → fade out → target scene → fade in.
        /// </summary>
        private IEnumerator LoadSceneWithLoadingCoroutine(string targetScene, Action onComplete)
        {
            IsLoading = true;
            CurrentlyLoadingScene = targetScene;
            CurrentProgress = 0f;

            OnLoadStarted?.Invoke(targetScene);
            EventManager.TriggerEvent("SceneLoadStarted", targetScene);

            // Fade out scene hiện tại
            yield return StartCoroutine(FadeOut());

            // Tải loading screen
            if (!string.IsNullOrEmpty(_loadingSceneName))
            {
                var loadingOp = SceneManager.LoadSceneAsync(_loadingSceneName);
                if (loadingOp != null)
                {
                    while (!loadingOp.isDone) yield return null;
                }

                // Fade in loading screen
                yield return StartCoroutine(FadeIn());
            }

            // Bắt đầu tải scene đích (chưa kích hoạt)
            var asyncOp = SceneManager.LoadSceneAsync(targetScene);
            if (asyncOp == null)
            {
                Debug.LogError($"[SceneLoader] Không thể tải scene: {targetScene}");
                IsLoading = false;
                yield break;
            }

            asyncOp.allowSceneActivation = false;

            float elapsedTime = 0f;

            // Cập nhật tiến trình cho đến khi sẵn sàng kích hoạt (0.9)
            while (asyncOp.progress < 0.9f)
            {
                elapsedTime += Time.unscaledDeltaTime;
                CurrentProgress = Mathf.Clamp01(asyncOp.progress / 0.9f);
                OnLoadProgress?.Invoke(CurrentProgress);
                yield return null;
            }

            // Đảm bảo thời gian loading tối thiểu
            while (elapsedTime < _minimumLoadingTime)
            {
                elapsedTime += Time.unscaledDeltaTime;
                CurrentProgress = 1f;
                OnLoadProgress?.Invoke(1f);
                yield return null;
            }

            CurrentProgress = 1f;
            OnLoadProgress?.Invoke(1f);

            // Đợi người chơi nhấn phím nếu được cấu hình
            if (_waitForInput)
            {
                EventManager.TriggerEvent("LoadingWaitForInput");

                while (!Input.GetKeyDown(_continueKey))
                {
                    yield return null;
                }
            }

            // Fade out loading screen
            yield return StartCoroutine(FadeOut());

            // Kích hoạt scene đích
            asyncOp.allowSceneActivation = true;

            while (!asyncOp.isDone)
            {
                yield return null;
            }

            // Fade in scene đích
            yield return StartCoroutine(FadeIn());

            CompleteLoading(targetScene, onComplete);
        }

        #endregion

        #region Coroutines - Additive

        /// <summary>
        /// Coroutine tải scene additive (không thay thế scene hiện tại).
        /// </summary>
        private IEnumerator LoadAdditiveCoroutine(string sceneName, Action onComplete)
        {
            var asyncOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (asyncOp == null)
            {
                Debug.LogError($"[SceneLoader] Không thể tải additive: {sceneName}");
                yield break;
            }

            while (!asyncOp.isDone)
            {
                yield return null;
            }

            Debug.Log($"[SceneLoader] Đã tải additive: {sceneName}");
            onComplete?.Invoke();
        }

        /// <summary>
        /// Coroutine gỡ bỏ scene.
        /// </summary>
        private IEnumerator UnloadSceneCoroutine(string sceneName, Action onComplete)
        {
            var asyncOp = SceneManager.UnloadSceneAsync(sceneName);
            if (asyncOp == null)
            {
                Debug.LogError($"[SceneLoader] Không thể gỡ scene: {sceneName}");
                yield break;
            }

            while (!asyncOp.isDone)
            {
                yield return null;
            }

            Debug.Log($"[SceneLoader] Đã gỡ scene: {sceneName}");
            onComplete?.Invoke();
        }

        #endregion

        #region Fade Helpers

        /// <summary>
        /// Thực hiện fade out (tối dần).
        /// Ưu tiên dùng GameManager nếu có, nếu không thì bỏ qua.
        /// </summary>
        private IEnumerator FadeOut()
        {
            if (GameManager.Instance != null)
            {
                bool fadeComplete = false;
                GameManager.Instance.FadeOut(() => fadeComplete = true);

                while (!fadeComplete) yield return null;
            }
            else
            {
                // Fallback: đợi một khoảng thời gian ngắn
                yield return new WaitForSecondsRealtime(_fadeDuration);
            }
        }

        /// <summary>
        /// Thực hiện fade in (sáng dần).
        /// </summary>
        private IEnumerator FadeIn()
        {
            if (GameManager.Instance != null)
            {
                bool fadeComplete = false;
                GameManager.Instance.FadeIn(() => fadeComplete = true);

                while (!fadeComplete) yield return null;
            }
            else
            {
                yield return new WaitForSecondsRealtime(_fadeDuration);
            }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Hoàn tất quá trình loading: reset trạng thái và gọi events.
        /// </summary>
        private void CompleteLoading(string sceneName, Action onComplete)
        {
            IsLoading = false;
            CurrentlyLoadingScene = null;

            OnLoadCompleted?.Invoke(sceneName);
            EventManager.TriggerEvent("SceneLoadCompleted", sceneName);

            onComplete?.Invoke();

            Debug.Log($"[SceneLoader] Hoàn tất tải scene: {sceneName}");
        }

        #endregion
    }
}
