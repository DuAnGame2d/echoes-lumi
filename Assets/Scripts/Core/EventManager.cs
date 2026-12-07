using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoesOfTheForgotten.Core
{
    /// <summary>
    /// Hệ thống sự kiện toàn cục dựa trên tên chuỗi (string-based).
    /// Hỗ trợ sự kiện không tham số và có tham số (generic).
    /// Truy cập tĩnh, không cần instance trong scene.
    /// </summary>
    public static class EventManager
    {
        #region Private Fields

        /// <summary>
        /// Bảng lưu trữ các sự kiện không tham số.
        /// Key: tên sự kiện, Value: danh sách callback.
        /// </summary>
        private static readonly Dictionary<string, Action> _events = new Dictionary<string, Action>();

        /// <summary>
        /// Bảng lưu trữ các sự kiện có tham số (dùng Delegate để chứa Action{T} bất kỳ).
        /// Key: tên sự kiện, Value: danh sách callback dạng Delegate.
        /// </summary>
        private static readonly Dictionary<string, Delegate> _typedEvents = new Dictionary<string, Delegate>();

        /// <summary>
        /// Khoá đồng bộ để đảm bảo thread-safe khi thêm/xoá event.
        /// </summary>
        private static readonly object _lock = new object();

        #endregion

        #region Events không tham số

        /// <summary>
        /// Đăng ký lắng nghe sự kiện không tham số.
        /// </summary>
        /// <param name="eventName">Tên sự kiện.</param>
        /// <param name="listener">Hàm callback khi sự kiện được kích hoạt.</param>
        public static void Subscribe(string eventName, Action listener)
        {
            if (string.IsNullOrEmpty(eventName) || listener == null)
            {
                Debug.LogWarning("[EventManager] Subscribe: eventName hoặc listener null.");
                return;
            }

            lock (_lock)
            {
                if (_events.ContainsKey(eventName))
                {
                    _events[eventName] += listener;
                }
                else
                {
                    _events[eventName] = listener;
                }
            }
        }

        /// <summary>
        /// Huỷ đăng ký lắng nghe sự kiện không tham số.
        /// </summary>
        /// <param name="eventName">Tên sự kiện.</param>
        /// <param name="listener">Hàm callback cần gỡ.</param>
        public static void Unsubscribe(string eventName, Action listener)
        {
            if (string.IsNullOrEmpty(eventName) || listener == null) return;

            lock (_lock)
            {
                if (_events.ContainsKey(eventName))
                {
                    _events[eventName] -= listener;

                    // Dọn dẹp nếu không còn listener nào
                    if (_events[eventName] == null)
                    {
                        _events.Remove(eventName);
                    }
                }
            }
        }

        /// <summary>
        /// Kích hoạt sự kiện không tham số. Tất cả listener đã đăng ký sẽ được gọi.
        /// </summary>
        /// <param name="eventName">Tên sự kiện.</param>
        public static void TriggerEvent(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return;

            Action callback;
            lock (_lock)
            {
                _events.TryGetValue(eventName, out callback);
            }

            if (callback != null)
            {
                try
                {
                    callback.Invoke();
                }
                catch (Exception e)
                {
                    Debug.LogError($"[EventManager] Lỗi khi kích hoạt '{eventName}': {e}");
                }
            }
        }

        #endregion

        #region Events có tham số (Generic)

        /// <summary>
        /// Đăng ký lắng nghe sự kiện có tham số kiểu T.
        /// </summary>
        /// <typeparam name="T">Kiểu dữ liệu tham số.</typeparam>
        /// <param name="eventName">Tên sự kiện.</param>
        /// <param name="listener">Hàm callback nhận tham số kiểu T.</param>
        public static void Subscribe<T>(string eventName, Action<T> listener)
        {
            if (string.IsNullOrEmpty(eventName) || listener == null)
            {
                Debug.LogWarning("[EventManager] Subscribe<T>: eventName hoặc listener null.");
                return;
            }

            lock (_lock)
            {
                if (_typedEvents.TryGetValue(eventName, out Delegate existing))
                {
                    _typedEvents[eventName] = Delegate.Combine(existing, listener);
                }
                else
                {
                    _typedEvents[eventName] = listener;
                }
            }
        }

        /// <summary>
        /// Huỷ đăng ký lắng nghe sự kiện có tham số kiểu T.
        /// </summary>
        /// <typeparam name="T">Kiểu dữ liệu tham số.</typeparam>
        /// <param name="eventName">Tên sự kiện.</param>
        /// <param name="listener">Hàm callback cần gỡ.</param>
        public static void Unsubscribe<T>(string eventName, Action<T> listener)
        {
            if (string.IsNullOrEmpty(eventName) || listener == null) return;

            lock (_lock)
            {
                if (_typedEvents.TryGetValue(eventName, out Delegate existing))
                {
                    var result = Delegate.Remove(existing, listener);
                    if (result == null)
                    {
                        _typedEvents.Remove(eventName);
                    }
                    else
                    {
                        _typedEvents[eventName] = result;
                    }
                }
            }
        }

        /// <summary>
        /// Kích hoạt sự kiện có tham số kiểu T.
        /// </summary>
        /// <typeparam name="T">Kiểu dữ liệu tham số.</typeparam>
        /// <param name="eventName">Tên sự kiện.</param>
        /// <param name="parameter">Dữ liệu truyền cho listener.</param>
        public static void TriggerEvent<T>(string eventName, T parameter)
        {
            if (string.IsNullOrEmpty(eventName)) return;

            Delegate callback;
            lock (_lock)
            {
                _typedEvents.TryGetValue(eventName, out callback);
            }

            if (callback is Action<T> typedCallback)
            {
                try
                {
                    typedCallback.Invoke(parameter);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[EventManager] Lỗi khi kích hoạt '{eventName}<{typeof(T).Name}>': {e}");
                }
            }
        }

        /// <summary>
        /// Đăng ký lắng nghe sự kiện có 2 tham số.
        /// </summary>
        /// <typeparam name="T1">Kiểu tham số thứ nhất.</typeparam>
        /// <typeparam name="T2">Kiểu tham số thứ hai.</typeparam>
        /// <param name="eventName">Tên sự kiện.</param>
        /// <param name="listener">Hàm callback nhận 2 tham số.</param>
        public static void Subscribe<T1, T2>(string eventName, Action<T1, T2> listener)
        {
            if (string.IsNullOrEmpty(eventName) || listener == null) return;

            lock (_lock)
            {
                if (_typedEvents.TryGetValue(eventName, out Delegate existing))
                {
                    _typedEvents[eventName] = Delegate.Combine(existing, listener);
                }
                else
                {
                    _typedEvents[eventName] = listener;
                }
            }
        }

        /// <summary>
        /// Huỷ đăng ký lắng nghe sự kiện có 2 tham số.
        /// </summary>
        public static void Unsubscribe<T1, T2>(string eventName, Action<T1, T2> listener)
        {
            if (string.IsNullOrEmpty(eventName) || listener == null) return;

            lock (_lock)
            {
                if (_typedEvents.TryGetValue(eventName, out Delegate existing))
                {
                    var result = Delegate.Remove(existing, listener);
                    if (result == null)
                    {
                        _typedEvents.Remove(eventName);
                    }
                    else
                    {
                        _typedEvents[eventName] = result;
                    }
                }
            }
        }

        /// <summary>
        /// Kích hoạt sự kiện có 2 tham số.
        /// </summary>
        public static void TriggerEvent<T1, T2>(string eventName, T1 param1, T2 param2)
        {
            if (string.IsNullOrEmpty(eventName)) return;

            Delegate callback;
            lock (_lock)
            {
                _typedEvents.TryGetValue(eventName, out callback);
            }

            if (callback is Action<T1, T2> typedCallback)
            {
                try
                {
                    typedCallback.Invoke(param1, param2);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[EventManager] Lỗi khi kích hoạt '{eventName}<{typeof(T1).Name},{typeof(T2).Name}>': {e}");
                }
            }
        }

        #endregion

        #region Utilities

        /// <summary>
        /// Kiểm tra xem sự kiện có listener nào đang đăng ký không.
        /// </summary>
        /// <param name="eventName">Tên sự kiện.</param>
        /// <returns>True nếu có ít nhất một listener.</returns>
        public static bool HasListeners(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return false;

            lock (_lock)
            {
                return _events.ContainsKey(eventName) || _typedEvents.ContainsKey(eventName);
            }
        }

        /// <summary>
        /// Xoá tất cả listener của một sự kiện cụ thể.
        /// </summary>
        /// <param name="eventName">Tên sự kiện cần xoá.</param>
        public static void ClearEvent(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return;

            lock (_lock)
            {
                _events.Remove(eventName);
                _typedEvents.Remove(eventName);
            }

            Debug.Log($"[EventManager] Đã xoá toàn bộ listener của '{eventName}'.");
        }

        /// <summary>
        /// Xoá tất cả sự kiện và listener. Thường gọi khi chuyển scene hoặc reset game.
        /// </summary>
        public static void ClearAll()
        {
            lock (_lock)
            {
                _events.Clear();
                _typedEvents.Clear();
            }

            Debug.Log("[EventManager] Đã xoá toàn bộ sự kiện.");
        }

        /// <summary>
        /// Lấy số lượng sự kiện đang được theo dõi (debug).
        /// </summary>
        public static int GetEventCount()
        {
            lock (_lock)
            {
                return _events.Count + _typedEvents.Count;
            }
        }

        #endregion
    }
}
