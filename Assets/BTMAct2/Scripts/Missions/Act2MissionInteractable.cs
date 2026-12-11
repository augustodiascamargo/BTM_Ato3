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
    private Material markerMaterial;
    private Vector3 markerBasePosition;
    private Camera view;
    private PlayerController player;
    private Renderer markerAnchor;
    public void AnchorMarkerTo(Renderer exhibit) => markerAnchor = exhibit;
    private void Start()
    {
        marker = new GameObject("Indicador_Objetivo_Atual");
        marker.name = "Indicador_Objetivo_Atual";
        marker.transform.SetParent(transform, false);
        markerBasePosition = Vector3.up * 1.05f;
        marker.transform.localPosition = markerBasePosition;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader != null)
        {
            markerMaterial = new Material(shader);
            markerMaterial.color = new Color(1f, 0.78f, 0.27f);
        }
        var diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
        diamond.name = "Losango";
        diamond.transform.SetParent(marker.transform, false);
        diamond.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        diamond.transform.localScale = new Vector3(0.3f, 0.3f, 0.09f);
        if (markerMaterial != null) diamond.GetComponent<Renderer>().sharedMaterial = markerMaterial;
        Destroy(diamond.GetComponent<Collider>());

        var point = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        point.name = "Ponto_Central";
        point.transform.SetParent(marker.transform, false);
        point.transform.localPosition = new Vector3(0f, 0f, -0.07f);
        point.transform.localScale = Vector3.one * 0.07f;
        Destroy(point.GetComponent<Collider>());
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
                marker.transform.localScale = Vector3.one * Mathf.Clamp(range / 9f, 1f, 2.3f);
            }
        }
    }
    private void OnDestroy() { if (markerMaterial != null) Destroy(markerMaterial); }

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
