using EchoShift.Interaction;
using EchoShift.Player;
using UnityEngine;

namespace EchoShift.TimeSystem
{
    /// <summary>
    /// Captures the player's state into the current take: fixed-rate samples
    /// plus timestamped interaction events. Takes are explicit (Record
    /// starts a new one) and capped to the configured window. Sample
    /// timestamps are synthetic and evenly spaced, so the buffer stays
    /// strictly ordered regardless of frame-rate jitter.
    /// </summary>
    public class TimeRecorder : MonoBehaviour
    {
        [SerializeField] private EchoConfig config;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerController playerController;

        private RecordingData take;
        private float nextSampleTime;
        private float sampleAccumulator;
        private bool subscribed;

        public bool IsRecording { get; private set; }

        public bool HasTake => take != null && !take.IsEmpty;

        public RecordingData Take => take;

        /// <summary>Duration of the current take (0 when idle).</summary>
        public float TakeDuration => HasTake ? take.LastTime : 0f;

        private void Start()
        {
            if (interactor == null)
                return;
            interactor.Interacted += OnPlayerInteracted;
            subscribed = true;
        }

        private void OnDestroy()
        {
            if (interactor != null && subscribed)
                interactor.Interacted -= OnPlayerInteracted;
        }

        private void Update()
        {
            if (!IsRecording || take == null || config == null)
                return;

            float interval = 1f / config.SampleRateHz;
            sampleAccumulator += Time.deltaTime;
            while (sampleAccumulator >= interval)
            {
                sampleAccumulator -= interval;
                CaptureSample(nextSampleTime);
                nextSampleTime += interval;
            }
        }

        /// <summary>Starts a new take, discarding any previous one.</summary>
        public void StartTake()
        {
            if (config == null)
                return;

            take = new RecordingData(config.RecordWindowSeconds);
            nextSampleTime = 0f;
            sampleAccumulator = 0f;
            IsRecording = true;
            CaptureSample(0f);
        }

        public void StopRecording() => IsRecording = false;

        /// <summary>
        /// Consumes the take: returns the sub-recording from
        /// <paramref name="startTime"/> onward for an Echo to replay, and
        /// stops recording. Safe with no active take (returns null).
        /// </summary>
        public RecordingData CopyTakeFrom(float startTime)
        {
            IsRecording = false;
            RecordingData copy = take != null ? take.CopyFrom(startTime) : null;
            take = null;
            return copy;
        }

        public void ClearTake()
        {
            IsRecording = false;
            take = null;
        }

        private void CaptureSample(float time)
        {
            bool crouching = playerController != null && playerController.IsCrouching;
            take.AddSample(new TimelineSample(time, transform.position, transform.eulerAngles.y, crouching));
        }

        private void OnPlayerInteracted(IInteractable target)
        {
            if (!IsRecording || take == null || !(target is InteractableBase baseTarget))
                return;
            if (!baseTarget.IsEchoReplayable)
                return;

            // The event fires after the interaction, so the captured state is
            // the resulting one (e.g. switch now ON).
            take.AddEvent(new TimelineEvent(
                take.LastTime + sampleAccumulator,
                baseTarget.StableId,
                baseTarget.CaptureReplayState()));
        }
    }
}