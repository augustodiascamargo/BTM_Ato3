using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class Interactable : MonoBehaviour
{
    [Header("Conteúdo do Jornal")]
    public string journalTitle = "JORNAL";

    [TextArea(5, 10)]
    public string journalContent = "12 de outubro — turno da noite\n\nAs máquinas não param nem quando alguém se machuca. Hoje, mais três colegas pediram uma jornada menor. A direção mandou apagar o aviso, mas vou deixar este registro escondido.";

    [HideInInspector] public bool isMuseumEpilogue;
    [HideInInspector] public string promptOverride;

    private Transform mirrorPlayer;
    private Camera mirrorCamera;
    private Transform factoryEnvironment;
    private Transform mirrorVisual;
    private Transform museumEnvironment;
    private bool mirrorTransitionConfigured;
    private bool mirrorTransitionStarted;
    public bool HasMirrorTransition => mirrorTransitionConfigured;

    public void ConfigureMirrorTransition(Transform player, Camera sceneCamera,
        Transform factoryRoot, Transform mirror, Transform museumRoot)
    {
        mirrorPlayer = player;
        mirrorCamera = sceneCamera;
        factoryEnvironment = factoryRoot;
        mirrorVisual = mirror;
        museumEnvironment = museumRoot;
        mirrorTransitionConfigured = player != null && sceneCamera != null &&
            factoryRoot != null && mirror != null && museumRoot != null;
    }

    public void Interact()
    {
        MuseumExhibit exhibit = GetComponent<MuseumExhibit>();
        if (exhibit != null) { exhibit.Open(); return; }
        PlayerController activePlayer = Object.FindFirstObjectByType<PlayerController>();
        if (!Act2MapMirrorInteraction.AllowsInteraction(this, activePlayer != null ? activePlayer.transform : null))
            return;
        Act2MapMirrorInteraction mapMirror = GetComponent<Act2MapMirrorInteraction>();
        if (mapMirror != null) { mapMirror.Interact(); return; }
        Act2FactoryStation factoryStation = GetComponent<Act2FactoryStation>();
        if (factoryStation != null) { factoryStation.Interact(); return; }
        Act2FactoryRecipient recipient = GetComponent<Act2FactoryRecipient>();
        if (recipient != null) { recipient.Interact(); return; }
        Act2HidingSpot hidingSpot = GetComponent<Act2HidingSpot>();
        if (hidingSpot != null)
        {
            hidingSpot.Interact();
            return;
        }

        Act2MissionInteractable missionInteraction = GetComponent<Act2MissionInteractable>();
        if (missionInteraction != null && missionInteraction.enabled)
        {
            missionInteraction.Interact();
            return;
        }

        MuseumGuard museumGuard = GetComponent<MuseumGuard>();
        if (museumGuard != null)
        {
            museumGuard.Interact();
            return;
        }

        if (mirrorTransitionConfigured)
        {
            GameFlowManager.MarkMirrorEntered();
            if (!mirrorTransitionStarted)
                StartCoroutine(PlayMirrorTransition());
            return;
        }

        WarehouseDoor door = GetComponent<WarehouseDoor>();
        if (door != null)
        {
            door.TryOpen();
            return;
        }

        Debug.Log("O botão E chegou no cubo!");

        if (JournalUI.Instance != null)
        {
            JournalUI.Instance.OpenJournal(journalTitle, journalContent);
            if (JournalUI.Instance.IsReading)
            {
                if (isMuseumEpilogue)
                    GameFlowManager.MarkMuseumCatalogRead();
                else
                    GameFlowManager.MarkJournalRead();
            }
        }
        else
        {
            Debug.LogError("O JournalUI.Instance está NULO!");
        }
    }

    public string GetInteractionPrompt()
    {
        Act2MapMirrorInteraction mapMirror = GetComponent<Act2MapMirrorInteraction>();
        if (mapMirror != null) return mapMirror.Prompt;
        Act2HidingSpot hidingSpot = GetComponent<Act2HidingSpot>();
        if (hidingSpot != null)
            return hidingSpot.Prompt;

        Act2MissionInteractable missionInteraction = GetComponent<Act2MissionInteractable>();
        if (missionInteraction != null && missionInteraction.enabled)
            return missionInteraction.GetPrompt();

        if (!string.IsNullOrEmpty(promptOverride))
            return promptOverride;
        if (HasMirrorTransition)
            return "OLHE PARA O ESPELHO";
        return GetComponent<WarehouseDoor>() != null ? "ABRIR GALPÃO" : "LER REGISTRO";
    }

    private IEnumerator PlayMirrorTransition()
    {
        mirrorTransitionStarted = true;
        Collider portalCollider = GetComponent<Collider>();
        if (portalCollider != null)
            portalCollider.enabled = false;

        // O controlador precisa continuar ativo enquanto o galpão é ocultado.
        transform.SetParent(null, true);
        PlayerController playerController = mirrorPlayer.GetComponent<PlayerController>();
        PlayerInteraction playerInteraction = mirrorPlayer.GetComponent<PlayerInteraction>();
        CharacterController characterController = mirrorPlayer.GetComponent<CharacterController>();
        CameraController cameraController = mirrorCamera.GetComponent<CameraController>();
        if (playerController != null) playerController.enabled = false;
        if (playerInteraction != null)
        {
            playerInteraction.HideInteractionPrompt();
            playerInteraction.enabled = false;
        }
        if (cameraController != null) cameraController.enabled = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        CanvasGroup fade = CreateFadeOverlay();
        Transform player = mirrorPlayer;
        Transform cameraTransform = mirrorCamera.transform;
        Vector3 facing = Vector3.ProjectOnPlane(mirrorVisual.position - player.position,
            Vector3.up).normalized;
        if (facing.sqrMagnitude < 0.001f)
            facing = player.forward;

        Vector3 pivotOffset = Vector3.up * 1.35f;
        Vector3 startOffset = cameraTransform.position - (player.position + pivotOffset);
        float startRadius = new Vector2(startOffset.x, startOffset.z).magnitude;
        if (startRadius < 2f) startRadius = 3.6f;
        float startHeight = Mathf.Clamp(startOffset.y, 1.3f, 2.5f);
        float startAngle = Mathf.Atan2(startOffset.x, startOffset.z) * Mathf.Rad2Deg;
        float targetAngle = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg + 180f;
        float orbitDegrees = 360f + Mathf.DeltaAngle(startAngle, targetAngle);
        float mirrorGap = Mathf.Max(1.35f,
            Vector3.Dot(mirrorVisual.position - player.position, facing) - 0.35f);
        float endRadius = Mathf.Clamp(mirrorGap * 0.48f, 2.8f, 4.2f);
        const float orbitDuration = 5.6f;

        for (float elapsed = 0f; elapsed < orbitDuration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / orbitDuration);
            float angle = (startAngle + orbitDegrees * t) * Mathf.Deg2Rad;
            float radius = Mathf.Lerp(startRadius, endRadius, t);
            float height = Mathf.Lerp(startHeight, 2.2f, t);
            Vector3 offset = new Vector3(Mathf.Sin(angle) * radius, height,
                Mathf.Cos(angle) * radius);
            cameraTransform.position = player.position + offset;
            cameraTransform.rotation = Quaternion.LookRotation(
                player.position + pivotOffset - cameraTransform.position, Vector3.up);
            yield return null;
        }

        Vector3 mirrorEntry = mirrorVisual.position - facing * 0.24f;
        mirrorEntry.y = mirrorVisual.position.y + 0.1f;
        Vector3 rightOfPlayer = Vector3.Cross(Vector3.up, facing).normalized;
        Vector3 orbitEnd = player.position - facing * endRadius + Vector3.up * 2f;
        float enterDuration = Mathf.Clamp(mirrorGap * 0.55f, 3f, 4.5f);
        Vector3 controlPointA = player.position - facing * 1.2f +
            rightOfPlayer * 2.1f + Vector3.up * 2.25f;
        Vector3 controlPointB = player.position + facing * 1.3f +
            rightOfPlayer * 1.15f + Vector3.up * 1.75f;
        for (float elapsed = 0f; elapsed < enterDuration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / enterDuration);
            float inverseT = 1f - t;
            cameraTransform.position = inverseT * inverseT * inverseT * orbitEnd +
                3f * inverseT * inverseT * t * controlPointA +
                3f * inverseT * t * t * controlPointB + t * t * t * mirrorEntry;
            Vector3 focus = Vector3.Lerp(player.position + pivotOffset, mirrorVisual.position,
                Mathf.SmoothStep(0f, 1f, t));
            cameraTransform.rotation = Quaternion.LookRotation(
                focus - cameraTransform.position, Vector3.up);
            yield return null;
        }

        yield return FadeTo(fade, 1f, 0.9f);

        // Mantém o mesmo espelho, mas o leva para a nova sala antes de ocultar a fábrica.
        mirrorVisual.SetParent(null, true);
        museumEnvironment.gameObject.SetActive(true);
        mirrorVisual.SetPositionAndRotation(new Vector3(0f, 1.91f, 9f), Quaternion.identity);
        factoryEnvironment.gameObject.SetActive(false);

        if (characterController != null)
            characterController.enabled = false;
        float museumFloorHeight = 0.1f;
        float playerRootHeight = museumFloorHeight + 0.04f - characterController.center.y +
            characterController.height * 0.5f;
        player.SetPositionAndRotation(new Vector3(0f, playerRootHeight, 4.65f),
            Quaternion.LookRotation(Vector3.forward, Vector3.up));
        ApplyGoldenAppearance(player);
        if (characterController != null)
            characterController.enabled = true;

        cameraTransform.position = player.position + new Vector3(0f, 1.55f, -4.4f);
        cameraTransform.rotation = Quaternion.LookRotation(
            player.position + Vector3.up * 1.45f - cameraTransform.position, Vector3.up);
        if (cameraController != null)
        {
            cameraController.SyncOrbitToCurrentTransform();
            cameraController.enabled = true;
        }

        yield return FadeTo(fade, 0f, 1.4f);
        Destroy(fade.gameObject);

        if (playerController != null) playerController.enabled = true;
        if (playerInteraction != null) playerInteraction.enabled = true;
    }

    private static CanvasGroup CreateFadeOverlay()
    {
        GameObject overlay = new GameObject("Transição do espelho",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        CanvasGroup group = overlay.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = true;

        GameObject black = new GameObject("Escurecimento",
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        black.transform.SetParent(overlay.transform, false);
        RectTransform rect = black.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        black.GetComponent<Image>().color = Color.black;
        black.GetComponent<Image>().raycastTarget = true;
        return group;
    }

    private static IEnumerator FadeTo(CanvasGroup group, float target, float duration)
    {
        float start = group.alpha;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            group.alpha = Mathf.Lerp(start, target, t);
            yield return null;
        }
        group.alpha = target;
    }

    private static void ApplyGoldenAppearance(Transform player)
    {
        Color goldenYellow = new Color(1f, 0.68f, 0.08f, 1f);
        Renderer[] renderers = player.GetComponentsInChildren<Renderer>(true);
        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        foreach (Renderer renderer in renderers)
        {
            renderer.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", goldenYellow);
            properties.SetColor("_Color", goldenYellow);
            renderer.SetPropertyBlock(properties);
        }
    }
}
