using System;
using UnityEngine;

namespace EchoShift.Interaction
{
    /// <summary>
    /// Common base for interactables: prompt text, enable gating and an
    /// <see cref="Interacted"/> event. Derived classes override
    /// <see cref="Interact"/> to add behaviour and call the base method to
    /// raise the event.
    /// </summary>
    public abstract class InteractableBase : MonoBehaviour, IInteractable
    {
        [SerializeField, TextArea] private string prompt = "Press E";
        [SerializeField] private bool isEnabled = true;

        /// <summary>Raised after a successful interaction, with the interactor.</summary>
        public event Action<GameObject> Interacted;

        public virtual string Prompt => prompt;

        public bool IsEnabled => isEnabled;

        public virtual bool CanInteract(GameObject interactor) => isEnabled && isActiveAndEnabled;

        public virtual void Interact(GameObject interactor)
        {
            Interacted?.Invoke(interactor);
        }

        public void SetEnabled(bool value) => isEnabled = value;
    }
}