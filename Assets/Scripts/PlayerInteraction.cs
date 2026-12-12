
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

    // Indicador de interação 3D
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
        // Desativa a antiga interface central
        if (interactionUI != null)
            interactionUI.SetActive(false);

        // Cria o novo indicador [E]
        CreateWorldPrompt();
    }

    private void Update()
    {
        CheckForInteractables();
    }

    private void CheckForInteractables()
    {
        // Esconde o indicador enquanto o jogador está ocupado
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

            if (interactable != null ||
                collectible != null ||
                key != null)
            {
                float distance;

                // Triggers não aumentam o alcance real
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

        // Atualiza o alvo mais próximo
        currentInteractable = closestInteractable;
        currentCollectible = closestCollectible;
        currentKey = closestKey;

        // Define o objeto que receberá o [E]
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

        // O texto 3D "[E]" ficou só como reserva: o jogo inteiro usa o selo do Ato 3 (Act3InteractMarker).
        if (worldPromptObject != null)
            worldPromptObject.SetActive(false);

        // Mantém a antiga interface central desativada
        if (interactionUI != null)
            interactionUI.SetActive(false);
    }

    // Cria o indicador [E] no mundo 3D
    private void CreateWorldPrompt()
    {
        worldPromptObject = new GameObject(
            "WorldInteractionPrompt"
        );

        worldPromptText =
            worldPromptObject.AddComponent<TextMeshPro>();

        worldPromptText.text = "[E]";

        worldPromptText.font = ProjectFonts.DisplayBold;

        // TAMANHO MAIOR
        worldPromptText.fontSize = 8f;

        worldPromptText.fontStyle = FontStyles.Bold;

        worldPromptText.alignment =
            TextAlignmentOptions.Center;

        worldPromptText.color =
            new Color(0.96f, 0.95f, 0.89f, 1f);

        // Contorno para melhorar a visibilidade
        worldPromptText.outlineWidth = 0.18f;

        worldPromptText.outlineColor =
            new Color(0.08f, 0.07f, 0.06f, 1f);

        worldPromptText.enableWordWrapping = false;

        worldPromptText.rectTransform.sizeDelta =
            new Vector2(4f, 1.5f);

        // ESCALA MAIOR
        worldPromptObject.transform.localScale =
            Vector3.one * 0.2f;

        worldPromptObject.SetActive(false);
    }

    // Mantém o [E] acima do NPC ou objeto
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
            // O losango do objetivo (Act2MissionInteractable) não é o objeto: fica de fora da altura do selo.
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

            // Evita que o indicador suba demais
            promptHeight = Mathf.Min(
                promptHeight,
                promptTarget.position.y + 2.8f
            );
        }
        else
        {
            // Ponto sem malha (ex.: "Assumir seu posto"): antes ficava 2,3 m acima do ponto e parecia voando.
            // Agora fica na altura de uma mesa/balcão, medida a partir do chão embaixo do ponto.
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

    /// <summary>Palavra curta embaixo do selo, como no Ato 3 ("Pegar", "Assumir seu posto").</summary>
    private string PromptLabel()
    {
        string prompt = currentInteractable != null ? currentInteractable.GetInteractionPrompt() : "Pegar";
        if (string.IsNullOrWhiteSpace(prompt)) return "Interagir";
        prompt = prompt.Trim().ToLowerInvariant();
        return char.ToUpperInvariant(prompt[0]) + prompt.Substring(1);
    }

    // Executa a interação ao pressionar E
    private void OnInteract(
        InputAction.CallbackContext context)
    {
        if ((JournalUI.Instance != null &&
            JournalUI.Instance.IsReading)
            || PickupToastUI.IsOpen
            || Act2Inventory.IsOpen
            || MuseumExhibitUI.IsOpen)
            return;

        // Atualiza o alcance antes da interação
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
