using System.Collections;
using UnityEngine;

namespace EchoesOfTheForgotten.Enemy
{
    /// <summary>
    /// Quái vật bóng tối - yếu trước ánh sáng đèn lồng.
    /// Bị đẩy lùi/tan biến khi tiếp xúc với ánh sáng mạnh.
    /// Xuất hiện từ vùng tối và chạy trốn khỏi Soul Lamp đã thắp.
    /// </summary>
    public class ShadowCreature : EnemyBase
    {
        #region Serialized Fields

        [Header("--- Cài đặt Bóng tối ---")]
        [Tooltip("Hệ số giảm sát thương từ ánh sáng (VD: 2 = nhận gấp đôi sát thương từ ánh sáng)")]
        [SerializeField, Min(1f)] private float lightDamageMultiplier = 2f;

        [Tooltip("Khoảng cách bị đẩy lùi bởi đèn lồng")]
        [SerializeField, Min(0f)] private float lanternRepelDistance = 5f;

        [Tooltip("Lực đẩy lùi khi bị ánh sáng chiếu vào")]
        [SerializeField, Min(0f)] private float lightRepelForce = 8f;

        [Tooltip("Tốc độ tan biến khi chịu ánh sáng mạnh (HP/giây)")]
        [SerializeField, Min(0f)] private float lightDissolveDPS = 25f;

        [Tooltip("Ngưỡng cường độ ánh sáng để kích hoạt tan biến")]
        [SerializeField, Min(0f)] private float strongLightThreshold = 0.8f;

        [Tooltip("Phạm vi phát hiện Soul Lamp để chạy trốn")]
        [SerializeField, Min(0f)] private float soulLampFleeRange = 7f;

        [Tooltip("Tốc độ chạy trốn khỏi Soul Lamp")]
        [SerializeField, Min(0f)] private float fleeSpeed = 6f;

        [Header("--- Hiệu ứng hạt ---")]
        [Tooltip("Particle System cho hiệu ứng bóng tối")]
        [SerializeField] private ParticleSystem shadowParticles;

        [Tooltip("Particle System cho hiệu ứng tan biến")]
        [SerializeField] private ParticleSystem dissolveParticles;

        [Header("--- Xuất hiện ---")]
        [Tooltip("Thời gian hiệu ứng xuất hiện từ bóng tối (giây)")]
        [SerializeField] private float emergeTime = 1.5f;

        [Tooltip("Cường độ ánh sáng tối đa cho phép xuất hiện")]
        [SerializeField, Range(0f, 1f)] private float maxLightToEmerge = 0.3f;

        #endregion

        #region Private Fields

        /// <summary>Đang bị ánh sáng ảnh hưởng.</summary>
        private bool isAffectedByLight;

        /// <summary>Cường độ ánh sáng hiện tại tác động lên creature.</summary>
        private float currentLightIntensity;

        /// <summary>Đang trong quá trình xuất hiện.</summary>
        private bool isEmerging;

        /// <summary>Đang chạy trốn khỏi Soul Lamp.</summary>
        private bool isFleeingFromLamp;

        /// <summary>Vị trí Soul Lamp gần nhất.</summary>
        private Transform nearestSoulLamp;

        /// <summary>Đang trong quá trình tan biến.</summary>
        private bool isDissolving;

        #endregion

        #region Unity Lifecycle

        protected override void Start()
        {
            base.Start();

            // Bắt đầu hiệu ứng xuất hiện
            StartCoroutine(EmergeFromDarkness());

            // Bật particle bóng tối
            if (shadowParticles != null && !shadowParticles.isPlaying)
            {
                shadowParticles.Play();
            }
        }

        protected override void Update()
        {
            if (!IsAlive || isEmerging) return;

            UpdateLightDetection();
            UpdateSoulLampDetection();

            if (isDissolving) return;

            base.Update();
        }

        #endregion

        #region Light Interaction

