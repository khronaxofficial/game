using UnityEngine;

namespace EchoShift.TimeSystem
{
    /// <summary>
    /// Designer-tunable temporal-system parameters (recording window, rewind
    /// speed, Echo limits), stored as a ScriptableObject like
    /// <see cref="EchoShift.Player.PlayerConfig"/>: one asset, editable
    /// without touching scenes.
    /// </summary>
    [CreateAssetMenu(fileName = "EchoConfig", menuName = "Echo Shift/Echo Config")]
    public class EchoConfig : ScriptableObject
    {
        [Header("Recording")]
        [SerializeField, Range(5f, 300f)] private float recordWindowSeconds = 60f;
        [SerializeField, Range(5f, 60f)] private float sampleRateHz = 20f;

        [Header("Rewind")]
        [Tooltip("Timeline seconds scrubbed per real second while Rewind is held.")]
        [SerializeField, Range(0.5f, 10f)] private float rewindSpeed = 3f;

        [Header("Echoes")]
        [SerializeField, Range(1, 8)] private int maxActiveEchoes = 3;
        [SerializeField, Range(0f, 5f)] private float echoLingerSeconds = 0.75f;
        [SerializeField, Range(0.5f, 3f)] private float echoHeight = 1.8f;
        [SerializeField, Range(0.5f, 2f)] private float echoCrouchHeight = 1.15f;

        public float RecordWindowSeconds => recordWindowSeconds;
        public float SampleRateHz => sampleRateHz;
        public float RewindSpeed => rewindSpeed;
        public int MaxActiveEchoes => maxActiveEchoes;
        public float EchoLingerSeconds => echoLingerSeconds;
        public float EchoHeight => echoHeight;
        public float EchoCrouchHeight => echoCrouchHeight;
    }
}