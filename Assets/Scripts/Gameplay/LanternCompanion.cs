using UnityEngine;
using EchoesOfTheForgotten.Player;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class LanternCompanion : MonoBehaviour
    {
        public PlayerController player;
        public PlayerLantern lantern;
        public SpriteRenderer visual;
        string forge;
        float nextCheck;
        void LateUpdate()
        {
            Vector3 desired = new Vector3(player.FacingDirection * .72f, .55f + Mathf.Sin(Time.time * 2.5f) * .08f, 0);
            transform.localPosition = Vector3.Lerp(transform.localPosition, desired, Time.deltaTime * 8);
            visual.color = !lantern.IsActive ? new Color(.35f, .35f, .4f) :
                lantern.CurrentMode == LanternMode.MemoryVision ? new Color(.55f, .85f, 1) :
                lantern.CurrentMode == LanternMode.SpiritSight ? new Color(.65f, 1, .7f) : Color.white;
            // Ông Tro's choice stays on the lantern. LateUpdate runs every frame, so the tint has to be applied here;
            // a colour set once from another script is overwritten on the next frame. The mode colour still shows through.
            if (Time.unscaledTime > nextCheck) { forge = StoryState.Get("forge"); nextCheck = Time.unscaledTime + .5f; }
            if (lantern.IsActive && forge == "reforge") visual.color = Color.Lerp(visual.color, new Color(.82f, .94f, 1f), .6f);
            else if (lantern.IsActive && forge == "keep") visual.color = Color.Lerp(visual.color, new Color(1f, .74f, .39f), .6f);
        }
    }
}
