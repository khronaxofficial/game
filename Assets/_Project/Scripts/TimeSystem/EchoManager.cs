using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EchoShift.TimeSystem
{
    /// <summary>
    /// Spawns and tracks Echoes, enforcing the configured maximum. When the
    /// limit is exceeded the oldest Echo is recycled first (FIFO). Completed
    /// Echoes linger briefly, then despawn.
    /// </summary>
    public class EchoManager : MonoBehaviour
    {
        [SerializeField] private EchoConfig config;
        [Tooltip("Optional prefab; when null a capsule hologram is built in code.")]
        [SerializeField] private GameObject echoPrefab;
        [SerializeField] private Material echoMaterial;

        private readonly List<EchoPlayback> active = new List<EchoPlayback>();

        public int ActiveCount => active.Count;
        public IReadOnlyList<EchoPlayback> Active => active;

        public EchoPlayback SpawnEcho(RecordingData data)
        {
            if (data == null || data.IsEmpty || config == null)
                return null;

            GameObject body = echoPrefab != null
                ? Instantiate(echoPrefab)
                : BuildEchoBody();

            EchoPlayback playback = body.GetComponent<EchoPlayback>();
            if (playback == null)
                playback = body.AddComponent<EchoPlayback>();

            playback.Completed += OnEchoCompleted;
            active.Add(playback);

            while (active.Count > config.MaxActiveEchoes)
                Despawn(active[0]);

            playback.Begin(data, config);
            return playback;
        }

        private void OnEchoCompleted(EchoPlayback playback) =>
            StartCoroutine(LingerAndDespawn(playback));

        private IEnumerator LingerAndDespawn(EchoPlayback playback)
        {
            yield return new WaitForSeconds(config != null ? config.EchoLingerSeconds : 0f);
            Despawn(playback);
        }

        private void Despawn(EchoPlayback playback)
        {
            if (playback == null)
                return;
            active.Remove(playback);
            playback.Completed -= OnEchoCompleted;
            Destroy(playback.gameObject);
        }

        /// <summary>
        /// Code-built hologram body: translucent capsule, no collider (an
        /// Echo never blocks the player), soft cyan light.
        /// </summary>
        private GameObject BuildEchoBody()
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Echo";
            Destroy(body.GetComponent<Collider>());

            if (echoMaterial != null)
                body.GetComponent<Renderer>().sharedMaterial = echoMaterial;

            var lightGo = new GameObject("EchoLight");
            lightGo.transform.SetParent(body.transform, false);
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.2f, 0.85f, 1f);
            light.intensity = 1.2f;
            light.range = 5f;

            return body;
        }
    }
}