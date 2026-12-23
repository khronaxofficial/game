using System;
using EchoShift.Interaction;
using UnityEngine;

namespace EchoShift.TimeSystem
{
    /// <summary>
    /// Executes one recorded interaction as an Echo, through the same
    /// validated contract as live play. Missing, destroyed, disabled or
    /// non-replayable targets are skipped with feedback instead of throwing.
    /// Stateless: safe as a static utility.
    /// </summary>
    public static class EchoInteractor
    {
        public static bool TryExecute(
            in TimelineEvent evt, GameObject echoBody, Action<TimelineEvent> onSkipped)
        {
            if (!InteractionRegistry.TryResolve(evt.targetId, out IInteractable target))
            {
                onSkipped?.Invoke(evt);
                return false;
            }

            if (!(target is InteractableBase baseTarget) || !baseTarget.IsEchoReplayable)
            {
                onSkipped?.Invoke(evt);
                return false;
            }

            if (!baseTarget.CanInteract(echoBody))
            {
                onSkipped?.Invoke(evt);
                return false;
            }

            baseTarget.ReplayEchoInteraction(echoBody, evt);
            return true;
        }
    }
}