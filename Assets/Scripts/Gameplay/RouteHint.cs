using UnityEngine;

namespace EchoesOfTheForgotten.Gameplay
{
    // Local guidance at turns or hidden bridges; never interrupts movement.
    public sealed class RouteHint : MonoBehaviour
    {
        public string message;
        float nextHint;
        void OnTriggerStay2D(Collider2D other)
        {
            var session=GameSession.Instance;
            if(!other.CompareTag("Player")||session==null||!session.Playing||Time.time<nextHint)return;
            GameUI.Instance.Toast(message);
            nextHint=Time.time+30f;
        }
    }
}
