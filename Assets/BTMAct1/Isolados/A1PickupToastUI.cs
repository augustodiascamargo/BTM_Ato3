using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class A1PickupToastUI : MonoBehaviour
{
    private static A1PickupToastUI instance;
    public static bool IsOpen { get; private set; }

    private CanvasGroup backdropGroup;
    private CanvasGroup panelGroup;
    private RectTransform panelRect;
    private TMP_Text titleText;
    private TMP_Text messageText;
    private TMP_Text closeText;
    private float previousTimeScale = 1f;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;
    private float openCooldown;
    private bool isClosing;

    public static void Show(string title, string message)
    {
        if (instance == null)
            CreateInstance();
        instance.ShowMessage(title, message);
    }

    private static void CreateInstance()
    {
        GameObject root = new GameObject("PickupReadingPanel");
        instance = root.AddComponent<A1PickupToastUI>();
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
        backdrop.AddComponent<Image>().color = GamePalette.Alpha(GamePalette.Ink, .78f);
        backdropGroup = backdrop.AddComponent<CanvasGroup>();
        backdropGroup.alpha = 0f;
        backdropGroup.blocksRaycasts = true;
        GameObject panel = CreateRect("PainelLeitura", transform);
        panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.1f, 0.14f);
        panelRect.anchorMax = new Vector2(0.9f, 0.86f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        panel.AddComponent<Image>().color = GamePalette.Paper;
        panelGroup = panel.AddComponent<CanvasGroup>();
        panelGroup.alpha = 0f;
        GameObject header = CreateRect("FaixaDoTítulo", panel.transform);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0.09f, 0.79f);
        headerRect.anchorMax = new Vector2(0.91f, 0.94f);
        headerRect.offsetMin = Vector2.zero;
        headerRect.offsetMax = Vector2.zero;
        header.AddComponent<Image>().color = GamePalette.MirrorGreen;
        header.GetComponent<Image>().raycastTarget = false;
        header.transform.SetAsFirstSibling();
        GameObject accent = CreateRect("DestaqueDourado", panel.transform);
        RectTransform accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(7f, 0f);
        accentRect.anchoredPosition = Vector2.zero;
        accent.AddComponent<Image>().color = GamePalette.Gold;
        titleText = CreateText("Título", panel.transform, 46f, FontStyles.Bold, new Vector2(0.09f, 0.79f), new Vector2(0.91f, 0.94f));
        titleText.color = GamePalette.Ivory;
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        messageText = CreateText("Conteúdo", panel.transform, 32f, FontStyles.Normal, new Vector2(0.09f, 0.2f), new Vector2(0.91f, 0.73f));
        messageText.color = GamePalette.PaperInk;
        messageText.alignment = TextAlignmentOptions.TopLeft;
        messageText.textWrappingMode = TextWrappingModes.Normal;
        messageText.paragraphSpacing = 8f;
        closeText = CreateText("InstruçãoFechar", panel.transform, 22f, FontStyles.Bold, new Vector2(0.5f, 0.055f), new Vector2(0.91f, 0.14f));
        closeText.text = "PRESSIONE [E] PARA VOLTAR";
        closeText.color = GamePalette.PaperInk;
        closeText.alignment = TextAlignmentOptions.BottomRight;
        backdrop.SetActive(false);
        panel.SetActive(false);
    }

    private void Update()
    {
        if (openCooldown > 0f)
        {
            openCooldown -= Time.unscaledDeltaTime;
            return;
        }

        if (IsOpen && !isClosing && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Close();
    }

    private void ShowMessage(string title, string message)
    {
        if (IsOpen || !isActiveAndEnabled || A1PlayerController.IsGameplayBlocked)
            return;
        previousTimeScale = Time.timeScale;
        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        Time.timeScale = 0f;
        IsOpen = true;
        isClosing = false;
        openCooldown = 0.3f;
        titleText.text = string.IsNullOrWhiteSpace(title) ? "ITEM ENCONTRADO" : title.ToUpperInvariant();
        messageText.text = message;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Transform backdrop = transform.Find("FundoEscurecido");
        Transform panel = transform.Find("PainelLeitura");
        backdrop.gameObject.SetActive(true);
        panel.gameObject.SetActive(true);
        panelRect.localScale = Vector3.one * 0.96f;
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
            panelGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            backdropGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            panelRect.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
            yield return null;
        }

        panelGroup.alpha = endAlpha;
        backdropGroup.alpha = endAlpha;
        panelRect.localScale = Vector3.one * endScale;
        if (!opening)
            FinishClose();
    }

    private void FinishClose()
    {
        if (instance != this || !IsOpen)
            return;
        if (panelGroup != null)
            panelGroup.gameObject.SetActive(false);
        if (backdropGroup != null)
            backdropGroup.gameObject.SetActive(false);
        IsOpen = false;
        isClosing = false;
        openCooldown = 0f;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        FinishClose();
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;
        FinishClose();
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

    private static TMP_Text CreateText(string objectName, Transform parent, float size, FontStyles style, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject child = CreateRect(objectName, parent);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        TextMeshProUGUI text = child.AddComponent<TextMeshProUGUI>();
        text.font = objectName == "Conteúdo" ? A1ProjectFonts.Handwriting : objectName == "Título" || objectName == "InstruçãoFechar" ? A1ProjectFonts.DisplayBold : A1ProjectFonts.Display;
        if (text.font == null)
            text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        text.fontSize = size;
        text.fontStyle = style;
        text.margin = Vector4.zero;
        text.raycastTarget = false;
        return text;
    }
}
