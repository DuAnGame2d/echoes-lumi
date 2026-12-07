using UnityEngine;
using EchoesOfTheForgotten.Interfaces;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class ExitGate : MonoBehaviour, IInteractable
    {
        public bool CanInteract => GameSession.Instance != null && GameSession.Instance.Playing;
        public string GetInteractionPrompt() => "E · Bước qua cổng ký ức";
        public void Interact() { if (CanInteract) GameSession.Instance.Finish(); }
    }
}
