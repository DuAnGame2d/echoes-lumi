using UnityEngine;
namespace EchoesOfTheForgotten.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ShadowPatrol : MonoBehaviour
    {
        public float left = 20, right = 25, speed = 1.5f;
        public SpriteRenderer sprite;
        int direction = -1;
        Rigidbody2D body;
        void Awake() { body = GetComponent<Rigidbody2D>(); }
        void FixedUpdate()
        {
            var session = GameSession.Instance;
            if (session == null || !session.Playing) return;
            if (body.position.x <= left) direction = 1;
            if (body.position.x >= right) direction = -1;
            float difference = session.player.transform.position.x - body.position.x;
            if (session.Lantern.IsActive && Mathf.Abs(difference) < 2.3f) direction = difference > 0 ? -1 : 1;
            float x = Mathf.Clamp(body.position.x + direction * speed * Time.fixedDeltaTime, left, right);
            body.MovePosition(new Vector2(x, body.position.y));
            sprite.flipX = direction > 0;
        }
        void OnTriggerStay2D(Collider2D other)
        {
            if (GameSession.Instance == null || !GameSession.Instance.Playing) return;
            var hp = other.GetComponentInParent<EchoesOfTheForgotten.Player.PlayerHealth>();
            if (hp != null) hp.TakeDamage(1, transform.position);
        }
    }
}
