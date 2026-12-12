using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Janela de leitura modal usada quando o jogador encontra um item.
/// Falas de personagem (ShowSpeech e ShowLiveConversation) aparecem no balão de diálogo da interface
/// (Act3DialogBox, a mesma caixa com a aba do nome dos Atos 1 e 3), em vez do painel de leitura.
/// </summary>
public class PickupToastUI : MonoBehaviour
{
    private static PickupToastUI instance;
    public static bool IsOpen { get; private set; }
    public static bool IsLiveConversation { get; private set; }

    // Texto maior que isso não cabe no balão: volta para o painel de leitura.
    private const int SpeechMaxLength = 320;

    /// <summary>Fala de um personagem no balão de diálogo (E fecha). Texto muito longo usa o painel de leitura.</summary>
    public static void ShowSpeech(string speaker, string line)
    {
        if (instance == null) CreateInstance();
        instance.ShowMessage(speaker, line, line == null || line.Length <= SpeechMaxLength);
    }

    public static void ShowLiveConversation(string title, string message)
    {
        if (instance == null) CreateInstance();
        if (IsOpen) return;
        instance.ShowMessage(title, message, message == null || message.Length <= SpeechMaxLength);
        IsLiveConversation = true;
        Time.timeScale = instance.previousTimeScale;
        instance.openCooldown = 5f;
    }

    public static void DismissImmediately()
    {
        if (instance == null || !IsOpen) return;
        instance.StopAllCoroutines();
        instance.transform.Find("PainelLeitura").gameObject.SetActive(false);
        instance.transform.Find("FundoEscurecido").gameObject.SetActive(false);
        if (instance.speechBox != null) instance.speechBox.Root.gameObject.SetActive(false);
        Time.timeScale = instance.previousTimeScale;
        IsOpen = false;
        IsLiveConversation = false;
        instance.isClosing = false;
    }

    private CanvasGroup backdropGroup;
    private CanvasGroup panelGroup;
    private RectTransform panelRect;
    private TMP_Text titleText;
    private TMP_Text messageText;
    private TMP_Text closeText;
    private float previousTimeScale = 1f;
    private float openCooldown;
    private bool isClosing;
    private Act3DialogBox speechBox;
    private TMP_Text speechHint;
    private bool speechMode;

    public static void Show(string title, string message)
    {
        if (instance == null)
            CreateInstance();

        instance.ShowMessage(title, message);
    }

    private static void CreateInstance()
    {
        GameObject root = new GameObject("PickupReadingPanel");
        instance = root.AddComponent<PickupToastUI>();
        instance.BuildUI();
    }

