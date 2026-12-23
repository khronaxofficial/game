namespace EchoShift.TimeSystem
{
    /// <summary>
    /// A timestamped, validated interaction captured during a take. Replayed
    /// exactly once by an Echo. <see cref="boolState"/> records the target's
    /// resulting state (e.g. switch ON) so replay restores the recorded
    /// outcome instead of blindly toggling.
    /// </summary>
    [System.Serializable]
    public struct TimelineEvent
    {
        public float time;
        public string targetId;
        public bool boolState;

        public TimelineEvent(float time, string targetId, bool boolState)
        {
            this.time = time;
            this.targetId = targetId;
            this.boolState = boolState;
        }
    }
}