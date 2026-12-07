using UnityEngine;

namespace EchoesOfTheForgotten.Interfaces
{
    /// <summary>
    /// Interface cho các đối tượng có thể nhận sát thương.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>Máu hiện tại.</summary>
        float CurrentHealth { get; }

        /// <summary>Máu tối đa.</summary>
        float MaxHealth { get; }

        /// <summary>Đối tượng còn sống hay không.</summary>
        bool IsAlive { get; }

        /// <summary>
        /// Nhận sát thương từ nguồn tấn công.
        /// </summary>
        /// <param name="damage">Lượng sát thương.</param>
        /// <param name="source">Nguồn gây sát thương (có thể null).</param>
        void TakeDamage(float damage, GameObject source = null);

        /// <summary>
        /// Hồi máu.
        /// </summary>
        /// <param name="amount">Lượng máu hồi.</param>
        void Heal(float amount);

        /// <summary>
        /// Xử lý khi đối tượng chết.
        /// </summary>
        void Die();
    }
}
