using UnityEngine;
using EchoesOfTheForgotten.Core;
using EchoesOfTheForgotten.Data;
using EchoesOfTheForgotten.Interfaces;
using EchoesOfTheForgotten.Player;
namespace EchoesOfTheForgotten.Gameplay
{
    public sealed class MemoryPickup : MonoBehaviour, IInteractable
    {
        public MemoryFragment memory;
        public bool needsMemoryVision;
        public int ownerSlot;
        public bool CanInteract => memory != null && GameSession.Instance != null && GameSession.Instance.Playing &&
            gameObject.activeInHierarchy && GameSession.Instance.Defeated(ownerSlot) && !GameManager.Instance.HasMemory(memory.MemoryId) &&
            (!needsMemoryVision || (GameSession.Instance.Lantern.IsActive && GameSession.Instance.Lantern.CurrentMode == LanternMode.MemoryVision));
        public string GetInteractionPrompt() => "E · Thu thập " + (memory != null ? memory.Title : "ký ức");
        public void Interact()
        {
            if (!CanInteract) return;
            GameSession.Instance.MemoryCollected(memory);
            Restore();
        }
        public void ReleaseAt(Vector3 position)
        {
            transform.position = position;
            gameObject.SetActive(true);
        }
        public void Restore()
        {
            var session=GameSession.Instance;
            gameObject.SetActive(memory!=null && session!=null && session.Defeated(ownerSlot) &&
                !GameManager.Instance.HasMemory(memory.MemoryId));
        }
    }
}
