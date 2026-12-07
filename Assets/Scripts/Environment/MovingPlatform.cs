using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace EchoesOfTheForgotten.Environment
{
    /// <summary>
    /// Nền tảng di chuyển theo các điểm đường (waypoint).
    /// Hỗ trợ: di chuyển theo vòng lặp hoặc ping-pong, người chơi bám theo nền tảng,
    /// và có thể là đối tượng ẩn (chỉ hiện với đèn lồng Memory Vision).
    /// </summary>
    public class MovingPlatform : MonoBehaviour
    {
        #region Enums

        /// <summary>
        /// Kiểu di chuyển của nền tảng.
        /// </summary>
        public enum MovementType
        {
            /// <summary>Di chuyển đến cuối rồi quay ngược lại.</summary>
            PingPong,
            /// <summary>Di chuyển vòng lặp liên tục.</summary>
            Loop,
            /// <summary>Di chuyển một chiều rồi dừng.</summary>
            OneWay
        }

        #endregion

        #region Serialized Fields

        [Header("=== ĐIỂM ĐƯỜNG (WAYPOINTS) ===")]

        [Tooltip("Danh sách các điểm đường mà nền tảng sẽ di chuyển qua")]
        [SerializeField] private Transform[] waypoints;

        [Tooltip("Kiểu di chuyển")]
        [SerializeField] private MovementType movementType = MovementType.PingPong;

        [Header("=== TỐC ĐỘ & THỜI GIAN ===")]

        [Tooltip("Tốc độ di chuyển (đơn vị/giây)")]
        [SerializeField] private float moveSpeed = 3f;

        [Tooltip("Thời gian chờ tại mỗi điểm đường (giây)")]
        [SerializeField] private float waitTimeAtWaypoint = 0.5f;

        [Tooltip("Bắt đầu di chuyển ngay khi game chạy")]
        [SerializeField] private bool startMovingOnAwake = true;

        [Header("=== NỀN TẢNG ẨN ===")]

        [Tooltip("Nền tảng này có ẩn (cần đèn lồng để thấy) hay không")]
        [SerializeField] private bool isHiddenPlatform = false;

        [Header("=== CẤU HÌNH NGƯỜI CHƠI ===")]

        [Tooltip("Tag của người chơi")]
        [SerializeField] private string playerTag = "Player";

        #endregion

        #region Private Fields

        /// <summary>Chỉ số điểm đường hiện tại.</summary>
        private int currentWaypointIndex;

        /// <summary>Hướng di chuyển (1 = tiến, -1 = lùi cho PingPong).</summary>
        private int direction = 1;

        /// <summary>Nền tảng đang di chuyển hay đang chờ.</summary>
        private bool isMoving;

        /// <summary>Nền tảng đã bị dừng từ bên ngoài.</summary>
        private bool isStopped;

        /// <summary>Coroutine xử lý chờ tại waypoint.</summary>
        private Coroutine waitCoroutine;

        /// <summary>Tham chiếu đến HiddenObject nếu là nền tảng ẩn.</summary>
        private HiddenObject hiddenObject;

        /// <summary>Danh sách các passenger đang đứng trên nền tảng.</summary>
        private readonly List<Transform> passengers = new List<Transform>();

        /// <summary>Vị trí nền tảng ở frame trước (tính delta cho passenger).</summary>
        private Vector3 previousPosition;

        #endregion

        #region Public Properties

        /// <summary>
        /// Nền tảng đang di chuyển hay không.
        /// </summary>
        public bool IsMoving => isMoving && !isStopped;

        /// <summary>
        /// Chỉ số waypoint hiện tại.
        /// </summary>
        public int CurrentWaypointIndex => currentWaypointIndex;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            hiddenObject = GetComponent<HiddenObject>();
        }

        private void Start()
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                Debug.LogWarning($"[MovingPlatform] {gameObject.name}: Cần ít nhất 2 waypoint!", this);
                enabled = false;
                return;
            }

            // Đặt nền tảng tại waypoint đầu tiên
            transform.position = waypoints[0].position;
            previousPosition = transform.position;
            currentWaypointIndex = 0;

            if (startMovingOnAwake)
            {
                StartMoving();
            }
        }

        private void FixedUpdate()
        {
            if (!isMoving || isStopped) return;
            if (waypoints == null || waypoints.Length < 2) return;

            // Nếu là nền tảng ẩn và chưa được hiện thì không di chuyển
            if (isHiddenPlatform && hiddenObject != null && !hiddenObject.IsRevealed)
            {
                return;
            }

            previousPosition = transform.position;

            // Di chuyển đến waypoint tiếp theo
            Transform targetWaypoint = waypoints[currentWaypointIndex];
            Vector3 targetPosition = targetWaypoint.position;

            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                moveSpeed * Time.fixedDeltaTime
            );

            // Di chuyển passenger theo delta
            Vector3 delta = transform.position - previousPosition;
            MovePassengers(delta);

            // Kiểm tra đã đến waypoint chưa
            if (Vector3.Distance(transform.position, targetPosition) < 0.01f)
            {
                transform.position = targetPosition;
                OnReachedWaypoint();
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!collision.collider.CompareTag(playerTag)) return;

            // Kiểm tra người chơi đứng trên nền tảng (contact normal hướng lên)
            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (contact.normal.y < -0.5f) // Người chơi ở phía trên
                {
                    AttachPassenger(collision.transform);
                    break;
                }
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (!collision.collider.CompareTag(playerTag)) return;
            DetachPassenger(collision.transform);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Bắt đầu di chuyển nền tảng.
        /// </summary>
        public void StartMoving()
        {
            isStopped = false;
            isMoving = true;
            AdvanceToNextWaypoint();
        }

        /// <summary>
        /// Dừng nền tảng tại vị trí hiện tại.
        /// </summary>
        public void StopMoving()
        {
            isStopped = true;
            if (waitCoroutine != null)
            {
                StopCoroutine(waitCoroutine);
                waitCoroutine = null;
            }
        }

        /// <summary>
        /// Đặt lại nền tảng về waypoint đầu tiên.
        /// </summary>
        public void ResetToStart()
        {
            StopMoving();
            currentWaypointIndex = 0;
            direction = 1;
            if (waypoints != null && waypoints.Length > 0)
            {
                transform.position = waypoints[0].position;
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Xử lý khi nền tảng đến một waypoint.
        /// </summary>
        private void OnReachedWaypoint()
        {
            if (waitCoroutine != null) StopCoroutine(waitCoroutine);
            waitCoroutine = StartCoroutine(WaitThenMove());
        }

        /// <summary>
        /// Chờ tại waypoint rồi tiếp tục di chuyển.
        /// </summary>
        private IEnumerator WaitThenMove()
        {
            isMoving = false;

            if (waitTimeAtWaypoint > 0f)
            {
                yield return new WaitForSeconds(waitTimeAtWaypoint);
            }

            AdvanceToNextWaypoint();
            isMoving = true;
            waitCoroutine = null;
        }

        /// <summary>
        /// Chuyển sang waypoint tiếp theo dựa trên kiểu di chuyển.
        /// </summary>
        private void AdvanceToNextWaypoint()
        {
            int waypointCount = waypoints.Length;

            switch (movementType)
            {
                case MovementType.PingPong:
                    currentWaypointIndex += direction;
                    if (currentWaypointIndex >= waypointCount)
                    {
                        currentWaypointIndex = waypointCount - 2;
                        direction = -1;
                    }
                    else if (currentWaypointIndex < 0)
                    {
                        currentWaypointIndex = 1;
                        direction = 1;
                    }
                    break;

                case MovementType.Loop:
                    currentWaypointIndex = (currentWaypointIndex + 1) % waypointCount;
                    break;

                case MovementType.OneWay:
                    if (currentWaypointIndex < waypointCount - 1)
                    {
                        currentWaypointIndex++;
                    }
                    else
                    {
                        // Đã đến điểm cuối, dừng lại
                        isStopped = true;
                    }
                    break;
            }
        }

        /// <summary>
        /// Gắn passenger (người chơi/vật thể) lên nền tảng.
        /// </summary>
        private void AttachPassenger(Transform passenger)
        {
            if (!passengers.Contains(passenger))
            {
                passengers.Add(passenger);
                passenger.SetParent(transform);
            }
        }

        /// <summary>
        /// Tách passenger khỏi nền tảng.
        /// </summary>
        private void DetachPassenger(Transform passenger)
        {
            if (passengers.Contains(passenger))
            {
                passengers.Remove(passenger);
                passenger.SetParent(null);
            }
        }

        /// <summary>
        /// Di chuyển tất cả passenger theo delta di chuyển của nền tảng.
        /// Dùng cho trường hợp không parent mà muốn di chuyển thủ công.
        /// </summary>
        private void MovePassengers(Vector3 delta)
        {
            // Passenger đã được parent nên sẽ tự di chuyển theo.
            // Method này để dự phòng cho logic mở rộng sau này.
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Length == 0) return;

            // Vẽ đường nối các waypoint
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;

                // Vẽ điểm
                Gizmos.DrawSphere(waypoints[i].position, 0.15f);

                // Vẽ đường nối
                int nextIndex = -1;
                if (movementType == MovementType.Loop)
                {
                    nextIndex = (i + 1) % waypoints.Length;
                }
                else if (i < waypoints.Length - 1)
                {
                    nextIndex = i + 1;
                }

                if (nextIndex >= 0 && waypoints[nextIndex] != null)
                {
                    Gizmos.DrawLine(waypoints[i].position, waypoints[nextIndex].position);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (waypoints == null) return;

            // Hiển thị số thứ tự waypoint
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.color = (i == currentWaypointIndex)
                    ? Color.green
                    : Color.cyan;
                Gizmos.DrawWireSphere(waypoints[i].position, 0.3f);
            }
        }

        #endregion
    }
}
