using UnityEngine;

/// <summary>Conecta um objeto/NPC à etapa atual da missão do Ato 2.</summary>
[RequireComponent(typeof(Interactable))]
public sealed class Act2MissionInteractable : MonoBehaviour
{
    [SerializeField] private string stepId = "investigar_sala_revoltas";
    [SerializeField] private string interactionId;
    [SerializeField] private string prompt = "INVESTIGAR";
    [SerializeField] private string responseTitle = "PISTA";
    [TextArea(3, 8)]
    [SerializeField] private string responseText = "";
    [SerializeField] private string inventoryReward;
    [SerializeField] private string investigationNote;
    public bool RequiresDiscretion => stepId == "investigar_sala_revoltas" || stepId == "conseguir_objeto_guarda";
    public GameObject collectedVisual;
    public string DisplayName => responseTitle;
    public static readonly System.Collections.Generic.List<Act2MissionInteractable> Nodes = new System.Collections.Generic.List<Act2MissionInteractable>();
    private void OnEnable() { Nodes.Add(this); }
    private void OnDisable() { Nodes.Remove(this); }
    public void MarkCollected() { if (collectedVisual != null) collectedVisual.SetActive(false); }
    private GameObject marker;
    private Vector3 markerBasePosition;
    private Camera view;
    private PlayerController player;
    private Renderer markerAnchor;
    public void AnchorMarkerTo(Renderer exhibit) => markerAnchor = exhibit;
    private void Start()
    {
        // Mesmo marcador de objetivo do Ato 1 (selo verde com "!" e borda dourada), no lugar do losango amarelo.
        marker = new GameObject("Indicador_Objetivo_Atual");
        marker.transform.SetParent(transform, false);
        markerBasePosition = Vector3.up * 1.05f;
        marker.transform.localPosition = markerBasePosition;

        var canvasObject = new GameObject("Marcador_Objetivo_Exclamacao", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        canvasObject.transform.SetParent(marker.transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 80;
        canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>().dynamicPixelsPerUnit = 12f;
        var canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(100f, 100f);
        canvasRect.localScale = Vector3.one * 0.0045f;

        var badge = new GameObject("Fundo", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Outline));
        badge.transform.SetParent(canvasObject.transform, false);
        var badgeRect = badge.GetComponent<RectTransform>();
        badgeRect.anchorMin = Vector2.zero;
        badgeRect.anchorMax = Vector2.one;
        badgeRect.offsetMin = new Vector2(9f, 5f);
        badgeRect.offsetMax = new Vector2(-9f, -5f);
        var badgeImage = badge.GetComponent<UnityEngine.UI.Image>();
        badgeImage.color = GamePalette.Alpha(GamePalette.MirrorGreen, .96f);
        badgeImage.raycastTarget = false;
        var outline = badge.GetComponent<UnityEngine.UI.Outline>();
        outline.effectColor = GamePalette.Alpha(GamePalette.Gold, .85f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var glyph = new GameObject("Exclamacao", typeof(RectTransform), typeof(CanvasRenderer), typeof(TMPro.TextMeshProUGUI));
        glyph.transform.SetParent(badge.transform, false);
        var text = glyph.GetComponent<TMPro.TMP_Text>();
        text.text = "!";
        text.font = A1ProjectFonts.Body;
        text.fontSize = 72f;
        text.fontStyle = TMPro.FontStyles.Bold;
        text.color = GamePalette.Ivory;
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.raycastTarget = false;
        var textRect = glyph.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        marker.SetActive(false);
    }
    private void Update()
    {
        if (marker == null) return;
        bool visible = CanInteractNow;
        // De perto o aviso "E" já aparece; o losango sumindo evita tampar o personagem (ex.: posto do Ethan no início).
        if (visible)
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                Vector3 d = player.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude < 1.6f * 1.6f) visible = false;
            }
        }
        marker.SetActive(visible);
        if (visible)
        {
            marker.transform.localPosition = markerBasePosition + Vector3.up * (Mathf.Sin(Time.unscaledTime * 2.8f) * 0.1f);
            if (markerAnchor != null)
            {
                Bounds bounds = markerAnchor.bounds;
                marker.transform.position = new Vector3(bounds.center.x, bounds.max.y + 0.45f, bounds.center.z)
                    + Vector3.up * (Mathf.Sin(Time.unscaledTime * 2.8f) * 0.06f);
            }
            if (view == null) view = Camera.main;
            if (view != null)
            {
                marker.transform.rotation = view.transform.rotation;
                float range = Vector3.Distance(view.transform.position, marker.transform.position);
                marker.transform.localScale = Vector3.one * Mathf.Clamp(range / 9f, 1f, 1.8f);
            }
        }
    }

    public string StepId => stepId;
    public string InteractionId => string.IsNullOrWhiteSpace(interactionId) ? gameObject.name : interactionId;
    public string ResponseTitle => responseTitle;
    public string ResponseText => responseText;
    public string InventoryReward => inventoryReward;
    public string InvestigationNote => investigationNote;
    public bool CanInteractNow => Act2MissionFlow.Instance != null &&
        Act2MissionFlow.Instance.CanInteract(stepId, InteractionId);

    public string GetPrompt() => CanInteractNow ? prompt : string.Empty;

    public void Configure(string configuredStepId, string configuredInteractionId, string configuredPrompt,
        string configuredTitle, string configuredResponse, string configuredInventoryReward = "",
        string configuredInvestigationNote = "")
    {
        stepId = configuredStepId;
        interactionId = configuredInteractionId;
        prompt = configuredPrompt;
        responseTitle = configuredTitle;
        responseText = configuredResponse;
        inventoryReward = configuredInventoryReward;
        investigationNote = configuredInvestigationNote;
    }

    public void Interact()
    {
        Act2MissionFlow flow = Act2MissionFlow.Instance;
        if (flow == null || !flow.CanInteract(stepId, InteractionId)) return;
        flow.BeginInteraction(this);
    }
}
