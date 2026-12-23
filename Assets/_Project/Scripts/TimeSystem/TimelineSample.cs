using UnityEngine;

namespace EchoShift.TimeSystem
{
    /// <summary>
    /// One player-state sample on the recording timeline. Times are
    /// take-relative: the first sample of a take is t = 0.
    /// </summary>
    [System.Serializable]
    public struct TimelineSample
    {
        public float time;
        public Vector3 position;
        public float yaw;
        public bool crouching;

        public TimelineSample(float time, Vector3 position, float yaw, bool crouching)
        {
            this.time = time;
            this.position = position;
            this.yaw = yaw;
            this.crouching = crouching;
        }
    }
}