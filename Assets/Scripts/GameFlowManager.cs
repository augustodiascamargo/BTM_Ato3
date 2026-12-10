using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Organiza o fio narrativo e mostra o próximo objetivo sem bloquear o jogo.</summary>
public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    private static readonly string[] Objectives =
    {
        "Leia o registro perto da entrada do pátio.",
        "Encontre o bilhete sobre uma caixa de carga.",
        "Recupere a chave com o vigia que a carrega.",
        "Use a chave para abrir o galpão.",
        "Aproxime-se do espelho antigo e atravesse-o.",
        "Leia o catálogo na sala dos reflexos."
    };

    private readonly bool[] completed = new bool[Objectives.Length];
    private TMP_Text objectiveText;
    private TMP_Text counterText;
    private Image progressFill;
    private GameObject objectivePanel;
    private Canvas objectiveCanvas;

    public static void CreateForCurrentRun()
    {
        if (Instance != null)
        {
            Destroy(Instance.gameObject);
            Instance = null;
        }

        new GameObject("GameFlowManager").AddComponent<GameFlowManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BuildObjectiveCard();
        RefreshObjectiveCard();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (objectivePanel == null)
            return;

        bool modalIsOpen = (JournalUI.Instance != null && JournalUI.Instance.IsReading) || PickupToastUI.IsOpen || Act2Inventory.IsOpen;
        if (objectivePanel.activeSelf == modalIsOpen)
            objectivePanel.SetActive(!modalIsOpen);
    }

    public static void MarkJournalRead() => Mark(0);
    public static void MarkNoteFound() => Mark(1);
    public static void MarkKeyFound() => Mark(2);
    public static void MarkWarehouseOpened() => Mark(3);
    public static void MarkMirrorEntered() => Mark(4);
    public static void MarkMuseumCatalogRead() => Mark(5);

    private static void Mark(int index)
    {
        if (Instance == null || index < 0 || index >= Instance.completed.Length || Instance.completed[index])
            return;

        Instance.completed[index] = true;
        Instance.RefreshObjectiveCard();
    }

    private void BuildObjectiveCard()
    {
        GameObject canvasObject = new GameObject("HUDObjetivos",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        objectivePanel = new GameObject("CartaoObjetivo",
            typeof(RectTransform), typeof(Image), typeof(Outline));
        objectivePanel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = objectivePanel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(-32f, -32f);
        panelRect.sizeDelta = new Vector2(520f, 148f);
        objectivePanel.GetComponent<Image>().color = new Color(0.075f, 0.09f, 0.15f, 0.98f);
        Outline outline = objectivePanel.GetComponent<Outline>();
        outline.effectColor = new Color(0.84f, 0.75f, 0.57f, 0.72f);
        outline.effectDistance = new Vector2(1.6f, -1.6f);

        GameObject accent = CreateImage("FileteDourado", objectivePanel.transform,
            new Color(0.84f, 0.75f, 0.57f, 1f));
        RectTransform accentRect = accent.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(5f, 0f);
        accentRect.anchoredPosition = Vector2.zero;

        TMP_Text heading = CreateText("CabecalhoObjetivo", objectivePanel.transform,
            "OBJETIVO ATUAL", 20f, FontStyles.Bold,
            new Color(0.96f, 0.84f, 0.59f, 1f));
        heading.font = ProjectFonts.DisplayBold;
        SetRect(heading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(320f, 32f));
        heading.characterSpacing = 1.5f;

        counterText = CreateText("ProgressoObjetivo", objectivePanel.transform,
            "01 / 06", 18f, FontStyles.Bold, new Color(0.9f, 0.91f, 0.94f, 1f));
        counterText.font = ProjectFonts.DisplayBold;
        SetRect(counterText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(1f, 1f), new Vector2(-24f, -16f), new Vector2(110f, 32f));
        counterText.alignment = TextAlignmentOptions.Right;

        objectiveText = CreateText("ProximoPasso", objectivePanel.transform, Objectives[0],
            27f, FontStyles.Bold, new Color(1f, 0.98f, 0.91f, 1f));
        objectiveText.font = ProjectFonts.DisplayBold;
        SetRect(objectiveText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f),
            new Vector2(0f, 0.5f), new Vector2(24f, -4f), new Vector2(-48f, -58f));
        objectiveText.alignment = TextAlignmentOptions.MidlineLeft;
        objectiveText.enableWordWrapping = true;

        GameObject progressTrack = CreateImage("TrilhoProgresso", objectivePanel.transform,
            new Color(0.28f, 0.3f, 0.37f, 1f));
        SetRect(progressTrack.GetComponent<RectTransform>(), new Vector2(0f, 0f),
            new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(23f, 15f), new Vector2(-43f, 5f));
        GameObject fill = CreateImage("ProgressoConcluido", progressTrack.transform,
            new Color(0.84f, 0.75f, 0.57f, 1f));
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        progressFill = fill.GetComponent<Image>();
    }

    private void RefreshObjectiveCard()
    {
        if (objectiveText == null)
            return;

        int finished = 0;
        while (finished < completed.Length && completed[finished])
            finished++;

        if (finished >= Objectives.Length)
        {
            objectiveText.text = "Investigação concluída. A última resposta ficou para trás do espelho.";
            counterText.text = "06 / 06";
        }
        else
        {
            objectiveText.text = Objectives[finished];
            counterText.text = (finished + 1).ToString("00") + " / 06";
        }

        RectTransform fillRect = progressFill.rectTransform;
        fillRect.anchorMax = new Vector2((float)finished / completed.Length, 1f);
    }

    private static GameObject CreateImage(string name, Transform parent, Color color)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        item.transform.SetParent(parent, false);
        Image image = item.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return item;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value,
        float size, FontStyles style, Color color)
    {
        GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        item.transform.SetParent(parent, false);
        TMP_Text text = item.GetComponent<TMP_Text>();
        text.font = ProjectFonts.Display;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max,
        Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
