using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Mostra o risco de ser notado durante a busca de Elisa no museu.</summary>
public sealed class Act2StealthMeter : MonoBehaviour
{
    public static Act2StealthMeter Instance { get; private set; }

    private GameObject panel;
    private Image fill;
    private TMP_Text status;
    private float suspicion;
    private float alertUntil;
    private bool isActive;
    private float lastExposure = -10f;
    private bool detectionLatched;
    private int cameraExposureFrame = -1;
    private float strongestCameraExposure;
    public bool IsActive => isActive;
    public float Suspicion => suspicion;
    // Depois de ser notado, virar uma esquina não apaga a suspeita imediatamente.
    public bool HasActiveAlert => Time.time < alertUntil;
    public bool BlocksInvestigation => isActive && (HasActiveAlert || suspicion > 0.35f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        // O medidor visual agora pertence ao HUD oficial.
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Act2BodySwapTransition.IsPlaying || (PickupToastUI.IsOpen && !PickupToastUI.IsLiveConversation) || Act2Inventory.IsOpen) return;
        if (Time.time - lastExposure > 1.5f)
            suspicion = Mathf.MoveTowards(suspicion, 0f, Time.deltaTime * 0.09f);
        if (Time.time - lastExposure > 3f && suspicion < 0.25f) detectionLatched = false;
        if (fill != null) fill.rectTransform.anchorMax = new Vector2(suspicion, 1f);
        if (status != null)
            status.text = Time.time - lastExposure < 0.2f ? "OBSERVADO — PROCURE COBERTURA"
                : BlocksInvestigation ? "AGUARDE A SUSPEITA DIMINUIR"
                : "FORA DE VISTA — INVESTIGUE COM CUIDADO";
    }

    public void SetActive(bool active)
    {
        isActive = active;
        if (panel != null) panel.SetActive(active);
        if (!active)
        {
            suspicion = 0f;
            alertUntil = 0f;
            lastExposure = -10f;
            detectionLatched = false;
        }
        else if (status != null)
        {
            status.text = "MANTENHA-SE FORA DO CAMPO DE VISÃO";
        }
    }

    public void ReportExposure(float amount, MuseumGuard observer = null)
    {
        if (isActive) AccumulateExposure(amount, observer, "exposure");
    }

    public void ReportCameraExposure(float amount)
    {
        // Em áreas sobrepostas, vale a câmera com a visão mais forte.
        if (cameraExposureFrame != Time.frameCount)
        {
            cameraExposureFrame = Time.frameCount;
            strongestCameraExposure = 0f;
        }
        if (amount <= strongestCameraExposure) return;

        // O espelho pode ser vigiado mesmo fora das etapas de investigação.
        float extraExposure = amount - strongestCameraExposure;
        strongestCameraExposure = amount;
        AccumulateExposure(extraExposure, null, "security_camera");
    }

    private void AccumulateExposure(float amount, MuseumGuard observer, string incident)
    {
        if (amount <= 0f) return;
        lastExposure = Time.time;
        suspicion = Mathf.Clamp01(suspicion + amount);
        if (suspicion < 1f) return;
        if (!detectionLatched)
        {
            detectionLatched = true;
            alertUntil = Time.time + 3f;
            Act2MissionFlow.Instance?.RegisterDetection(observer, incident);
        }

        // Os guardas são observadores, não violentos. A consequência nesta fase
        // é um alerta e uma pausa para o jogador procurar cobertura.
        if (status != null) status.text = "VOCÊ FOI FLAGRADO — PROCURE COBERTURA";
    }

    private void BuildHud()
    {
        GameObject canvasObject = new GameObject("HUD_Suspeita_Ato2", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 84;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        panel = new GameObject("MedidorDeSuspeita", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(20f, -112f);
        panelRect.sizeDelta = new Vector2(320f, 68f);
        panel.GetComponent<Image>().color = new Color(0.075f, 0.09f, 0.15f, 0.94f);

        GameObject label = new GameObject("Rotulo", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        label.transform.SetParent(panel.transform, false);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0.5f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(18f, 0f);
        labelRect.offsetMax = new Vector2(-18f, -9f);
        status = label.GetComponent<TMP_Text>();
        status.font = ProjectFonts.DisplayBold != null ? ProjectFonts.DisplayBold : TMP_Settings.defaultFontAsset;
        status.fontSize = 18f;
        status.enableAutoSizing = true;
        status.fontSizeMin = 15f;
        status.fontSizeMax = 18f;
        status.textWrappingMode = TextWrappingModes.Normal;
        status.fontStyle = FontStyles.Bold;
        status.characterSpacing = 0.8f;
        status.color = new Color(0.93f, 0.86f, 0.68f);
        status.raycastTarget = false;

        GameObject track = new GameObject("Barra", typeof(RectTransform), typeof(Image));
        track.transform.SetParent(panel.transform, false);
        RectTransform trackRect = track.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0.46f);
        trackRect.offsetMin = new Vector2(14f, 8f);
        trackRect.offsetMax = new Vector2(-14f, 0f);
        track.GetComponent<Image>().color = new Color(0.2f, 0.21f, 0.25f, 1f);

        GameObject fillObject = new GameObject("Nivel", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(track.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
        fill = fillObject.GetComponent<Image>();
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.color = new Color(0.82f, 0.48f, 0.2f, 1f);

        panel.SetActive(false);
    }
}
