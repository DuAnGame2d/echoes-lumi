using UnityEngine;
using UnityEngine.InputSystem;
using EchoesOfTheForgotten.Core;
using EchoesOfTheForgotten.Data;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class DialogueRunner : MonoBehaviour
    {
        public static DialogueRunner Instance { get; private set; }
        public bool Active => current != null;
        public bool Choosing => Active && index >= current.LineCount;
        public DialogueData Current => current;
        private DialogueData current;
        private int index;
        private float characters, wait;
        private int openedFrame;
        void Awake() { Instance = this; }
        public void Begin(DialogueData data)
        {
            if (data == null || data.LineCount == 0) return;
            current = data; index = 0; characters = wait = 0; openedFrame = Time.frameCount;
            GameManager.Instance.SetGameState(GameState.Dialogue);
            ShowLine();
        }
        void Update()
        {
            if (!Active || Choosing || Time.frameCount <= openedFrame) return;
            var line = current.Lines[index];
            string text = line.text ?? "";
            characters += Time.unscaledDeltaTime * (line.typeSpeed > 0 ? line.typeSpeed : current.DefaultTypeSpeed);
            GameUI.Instance.SetDialogueText(line.speakerName, text.Substring(0, Mathf.Min(text.Length, Mathf.FloorToInt(characters))));
            if (characters >= text.Length && line.autoAdvanceDelay > 0) { wait += Time.unscaledDeltaTime; if (wait >= line.autoAdvanceDelay) Next(); }
            var k = Keyboard.current;
            if (k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) Next();
        }
        public void Next()
        {
            if (!Active || Choosing || Time.frameCount <= openedFrame) return;
            var line = current.Lines[index];
            if (characters < (line.text ?? "").Length) { characters = (line.text ?? "").Length; return; }
            index++; characters = wait = 0; openedFrame = Time.frameCount;
            if (index < current.LineCount) ShowLine();
            else if (current.HasChoices) GameUI.Instance.ShowChoices(current.Choices, Choose);
            else Complete();
        }
        void ShowLine() { GameUI.Instance.ShowDialogue(current.Lines[index].speakerName, ""); }
        public void Choose(int choiceIndex)
        {
            if (!Choosing || choiceIndex < 0 || choiceIndex >= current.Choices.Count) return;
            var choice = current.Choices[choiceIndex];
            var session=GameSession.Instance;
            if(session!=null && session.Data!=null && session.Data.CustomData.Get("dialogue:"+current.DialogueId)!="1")
                StoryState.Apply(choice.eventId);   // story flags are written before MarkRead saves
            MarkRead();
            if (!string.IsNullOrEmpty(choice.eventId)) EventManager.TriggerEvent(choice.eventId);
            if (choice.nextDialogue != null) Begin(choice.nextDialogue); else Close();
        }
        void MarkRead()
        {
            if (current == null || GameSession.Instance == null) return;
            GameSession.Instance.Data.CustomData.Set("dialogue:" + current.DialogueId, "1");
            GameSession.Instance.SaveProgress();
        }
        void Complete() { MarkRead(); Close(); }
        public void TryClose() { if (Active && current.IsSkippable) Close(); }
        public void Close()
        {
            current = null;
            if (GameUI.Instance != null) GameUI.Instance.HideDialogue();
            if (GameSession.Instance != null && !GameSession.Instance.Busy) GameSession.Instance.BeginPlay();
        }
        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
