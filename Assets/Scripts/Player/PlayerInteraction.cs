using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerControl))]
public class PlayerInteraction : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerControl playerControl;
    [SerializeField] private Transform playerCamera;

    [Header("Interaction Settings")]
    [SerializeField, Min(0.1f)]
    private float interactionDistance = 10f;

    [SerializeField]
    private LayerMask interactionMask = ~0;

    [Header("Debug")]
    [SerializeField] private bool debugMode = false;

    private InputAction interactAction;

    private void Awake()
    {
        if (playerControl == null)
        {
            playerControl = GetComponent<PlayerControl>();
        }

        if (playerCamera == null)
        {
            Debug.LogWarning(
                "[PlayerInteraction] Câmera não configurada.",
                this
            );
        }
    }

    private void OnEnable()
    {
        if (playerControl == null || playerControl.InputActions == null)
        {
            Debug.LogWarning(
                "[PlayerInteraction] InputActions não encontrado.",
                this
            );

            return;
        }

        InputActionMap playerMap =
            playerControl.InputActions.FindActionMap("Player");

        interactAction = playerMap?.FindAction("Interact");

        if (interactAction == null)
        {
            Debug.LogWarning(
                "[PlayerInteraction] Action Interact não encontrada.",
                this
            );
        }
    }

    private void LateUpdate()
    {
        if (interactAction == null || !interactAction.enabled || playerCamera == null)
        {
            return;
        }

        if (interactAction.WasPressedThisFrame())
        {
            Interact();
        }
    }

    private void Interact()
    {
        Vector3 origin = playerCamera.position;
        Vector3 direction = playerCamera.forward;

        bool hasHit = Physics.Raycast(
            origin,
            direction,
            out RaycastHit hit,
            interactionDistance,
            interactionMask,
            QueryTriggerInteraction.Ignore
        );

        if (debugMode)
        {
            Debug.DrawRay(
                origin,
                direction * interactionDistance,
                hasHit ? Color.green : Color.red,
                2f
            );
        }

        if (!hasHit)
        {
            if (debugMode)
            {
                Debug.Log(
                    "[PlayerInteraction] Nenhum objeto atingido."
                );
            }

            return;
        }

        Radio radio = hit.collider.GetComponentInParent<Radio>();

        if (radio == null)
        {
            if (debugMode)
            {
                Debug.Log(
                    $"[PlayerInteraction] Objeto não interagível: " +
                    $"{hit.collider.name}"
                );
            }

            return;
        }

        if (!radio.isActiveAndEnabled)
            return;

        radio.ChangeMusic();

        if (debugMode)
        {
            Debug.Log(
                $"[PlayerInteraction] Interação com: {radio.name}"
            );
        }
    }

    private void OnDisable()
    {
        interactAction = null;
    }

    private void OnDrawGizmosSelected()
    {
        if (!debugMode || playerCamera == null)
            return;

        Vector3 origin = playerCamera.position;

        Vector3 end = origin + playerCamera.forward * interactionDistance;

        Gizmos.color = Color.yellow;

        Gizmos.DrawLine(origin, end);
        Gizmos.DrawWireSphere(end, 0.05f);
    }
}