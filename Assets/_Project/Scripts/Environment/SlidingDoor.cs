using EchoShift.Interaction;
using UnityEngine;

namespace EchoShift.Environment
{
    /// <summary>
    /// A door panel that slides open while its trigger switch is on. Purely
    /// state-driven: the door polls the switch every frame, so the player and
    /// Echo replays move it through the same switch state — no event wiring
    /// order or subscription timing to get right.
    /// </summary>
    public class SlidingDoor : MonoBehaviour
    {
        [SerializeField] private SwitchObject trigger;
        [SerializeField] private Vector3 openOffset = new Vector3(0f, 2.6f, 0f);
        [SerializeField, Range(0.25f, 10f)] private float moveSpeed = 2.5f;

        private Vector3 closedPosition;

        /// <summary>Logical state: does the trigger want this door open?</summary>
        public bool IsOpen => trigger != null && trigger.IsOn;

        /// <summary>0 = fully closed, 1 = fully open (based on travel).</summary>
        public float OpenFraction =>
            openOffset.sqrMagnitude > 0f
                ? Vector3.Distance(closedPosition, transform.position) / openOffset.magnitude
                : 0f;

        private void Awake() => closedPosition = transform.position;

        private void Update()
        {
            Vector3 target = IsOpen ? closedPosition + openOffset : closedPosition;
            transform.position = Vector3.MoveTowards(
                transform.position, target, moveSpeed * Time.deltaTime);
        }
    }
}