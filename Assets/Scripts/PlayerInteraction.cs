
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Configurações de Interação")]
    public float interactionDistance = 1.5f;
    public GameObject interactionUI;

    private PlayerControls controls;
    private Interactable currentInteractable;
    private CollectibleItem currentCollectible;
    private KeyPickup currentKey;

    private CharacterController characterController;

    private GameObject worldPromptObject;
    private TextMeshPro worldPromptText;
    private Transform promptTarget;

    public void HideInteractionPrompt()
    {
        if (interactionUI != null)
            interactionUI.SetActive(false);

        if (worldPromptObject != null)
            worldPromptObject.SetActive(false);

        promptTarget = null;

        currentInteractable = null;
        currentCollectible = null;
        currentKey = null;
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        controls = new PlayerControls();
        controls.Player.Interact.performed += OnInteract;
    }

    private void OnEnable() => controls?.Enable();
    private void OnDisable() => controls?.Disable();

    private void OnDestroy()
    {
        if (controls == null)
            return;

        controls.Player.Interact.performed -= OnInteract;
        controls.Dispose();
    }

    private void Start()
    {
        if (interactionUI != null)
            interactionUI.SetActive(false);

        CreateWorldPrompt();
    }

    private void Update()
    {
        CheckForInteractables();
    }

    private void CheckForInteractables()
    {
        if ((JournalUI.Instance != null &&
            JournalUI.Instance.IsReading)
            || PickupToastUI.IsOpen
            || Act2Inventory.IsOpen
            || MuseumExhibitUI.IsOpen)
        {
            if (worldPromptObject != null)
                worldPromptObject.SetActive(false);

            promptTarget = null;

            currentInteractable = null;
            currentCollectible = null;
            currentKey = null;

            return;
        }

        Vector3 interactionOrigin = characterController != null
            ? characterController.bounds.center
            : transform.position;

        Collider[] colliders = Physics.OverlapSphere(
            interactionOrigin,
            interactionDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide
        );

        Interactable closestInteractable = null;
        CollectibleItem closestCollectible = null;
        KeyPickup closestKey = null;

        float minDistance = float.MaxValue;

        foreach (Collider col in colliders)
        {
            if (col.gameObject == gameObject ||
                col.transform.IsChildOf(transform))
                continue;

            Act2MissionInteractable missionInteraction =
                col.GetComponentInParent<Act2MissionInteractable>();

            if (missionInteraction != null &&
                !missionInteraction.CanInteractNow)
                continue;

            Interactable interactable =
                col.GetComponentInParent<Interactable>();

            if (interactable != null &&
                !Act2MapMirrorInteraction.AllowsInteraction(
                    interactable, transform))
                continue;

            Act2FactoryRecipient recipient =
                interactable != null
                    ? interactable.GetComponent<Act2FactoryRecipient>()
                    : null;

            if (recipient != null && !recipient.Available)
                continue;

            WarehouseDoor door =
                interactable != null
                    ? interactable.GetComponent<WarehouseDoor>()
                    : null;

            if (door != null && door.IsOpen)
                interactable = null;

            CollectibleItem collectible =
                col.GetComponentInParent<CollectibleItem>();

            KeyPickup key =
                col.GetComponentInParent<KeyPickup>();

            if ((interactable != null || collectible != null || key != null) &&
                BTMInteractionSight.Blocked(interactionOrigin, col,
                    interactable != null ? interactable.transform : collectible != null ? collectible.transform : key.transform,
                    transform))
                continue;

            if (interactable != null ||
                collectible != null ||
                key != null)
            {
                float distance;

                if (col.isTrigger)
                {
                    Transform candidateTarget =
                        missionInteraction != null
                            ? missionInteraction.transform
                            : interactable != null
                                ? interactable.transform
                                : collectible != null
                                    ? collectible.transform
                                    : key.transform;

                    distance = Vector3.Distance(
                        interactionOrigin,
                        candidateTarget.position
                    );
                }
                else
                {
                    distance = Vector3.Distance(
                        interactionOrigin,
                        col.ClosestPoint(interactionOrigin)
                    );
                }

                if (distance <= interactionDistance &&
                    distance < minDistance)
                {
                    minDistance = distance;

                    closestInteractable = interactable;
                    closestCollectible = collectible;
                    closestKey = key;
                }
            }
        }

        currentInteractable = closestInteractable;
        currentCollectible = closestCollectible;
        currentKey = closestKey;

        Transform promptTransform = null;

        if (currentInteractable != null)
        {
            promptTransform = currentInteractable.transform;
        }
        else if (currentCollectible != null)
        {
            promptTransform = currentCollectible.transform;
        }
        else if (currentKey != null)
        {
            promptTransform = currentKey.transform;
        }

        promptTarget = promptTransform;

        if (worldPromptObject != null)
            worldPromptObject.SetActive(false);

        if (interactionUI != null)
            interactionUI.SetActive(false);
    }

    private void CreateWorldPrompt()
    {
        worldPromptObject = new GameObject(
            "WorldInteractionPrompt"
        );

        worldPromptText =
            worldPromptObject.AddComponent<TextMeshPro>();

        worldPromptText.text = "[E]";

        worldPromptText.font = ProjectFonts.DisplayBold;

        worldPromptText.fontSize = 8f;

        worldPromptText.fontStyle = FontStyles.Bold;

        worldPromptText.alignment =
            TextAlignmentOptions.Center;

        worldPromptText.color =
            new Color(0.96f, 0.95f, 0.89f, 1f);

        worldPromptText.outlineWidth = 0.18f;

        worldPromptText.outlineColor =
            new Color(0.08f, 0.07f, 0.06f, 1f);

        worldPromptText.textWrappingMode = TextWrappingModes.NoWrap;

        worldPromptText.rectTransform.sizeDelta =
            new Vector2(4f, 1.5f);

        worldPromptObject.transform.localScale =
            Vector3.one * 0.2f;

        worldPromptObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (promptTarget == null)
            return;

        Bounds bounds = new Bounds();

        bool hasBounds = false;

        Renderer[] renderers =
            promptTarget.GetComponentsInChildren<Renderer>();

        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled || renderer.transform.parent != null &&
                renderer.transform.parent.name == "Indicador_Objetivo_Atual")
                continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        float promptHeight;

        if (hasBounds)
        {
            promptHeight = bounds.max.y + 0.35f;

            promptHeight = Mathf.Min(
                promptHeight,
                promptTarget.position.y + 2.8f
            );
        }
        else
        {
            float floor = promptTarget.position.y;
            if (Physics.Raycast(promptTarget.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit ground, 3f,
                    ~0, QueryTriggerInteraction.Ignore))
                floor = ground.point.y;
            promptHeight = floor + 1.15f;
        }

        MuseumExhibit exhibit = promptTarget.GetComponent<MuseumExhibit>();
        Act3InteractMarker.Request(
            exhibit != null ? exhibit.MarkerPoint
                : new Vector3(promptTarget.position.x, promptHeight, promptTarget.position.z),
            PromptLabel());
    }

    private string PromptLabel()
    {
        string prompt = currentInteractable != null ? currentInteractable.GetInteractionPrompt() : "Pegar";
        if (string.IsNullOrWhiteSpace(prompt)) return "Interagir";
        prompt = prompt.Trim().ToLowerInvariant();
        return char.ToUpperInvariant(prompt[0]) + prompt.Substring(1);
    }

    private void OnInteract(
        InputAction.CallbackContext context)
    {
        if ((JournalUI.Instance != null &&
            JournalUI.Instance.IsReading)
            || PickupToastUI.IsOpen
            || Act2Inventory.IsOpen
            || MuseumExhibitUI.IsOpen)
            return;

        CheckForInteractables();

        if (currentKey != null)
        {
            currentKey.Collect();
            currentKey = null;
        }
        else if (currentCollectible != null)
        {
            currentCollectible.Collect();
            currentCollectible = null;
        }
        else if (currentInteractable != null)
        {
            currentInteractable.Interact();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Vector3 origin = characterController != null
            ? characterController.bounds.center
            : transform.position;

        Gizmos.DrawWireSphere(
            origin,
            interactionDistance
        );
    }
}
