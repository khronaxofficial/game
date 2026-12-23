using System;
using EchoShift.TimeSystem;
using UnityEngine;

namespace EchoShift.Interaction
{
    /// <summary>
    /// Common base for interactables: prompt text, enable gating, an
    /// <see cref="Interacted"/> event, and the Echo-replay contract.
    /// Derived classes override <see cref="Interact"/> to add behaviour and
    /// call the base method to raise the event.
    ///
    /// Every interactable carries a <see cref="StableId"/> used by the
    /// recording system, and registers itself with
    /// <see cref="InteractionRegistry"/> so Echo playback can resolve
    /// recorded targets safely.
    /// </summary>
    public abstract class InteractableBase : MonoBehaviour, IInteractable
    {
        [SerializeField, TextArea] private string prompt = "Press E";
        [SerializeField] private bool isEnabled = true;

        [Tooltip("Stable identity for recording/replay. Auto-generated if empty.")]
        [SerializeField] private string stableId = "";

        /// <summary>Raised after a successful interaction, with the interactor.</summary>
        public event Action<GameObject> Interacted;

        public virtual string Prompt => prompt;

        public bool IsEnabled => isEnabled;

        /// <summary>
        /// Stable recording identity. Auto-generated once if empty, so
        /// runtime-created objects are always identifiable.
        /// </summary>
        public string StableId
        {
            get
            {
                if (string.IsNullOrEmpty(stableId))
                    stableId = System.Guid.NewGuid().ToString("N");
                return stableId;
            }
        }

        /// <summary>Can an Echo replay interactions with this object?</summary>
        public virtual bool IsEchoReplayable => true;

        public virtual bool CanInteract(GameObject interactor) => isEnabled && isActiveAndEnabled;

        public virtual void Interact(GameObject interactor)
        {
            RaiseInteracted(interactor);
        }

        /// <summary>
        /// Resulting boolean state to record for replay (e.g. switch on/off).
        /// Called right after a live interaction.
        /// </summary>
        public virtual bool CaptureReplayState() => false;

        /// <summary>
        /// Replays a recorded interaction as an Echo. Default: identical to a
        /// live interaction. Stateful objects override this to restore the
        /// recorded outcome instead of toggling blindly.
        /// </summary>
        public virtual void ReplayEchoInteraction(GameObject echo, TimelineEvent evt)
        {
            Interact(echo);
        }

        protected void RaiseInteracted(GameObject interactor) => Interacted?.Invoke(interactor);

        public void SetEnabled(bool value) => isEnabled = value;

        protected virtual void OnEnable() => InteractionRegistry.Register(this);

        protected virtual void OnDisable() => InteractionRegistry.Unregister(this);

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(stableId))
                stableId = System.Guid.NewGuid().ToString("N");
        }
    }
}