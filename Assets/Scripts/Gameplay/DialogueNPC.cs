using UnityEngine;
using EchoesOfTheForgotten.Data;
using EchoesOfTheForgotten.Interfaces;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class DialogueNPC : MonoBehaviour, IInteractable
    {
        public DialogueData dialogue;
        public bool CanInteract => dialogue != null && GameSession.Instance != null && GameSession.Instance.Playing;
        public string GetInteractionPrompt() => "E · Trò chuyện với người giữ rừng";
        public void Interact() { if (CanInteract) DialogueRunner.Instance.Begin(dialogue); }
    }
}
