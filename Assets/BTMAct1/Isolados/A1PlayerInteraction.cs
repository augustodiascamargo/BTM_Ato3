using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class A1PlayerInteraction : MonoBehaviour
{
    [Header("Configurações de Interação")]
    public float interactionDistance = 2.75f;
    [SerializeField, HideInInspector] private GameObject interactionUI;
    private PlayerControls controls;
    private A1Interactable currentInteractable;
    private A1CollectibleItem currentCollectible;
    private A1KeyPickup currentKey;
    private Collider currentCollider;
    private CharacterController characterController;
    private RectTransform interactionPrompt;
    private GameObject lockedNotice;
    private PlayerInventory inventory;
    public bool HasAvailableInteraction => currentInteractable != null || currentCollectible != null || currentKey != null;
    public A1Interactable CurrentInteractable => currentInteractable;

    public void ConfigureInteractionUI(GameObject prompt)
    {
        if (prompt != null)
            prompt.SetActive(false);
    }

    public void HideInteractionPrompt()
    {
        SetPromptVisible(false);
        SetLockedNoticeVisible(false);
        ObjectiveMarker.SetInteractionTarget(null);
        currentInteractable = null;
        currentCollectible = null;
        currentKey = null;
        currentCollider = null;
    }

    private void Awake() => ConfigureInteractionUI(interactionUI);

    private void OnEnable()
    {
        if (controls == null)
        {
            characterController = GetComponent<CharacterController>();
            inventory = GetComponent<PlayerInventory>();
            controls = new PlayerControls();
            controls.Player.Interact.performed += OnInteract;
        }
        controls.Enable();
    }

    private void OnDisable()
    {
        controls?.Disable();
        HideInteractionPrompt();
    }

    private void OnDestroy()
    {
        if (interactionPrompt != null)
            Destroy(interactionPrompt.gameObject);
        if (lockedNotice != null)
            Destroy(lockedNotice);
        if (controls == null)
            return;
        controls.Player.Interact.performed -= OnInteract;
        controls.Dispose();
    }

    private void Update()
    {
        CheckForInteractables();
    }

    private void CheckForInteractables()
    {
        if (A1PlayerController.IsGameplayBlocked)
        {
            HideInteractionPrompt();
            return;
        }

        Vector3 interactionOrigin = characterController != null ? characterController.bounds.center : transform.position;
        Collider[] colliders = Physics.OverlapSphere(interactionOrigin, interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        A1Interactable closestInteractable = null;
        A1CollectibleItem closestCollectible = null;
        A1KeyPickup closestKey = null;
        Collider closestCollider = null;
        float minDistance = float.MaxValue;
        foreach (Collider col in colliders)
        {
            if (col.gameObject == gameObject || col.transform.IsChildOf(transform))
                continue;
            A1Interactable interactable = col.GetComponentInParent<A1Interactable>();
            A1NarrativePoint narrative = interactable != null ? interactable.GetComponent<A1NarrativePoint>() : null;
            if (narrative != null && !narrative.IsAvailable)
                interactable = null;
            A1StoryPoint storyPoint = narrative == null && interactable != null && interactable.GetComponent<A1InfiltrationPoint>() == null ? interactable.GetComponent<A1StoryPoint>() : null;
            if (storyPoint != null && !storyPoint.IsAvailable)
                interactable = null;
            if (narrative != null && interactable != null)
            {
                Vector3 destination = col.bounds.center;
                if (Physics.Linecast(interactionOrigin, destination, out RaycastHit obstruction, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && obstruction.collider.GetComponentInParent<A1Interactable>() != interactable && !obstruction.transform.IsChildOf(transform))
                    interactable = null;
            }

            var museumDoor = interactable != null ? interactable.GetComponent<MuseumDoor>() : null;
            if (museumDoor != null && (!museumDoor.CanInteract || (museumDoor.MountedLeaf != null &&
                Physics.Linecast(interactionOrigin, col.bounds.center, out var doorObstruction, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                !museumDoor.OwnsObstruction(doorObstruction.transform) &&
                !doorObstruction.transform.IsChildOf(transform))))
                interactable = null;

            if (interactable != null && narrative == null && museumDoor == null &&
                BTMInteractionSight.Blocked(interactionOrigin, col, interactable.transform, transform))
                interactable = null;

            A1WarehouseDoor door = interactable != null ? interactable.GetComponent<A1WarehouseDoor>() : null;
            if (door != null && door.IsOpen)
                interactable = null;
            A1CollectibleItem collectible = col.GetComponentInParent<A1CollectibleItem>();
            A1KeyPickup key = col.GetComponentInParent<A1KeyPickup>();
            if (interactable == null && (collectible != null || key != null) &&
                BTMInteractionSight.Blocked(interactionOrigin, col, collectible != null ? collectible.transform : key.transform, transform))
                continue;
            if (interactable != null || collectible != null || key != null)
            {
                float distance = Vector3.Distance(interactionOrigin, col.ClosestPoint(interactionOrigin));
                if (distance <= interactionDistance && distance < minDistance)
                {
                    minDistance = distance;
                    closestInteractable = interactable;
                    closestCollectible = collectible;
                    closestKey = key;
                    closestCollider = col;
                }
            }
        }

        currentInteractable = closestInteractable;
        currentCollectible = closestCollectible;
        currentKey = closestKey;
        currentCollider = closestCollider;
    }

    private void LateUpdate()
    {
        var target = currentKey != null ? currentKey.transform : currentCollectible != null ? currentCollectible.transform :
            currentInteractable != null ? currentInteractable.transform : null;
        var view = Camera.main;
        bool showPrompt = target != null && currentCollider != null && view != null && !A1PlayerController.IsGameplayBlocked;
        var door = target != null ? target.GetComponent<MuseumDoor>() : null;
        bool showLockedNotice = showPrompt && door != null && door.ShowsLockedNotice;
        ObjectiveMarker.SetInteractionTarget(showPrompt ? target : null);
        SetPromptVisible(false);
        SetLockedNoticeVisible(showLockedNotice);
        if (!showPrompt || showLockedNotice)
            return;

        if (!ObjectiveMarker.TryGetInteractionPosition(target, out Vector3 position) &&
            !(door != null && door.TryGetPromptPosition(view.transform.position, out position)))
        {
            var bounds = currentCollider.bounds;
            position = new Vector3(bounds.center.x, bounds.max.y + .20f, bounds.center.z);
        }

        MuseumExhibit exhibit = target.GetComponent<MuseumExhibit>();
        if (exhibit != null) position = exhibit.MarkerPoint;
        Act3InteractMarker.Request(position, PromptLabel());
    }

    private string PromptLabel()
    {
        string prompt = currentKey != null || currentCollectible != null ? "Pegar"
            : currentInteractable != null ? currentInteractable.GetInteractionPrompt() : "";
        if (string.IsNullOrWhiteSpace(prompt)) return "Interagir";
        prompt = prompt.Trim().ToLowerInvariant();
        return char.ToUpperInvariant(prompt[0]) + prompt.Substring(1);
    }

    private void SetPromptVisible(bool visible)
    {
        if (visible && interactionPrompt == null)
            CreateInteractionPrompt();
        if (interactionPrompt != null && interactionPrompt.gameObject.activeSelf != visible)
            interactionPrompt.gameObject.SetActive(visible);
    }

    private void SetLockedNoticeVisible(bool visible)
    {
        if (visible && lockedNotice == null)
        {
            lockedNotice = new GameObject("Aviso_Porta_Trancada", typeof(Canvas), typeof(CanvasScaler));
            var canvas = lockedNotice.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 82;
            var scaler = lockedNotice.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = .5f;

            var label = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            var rect = label.rectTransform;
            rect.SetParent(lockedNotice.transform, false);
            rect.anchorMin = new Vector2(.12f, .18f);
            rect.anchorMax = new Vector2(.88f, .18f);
            rect.offsetMin = new Vector2(0f, -32f);
            rect.offsetMax = new Vector2(0f, 32f);
            label.text = "A porta está trancada.";
            label.font = A1ProjectFonts.Body;
            label.fontSize = 42f;
            label.fontStyle = FontStyles.Bold;
            label.color = GamePalette.Ivory;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
        }

        if (lockedNotice != null && lockedNotice.activeSelf != visible)
            lockedNotice.SetActive(visible);
    }

    private void CreateInteractionPrompt()
    {
        var root = new GameObject("Marcador_Interacao_E", typeof(RectTransform), typeof(Canvas));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 81;
        interactionPrompt = root.GetComponent<RectTransform>();
        interactionPrompt.sizeDelta = new Vector2(126f, 66f);
        interactionPrompt.localScale = Vector3.one * .0042f;

        var label = new GameObject("Tecla", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(interactionPrompt, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.text = "[E]";
        label.font = A1ProjectFonts.Body;
        label.fontSize = 42f;
        label.fontStyle = FontStyles.Bold;
        label.color = GamePalette.Ivory;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private void OnInteract(InputAction.CallbackContext context)
    {
        if (A1PlayerController.IsGameplayBlocked)
            return;
        if (currentKey != null)
        {
            currentKey.Collect(inventory);
            currentKey = null;
        }
        else if (currentCollectible != null)
        {
            currentCollectible.Collect(inventory);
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
        Vector3 origin = characterController != null ? characterController.bounds.center : transform.position;
        Gizmos.DrawWireSphere(origin, interactionDistance);
    }
}
