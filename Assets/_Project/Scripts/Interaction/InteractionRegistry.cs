using System.Collections.Generic;
using UnityEngine;

namespace EchoShift.Interaction
{
    /// <summary>
    /// Stable-ID → interactable lookup used by Echo playback to resolve
    /// recorded targets. Interactables register themselves in OnEnable and
    /// unregister in OnDisable, so destroyed or disabled objects never
    /// resolve stale entries.
    ///
    /// Static by design (no scene instance required). Because Play Mode runs
    /// without a domain reload in this project, the map is cleared on
    /// subsystem registration; EditMode tests must call <see cref="ClearAll"/>
    /// themselves.
    /// </summary>
    public static class InteractionRegistry
    {
        private static readonly Dictionary<string, IInteractable> byId =
            new Dictionary<string, IInteractable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => byId.Clear();

        public static int Count => byId.Count;

        /// <summary>Test/tooling hook: forget every registration.</summary>
        public static void ClearAll() => byId.Clear();

        public static void Register(InteractableBase interactable)
        {
            if (interactable == null)
                return;

            string id = interactable.StableId;
            if (byId.TryGetValue(id, out IInteractable existing))
            {
                if (!ReferenceEquals(existing, interactable))
                    Debug.LogWarning(
                        $"[InteractionRegistry] Duplicate stable id '{id}'; keeping the first registrant.");
                return;
            }
            byId[id] = interactable;
        }

        public static void Unregister(InteractableBase interactable)
        {
            if (interactable == null)
                return;

            string id = interactable.StableId;
            if (byId.TryGetValue(id, out IInteractable existing) && ReferenceEquals(existing, interactable))
                byId.Remove(id);
        }

        /// <summary>
        /// Resolves a recorded target id. Destroyed entries are pruned
        /// lazily (interface references do not use Unity's null override).
        /// </summary>
        public static bool TryResolve(string id, out IInteractable interactable)
        {
            interactable = null;
            if (string.IsNullOrEmpty(id) || !byId.TryGetValue(id, out IInteractable found))
                return false;

            if (found is Object unityObject && unityObject == null)
            {
                byId.Remove(id);
                return false;
            }

            interactable = found;
            return true;
        }
    }
}