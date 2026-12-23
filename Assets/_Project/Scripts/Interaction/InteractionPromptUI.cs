using UnityEngine;

namespace EchoShift.Interaction
{
    /// <summary>
    /// Minimal world-space interaction prompt. Placeholder UI for Milestone 1
    /// (legacy TextMesh); a proper screen-space HUD arrives with the UI milestone.
    /// Billboards toward the main camera and follows the current target.
    /// </summary>
    public class InteractionPromptUI : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private TextMesh textMesh;
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 0.4f, 0f);

        private Transform promptTransform;
        private Camera mainCamera;

        private void Awake()
        {
            promptTransform = textMesh != null ? textMesh.transform : transform;
            mainCamera = Camera.main;
        }

        private void Update()
        {
            IInteractable target = interactor != null ? interactor.CurrentTarget : null;
            var behaviour = target as MonoBehaviour;

            if (behaviour == null)
            {
                if (textMesh != null && textMesh.gameObject.activeSelf)
                    textMesh.gameObject.SetActive(false);
                return;
            }

            if (textMesh != null)
            {
                textMesh.gameObject.SetActive(true);
                textMesh.text = target.Prompt;
            }

            promptTransform.position = behaviour.transform.position + worldOffset;
            if (mainCamera != null)
            {
                // TextMesh faces -Z, so point +Z away from the camera to face it.
                Vector3 away = promptTransform.position - mainCamera.transform.position;
                if (away.sqrMagnitude > 0.0001f)
                    promptTransform.rotation = Quaternion.LookRotation(away);
            }
        }
    }
}