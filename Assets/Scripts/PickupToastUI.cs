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

        // Cartão de leitura na folha oficial do inventário do Ato 1 (antes: painel creme com faixa roxa).
        panelRect = BTMPaperUI.Sheet(transform, "PainelLeitura");
        GameObject panel = panelRect.gameObject;
        panelRect.sizeDelta *= 1.08f;
        panelGroup = panel.AddComponent<CanvasGroup>();
        panelGroup.alpha = 0f;
        float scale = 1.08f;

        titleText = BTMPaperUI.Title(panelRect, "", 72f * scale, 50f);
        titleText.name = "Título";
        BTMPaperUI.Place(titleText.rectTransform, BTMPaperUI.ContentLeft * scale, 72f * scale, BTMPaperUI.ContentWidth * scale, 70f);
        GameObject rule = CreateRect("Regua", panel.transform);
        BTMPaperUI.Place(rule.GetComponent<RectTransform>(), BTMPaperUI.ContentLeft * scale, 155f * scale, BTMPaperUI.ContentWidth * scale, 1f);
        rule.AddComponent<Image>().color = GamePalette.Alpha(GamePalette.Gold, .62f);

        messageText = BTMPaperUI.Text("Conteúdo", panelRect, "", 30f, GamePalette.Ivory, 185f * scale, 455f * scale,
            BTMPaperUI.ContentLeft * scale, BTMPaperUI.ContentWidth * scale);
        messageText.alignment = TextAlignmentOptions.TopLeft;
        messageText.enableAutoSizing = true;
        messageText.fontSizeMin = 19f;
        messageText.fontSizeMax = 30f;
        messageText.paragraphSpacing = 10f;

        GameObject footer = CreateRect("ReguaRodape", panel.transform);
        BTMPaperUI.Place(footer.GetComponent<RectTransform>(), BTMPaperUI.ContentLeft * scale, 655f * scale, BTMPaperUI.ContentWidth * scale, 1f);
        footer.AddComponent<Image>().color = GamePalette.Alpha(GamePalette.Gold, .45f);
        closeText = BTMPaperUI.Text("InstruçãoFechar", panelRect, "E  ·  VOLTAR", 19f, GamePalette.Muted, 688f * scale, 44f,
            BTMPaperUI.ContentLeft * scale, BTMPaperUI.ContentWidth * scale);
        closeText.alignment = TextAlignmentOptions.Center;
        closeText.characterSpacing = 2f;

        // Balão de fala (mesma arte das conversas dos Atos 1 e 3), preso à base da tela.
        // Mesma caixa, fontes, cores, escrita letra a letra e dica dos Atos 1 e 3 (Act3DialogBox).
        speechBox = Act3DialogBox.Create(transform, 1300f, 40f, 34f, Act3DialogBox.StyleSpeaker, Act3DialogBox.StyleLine);
        speechHint = speechBox.Hint;
        speechBox.Root.gameObject.SetActive(false);

        backdrop.SetActive(false);
        panel.SetActive(false);
    }

    private void Update()
    {
        if (IsOpen && speechMode && !isClosing)
        {
            speechBox.Tick(Time.unscaledDeltaTime);
            if (!IsLiveConversation || openCooldown <= 0f) speechBox.RefreshHint();
        }
        if (openCooldown > 0f)
        {
            openCooldown -= Time.unscaledDeltaTime;
            if (IsLiveConversation)
                closeText.text = openCooldown > 0f ? "CONVERSANDO COM ELISA…" : "E  ·  VOLTAR";
            if (IsLiveConversation && speechHint != null && openCooldown > 0f)
                speechHint.text = "Conversando com Elisa…";
            return;
        }

        var keyboard = Keyboard.current;
        if (!IsOpen || isClosing || keyboard == null) return;
        // Falas avançam com E, Espaço ou Enter, como no Ato 1; a primeira tecla mostra a fala inteira.
        bool advance = keyboard.eKey.wasPressedThisFrame ||
            (speechMode && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame));
        if (!advance) return;
        if (speechMode && speechBox.Revealing) { speechBox.RevealAll(); speechBox.RefreshHint(); return; }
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

        titleText.text = string.IsNullOrWhiteSpace(title) ? "Item encontrado" : title;
        closeText.text = "E  ·  VOLTAR";
        messageText.text = message;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Transform backdrop = transform.Find("FundoEscurecido");
        Transform panel = transform.Find("PainelLeitura");
        if (speechMode)
        {
            // Fala: só o balão embaixo, sem escurecer a tela toda.
            speechBox.Show(title, message, false, true);
            speechBox.RefreshHint();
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

        GameAudio.StopDialogueBlip();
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
