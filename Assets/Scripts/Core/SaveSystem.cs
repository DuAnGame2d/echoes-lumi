using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EchoesOfTheForgotten.Core
{
    /// <summary>
    /// Dữ liệu lưu trữ cho một slot save.
    /// Chứa toàn bộ thông tin tiến trình người chơi.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        // Zero HP here means a save from before health was persisted.
        public int SavedHP;
        public float HealingCooldown;
        /// <summary>Tên slot lưu.</summary>
        public string SlotName;

        /// <summary>Thời điểm lưu (UTC, dạng chuỗi ISO 8601).</summary>
        public string SaveTimestamp;

        /// <summary>Tên scene hiện tại khi lưu.</summary>
        public string CurrentScene;

        /// <summary>Vị trí người chơi (X).</summary>
        public float PlayerPosX;

        /// <summary>Vị trí người chơi (Y).</summary>
        public float PlayerPosY;

        /// <summary>Vị trí người chơi (Z).</summary>
        public float PlayerPosZ;

        /// <summary>Danh sách ID ký ức đã thu thập.</summary>
        public List<string> CollectedMemories = new List<string>();

        /// <summary>Danh sách ID khu vực đã mở khóa.</summary>
        public List<string> UnlockedAreas = new List<string>();

        /// <summary>Danh sách ID vật phẩm đã thu thập.</summary>
        public List<string> CollectedItems = new List<string>();

        /// <summary>Tổng thời gian chơi (giây).</summary>
        public float PlayTime;

        /// <summary>Dữ liệu tùy chỉnh bổ sung (key-value dạng string).</summary>
        public SerializableDictionary CustomData = new SerializableDictionary();

        /// <summary>
        /// Thiết lập vị trí người chơi từ Vector3.
        /// </summary>
        public void SetPlayerPosition(Vector3 position)
        {
            PlayerPosX = position.x;
            PlayerPosY = position.y;
            PlayerPosZ = position.z;
        }

        /// <summary>
        /// Lấy vị trí người chơi dưới dạng Vector3.
        /// </summary>
        public Vector3 GetPlayerPosition()
        {
            return new Vector3(PlayerPosX, PlayerPosY, PlayerPosZ);
        }
    }

    /// <summary>
    /// Dictionary có thể serialize bằng JSON (Unity không hỗ trợ serialize Dictionary mặc định).
    /// </summary>
    [Serializable]
    public class SerializableDictionary
    {
        [SerializeField] private List<string> _keys = new List<string>();
        [SerializeField] private List<string> _values = new List<string>();

        /// <summary>Số lượng phần tử.</summary>
        public int Count => _keys.Count;

        /// <summary>
        /// Thêm hoặc cập nhật một cặp key-value.
        /// </summary>
        public void Set(string key, string value)
        {
            int index = _keys.IndexOf(key);
            if (index >= 0)
            {
                _values[index] = value;
            }
            else
            {
                _keys.Add(key);
                _values.Add(value);
            }
        }

        /// <summary>
        /// Lấy giá trị theo key. Trả về defaultValue nếu không tìm thấy.
        /// </summary>
        public string Get(string key, string defaultValue = "")
        {
            int index = _keys.IndexOf(key);
            return index >= 0 ? _values[index] : defaultValue;
        }

        /// <summary>
        /// Kiểm tra key có tồn tại không.
        /// </summary>
        public bool HasKey(string key)
        {
            return _keys.Contains(key);
        }

        /// <summary>
        /// Xoá một key.
        /// </summary>
        public bool Remove(string key)
        {
            int index = _keys.IndexOf(key);
            if (index >= 0)
            {
                _keys.RemoveAt(index);
                _values.RemoveAt(index);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Xoá toàn bộ dữ liệu.
        /// </summary>
        public void Clear()
        {
            _keys.Clear();
            _values.Clear();
        }
    }

    /// <summary>
    /// Hệ thống lưu/tải game sử dụng JSON.
    /// Hỗ trợ nhiều slot save, auto-save, và lưu cài đặt qua PlayerPrefs.
    /// </summary>
    public static class SaveSystem
    {
        #region Constants

        /// <summary>Tên thư mục chứa file save.</summary>
        private const string SaveFolderName = "Saves";

        /// <summary>Phần mở rộng file save.</summary>
        private const string SaveFileExtension = ".json";

        /// <summary>Tên slot auto-save.</summary>
        public const string AutoSaveSlot = "autosave";

        /// <summary>Số slot save tối đa.</summary>
        public const int MaxSaveSlots = 5;

        // PlayerPrefs keys cho settings
        private const string PrefKeyResWidth = "Settings_ResWidth";
        private const string PrefKeyResHeight = "Settings_ResHeight";
        private const string PrefKeyFullscreen = "Settings_Fullscreen";
        private const string PrefKeyQuality = "Settings_Quality";
        private const string PrefKeyLanguage = "Settings_Language";

        #endregion

        #region Properties

        /// <summary>
        /// Đường dẫn thư mục lưu trữ save files.
        /// </summary>
        public static string SaveDirectory =>
            Path.Combine(Application.persistentDataPath, SaveFolderName);

        #endregion

        #region Save / Load

        /// <summary>
        /// Lưu dữ liệu vào slot chỉ định.
        /// </summary>
        /// <param name="data">Dữ liệu cần lưu.</param>
        /// <param name="slotName">Tên slot (ví dụ: "slot1", "autosave").</param>
        /// <returns>True nếu lưu thành công.</returns>
        public static bool Save(SaveData data, string slotName)
        {
            if (data == null)
            {
                Debug.LogError("[SaveSystem] Dữ liệu save null.");
                return false;
            }

            try
            {
                // Đảm bảo thư mục tồn tại
                if (!Directory.Exists(SaveDirectory))
                {
                    Directory.CreateDirectory(SaveDirectory);
                }

                data.SlotName = slotName;
                data.SaveTimestamp = DateTime.UtcNow.ToString("o");

                string json = JsonUtility.ToJson(data, true);
                string filePath = GetSaveFilePath(slotName);

                string temporary = filePath + ".tmp";
                File.WriteAllText(temporary, json);
                if (File.Exists(filePath)) File.Replace(temporary, filePath, filePath + ".bak");
                else File.Move(temporary, filePath);

                Debug.Log($"[SaveSystem] Đã lưu slot '{slotName}' tại: {filePath}");
                EventManager.TriggerEvent("GameSaved", slotName);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Lỗi khi lưu slot '{slotName}': {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// Tải dữ liệu từ slot chỉ định.
        /// </summary>
        /// <param name="slotName">Tên slot cần tải.</param>
        /// <returns>SaveData nếu thành công, null nếu thất bại.</returns>
        public static SaveData Load(string slotName)
        {
            string filePath = GetSaveFilePath(slotName);

            if (!File.Exists(filePath))
            {
                Debug.LogWarning($"[SaveSystem] Không tìm thấy file save: {slotName}");
                return null;
            }

            try
            {
                string json = File.ReadAllText(filePath);
                var data = JsonUtility.FromJson<SaveData>(json);

                if (data == null || string.IsNullOrEmpty(data.CurrentScene))
                    throw new InvalidDataException("Save không có scene hợp lệ.");
                data.CollectedMemories ??= new List<string>();
                data.UnlockedAreas ??= new List<string>();
                data.CollectedItems ??= new List<string>();
                data.CustomData ??= new SerializableDictionary();
                Debug.Log($"[SaveSystem] Đã tải slot '{slotName}' (lưu lúc: {data.SaveTimestamp})");
                EventManager.TriggerEvent("GameLoaded", slotName);
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Lỗi khi tải slot '{slotName}': {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Auto-save: lưu nhanh vào slot auto-save.
        /// </summary>
        /// <param name="data">Dữ liệu cần lưu.</param>
        /// <returns>True nếu lưu thành công.</returns>
        public static bool AutoSave(SaveData data)
        {
            Debug.Log("[SaveSystem] Đang thực hiện auto-save...");
            return Save(data, AutoSaveSlot);
        }

        /// <summary>
        /// Tải dữ liệu từ slot auto-save.
        /// </summary>
        /// <returns>SaveData nếu có, null nếu không.</returns>
        public static SaveData LoadAutoSave()
        {
            return Load(AutoSaveSlot);
        }

        #endregion

        #region Slot Management

        /// <summary>
        /// Kiểm tra xem slot có tồn tại (đã có dữ liệu save) không.
        /// </summary>
        /// <param name="slotName">Tên slot.</param>
        public static bool SlotExists(string slotName)
        {
            return File.Exists(GetSaveFilePath(slotName));
        }

        /// <summary>
        /// Xoá dữ liệu save của một slot.
        /// </summary>
        /// <param name="slotName">Tên slot cần xoá.</param>
        /// <returns>True nếu xoá thành công.</returns>
        public static bool DeleteSlot(string slotName)
        {
            string filePath = GetSaveFilePath(slotName);

            if (!File.Exists(filePath))
            {
                Debug.LogWarning($"[SaveSystem] Slot '{slotName}' không tồn tại.");
                return false;
            }

            try
            {
                File.Delete(filePath);
                Debug.Log($"[SaveSystem] Đã xoá slot '{slotName}'.");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Lỗi khi xoá slot '{slotName}': {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// Lấy danh sách tất cả slot save hiện có (bao gồm thông tin cơ bản).
        /// </summary>
        /// <returns>Danh sách thông tin các slot.</returns>
        public static List<SaveSlotInfo> GetAllSlots()
        {
            var slots = new List<SaveSlotInfo>();

            if (!Directory.Exists(SaveDirectory))
            {
                return slots;
            }

            string[] files = Directory.GetFiles(SaveDirectory, $"*{SaveFileExtension}");
            foreach (string file in files)
            {
                try
                {
                    string json = File.ReadAllText(file);
                    var data = JsonUtility.FromJson<SaveData>(json);

                    slots.Add(new SaveSlotInfo
                    {
                        SlotName = data.SlotName,
                        SaveTimestamp = data.SaveTimestamp,
                        CurrentScene = data.CurrentScene,
                        PlayTime = data.PlayTime,
                        MemoryCount = data.CollectedMemories?.Count ?? 0
                    });
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[SaveSystem] Không thể đọc file save: {file} - {e.Message}");
                }
            }

            return slots;
        }

        /// <summary>
        /// Xoá toàn bộ dữ liệu save.
        /// </summary>
        public static void DeleteAllSaves()
        {
            if (Directory.Exists(SaveDirectory))
            {
                try
                {
                    Directory.Delete(SaveDirectory, true);
                    Debug.Log("[SaveSystem] Đã xoá toàn bộ dữ liệu save.");
                }
                catch (Exception e)
                {
                    Debug.LogError($"[SaveSystem] Lỗi khi xoá thư mục save: {e.Message}");
                }
            }
        }

        /// <summary>
        /// Lấy đường dẫn file save theo tên slot.
        /// </summary>
        private static string GetSaveFilePath(string slotName)
        {
            return Path.Combine(SaveDirectory, slotName + SaveFileExtension);
        }

        #endregion

        #region Settings (PlayerPrefs)

        /// <summary>
        /// Lưu cài đặt độ phân giải.
        /// </summary>
        /// <param name="width">Chiều rộng.</param>
        /// <param name="height">Chiều cao.</param>
        /// <param name="fullscreen">Toàn màn hình.</param>
        public static void SaveResolution(int width, int height, bool fullscreen)
        {
            PlayerPrefs.SetInt(PrefKeyResWidth, width);
            PlayerPrefs.SetInt(PrefKeyResHeight, height);
            PlayerPrefs.SetInt(PrefKeyFullscreen, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Tải cài đặt độ phân giải.
        /// </summary>
        public static (int width, int height, bool fullscreen) LoadResolution()
        {
            int w = PlayerPrefs.GetInt(PrefKeyResWidth, Screen.currentResolution.width);
            int h = PlayerPrefs.GetInt(PrefKeyResHeight, Screen.currentResolution.height);
            bool fs = PlayerPrefs.GetInt(PrefKeyFullscreen, 1) == 1;
            return (w, h, fs);
        }

        /// <summary>
        /// Lưu cài đặt chất lượng đồ hoạ.
        /// </summary>
        /// <param name="qualityIndex">Chỉ số chất lượng (tương ứng QualitySettings).</param>
        public static void SaveQuality(int qualityIndex)
        {
            PlayerPrefs.SetInt(PrefKeyQuality, qualityIndex);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Tải cài đặt chất lượng đồ hoạ.
        /// </summary>
        public static int LoadQuality()
        {
            return PlayerPrefs.GetInt(PrefKeyQuality, QualitySettings.GetQualityLevel());
        }

        /// <summary>
        /// Lưu ngôn ngữ game.
        /// </summary>
        /// <param name="languageCode">Mã ngôn ngữ (ví dụ: "vi", "en").</param>
        public static void SaveLanguage(string languageCode)
        {
            PlayerPrefs.SetString(PrefKeyLanguage, languageCode);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Tải ngôn ngữ game.
        /// </summary>
        public static string LoadLanguage()
        {
            return PlayerPrefs.GetString(PrefKeyLanguage, "vi");
        }

        /// <summary>
        /// Xoá toàn bộ PlayerPrefs (cài đặt).
        /// </summary>
        public static void ClearAllSettings()
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[SaveSystem] Đã xoá toàn bộ cài đặt (PlayerPrefs).");
        }

        #endregion
    }

    /// <summary>
    /// Thông tin tổng quan của một slot save (dùng để hiển thị trong UI).
    /// </summary>
    [Serializable]
    public struct SaveSlotInfo
    {
        /// <summary>Tên slot.</summary>
        public string SlotName;

        /// <summary>Thời điểm lưu.</summary>
        public string SaveTimestamp;

        /// <summary>Scene khi lưu.</summary>
        public string CurrentScene;

        /// <summary>Tổng thời gian chơi.</summary>
        public float PlayTime;

        /// <summary>Số ký ức đã thu thập.</summary>
        public int MemoryCount;

        /// <summary>
        /// Định dạng thời gian chơi thành chuỗi dễ đọc (HH:MM:SS).
        /// </summary>
        public string FormattedPlayTime
        {
            get
            {
                var ts = TimeSpan.FromSeconds(PlayTime);
                return $"{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
            }
        }
    }
}
