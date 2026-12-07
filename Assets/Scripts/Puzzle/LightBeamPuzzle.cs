using UnityEngine;
using System.Collections.Generic;

namespace EchoesOfTheForgotten.Puzzle
{
    /// <summary>
    /// Puzzle tia sáng - Người chơi hướng tia sáng từ đèn lồng qua các gương
    /// để chiếu đến bộ thu mục tiêu. Sử dụng Raycast2D để mô phỏng tia sáng
    /// và LineRenderer để hiển thị.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class LightBeamPuzzle : MonoBehaviour
    {
        #region Serialized Fields

        [Header("=== CẤU HÌNH TIA SÁNG ===")]

        [Tooltip("Điểm phát tia sáng (vị trí đèn lồng hoặc nguồn sáng)")]
        [SerializeField] private Transform beamOrigin;

        [Tooltip("Hướng ban đầu của tia sáng")]
        [SerializeField] private Vector2 initialDirection = Vector2.right;

        [Tooltip("Chiều dài tối đa của tia sáng")]
        [SerializeField] private float maxBeamLength = 50f;

        [Tooltip("Số lần phản xạ tối đa")]
        [SerializeField] private int maxReflections = 10;

        [Tooltip("Layer mask cho các đối tượng phản xạ và chặn tia")]
        [SerializeField] private LayerMask beamLayerMask;

        [Tooltip("Tag của đối tượng gương phản xạ")]
        [SerializeField] private string mirrorTag = "Mirror";

        [Tooltip("Tag của bộ thu mục tiêu")]
        [SerializeField] private string receptorTag = "Receptor";

        [Header("=== HIỂN THỊ TIA SÁNG ===")]

        [Tooltip("Độ rộng tia sáng")]
        [SerializeField] private float beamWidth = 0.1f;

        [Tooltip("Màu tia sáng bắt đầu")]
        [SerializeField] private Color beamStartColor = new Color(1f, 0.95f, 0.7f, 1f);

        [Tooltip("Màu tia sáng kết thúc")]
        [SerializeField] private Color beamEndColor = new Color(1f, 0.85f, 0.5f, 0.5f);

        [Tooltip("Material cho LineRenderer")]
        [SerializeField] private Material beamMaterial;

        [Header("=== LIÊN KẾT PUZZLE ===")]

        [Tooltip("PuzzleManager quản lý puzzle này")]
        [SerializeField] private PuzzleManager puzzleManager;

        [Tooltip("Tia sáng đang hoạt động hay không")]
        [SerializeField] private bool isBeamActive = false;

        [Header("=== HIỆU ỨNG ===")]

        [Tooltip("Hệ thống hạt tại điểm phản xạ")]
        [SerializeField] private ParticleSystem reflectionParticlePrefab;

        [Tooltip("Hệ thống hạt tại bộ thu khi nhận tia")]
        [SerializeField] private ParticleSystem receptorHitParticles;

        [Header("=== ÂM THANH ===")]

        [Tooltip("Âm thanh khi tia sáng chạm đích")]
        [SerializeField] private AudioClip beamHitSound;

        [Tooltip("Âm thanh nền khi tia sáng đang chiếu")]
        [SerializeField] private AudioClip beamActiveSound;

        #endregion

        #region Private Fields

        /// <summary>LineRenderer để hiển thị tia sáng.</summary>
        private LineRenderer lineRenderer;

        /// <summary>Danh sách các điểm trên đường tia sáng.</summary>
        private readonly List<Vector3> beamPoints = new List<Vector3>();

        /// <summary>Tia sáng có đang chạm bộ thu hay không.</summary>
        private bool isHittingReceptor;

        /// <summary>Trạng thái trước đó (để phát hiện thay đổi).</summary>
        private bool wasHittingReceptor;

        /// <summary>AudioSource cho âm thanh.</summary>
        private AudioSource audioSource;

        /// <summary>Pool hạt phản xạ đang hoạt động.</summary>
        private readonly List<ParticleSystem> activeReflectionParticles = new List<ParticleSystem>();

        /// <summary>Offset nhỏ để tránh raycast tự va chạm.</summary>
        private const float RaycastOffset = 0.01f;

        #endregion

        #region Public Properties

        /// <summary>
        /// Tia sáng đang hoạt động hay không.
        /// </summary>
        public bool IsBeamActive
        {
            get => isBeamActive;
            set
            {
                if (isBeamActive != value)
                {
                    isBeamActive = value;
                    if (!isBeamActive)
                    {
                        ClearBeam();
                    }
                }
            }
        }

        /// <summary>
        /// Tia sáng có đang chạm bộ thu mục tiêu hay không.
        /// </summary>
        public bool IsHittingReceptor => isHittingReceptor;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            SetupLineRenderer();

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
        }

