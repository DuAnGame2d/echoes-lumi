using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoesOfTheForgotten.Core
{
    /// <summary>
    /// Pool đối tượng generic cho Unity.
    /// Hỗ trợ khởi tạo trước (pre-warm), tự mở rộng (auto-expand),
    /// và trả đối tượng về pool để tái sử dụng.
    /// </summary>
    /// <typeparam name="T">Kiểu Component cần pool.</typeparam>
    public class ObjectPool<T> where T : Component
    {
        #region Private Fields

        /// <summary>Hàng đợi chứa các đối tượng không hoạt động.</summary>
        private readonly Queue<T> _available = new Queue<T>();

        /// <summary>Tập hợp tất cả đối tượng đã tạo (cả đang dùng và rảnh).</summary>
        private readonly HashSet<T> _allObjects = new HashSet<T>();

        /// <summary>Prefab gốc dùng để tạo đối tượng mới.</summary>
        private readonly T _prefab;

        /// <summary>Transform cha chứa các đối tượng trong pool.</summary>
        private readonly Transform _parent;

        /// <summary>Có tự mở rộng khi hết đối tượng không.</summary>
        private readonly bool _autoExpand;

        /// <summary>Số lượng đối tượng tối đa (0 = không giới hạn).</summary>
        private readonly int _maxSize;

        /// <summary>Hành động tuỳ chỉnh khi lấy đối tượng từ pool.</summary>
        private readonly Action<T> _onGet;

        /// <summary>Hành động tuỳ chỉnh khi trả đối tượng về pool.</summary>
        private readonly Action<T> _onReturn;

        /// <summary>Hành động tuỳ chỉnh khi tạo đối tượng mới.</summary>
        private readonly Action<T> _onCreate;

        #endregion

        #region Properties

        /// <summary>Số đối tượng đang rảnh trong pool.</summary>
        public int AvailableCount => _available.Count;

        /// <summary>Tổng số đối tượng đã tạo.</summary>
        public int TotalCount => _allObjects.Count;

        /// <summary>Số đối tượng đang được sử dụng.</summary>
        public int ActiveCount => TotalCount - AvailableCount;

        #endregion

        #region Constructor

        /// <summary>
        /// Tạo Object Pool mới.
        /// </summary>
        /// <param name="prefab">Prefab gốc để nhân bản.</param>
        /// <param name="initialSize">Số lượng đối tượng khởi tạo sẵn (pre-warm).</param>
        /// <param name="parent">Transform cha (tuỳ chọn).</param>
        /// <param name="autoExpand">Tự động tạo thêm khi pool hết (mặc định: true).</param>
        /// <param name="maxSize">Giới hạn tối đa (0 = không giới hạn).</param>
        /// <param name="onCreate">Callback khi tạo đối tượng mới.</param>
        /// <param name="onGet">Callback khi lấy đối tượng từ pool.</param>
        /// <param name="onReturn">Callback khi trả đối tượng về pool.</param>
        public ObjectPool(
            T prefab,
            int initialSize = 10,
            Transform parent = null,
            bool autoExpand = true,
            int maxSize = 0,
            Action<T> onCreate = null,
            Action<T> onGet = null,
            Action<T> onReturn = null)
        {
            _prefab = prefab ?? throw new ArgumentNullException(nameof(prefab));
            _parent = parent;
            _autoExpand = autoExpand;
            _maxSize = maxSize;
            _onCreate = onCreate;
            _onGet = onGet;
            _onReturn = onReturn;

            // Pre-warm: khởi tạo sẵn các đối tượng
            PreWarm(initialSize);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Khởi tạo sẵn một số lượng đối tượng (pre-warm).
        /// </summary>
        /// <param name="count">Số lượng cần tạo sẵn.</param>
        public void PreWarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (_maxSize > 0 && _allObjects.Count >= _maxSize) break;

                var obj = CreateNewObject();
                obj.gameObject.SetActive(false);
                _available.Enqueue(obj);
            }
        }

        /// <summary>
        /// Lấy một đối tượng từ pool. Tự tạo mới nếu pool rỗng và autoExpand = true.
        /// </summary>
        /// <returns>Đối tượng Component, hoặc null nếu pool đầy và không tự mở rộng.</returns>
        public T Get()
        {
            T obj;

            if (_available.Count > 0)
            {
                obj = _available.Dequeue();

                // Kiểm tra đối tượng bị destroy bất ngờ
                if (obj == null)
                {
                    _allObjects.Remove(obj);
                    return Get(); // Đệ quy lấy cái tiếp theo
                }
            }
            else if (_autoExpand)
            {
                if (_maxSize > 0 && _allObjects.Count >= _maxSize)
                {
                    Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Đã đạt giới hạn tối đa ({_maxSize}).");
                    return null;
                }

                obj = CreateNewObject();
            }
            else
            {
                Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Pool rỗng và không tự mở rộng.");
                return null;
            }

            obj.gameObject.SetActive(true);
            _onGet?.Invoke(obj);

            return obj;
        }

        /// <summary>
        /// Lấy đối tượng từ pool và đặt tại vị trí/góc xoay chỉ định.
        /// </summary>
        /// <param name="position">Vị trí trong world space.</param>
        /// <param name="rotation">Góc xoay.</param>
        /// <returns>Đối tượng Component.</returns>
        public T Get(Vector3 position, Quaternion rotation)
        {
            var obj = Get();
            if (obj != null)
            {
                obj.transform.SetPositionAndRotation(position, rotation);
            }
            return obj;
        }

        /// <summary>
        /// Trả đối tượng về pool để tái sử dụng.
        /// </summary>
        /// <param name="obj">Đối tượng cần trả về.</param>
        public void Return(T obj)
        {
            if (obj == null)
            {
                Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Cố trả về đối tượng null.");
                return;
            }

            if (!_allObjects.Contains(obj))
            {
                Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Đối tượng không thuộc pool này, huỷ.");
                UnityEngine.Object.Destroy(obj.gameObject);
                return;
            }

            _onReturn?.Invoke(obj);
            obj.gameObject.SetActive(false);

            if (_parent != null)
            {
                obj.transform.SetParent(_parent);
            }

            _available.Enqueue(obj);
        }

        /// <summary>
        /// Trả tất cả đối tượng đang hoạt động về pool.
        /// </summary>
        public void ReturnAll()
        {
            foreach (var obj in _allObjects)
            {
                if (obj != null && obj.gameObject.activeInHierarchy)
                {
                    Return(obj);
                }
            }
        }

        /// <summary>
        /// Xoá toàn bộ pool, huỷ tất cả đối tượng.
        /// </summary>
        public void Clear()
        {
            foreach (var obj in _allObjects)
            {
                if (obj != null)
                {
                    UnityEngine.Object.Destroy(obj.gameObject);
                }
            }

            _available.Clear();
            _allObjects.Clear();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Tạo đối tượng mới từ prefab.
        /// </summary>
        private T CreateNewObject()
        {
            var obj = UnityEngine.Object.Instantiate(_prefab, _parent);
            obj.name = $"{_prefab.name}_Pool_{_allObjects.Count}";
            _allObjects.Add(obj);
            _onCreate?.Invoke(obj);
            return obj;
        }

        #endregion
    }

    /// <summary>
    /// MonoBehaviour hỗ trợ quản lý nhiều pool trong scene thông qua Inspector.
    /// Đăng ký pool theo tên (string key) để truy cập từ bất kỳ script nào.
    /// </summary>
    public class PoolManager : MonoBehaviour
    {
        #region Singleton

        private static PoolManager _instance;

        /// <summary>
        /// Truy cập instance duy nhất của PoolManager.
        /// </summary>
        public static PoolManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<PoolManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[PoolManager]");
                        _instance = go.AddComponent<PoolManager>();
                    }
                }
                return _instance;
            }
        }

        #endregion

        #region Serialized Fields

        [Header("=== Cấu hình Pool ===")]
        [SerializeField, Tooltip("Danh sách pool cần tạo sẵn")]
        private PoolConfig[] _poolConfigs;

        #endregion

        #region Private Fields

        /// <summary>Bảng lưu các pool theo tên.</summary>
        private readonly Dictionary<string, ObjectPool<Transform>> _pools =
            new Dictionary<string, ObjectPool<Transform>>();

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

            InitializePools();
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Khởi tạo các pool từ cấu hình Inspector.
        /// </summary>
        private void InitializePools()
        {
            if (_poolConfigs == null) return;

            foreach (var config in _poolConfigs)
            {
                if (config.Prefab == null || string.IsNullOrEmpty(config.PoolName))
                {
                    Debug.LogWarning("[PoolManager] Cấu hình pool thiếu prefab hoặc tên.");
                    continue;
                }

                CreatePool(config.PoolName, config.Prefab, config.InitialSize,
                    config.AutoExpand, config.MaxSize);
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Tạo một pool mới và đăng ký theo tên.
        /// </summary>
        /// <param name="poolName">Tên duy nhất của pool.</param>
        /// <param name="prefab">Prefab gốc.</param>
        /// <param name="initialSize">Số lượng khởi tạo sẵn.</param>
        /// <param name="autoExpand">Tự mở rộng.</param>
        /// <param name="maxSize">Giới hạn tối đa.</param>
        public ObjectPool<Transform> CreatePool(string poolName, GameObject prefab,
            int initialSize = 10, bool autoExpand = true, int maxSize = 0)
        {
            if (_pools.ContainsKey(poolName))
            {
                Debug.LogWarning($"[PoolManager] Pool '{poolName}' đã tồn tại.");
                return _pools[poolName];
            }

            // Tạo container cho pool
            var container = new GameObject($"Pool_{poolName}");
            container.transform.SetParent(transform);

            var pool = new ObjectPool<Transform>(
                prefab.transform,
                initialSize,
                container.transform,
                autoExpand,
                maxSize
            );

            _pools[poolName] = pool;
            Debug.Log($"[PoolManager] Tạo pool '{poolName}' (khởi tạo: {initialSize})");

            return pool;
        }

        /// <summary>
        /// Lấy đối tượng từ pool theo tên.
        /// </summary>
        /// <param name="poolName">Tên pool.</param>
        /// <returns>Transform đối tượng, hoặc null.</returns>
        public Transform GetFromPool(string poolName)
        {
            if (_pools.TryGetValue(poolName, out var pool))
            {
                return pool.Get();
            }

            Debug.LogWarning($"[PoolManager] Pool '{poolName}' không tồn tại.");
            return null;
        }

        /// <summary>
        /// Lấy đối tượng từ pool và đặt tại vị trí chỉ định.
        /// </summary>
        public Transform GetFromPool(string poolName, Vector3 position, Quaternion rotation)
        {
            if (_pools.TryGetValue(poolName, out var pool))
            {
                return pool.Get(position, rotation);
            }

            Debug.LogWarning($"[PoolManager] Pool '{poolName}' không tồn tại.");
            return null;
        }

        /// <summary>
        /// Trả đối tượng về pool theo tên.
        /// </summary>
        /// <param name="poolName">Tên pool.</param>
        /// <param name="obj">Transform đối tượng cần trả.</param>
        public void ReturnToPool(string poolName, Transform obj)
        {
            if (_pools.TryGetValue(poolName, out var pool))
            {
                pool.Return(obj);
            }
            else
            {
                Debug.LogWarning($"[PoolManager] Pool '{poolName}' không tồn tại, huỷ đối tượng.");
                Destroy(obj.gameObject);
            }
        }

        /// <summary>
        /// Lấy pool theo tên (để truy cập nâng cao).
        /// </summary>
        public ObjectPool<Transform> GetPool(string poolName)
        {
            _pools.TryGetValue(poolName, out var pool);
            return pool;
        }

        /// <summary>
        /// Xoá tất cả pool và huỷ đối tượng.
        /// </summary>
        public void ClearAllPools()
        {
            foreach (var kvp in _pools)
            {
                kvp.Value.Clear();
            }
            _pools.Clear();
        }

        #endregion
    }

    /// <summary>
    /// Cấu hình cho một pool, dùng trong Inspector của PoolManager.
    /// </summary>
    [Serializable]
    public class PoolConfig
    {
        [Tooltip("Tên duy nhất của pool")]
        public string PoolName;

        [Tooltip("Prefab gốc")]
        public GameObject Prefab;

        [Tooltip("Số lượng khởi tạo sẵn")]
        public int InitialSize = 10;

        [Tooltip("Tự động mở rộng khi hết")]
        public bool AutoExpand = true;

        [Tooltip("Giới hạn tối đa (0 = không giới hạn)")]
        public int MaxSize = 0;
    }

    /// <summary>
    /// Component gắn vào đối tượng pool để tự động trả về pool sau một khoảng thời gian.
    /// Hữu ích cho hiệu ứng (particle, projectile) có thời gian sống cố định.
    /// </summary>
    public class AutoReturnToPool : MonoBehaviour
    {
        [SerializeField, Tooltip("Tên pool để trả về")]
        private string _poolName;

        [SerializeField, Tooltip("Thời gian sống (giây) trước khi trả về pool")]
        private float _lifetime = 3f;

        private float _timer;

        /// <summary>
        /// Thiết lập pool name và lifetime từ code.
        /// </summary>
        public void Setup(string poolName, float lifetime)
        {
            _poolName = poolName;
            _lifetime = lifetime;
        }

        private void OnEnable()
        {
            _timer = _lifetime;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                ReturnToPool();
            }
        }

        /// <summary>
        /// Trả đối tượng về pool ngay lập tức.
        /// </summary>
        public void ReturnToPool()
        {
            if (PoolManager.Instance != null && !string.IsNullOrEmpty(_poolName))
            {
                PoolManager.Instance.ReturnToPool(_poolName, transform);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