        /// <summary>
        /// Kiểm tra và phản ứng với ánh sáng trong môi trường.
        /// </summary>
        private void UpdateLightDetection()
        {
            // Tìm tất cả nguồn sáng gần
            // Sử dụng tag "Lantern" cho đèn lồng của player
            GameObject lantern = GameObject.FindGameObjectWithTag("Lantern");
            if (lantern == null)
            {
                isAffectedByLight = false;
                currentLightIntensity = 0f;
                RestoreShadowAppearance();
                return;
            }

            float distanceToLantern = Vector2.Distance(transform.position, lantern.transform.position);

            if (distanceToLantern <= lanternRepelDistance)
            {
                isAffectedByLight = true;
                // Cường độ tỷ lệ nghịch với khoảng cách
                currentLightIntensity = 1f - (distanceToLantern / lanternRepelDistance);

                HandleLightEffect(lantern.transform);
            }
            else
            {
                isAffectedByLight = false;
                currentLightIntensity = 0f;
                RestoreShadowAppearance();
            }
        }

        /// <summary>
        /// Xử lý hiệu ứng ánh sáng lên Shadow Creature.
        /// </summary>
        /// <param name="lightSource">Transform nguồn sáng.</param>
        private void HandleLightEffect(Transform lightSource)
        {
            // Làm mờ sprite theo cường độ ánh sáng
            if (spriteRenderer != null)
            {
                float alpha = Mathf.Lerp(1f, 0.2f, currentLightIntensity);
                Color c = spriteRenderer.color;
                spriteRenderer.color = new Color(c.r, c.g, c.b, alpha);
            }

            // Đẩy lùi khỏi nguồn sáng
            Vector2 repelDirection = ((Vector2)transform.position - (Vector2)lightSource.position).normalized;
            rb.AddForce(repelDirection * lightRepelForce * currentLightIntensity, ForceMode2D.Force);

            // Tan biến nếu ánh sáng quá mạnh
            if (currentLightIntensity >= strongLightThreshold && !isDissolving)
            {
                StartCoroutine(DissolveRoutine());
            }
            else if (currentLightIntensity > 0.3f)
            {
                // Nhận sát thương liên tục từ ánh sáng trung bình
                float lightDamage = lightDissolveDPS * currentLightIntensity * Time.deltaTime;
                TakeDamage(lightDamage);
            }
        }

        /// <summary>
        /// Khôi phục hiển thị bình thường khi không bị ánh sáng ảnh hưởng.
        /// </summary>
        private void RestoreShadowAppearance()
        {
            if (spriteRenderer == null || isDissolving) return;

            Color c = spriteRenderer.color;
            spriteRenderer.color = new Color(c.r, c.g, c.b,
                Mathf.MoveTowards(c.a, 1f, Time.deltaTime * 3f));
        }

        #endregion

        #region Soul Lamp Interaction

        /// <summary>
        /// Phát hiện và chạy trốn khỏi Soul Lamp đã thắp.
        /// </summary>
        private void UpdateSoulLampDetection()
        {
            // Tìm tất cả Soul Lamp đã thắp (tag "SoulLamp")
            GameObject[] soulLamps = GameObject.FindGameObjectsWithTag("SoulLamp");
            nearestSoulLamp = null;
            float nearestDistance = float.MaxValue;

            foreach (var lamp in soulLamps)
            {
                float dist = Vector2.Distance(transform.position, lamp.transform.position);
                if (dist < nearestDistance && dist <= soulLampFleeRange)
                {
                    nearestDistance = dist;
                    nearestSoulLamp = lamp.transform;
                }
            }

            isFleeingFromLamp = nearestSoulLamp != null;
        }

        #endregion

        #region State Overrides

        /// <summary>
        /// Override Chase để xử lý hành vi chạy trốn Soul Lamp.
        /// </summary>
        protected override void HandleChaseState()
        {
            // Ưu tiên chạy trốn nếu gần Soul Lamp
            if (isFleeingFromLamp && nearestSoulLamp != null)
            {
                FleeFromSoulLamp();
                return;
            }

            // Bị ánh sáng ảnh hưởng => không đuổi theo
            if (isAffectedByLight && currentLightIntensity > 0.5f)
            {
                ChangeState(EnemyState.Idle);
                return;
            }

            base.HandleChaseState();
        }

        /// <summary>
        /// Override Patrol để xử lý hành vi chạy trốn Soul Lamp.
        /// </summary>
        protected override void HandlePatrolState()
        {
            if (isFleeingFromLamp && nearestSoulLamp != null)
            {
                FleeFromSoulLamp();
                return;
            }

            base.HandlePatrolState();
        }

