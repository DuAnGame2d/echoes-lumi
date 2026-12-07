using UnityEngine;
using EchoesOfTheForgotten.Player;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class LumiAnimator : MonoBehaviour
    {
        public Animator animator;
        public SpriteRenderer sprite;
        PlayerController controller;
        PlayerHealth health;
        LumiCombat combat;
        float hurtUntil;
        int lastCast;
        string state;
        void Awake() { controller = GetComponent<PlayerController>(); health = GetComponent<PlayerHealth>(); combat=GetComponent<LumiCombat>(); }
        void OnEnable() { health.OnDamageTaken += Hurt; health.OnRevived += Revived; }
        void OnDisable() { health.OnDamageTaken -= Hurt; health.OnRevived -= Revived; }
        void Hurt(int damage) { hurtUntil = Time.time + .24f; }
        void Revived() { state = null; hurtUntil = 0; animator.Play("Idle", 0, 0); }
        void LateUpdate()
        {
            sprite.flipX = controller.FacingDirection < 0;
            string next = !health.IsAlive ? "Death" : Time.time < hurtUntil ? "Hurt" :
                combat!=null && combat.Attacking ? combat.CastAnimation :
                !controller.IsGrounded ? (controller.Velocity.y > .1f ? "Jump" : "Fall") :
                Mathf.Abs(controller.Velocity.x) > .15f ? "Run" : "Idle";
            bool newCast=combat!=null && next==combat.CastAnimation && combat.CastSerial!=lastCast;
            if (state == next && !newCast) return;
            if(newCast)lastCast=combat.CastSerial;
            state = next; animator.Play(next, 0, 0);
        }
    }
}
