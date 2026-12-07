using UnityEngine;
using EchoesOfTheForgotten.Data;
using EchoesOfTheForgotten.Interfaces;

namespace EchoesOfTheForgotten.Gameplay
{
    // A talkative figure whose lines follow the chapter: arrival, first echo found, boss awake, boss defeated.
    public sealed class StoryNPC : MonoBehaviour, IInteractable
    {
        public string displayName;
        public int minPhase;
        public DialogueData[] phases, again, endings;
        public GameObject figure;
        BoxCollider2D zone;

        void Awake() { zone = GetComponent<BoxCollider2D>(); }

        void Update()
        {
            var session = GameSession.Instance;
            if (session == null || !session.Ready) return;
            bool show = Phase(session) >= minPhase;
            if (figure != null && figure.activeSelf != show) figure.SetActive(show);
            if (zone != null && zone.enabled != show) zone.enabled = show;
        }

        static int Phase(GameSession s)
        {
            if (s.Defeated(2)) return 3;
            if (s.BossAwake) return 2;
            return s.Shards >= 1 ? 1 : 0;
        }

        public bool CanInteract
        {
            get
            {
                var s = GameSession.Instance;
                return s != null && s.Ready && s.Playing && Phase(s) >= minPhase && ChooseTalk(s) != null;
            }
        }
        public string GetInteractionPrompt() => "E · Trò chuyện với " + displayName;
        public void Interact()
        {
            var s = GameSession.Instance;
            if (s == null || !CanInteract) return;
            DialogueRunner.Instance.Begin(ChooseTalk(s));
        }

        static bool Read(GameSession s, DialogueData d) => s.Data != null && s.Data.CustomData.Get("dialogue:" + d.DialogueId) == "1";

        DialogueData Variant(int phase)
        {
            if (phase == 3 && endings != null && endings.Length == 3 && endings[StoryState.Tier()] != null) return endings[StoryState.Tier()];
            return phases != null && phase < phases.Length ? phases[phase] : null;
        }

        // A talk with a choice that was never answered comes first, then the current chapter beat, then a short repeat.
        DialogueData ChooseTalk(GameSession s)
        {
            int p = Phase(s);
            for (int q = 0; q <= p; q++)
            {
                var d = Variant(q);
                if (d != null && d.HasChoices && !Read(s, d)) return d;
            }
            var current = Variant(p);
            if (current != null && !Read(s, current)) return current;
            var repeat = again != null && p < again.Length ? again[p] : null;
            return repeat != null ? repeat : current;
        }
    }
}
