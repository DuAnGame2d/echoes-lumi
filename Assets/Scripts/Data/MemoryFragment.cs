using UnityEngine;

namespace EchoesOfTheForgotten.Data
{
    /// <summary>
    /// ScriptableObject đại diện cho một mảnh ký ức thu thập được.
    /// Chứa lore, hình ảnh, và điều kiện mở khoá cho hệ thống sưu tập.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMemoryFragment", menuName = "Echoes/Memory Fragment")]
    public class MemoryFragment : ScriptableObject
    {
        [Header("--- Thông tin cơ bản ---")]
        [Tooltip("ID duy nhất dùng trong hệ thống save/load")]
        [SerializeField] private string memoryId;

        [Tooltip("Tiêu đề mảnh ký ức")]
        [SerializeField] private string title;

        [Tooltip("Mô tả ngắn hiển thị trong inventory")]
        [TextArea(2, 4)]
        [SerializeField] private string description;

        [Header("--- Nội dung câu chuyện ---")]
        [Tooltip("Nội dung lore đầy đủ khi đọc mảnh ký ức")]
        [TextArea(5, 15)]
        [SerializeField] private string storyText;

        [Header("--- Hình ảnh ---")]
        [Tooltip("Sprite hiển thị trong collection/inventory")]
        [SerializeField] private Sprite memoryImage;

        [Tooltip("Sprite icon nhỏ dùng trong HUD hoặc danh sách")]
        [SerializeField] private Sprite icon;

        [Header("--- Điều kiện mở khoá ---")]
        [Tooltip("Kiểu điều kiện để mở khoá mảnh ký ức này")]
        [SerializeField] private UnlockConditionType unlockCondition = UnlockConditionType.Pickup;

        [Tooltip("Giá trị điều kiện (VD: tên boss, ID quest, tên khu vực)")]
        [SerializeField] private string conditionValue;

        [Header("--- Phân loại ---")]
        [Tooltip("Loại mảnh ký ức")]
        [SerializeField] private MemoryCategory category = MemoryCategory.Lore;

        [Tooltip("Thứ tự hiển thị trong collection")]
        [SerializeField] private int sortOrder;

        // --- Properties ---
        /// <summary>ID duy nhất cho save system.</summary>
        public string MemoryId => memoryId;
        /// <summary>Tiêu đề mảnh ký ức.</summary>
        public string Title => title;
        /// <summary>Mô tả ngắn.</summary>
        public string Description => description;
        /// <summary>Nội dung lore đầy đủ.</summary>
        public string StoryText => storyText;
        /// <summary>Sprite hình ảnh chính.</summary>
        public Sprite MemoryImage => memoryImage;
        /// <summary>Sprite icon nhỏ.</summary>
        public Sprite Icon => icon;
        /// <summary>Kiểu điều kiện mở khoá.</summary>
        public UnlockConditionType UnlockCondition => unlockCondition;
        /// <summary>Giá trị điều kiện.</summary>
        public string ConditionValue => conditionValue;
        /// <summary>Phân loại.</summary>
        public MemoryCategory Category => category;
        /// <summary>Thứ tự sắp xếp.</summary>
        public int SortOrder => sortOrder;
    }

    /// <summary>
    /// Các kiểu điều kiện mở khoá mảnh ký ức.
    /// </summary>
    public enum UnlockConditionType
    {
        /// <summary>Nhặt trực tiếp trong map.</summary>
        Pickup,
        /// <summary>Đánh bại boss cụ thể.</summary>
        DefeatBoss,
        /// <summary>Hoàn thành quest.</summary>
        CompleteQuest,
        /// <summary>Khám phá khu vực bí mật.</summary>
        ExploreArea,
        /// <summary>Tương tác với NPC.</summary>
        NPCInteraction,
        /// <summary>Thắp sáng Soul Lamp cụ thể.</summary>
        LightSoulLamp
    }

    /// <summary>
    /// Phân loại mảnh ký ức.
    /// </summary>
    public enum MemoryCategory
    {
        /// <summary>Lore/truyện nền.</summary>
        Lore,
        /// <summary>Nhật ký nhân vật.</summary>
        CharacterJournal,
        /// <summary>Bản đồ/vị trí.</summary>
        Map,
        /// <summary>Hướng dẫn/manh mối puzzle.</summary>
        PuzzleClue,
        /// <summary>Tiết lộ câu chuyện chính.</summary>
        MainStory
    }
}
