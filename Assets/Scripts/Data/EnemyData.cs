using UnityEngine;

namespace EchoesOfTheForgotten.Data
{
    /// <summary>
    /// ScriptableObject lưu trữ thông số cơ bản của enemy.
    /// Dùng để cấu hình các loại quái vật khác nhau mà không cần sửa code.
    /// </summary>
    [CreateAssetMenu(fileName = "NewEnemyData", menuName = "Echoes/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        [Header("--- Thông tin cơ bản ---")]
        [Tooltip("Tên hiển thị của enemy")]
        [SerializeField] private string displayName = "Enemy";

        [Tooltip("Mô tả ngắn về enemy")]
        [TextArea(2, 4)]
        [SerializeField] private string description;

        [Header("--- Chỉ số chiến đấu ---")]
        [Tooltip("Máu tối đa")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        [Tooltip("Sát thương mỗi đòn tấn công")]
        [SerializeField, Min(0f)] private float attackDamage = 10f;

        [Tooltip("Tốc độ di chuyển")]
        [SerializeField, Min(0f)] private float moveSpeed = 3f;

        [Tooltip("Tốc độ khi đuổi theo người chơi")]
        [SerializeField, Min(0f)] private float chaseSpeed = 5f;

        [Header("--- Phát hiện & Tấn công ---")]
        [Tooltip("Phạm vi phát hiện người chơi")]
        [SerializeField, Min(0f)] private float detectionRange = 8f;

        [Tooltip("Phạm vi tấn công")]
        [SerializeField, Min(0f)] private float attackRange = 1.5f;

        [Tooltip("Thời gian hồi chiêu giữa các đòn tấn công (giây)")]
        [SerializeField, Min(0f)] private float attackCooldown = 1.5f;

        [Tooltip("Thời gian bị choáng khi nhận sát thương (giây)")]
        [SerializeField, Min(0f)] private float hurtDuration = 0.3f;

        [Header("--- Prefab ---")]
        [Tooltip("Prefab của enemy để spawn")]
        [SerializeField] private GameObject prefab;

        [Tooltip("Sprite icon dùng trong UI")]
        [SerializeField] private Sprite icon;

        // --- Properties công khai ---
        /// <summary>Tên hiển thị.</summary>
        public string DisplayName => displayName;
        /// <summary>Mô tả.</summary>
        public string Description => description;
        /// <summary>Máu tối đa.</summary>
        public float MaxHealth => maxHealth;
        /// <summary>Sát thương tấn công.</summary>
        public float AttackDamage => attackDamage;
        /// <summary>Tốc độ di chuyển bình thường.</summary>
        public float MoveSpeed => moveSpeed;
        /// <summary>Tốc độ đuổi theo.</summary>
        public float ChaseSpeed => chaseSpeed;
        /// <summary>Phạm vi phát hiện.</summary>
        public float DetectionRange => detectionRange;
        /// <summary>Phạm vi tấn công.</summary>
        public float AttackRange => attackRange;
        /// <summary>Thời gian hồi chiêu tấn công.</summary>
        public float AttackCooldown => attackCooldown;
        /// <summary>Thời gian bị choáng.</summary>
        public float HurtDuration => hurtDuration;
        /// <summary>Prefab của enemy.</summary>
        public GameObject Prefab => prefab;
        /// <summary>Icon sprite.</summary>
        public Sprite Icon => icon;
    }
}
