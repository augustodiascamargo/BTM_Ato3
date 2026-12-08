using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Configurações de Interação")]
    public float interactionDistance = 2.75f;
    public GameObject interactionUI;

    private PlayerControls controls;
    private Interactable currentInteractable;
    private CollectibleItem currentCollectible;
    private KeyPickup currentKey;
    private TMP_Text promptText;
    private string currentPrompt;
    private CharacterController characterController;
    private GameObject promptBackground;
    private TMP_Text keyHintText;

    public void HideInteractionPrompt()
    {
        if (interactionUI != null) interactionUI.SetActive(false);
        if (promptBackground != null) promptBackground.SetActive(false);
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

    // "?." porque, se a Unity recompilar durante o Play, OnEnable/OnDisable rodam sem passar pelo Awake.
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
        {
            interactionUI.SetActive(false);
            promptText = interactionUI.GetComponent<TMP_Text>();
            StyleInteractionPrompt();
        }
    }

    private void Update()
    {
        CheckForInteractables();
    }

    private void CheckForInteractables()
    {
        if ((JournalUI.Instance != null && JournalUI.Instance.IsReading) || PickupToastUI.IsOpen)
        {
            if (interactionUI != null && interactionUI.activeSelf)
                interactionUI.SetActive(false);
            if (promptBackground != null)
                promptBackground.SetActive(false);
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
            QueryTriggerInteraction.Collide);
        Interactable closestInteractable = null;
        CollectibleItem closestCollectible = null;
        KeyPickup closestKey = null;
        float minDistance = float.MaxValue;

        foreach (Collider col in colliders)
        {
            if (col.gameObject == gameObject || col.transform.IsChildOf(transform))
                continue;

            Interactable interactable = col.GetComponentInParent<Interactable>();
            WarehouseDoor door = interactable != null ? interactable.GetComponent<WarehouseDoor>() : null;
            if (door != null && door.IsOpen)
                interactable = null;
            CollectibleItem collectible = col.GetComponentInParent<CollectibleItem>();
            KeyPickup key = col.GetComponentInParent<KeyPickup>();

            if (interactable != null || collectible != null || key != null)
            {
                // Calcula a distância real até a superfície do colisor
                float distance = Vector3.Distance(interactionOrigin, col.ClosestPoint(interactionOrigin));

                // Valida estritamente se está dentro da distância limite
                if (distance <= interactionDistance && distance < minDistance)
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

        string prompt = currentKey != null
            ? "PEGAR A CHAVE"
            : currentCollectible != null
                ? "PEGAR BILHETE"
                : currentInteractable != null
                    ? currentInteractable.GetInteractionPrompt()
                    : string.Empty;

        if (promptText != null && currentPrompt != prompt)
        {
            promptText.text = prompt;
            currentPrompt = prompt;
        }

        if (interactionUI != null)
        {
            bool showPrompt = currentInteractable != null || currentCollectible != null || currentKey != null;
            interactionUI.SetActive(showPrompt);
            if (promptBackground != null)
                promptBackground.SetActive(showPrompt);
        }
    }

    private void StyleInteractionPrompt()
    {
        if (interactionUI == null)
            return;

        RectTransform textRect = interactionUI.GetComponent<RectTransform>();
        if (textRect != null)
        {
            textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.sizeDelta = new Vector2(320f, 54f);
            textRect.anchoredPosition = new Vector2(42f, -66f);
        }

        if (promptText != null)
        {
            promptText.font = ProjectFonts.DisplayBold;
            promptText.fontSize = 22f;
            promptText.fontStyle = FontStyles.Bold;
            promptText.color = new Color(0.949f, 0.929f, 0.8f, 1f);
            promptText.alignment = TextAlignmentOptions.MidlineLeft;
            promptText.characterSpacing = 1.2f;
            promptText.raycastTarget = false;
        }

        if (textRect == null || textRect.parent == null)
            return;

        promptBackground = new GameObject("InteractionPromptBackground", typeof(RectTransform), typeof(Image), typeof(Outline));
        promptBackground.transform.SetParent(textRect.parent, false);
        promptBackground.transform.SetSiblingIndex(interactionUI.transform.GetSiblingIndex());

        RectTransform backgroundRect = promptBackground.GetComponent<RectTransform>();
        backgroundRect.anchorMin = backgroundRect.anchorMax = new Vector2(0.5f, 0.5f);
        backgroundRect.sizeDelta = new Vector2(440f, 72f);
        backgroundRect.anchoredPosition = new Vector2(0f, -66f);

        Image background = promptBackground.GetComponent<Image>();
        background.color = new Color(0.11f, 0.14f, 0.22f, 0.96f);
        background.raycastTarget = false;
        Outline outline = promptBackground.GetComponent<Outline>();
        outline.effectColor = new Color(0.37f, 0.4f, 0.46f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject keyBadge = new GameObject("TeclaE", typeof(RectTransform), typeof(Image), typeof(Outline));
        keyBadge.transform.SetParent(promptBackground.transform, false);
        RectTransform badgeRect = keyBadge.GetComponent<RectTransform>();
        badgeRect.anchorMin = badgeRect.anchorMax = new Vector2(0f, 0.5f);
        badgeRect.pivot = new Vector2(0f, 0.5f);
        badgeRect.anchoredPosition = new Vector2(12f, 0f);
        badgeRect.sizeDelta = new Vector2(44f, 44f);
        keyBadge.GetComponent<Image>().color = new Color(0.18f, 0.19f, 0.24f, 1f);
        Outline badgeOutline = keyBadge.GetComponent<Outline>();
        badgeOutline.effectColor = new Color(0.84f, 0.75f, 0.57f, 1f);
        badgeOutline.effectDistance = new Vector2(1f, -1f);
        GameObject keyLabel = new GameObject("LetraE", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        keyLabel.transform.SetParent(keyBadge.transform, false);
        RectTransform keyRect = keyLabel.GetComponent<RectTransform>();
        keyRect.anchorMin = Vector2.zero;
        keyRect.anchorMax = Vector2.one;
        keyRect.offsetMin = Vector2.zero;
        keyRect.offsetMax = Vector2.zero;
        keyHintText = keyLabel.GetComponent<TextMeshProUGUI>();
        keyHintText.font = ProjectFonts.DisplayBold;
        keyHintText.text = "E";
        keyHintText.fontSize = 23f;
        keyHintText.fontStyle = FontStyles.Bold;
        keyHintText.alignment = TextAlignmentOptions.Center;
        keyHintText.color = new Color(0.949f, 0.929f, 0.8f, 1f);
        keyHintText.raycastTarget = false;
        promptBackground.SetActive(false);
    }

    private void OnInteract(InputAction.CallbackContext context)
    {
        if ((JournalUI.Instance != null && JournalUI.Instance.IsReading) || PickupToastUI.IsOpen)
            return;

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
        Gizmos.DrawWireSphere(origin, interactionDistance);
    }
}