        private void Update()
        {
            if (!isBeamActive)
            {
                if (lineRenderer.positionCount > 0)
                {
                    ClearBeam();
                }
                return;
            }

            // Tính toán và vẽ tia sáng mỗi frame
            CalculateBeam();
            RenderBeam();
            CheckReceptorStateChange();
        }

        private void OnDisable()
        {
            ClearBeam();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Bật tia sáng.
        /// </summary>
        public void ActivateBeam()
        {
            IsBeamActive = true;

            if (beamActiveSound != null && audioSource != null)
            {
                audioSource.clip = beamActiveSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }

        /// <summary>
        /// Tắt tia sáng.
        /// </summary>
        public void DeactivateBeam()
        {
            IsBeamActive = false;

            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.loop = false;
            }
        }

        /// <summary>
        /// Thiết lập hướng tia sáng ban đầu.
        /// </summary>
        /// <param name="direction">Hướng mới (sẽ được chuẩn hóa).</param>
        public void SetBeamDirection(Vector2 direction)
        {
            initialDirection = direction.normalized;
        }

        /// <summary>
        /// Thiết lập điểm phát tia sáng.
        /// </summary>
        /// <param name="origin">Transform nguồn phát.</param>
        public void SetBeamOrigin(Transform origin)
        {
            beamOrigin = origin;
        }

        #endregion

        #region Private Methods - Tính toán tia sáng

        /// <summary>
        /// Tính toán đường đi của tia sáng bao gồm phản xạ.
        /// </summary>
        private void CalculateBeam()
        {
            beamPoints.Clear();
            isHittingReceptor = false;

            if (beamOrigin == null) return;

            Vector2 origin = beamOrigin.position;
            Vector2 direction = initialDirection.normalized;
            float remainingLength = maxBeamLength;

            beamPoints.Add(origin);

            for (int i = 0; i < maxReflections + 1; i++)
            {
                if (remainingLength <= 0f) break;

                // Thực hiện raycast
                RaycastHit2D hit = Physics2D.Raycast(
                    origin + direction * RaycastOffset,
                    direction,
                    remainingLength,
                    beamLayerMask
                );

                if (hit.collider != null)
                {
                    beamPoints.Add(hit.point);
                    remainingLength -= hit.distance;

                    // Kiểm tra đây là bộ thu mục tiêu
                    if (hit.collider.CompareTag(receptorTag))
                    {
                        isHittingReceptor = true;
                        OnBeamHitReceptor(hit);
                        break;
                    }

                    // Kiểm tra đây là gương phản xạ
                    if (hit.collider.CompareTag(mirrorTag))
                    {
                        // Tính hướng phản xạ
                        direction = Vector2.Reflect(direction, hit.normal);
                        origin = hit.point;

                        SpawnReflectionEffect(hit.point);
                        continue;
                    }

                    // Chạm vật cản khác → dừng tia
                    break;
                }
                else
                {
                    // Không chạm gì → vẽ đến hết chiều dài
                    beamPoints.Add(origin + direction * remainingLength);
                    break;
                }
            }
        }

        /// <summary>
        /// Xử lý khi tia sáng chạm bộ thu mục tiêu.
        /// </summary>
        private void OnBeamHitReceptor(RaycastHit2D hit)
        {
            if (receptorHitParticles != null && !receptorHitParticles.isPlaying)
            {
                receptorHitParticles.transform.position = hit.point;
                receptorHitParticles.Play();
            }
        }

        /// <summary>
        /// Kiểm tra thay đổi trạng thái chạm bộ thu.
        /// </summary>
        private void CheckReceptorStateChange()
        {
            if (isHittingReceptor && !wasHittingReceptor)
            {
                // Vừa chạm đích
                OnReceptorActivated();
            }
            else if (!isHittingReceptor && wasHittingReceptor)
            {
                // Vừa mất kết nối
                OnReceptorDeactivated();
            }

            wasHittingReceptor = isHittingReceptor;
        }

        /// <summary>
        /// Khi bộ thu được kích hoạt.
        /// </summary>
        private void OnReceptorActivated()
        {
            PlaySound(beamHitSound);

            if (puzzleManager != null)
            {
                puzzleManager.NotifyLightBeamComplete();
            }

            Debug.Log("[LightBeamPuzzle] Tia sáng đã chạm đích!");
        }

        /// <summary>
        /// Khi bộ thu mất kết nối.
        /// </summary>
        private void OnReceptorDeactivated()
        {
            if (receptorHitParticles != null && receptorHitParticles.isPlaying)
            {
                receptorHitParticles.Stop();
            }

            if (puzzleManager != null)
            {
                puzzleManager.NotifyLightBeamBroken();
            }

            Debug.Log("[LightBeamPuzzle] Tia sáng mất kết nối với đích.");
        }

        #endregion

        #region Private Methods - Hiển thị

        /// <summary>
        /// Thiết lập LineRenderer ban đầu.
        /// </summary>
        private void SetupLineRenderer()
        {
            lineRenderer.startWidth = beamWidth;
            lineRenderer.endWidth = beamWidth * 0.7f;
            lineRenderer.startColor = beamStartColor;
            lineRenderer.endColor = beamEndColor;
            lineRenderer.useWorldSpace = true;
            lineRenderer.positionCount = 0;

            if (beamMaterial != null)
            {
                lineRenderer.material = beamMaterial;
            }

            // Sắp xếp trên sorting layer
            lineRenderer.sortingOrder = 10;
        }

        /// <summary>
        /// Vẽ tia sáng lên LineRenderer.
        /// </summary>
        private void RenderBeam()
        {
            if (beamPoints.Count < 2)
            {
                lineRenderer.positionCount = 0;
                return;
            }

            lineRenderer.positionCount = beamPoints.Count;
            for (int i = 0; i < beamPoints.Count; i++)
            {
                lineRenderer.SetPosition(i, beamPoints[i]);
            }
        }

        /// <summary>
        /// Xóa tia sáng.
        /// </summary>
        private void ClearBeam()
        {
            lineRenderer.positionCount = 0;
            beamPoints.Clear();

            if (wasHittingReceptor)
            {
                isHittingReceptor = false;
                OnReceptorDeactivated();
                wasHittingReceptor = false;
            }

            // Dọn dẹp hiệu ứng phản xạ
            ClearReflectionEffects();
        }

        /// <summary>
        /// Tạo hiệu ứng hạt tại điểm phản xạ.
        /// </summary>
        private void SpawnReflectionEffect(Vector2 position)
        {
            if (reflectionParticlePrefab == null) return;

            // Tái sử dụng hoặc tạo mới hạt
            ParticleSystem particle = GetOrCreateReflectionParticle();
            if (particle != null)
            {
                particle.transform.position = position;
                if (!particle.isPlaying) particle.Play();
            }
        }

        /// <summary>
        /// Lấy hoặc tạo mới hệ thống hạt phản xạ.
        /// </summary>
        private ParticleSystem GetOrCreateReflectionParticle()
        {
            // Tìm hạt không hoạt động
            for (int i = 0; i < activeReflectionParticles.Count; i++)
            {
                if (activeReflectionParticles[i] != null && !activeReflectionParticles[i].isPlaying)
                {
                    return activeReflectionParticles[i];
                }
            }

            // Tạo mới nếu cần
            if (reflectionParticlePrefab != null)
            {
                ParticleSystem newParticle = Instantiate(
                    reflectionParticlePrefab,
                    Vector3.zero,
                    Quaternion.identity,
                    transform
                );
                activeReflectionParticles.Add(newParticle);
                return newParticle;
            }

            return null;
        }

        /// <summary>
        /// Dọn dẹp tất cả hiệu ứng phản xạ.
        /// </summary>
        private void ClearReflectionEffects()
        {
            for (int i = 0; i < activeReflectionParticles.Count; i++)
            {
                if (activeReflectionParticles[i] != null && activeReflectionParticles[i].isPlaying)
                {
                    activeReflectionParticles[i].Stop();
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

        #region Gizmos

        private void OnDrawGizmos()
        {
            if (beamOrigin == null) return;

            // Hiển thị hướng tia sáng ban đầu
            Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.6f);
            Vector3 start = beamOrigin.position;
            Vector3 end = start + (Vector3)(initialDirection.normalized * 3f);
            Gizmos.DrawLine(start, end);
            Gizmos.DrawSphere(start, 0.1f);

            // Mũi tên chỉ hướng
            Vector3 arrowDir = (end - start).normalized;
            Vector3 right = Quaternion.Euler(0, 0, 30) * -arrowDir * 0.3f;
            Vector3 left = Quaternion.Euler(0, 0, -30) * -arrowDir * 0.3f;
            Gizmos.DrawLine(end, end + right);
            Gizmos.DrawLine(end, end + left);
        }

        private void OnDrawGizmosSelected()
        {
            // Hiển thị đường tia khi đang chạy
            if (!Application.isPlaying || beamPoints.Count < 2) return;

            Gizmos.color = Color.yellow;
            for (int i = 0; i < beamPoints.Count - 1; i++)
            {
                Gizmos.DrawLine(beamPoints[i], beamPoints[i + 1]);
            }

            // Hiển thị điểm phản xạ
            Gizmos.color = Color.white;
            for (int i = 1; i < beamPoints.Count - 1; i++)
            {
                Gizmos.DrawWireSphere(beamPoints[i], 0.15f);
            }
        }

        #endregion
    }
}
