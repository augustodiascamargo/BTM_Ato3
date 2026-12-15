using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections;

public class JournalUI : MonoBehaviour
{
    public static JournalUI Instance { get; private set; }

    [Header("Componentes da UI")]
    public GameObject journalPanel;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI contentText;
    private TMP_Text closeHintText;

    public bool IsReading { get; private set; } = false;
    private float openCooldown = 0f;
    private float previousTimeScale = 1f;
    private CanvasGroup panelCanvasGroup;
    private GameObject backdropObject;
    private CanvasGroup backdropCanvasGroup;
    private RectTransform panelRect;
    private bool isClosing;
    private Canvas journalCanvas;
    private bool previousCanvasOverrideSorting;
    private int previousCanvasSortingOrder;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (journalPanel != null)
        {
            CreateModalCanvas();
            StyleJournalPanel();
            journalPanel.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        if (IsReading)
        {
            Time.timeScale = previousTimeScale;
            RestoreCanvasSorting();
        }

        Instance = null;
    }

    private void Update()
    {
        if (openCooldown > 0f)
        {
            openCooldown -= Time.unscaledDeltaTime;
            return;
        }

        if (IsReading && !isClosing && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            CloseJournal();
        }
    }

    public void OpenJournal(string title, string content)
    {
        if (journalPanel == null || IsReading) return;

        if (titleText != null) titleText.text = title;
        if (contentText != null) contentText.text = content;

        journalPanel.SetActive(true);
        Canvas.ForceUpdateCanvases();
        if (contentText != null)
            contentText.ForceMeshUpdate(true, true);
        if (journalCanvas != null)
        {
            previousCanvasOverrideSorting = journalCanvas.overrideSorting;
            previousCanvasSortingOrder = journalCanvas.sortingOrder;
            journalCanvas.overrideSorting = true;
            journalCanvas.sortingOrder = 150;
        }
        IsReading = true;
        isClosing = false;
        openCooldown = 0.25f;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        panelCanvasGroup.alpha = 0f;
        panelRect.localScale = Vector3.one * 0.96f;
        backdropObject.SetActive(true);
        backdropCanvasGroup.alpha = 0f;
        StartCoroutine(AnimatePanel(true));
    }

    public void CloseJournal()
    {
        if (journalPanel == null || !IsReading || isClosing) return;

        isClosing = true;
        StartCoroutine(AnimatePanel(false));
    }

    private void StyleJournalPanel()
    {
        panelRect = journalPanel.GetComponent<RectTransform>();
        panelCanvasGroup = journalPanel.GetComponent<CanvasGroup>();
        if (panelCanvasGroup == null)
            panelCanvasGroup = journalPanel.AddComponent<CanvasGroup>();

        if (panelRect != null)
        {
            panelRect.anchorMin = new Vector2(0.07f, 0.08f);
            panelRect.anchorMax = new Vector2(0.93f, 0.92f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = Vector2.zero;
        }

        Image background = journalPanel.GetComponent<Image>();
        if (background != null)
        {
            background.color = new Color(0.949f, 0.929f, 0.8f, 1f);
            background.raycastTarget = true;
        }
        Outline paperOutline = journalPanel.GetComponent<Outline>();
        if (paperOutline == null) paperOutline = journalPanel.AddComponent<Outline>();
        paperOutline.effectColor = new Color(0.24f, 0.11f, 0.27f, 0.7f);
        paperOutline.effectDistance = new Vector2(2f, -2f);

        Transform header = journalPanel.transform.Find("JournalHeader");
        if (header == null)
        {
            GameObject headerObject = new GameObject("JournalHeader", typeof(RectTransform), typeof(Image));
            headerObject.transform.SetParent(journalPanel.transform, false);
            header = headerObject.transform;
            RectTransform headerRect = headerObject.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0.08f, 0.84f);
            headerRect.anchorMax = new Vector2(0.92f, 0.95f);
            headerRect.offsetMin = Vector2.zero;
            headerRect.offsetMax = Vector2.zero;
            headerObject.GetComponent<Image>().color = new Color(0.286f, 0.298f, 0.365f, 1f);
            headerObject.GetComponent<Image>().raycastTarget = false;
            header.SetAsFirstSibling();
        }

        Transform canvasRoot = journalPanel.transform.parent;
        Transform existingBackdrop = canvasRoot.Find("JournalBackdrop");
        if (existingBackdrop == null)
        {
            backdropObject = new GameObject("JournalBackdrop", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            backdropObject.transform.SetParent(canvasRoot, false);
            RectTransform backdropRect = backdropObject.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            backdropObject.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.13f, 0.78f);
            backdropCanvasGroup = backdropObject.GetComponent<CanvasGroup>();
            backdropCanvasGroup.alpha = 0f;
        }
        else
        {
            backdropObject = existingBackdrop.gameObject;
            backdropCanvasGroup = backdropObject.GetComponent<CanvasGroup>();
        }
        backdropObject.transform.SetSiblingIndex(journalPanel.transform.GetSiblingIndex());
        backdropObject.SetActive(false);

        if (titleText != null)
        {
            StyleTextRect(titleText.rectTransform, new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.95f));
            titleText.font = ProjectFonts.DisplayBold;
            titleText.enableAutoSizing = true;
            titleText.fontSize = 48f;
            titleText.fontSizeMin = 36f;
            titleText.fontSizeMax = 48f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.color = new Color(0.949f, 0.929f, 0.8f, 1f);
            titleText.alignment = TextAlignmentOptions.MidlineLeft;
            titleText.margin = new Vector4(0f, 0f, 0f, 0f);
        }

