using UnityEngine;

namespace EchoShift.Interaction
{
    /// <summary>
    /// Shared interaction contract used by the live player AND Echo playback
    /// (later milestone). Implementations must tolerate repeated calls and must
    /// not assume the interactor is the player.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Short prompt shown to the player, e.g. "Press E to flip switch".</summary>
        string Prompt { get; }

        /// <summary>Whether the given interactor may currently interact with this object.</summary>
        bool CanInteract(GameObject interactor);

        /// <summary>Perform the interaction. Must be safe to call once per activation.</summary>
        void Interact(GameObject interactor);
    }
}