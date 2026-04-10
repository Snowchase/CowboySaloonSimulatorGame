using UnityEngine;

namespace CowboySaloon.Saloon
{
    /// <summary>
    /// Abstract base class for everything a cowboy can interact with
    /// in the saloon (bar stools, poker tables, piano, duel trigger, etc.).
    ///
    /// Derived classes override Interact(), CanInteract(), and optionally
    /// OnHighlight() / OnUnhighlight() for hover feedback.
    /// </summary>
    public abstract class InteractableBase : MonoBehaviour
    {
        [Header("Interaction")]
        [Tooltip("Label shown in the HUD interaction prompt, e.g. \"[E] Sit down\".")]
        [SerializeField] protected string interactionLabel = "[E] Interact";

        [Tooltip("Outline or highlight renderer to enable on hover.")]
        [SerializeField] private Renderer highlightRenderer;

        private static readonly int OutlineEnabled = Shader.PropertyToID("_OutlineEnabled");

        // ──────────────────────────────────────────────
        // Public API
        // ──────────────────────────────────────────────

        public string InteractionLabel => interactionLabel;

        /// <summary>Returns true when the interactable can currently be used.</summary>
        public virtual bool CanInteract(Player.CowboyController cowboy) => true;

        /// <summary>Called by CowboyController when the player presses E.</summary>
        public abstract void Interact(Player.CowboyController cowboy);

        // ──────────────────────────────────────────────
        // Highlight feedback (optional)
        // ──────────────────────────────────────────────

        public virtual void OnHighlight()
        {
            if (highlightRenderer != null)
                highlightRenderer.material.SetFloat(OutlineEnabled, 1f);
        }

        public virtual void OnUnhighlight()
        {
            if (highlightRenderer != null)
                highlightRenderer.material.SetFloat(OutlineEnabled, 0f);
        }
    }
}
