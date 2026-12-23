using System;
using EchoShift.PlayerInput;
using UnityEngine;

namespace EchoShift.Interaction
{
    /// <summary>
    /// Human-input side of the interaction contract: casts a ray from the screen
    /// centre each frame, tracks the current target and triggers interaction on
    /// the Interact input. Echo playback will call <see cref="IInteractable"/>
    /// directly on recorded targets, sharing the same contract.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerInputSource input;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float range = 3f;
        [SerializeField] private LayerMask interactionMask = ~0;

        /// <summary>Current target under the crosshair, or null. Reference-compared.</summary>
        public IInteractable CurrentTarget { get; private set; }

        /// <summary>Raised with the new target (may be null) whenever it changes.</summary>
        public event Action<IInteractable> TargetChanged;

        /// <summary>Raised after a successful interaction.</summary>
        public event Action<IInteractable> Interacted;

        private void Awake()
        {
            if (viewCamera == null)
                viewCamera = GetComponent<Camera>();
        }

        private void Update()
        {
            if (input == null)
                return;

            TryGetTarget(out IInteractable target);
            if (!ReferenceEquals(target, CurrentTarget))
            {
                CurrentTarget = target;
                TargetChanged?.Invoke(target);
            }

            if (input.InteractPressedThisFrame && target != null && target.CanInteract(gameObject))
                InteractWith(target);
        }

        /// <summary>Raycast from the screen centre and return the first interactable hit.</summary>
        public bool TryGetTarget(out IInteractable target)
        {
            target = null;
            if (viewCamera == null)
                viewCamera = GetComponent<Camera>();
            if (viewCamera == null)
                return false;

            Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (!Physics.Raycast(ray, out RaycastHit hit, range, interactionMask, QueryTriggerInteraction.Ignore))
                return false;

            // The interactable component may sit on the hit collider or on a parent.
            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable == null || !interactable.CanInteract(gameObject))
                return false;

            target = interactable;
            return true;
        }

        /// <summary>Perform an interaction with the given target (also used by tests).</summary>
        public void InteractWith(IInteractable target)
        {
            if (target == null)
                return;

            target.Interact(gameObject);
            Interacted?.Invoke(target);
        }
    }
}