        if (contentText != null)
        {
            StyleTextRect(contentText.rectTransform, new Vector2(0.08f, 0.15f), new Vector2(0.92f, 0.79f));
            contentText.font = ProjectFonts.Handwriting;
            contentText.enableAutoSizing = true;
            contentText.fontSize = 36f;
            contentText.fontSizeMin = 28f;
            contentText.fontSizeMax = 36f;
            contentText.overflowMode = TextOverflowModes.Truncate;
            contentText.color = new Color(0.12f, 0.13f, 0.18f, 1f);
            contentText.alignment = TextAlignmentOptions.TopLeft;
            contentText.textWrappingMode = TextWrappingModes.Normal;
            contentText.margin = new Vector4(0f, 4f, 0f, 0f);
            contentText.paragraphSpacing = 8f;
        }

        if (closeHintText == null)
        {
            GameObject hintObject = new GameObject("CloseHint", typeof(RectTransform), typeof(TextMeshProUGUI));
            hintObject.transform.SetParent(journalPanel.transform, false);
            closeHintText = hintObject.GetComponent<TextMeshProUGUI>();
            closeHintText.font = ProjectFonts.Display;
            closeHintText.text = "PRESSIONE [E] PARA FECHAR";
            closeHintText.fontSize = 24f;
            closeHintText.fontStyle = FontStyles.Bold;
            closeHintText.color = new Color(0.42f, 0.22f, 0.36f, 1f);
            closeHintText.alignment = TextAlignmentOptions.BottomRight;
            closeHintText.raycastTarget = false;
        }
        StyleTextRect(closeHintText.rectTransform, new Vector2(0.5f, 0.045f), new Vector2(0.92f, 0.13f));

        Transform accent = journalPanel.transform.Find("JournalAccent");
        if (accent == null)
        {
            GameObject accentObject = new GameObject("JournalAccent", typeof(RectTransform), typeof(Image));
            accentObject.transform.SetParent(journalPanel.transform, false);
            RectTransform accentRect = accentObject.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.sizeDelta = new Vector2(7f, 0f);
            accentRect.anchoredPosition = Vector2.zero;
            accentObject.GetComponent<Image>().color = new Color(0.42f, 0.22f, 0.36f, 1f);
        }
    }

    private void CreateModalCanvas()
    {
        GameObject canvasObject = new GameObject("HUDLeituraJornal",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        journalCanvas = canvasObject.GetComponent<Canvas>();
        journalCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        journalCanvas.overrideSorting = true;
        journalCanvas.sortingOrder = 150;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        journalPanel.transform.SetParent(canvasObject.transform, false);
    }

    private static void StyleTextRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
    }

    private IEnumerator AnimatePanel(bool opening)
    {
        float duration = 0.24f;
        float elapsed = 0f;
        float startAlpha = opening ? 0f : 1f;
        float endAlpha = opening ? 1f : 0f;
        float startBackdropAlpha = opening ? 0f : 0.72f;
        float endBackdropAlpha = opening ? 0.72f : 0f;
        float startScale = opening ? 0.96f : 1f;
        float endScale = opening ? 1f : 0.96f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            panelCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            panelRect.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
            backdropCanvasGroup.alpha = Mathf.Lerp(startBackdropAlpha, endBackdropAlpha, t);
            yield return null;
        }

        panelCanvasGroup.alpha = endAlpha;
        panelRect.localScale = Vector3.one * endScale;
        backdropCanvasGroup.alpha = endBackdropAlpha;

        if (!opening)
        {
            journalPanel.SetActive(false);
            backdropObject.SetActive(false);
            IsReading = false;
            isClosing = false;
            Time.timeScale = previousTimeScale;
            RestoreCanvasSorting();
        }
    }

    private void RestoreCanvasSorting()
    {
        if (journalCanvas == null)
            return;

        journalCanvas.overrideSorting = previousCanvasOverrideSorting;
        journalCanvas.sortingOrder = previousCanvasSortingOrder;
    }
}