        /// <summary>
        /// Chạy trốn khỏi Soul Lamp.
        /// </summary>
        private void FleeFromSoulLamp()
        {
            if (nearestSoulLamp == null) return;

            float fleeDirection = Mathf.Sign(transform.position.x - nearestSoulLamp.position.x);
            MoveInDirection(fleeDirection, fleeSpeed);
            FlipSprite(fleeDirection);
        }

        #endregion

        #region Combat Overrides

        /// <summary>
        /// Override TakeDamage để xử lý sát thương ánh sáng tăng cường.
        /// </summary>
        public override void TakeDamage(float damage, GameObject source = null)
        {
            float finalDamage = damage;

            // Tăng sát thương nếu nguồn là ánh sáng
            if (source != null && (source.CompareTag("Lantern") || source.CompareTag("LightSource")))
            {
                finalDamage *= lightDamageMultiplier;
            }

            base.TakeDamage(finalDamage, source);
        }

        /// <summary>
        /// Override Die để thêm hiệu ứng tan biến bóng tối.
        /// </summary>
        public override void Die()
        {
            // Tắt particles bóng tối
            if (shadowParticles != null)
            {
                shadowParticles.Stop();
            }

            // Bật particles tan biến
            if (dissolveParticles != null)
            {
                dissolveParticles.Play();
            }

            base.Die();
        }

        #endregion

        #region Coroutines

        /// <summary>
        /// Hiệu ứng xuất hiện từ bóng tối.
        /// Creature mờ dần rồi hiện ra hoàn toàn.
        /// </summary>
        private IEnumerator EmergeFromDarkness()
        {
            isEmerging = true;
            canAct = false;

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                spriteRenderer.color = new Color(c.r, c.g, c.b, 0f);

                float elapsed = 0f;
                while (elapsed < emergeTime)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Lerp(0f, 1f, elapsed / emergeTime);
                    spriteRenderer.color = new Color(c.r, c.g, c.b, alpha);
                    yield return null;
                }

                spriteRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }
            else
            {
                yield return new WaitForSeconds(emergeTime);
            }

            isEmerging = false;
            canAct = true;
        }

        /// <summary>
        /// Hiệu ứng tan biến khi bị ánh sáng mạnh chiếu vào.
        /// </summary>
        private IEnumerator DissolveRoutine()
        {
            isDissolving = true;
            canAct = false;

            // Bật particles tan biến
            if (dissolveParticles != null && !dissolveParticles.isPlaying)
            {
                dissolveParticles.Play();
            }

            // Nhận sát thương liên tục cho đến khi chết
            while (IsAlive && isAffectedByLight && currentLightIntensity >= strongLightThreshold)
            {
                float dissolveDamage = lightDissolveDPS * 2f * Time.deltaTime;
                currentHealth = Mathf.Max(0f, currentHealth - dissolveDamage);

                // Mờ dần sprite
                if (spriteRenderer != null)
                {
                    float alpha = currentHealth / MaxHealth;
                    Color c = spriteRenderer.color;
                    spriteRenderer.color = new Color(c.r, c.g, c.b, alpha * 0.5f);
                }

                if (currentHealth <= 0f)
                {
                    Die();
                    yield break;
                }

                yield return null;
            }

            // Nếu ánh sáng tắt trước khi chết, hồi phục
            isDissolving = false;
            canAct = true;
        }

        /// <summary>
        /// Override DeathRoutine để thêm hiệu ứng bóng tối tan biến.
        /// </summary>
        protected override IEnumerator DeathRoutine()
        {
            // Chờ particles tan biến hoàn tất
            if (dissolveParticles != null && dissolveParticles.isPlaying)
            {
                yield return new WaitForSeconds(dissolveParticles.main.duration);
            }

            // Mờ dần và huỷ
            if (spriteRenderer != null)
            {
                float fadeDuration = 0.5f;
                float elapsed = 0f;
                Color startColor = spriteRenderer.color;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Lerp(startColor.a, 0f, elapsed / fadeDuration);
                    spriteRenderer.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                    yield return null;
                }
            }

            Destroy(gameObject);
        }

        #endregion

        #region Gizmos

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();

            // Phạm vi đẩy lùi bởi đèn lồng
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, lanternRepelDistance);

            // Phạm vi chạy trốn Soul Lamp
            Gizmos.color = new Color(0f, 1f, 1f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, soulLampFleeRange);
        }

        #endregion
    }
}
