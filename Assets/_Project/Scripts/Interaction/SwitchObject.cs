using System;
using UnityEngine;

namespace EchoShift.Interaction
{
    /// <summary>
    /// A toggle switch: flips state, swaps visual materials and toggles an
    /// optional indicator light. Activatable by the player or by an Echo.
    /// </summary>
    public class SwitchObject : InteractableBase
    {
        [SerializeField] private Renderer visualRenderer;
        [SerializeField] private Light indicatorLight;
        [SerializeField] private Material offMaterial;
        [SerializeField] private Material onMaterial;

        public bool IsOn { get; private set; }

        /// <summary>Raised whenever the switch state changes, with the new state.</summary>
        public event Action<bool> StateChanged;

        public override void Interact(GameObject interactor)
        {
            SetState(!IsOn);
            base.Interact(interactor);
        }

        public void SetState(bool on)
        {
            if (IsOn == on)
                return; // Idempotent: no event, no visual churn (Echo-safe).

            IsOn = on;
            ApplyVisuals();
            StateChanged?.Invoke(IsOn);
        }

        private void ApplyVisuals()
        {
            // .material (instanced) so play-mode changes never leak into the assets.
            if (visualRenderer != null && offMaterial != null && onMaterial != null)
                visualRenderer.material = IsOn ? onMaterial : offMaterial;
            if (indicatorLight != null)
                indicatorLight.enabled = IsOn;
        }
    }
}