    private void BuildUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        GameObject backdrop = CreateRect("FundoEscurecido", transform);
        RectTransform backdropRect = backdrop.GetComponent<RectTransform>();
        Stretch(backdropRect);
        backdrop.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.13f, 0.78f);
        backdropGroup = backdrop.AddComponent<CanvasGroup>();
        backdropGroup.alpha = 0f;
        backdropGroup.blocksRaycasts = true;

        GameObject panel = CreateRect("PainelLeitura", transform);
        panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.1f, 0.14f);
        panelRect.anchorMax = new Vector2(0.9f, 0.86f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = new Color(0.949f, 0.929f, 0.8f, 1f);
        panelGroup = panel.AddComponent<CanvasGroup>();
        panelGroup.alpha = 0f;

        GameObject header = CreateRect("FaixaDoTítulo", panel.transform);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0.09f, 0.79f);
        headerRect.anchorMax = new Vector2(0.91f, 0.94f);
        headerRect.offsetMin = Vector2.zero;
        headerRect.offsetMax = Vector2.zero;
        header.AddComponent<Image>().color = new Color(0.286f, 0.298f, 0.365f, 1f);
        header.GetComponent<Image>().raycastTarget = false;
        header.transform.SetAsFirstSibling();

        GameObject accent = CreateRect("DestaqueDourado", panel.transform);
        RectTransform accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(7f, 0f);
        accentRect.anchoredPosition = Vector2.zero;
        accent.AddComponent<Image>().color = new Color(0.42f, 0.22f, 0.36f, 1f);

        titleText = CreateText("Título", panel.transform, 46f, FontStyles.Bold,
            new Vector2(0.09f, 0.79f), new Vector2(0.91f, 0.94f));
        titleText.color = new Color(0.949f, 0.929f, 0.8f, 1f);
        titleText.alignment = TextAlignmentOptions.MidlineLeft;

        messageText = CreateText("Conteúdo", panel.transform, 32f, FontStyles.Normal,
            new Vector2(0.09f, 0.2f), new Vector2(0.91f, 0.73f));
        messageText.color = new Color(0.12f, 0.13f, 0.18f, 1f);
        messageText.alignment = TextAlignmentOptions.TopLeft;
        messageText.enableWordWrapping = true;
        messageText.paragraphSpacing = 8f;

        closeText = CreateText("InstruçãoFechar", panel.transform, 22f, FontStyles.Bold,
            new Vector2(0.5f, 0.055f), new Vector2(0.91f, 0.14f));
        closeText.text = "PRESSIONE [E] PARA VOLTAR";
        closeText.color = new Color(0.42f, 0.22f, 0.36f, 1f);
        closeText.alignment = TextAlignmentOptions.BottomRight;

        // Balão de fala (mesma arte das conversas dos Atos 1 e 3), preso à base da tela.
        speechBox = Act3DialogBox.Create(transform, 1300f, 40f, 34f, new Color(0.95f, 0.85f, 0.6f), new Color(0.95f, 0.93f, 0.86f));
        GameObject hint = CreateRect("InstruçãoFala", speechBox.Root);
        RectTransform hintRect = hint.GetComponent<RectTransform>();
        hintRect.anchorMin = new Vector2(0.5f, 0.02f);
        hintRect.anchorMax = new Vector2(0.92f, 0.15f);
        hintRect.offsetMin = hintRect.offsetMax = Vector2.zero;
        speechHint = hint.AddComponent<TextMeshProUGUI>();
        speechHint.font = Act3Fonts.Body;
        speechHint.fontSize = 18f;
        speechHint.color = new Color(0.91f, 0.79f, 0.55f);
        speechHint.alignment = TextAlignmentOptions.BottomRight;
        speechHint.raycastTarget = false;
        speechBox.Root.gameObject.SetActive(false);

        backdrop.SetActive(false);
        panel.SetActive(false);
    }

    private void Update()
    {
        if (openCooldown > 0f)
        {
            openCooldown -= Time.unscaledDeltaTime;
            if (IsLiveConversation)
                closeText.text = openCooldown > 0f ? "CONVERSANDO COM ELISA…" : "PRESSIONE [E] PARA VOLTAR";
            if (IsLiveConversation && speechHint != null)
                speechHint.text = openCooldown > 0f ? "Conversando com Elisa…" : "E · Continuar";
            return;
        }

        if (IsOpen && !isClosing && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Close();
    }

    private void ShowMessage(string title, string message, bool speech = false)
    {
        if (IsOpen)
            return;
        speechMode = speech && speechBox != null;

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        IsOpen = true;
        isClosing = false;
        openCooldown = 0.3f;

        titleText.text = string.IsNullOrWhiteSpace(title) ? "ITEM ENCONTRADO" : title.ToUpperInvariant();
        closeText.text = "PRESSIONE [E] PARA VOLTAR";
        messageText.text = message;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Transform backdrop = transform.Find("FundoEscurecido");
        Transform panel = transform.Find("PainelLeitura");
        if (speechMode)
        {
            // Fala: só o balão embaixo, sem escurecer a tela toda.
            speechBox.Show(title, message, false);
            speechHint.text = "E · Continuar";
            speechBox.Group.alpha = 0f;
            speechBox.Root.gameObject.SetActive(true);
            backdrop.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }
        else
        {
            backdrop.gameObject.SetActive(true);
            panel.gameObject.SetActive(true);
            panelRect.localScale = Vector3.one * 0.96f;
        }
        StartCoroutine(AnimatePanel(true));
    }

    private void Close()
    {
        if (!IsOpen || isClosing)
            return;

        isClosing = true;
        StartCoroutine(AnimatePanel(false));
    }

    private IEnumerator AnimatePanel(bool opening)
    {
        const float duration = 0.24f;
        float elapsed = 0f;
        float startAlpha = opening ? 0f : 1f;
        float endAlpha = opening ? 1f : 0f;
        float startScale = opening ? 0.96f : 1f;
        float endScale = opening ? 1f : 0.96f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            if (speechMode)
                speechBox.Group.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            else
            {
                panelGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
                backdropGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
                panelRect.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
            }
            yield return null;
        }

        if (speechMode)
            speechBox.Group.alpha = endAlpha;
        else
        {
            panelGroup.alpha = endAlpha;
            backdropGroup.alpha = endAlpha;
            panelRect.localScale = Vector3.one * endScale;
        }

        if (!opening)
        {
            transform.Find("PainelLeitura").gameObject.SetActive(false);
            transform.Find("FundoEscurecido").gameObject.SetActive(false);
            speechBox?.Root.gameObject.SetActive(false);
            IsOpen = false;
            IsLiveConversation = false;
            isClosing = false;
            Time.timeScale = previousTimeScale;
        }
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        if (IsOpen)
            Time.timeScale = previousTimeScale;

        IsOpen = false;
        IsLiveConversation = false;
        instance = null;
    }

    private static GameObject CreateRect(string objectName, Transform parent)
    {
        GameObject child = new GameObject(objectName, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static TMP_Text CreateText(string objectName, Transform parent, float size,
        FontStyles style, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject child = CreateRect(objectName, parent);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = child.AddComponent<TextMeshProUGUI>();
        text.font = objectName == "Conteúdo" ? ProjectFonts.Handwriting
            : objectName == "Título" || objectName == "InstruçãoFechar"
                ? ProjectFonts.DisplayBold : ProjectFonts.Display;
        if (text.font == null)
            text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        text.fontSize = size;
        text.fontStyle = style;
        text.margin = Vector4.zero;
        text.raycastTarget = false;
        return text;
    }
}
