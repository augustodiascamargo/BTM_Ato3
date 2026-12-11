using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerInventory : MonoBehaviour
{
    private static PlayerInventory instance;
    private readonly List<string> items = new List<string>();
    private GameObject panel;
    private GameObject canvasObject;
    private RectTransform itemList;
    private TMP_Text emptyItemsText;
    private TMP_Text objectiveText;
    private TMP_Text itemCountText, shortcutText;
    private Button closeButton;
    private ScrollRect itemScroll;
    private GameObject previousSelection;
    private float previousTimeScale = 1f;
    private bool isOpen;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;
    public static bool IsOpen => instance != null && instance.isOpen;
    private static string CurrentObjective => A1Sequence.Active != null ? A1Sequence.Active.CurrentObjective : A1GameFlowManager.Instance != null ? A1GameFlowManager.Instance.CurrentObjective : string.Empty;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        BuildInventoryUI();
    }

    private void Update()
    {
        if (panel == null)
        {
            SetOpen(false);
            return;
        }
        if (IsOpen && objectiveText.text != ObjectiveDescription())
            objectiveText.text = ObjectiveDescription();
        if (shortcutText != null)
            shortcutText.gameObject.SetActive(!A1PlayerController.IsGameplayBlocked);
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            SetOpen(false);
            return;
        }
        if (Input.GetKeyDown(KeyCode.Tab) && (A1JournalUI.Instance == null || !A1JournalUI.Instance.IsReading) && !A1PickupToastUI.IsOpen && !MuseumDialogueUI.IsOpen)
            SetOpen(!IsOpen);
    }

    private void OnEnable()
    {
        if (canvasObject != null)
            canvasObject.SetActive(true);
    }

    private void OnDisable()
    {
        SetOpen(false);
        if (canvasObject != null)
            canvasObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;
        SetOpen(false);
        if (canvasObject != null)
            Destroy(canvasObject);
        instance = null;
    }

    public void AddItem(string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName) || items.Contains(itemName))
            return;
        items.Add(itemName);
        RefreshContents();
    }

    public bool Contains(string itemName) => items.Contains(itemName);

    public void RemoveItem(string itemName)
    {
        if (items.Remove(itemName))
            RefreshContents();
    }

    private void SetOpen(bool open)
    {
        // Pause ownership must survive destruction of the generated UI, and
        // duplicate components must never release another inventory's pause.
        if (instance != this || open == isOpen)
            return;
        if (open && (panel == null || !isActiveAndEnabled || A1PlayerController.IsGameplayBlocked))
            return;
        if (open)
        {
            RefreshContents();
            previousTimeScale = Time.timeScale;
            previousCursorVisible = Cursor.visible;
            previousCursorLock = Cursor.lockState;
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = previousTimeScale;
        }

        isOpen = open;
        if (panel != null)
            panel.SetActive(open);
        Cursor.lockState = open ? CursorLockMode.None : previousCursorLock;
        Cursor.visible = open || previousCursorVisible;
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (events != null)
        {
            if (open)
            {
                previousSelection = events.currentSelectedGameObject;
                events.SetSelectedGameObject(closeButton != null ? closeButton.gameObject : null);
            }
            else events.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
        }
    }

    private void BuildInventoryUI()
    {
        canvasObject = new GameObject("InventarioDoJogador", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .65f;
        panel = new GameObject("PainelInventario", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color32(9, 12, 12, 202);
        var sheet = new GameObject("Caderno", typeof(RectTransform), typeof(Image));
        sheet.transform.SetParent(panel.transform, false);
        var sheetRect = sheet.GetComponent<RectTransform>();
        SetRect(sheetRect, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, new Vector2(660, 824));
        var frame = sheet.GetComponent<Image>();
        frame.sprite = Resources.Load<Sprite>("OfficialInterface/InventarioMedio");
        frame.color = frame.sprite != null ? Color.white : GamePalette.MirrorGreen;
        frame.raycastTarget = false;
        var ink = GamePalette.Ivory;
        var brass = GamePalette.Gold;
        var muted = GamePalette.Muted;
        var title = Entry("TituloInventario", sheet.transform, "Inventário", 58, ink, 94, 72, 472, 70);
        title.font = A1ProjectFonts.Title;
        title.alignment = TextAlignmentOptions.Center;
        Line(sheet.transform, "ReguaSuperior", 94, 155, 472, 1, GamePalette.Alpha(brass, .62f));
        Entry("TituloObjetivoInventario", sheet.transform, "OBJETIVO ATUAL", 19, brass, 94, 181, 472, 27).characterSpacing = 2f;
        objectiveText = Entry("ObjetivoInventario", sheet.transform, "", 29, ink, 94, 217, 472, 119);
        objectiveText.enableAutoSizing = true;
        objectiveText.fontSizeMin = 22;
        objectiveText.fontSizeMax = 29;
        objectiveText.alignment = TextAlignmentOptions.TopLeft;
        objectiveText.textWrappingMode = TextWrappingModes.Normal;
        Line(sheet.transform, "ReguaCentral", 94, 342, 472, 1, GamePalette.Alpha(brass, .45f));
        itemCountText = Entry("TituloItensInventario", sheet.transform, "PERTENCES  (0)", 19, brass, 94, 369, 472, 28);
        itemCountText.characterSpacing = 2f;
        var viewport = new GameObject("ListaPertences", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewport.transform.SetParent(sheet.transform, false);
        var viewportRect = viewport.GetComponent<RectTransform>();
        Place(viewportRect, 94, 414, 472, 223);
        viewport.GetComponent<Image>().color = Color.clear;
        emptyItemsText = Entry("InventarioVazio", viewport.transform, "Nenhum item coletado.", 24, muted, 0, 13, 472, 60);
        emptyItemsText.textWrappingMode = TextWrappingModes.Normal;
        var list = new GameObject("ItensInventario", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        list.transform.SetParent(viewport.transform, false);
        itemList = list.GetComponent<RectTransform>();
        Place(itemList, 0, 0, 472, 0);
        var layout = list.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        var fit = list.GetComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        itemScroll = viewport.GetComponent<ScrollRect>();
        itemScroll.viewport = viewportRect;
        itemScroll.content = itemList;
        itemScroll.horizontal = false;
        itemScroll.movementType = ScrollRect.MovementType.Clamped;
        itemScroll.scrollSensitivity = 28;
        Line(sheet.transform, "ReguaRodape", 94, 655, 472, 1, GamePalette.Alpha(brass, .45f));
        var closeKeys = Entry("AtalhosFecharInventario", sheet.transform, "TAB ou ESC", 19, muted, 94, 688, 174, 44);
        closeKeys.alignment = TextAlignmentOptions.MidlineLeft;
        var close = new GameObject("FecharInventario", typeof(RectTransform), typeof(Image), typeof(Button));
        close.transform.SetParent(sheet.transform, false);
        Place(close.GetComponent<RectTransform>(), 351, 683, 215, 54);
        close.GetComponent<Image>().color = Color.white;
        closeButton = close.GetComponent<Button>();
        var colors = closeButton.colors;
        colors.normalColor = GamePalette.Gold;
        colors.highlightedColor = colors.selectedColor = GamePalette.Ivory;
        colors.pressedColor = GamePalette.GoldPressed;
        colors.disabledColor = GamePalette.Muted;
        closeButton.colors = colors;
        closeButton.onClick.AddListener(() => SetOpen(false));
        var closeLabel = Entry("RotuloFechar", close.transform, "Voltar ao jogo", 23, GamePalette.PaperInk, 0, 0, 215, 54);
        closeLabel.alignment = TextAlignmentOptions.Center;
        shortcutText = CreateText("AtalhoInventario", canvasObject.transform, "TAB  ·  OBJETIVO / INVENTÁRIO", 18f, FontStyles.Bold, ink);
        SetRect(shortcutText.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(34f, 28f), new Vector2(440f, 36f));
        panel.SetActive(false);
        RefreshContents();
    }

    private static string ObjectiveDescription() => string.IsNullOrWhiteSpace(CurrentObjective) ? "Nenhum objetivo ativo." : CurrentObjective;

    private void RefreshContents()
    {
        if (itemList == null)
            return;
        objectiveText.text = ObjectiveDescription();
        itemCountText.text = $"PERTENCES  ({items.Count})";
        emptyItemsText.gameObject.SetActive(items.Count == 0);
        foreach (Transform row in itemList)
        {
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        foreach (string item in items)
            CreateItemRow(item);
    }

    private void CreateItemRow(string item)
    {
        var row = new GameObject("Pertence", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.transform.SetParent(itemList, false);
        var rowBackground = row.GetComponent<Image>();
        rowBackground.color = new Color32(12, 9, 7, 130);
        rowBackground.raycastTarget = false;
        row.GetComponent<LayoutElement>().minHeight = 64f;
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 6, 6);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var sprite = item == "Colar de Elisa" ? Resources.Load<Sprite>("StoryItemIcons/ColarDeElisa") : null;
        if (sprite != null)
        {
            var icon = new GameObject("IconeColar", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            icon.transform.SetParent(row.transform, false);
            var image = icon.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var size = icon.GetComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 48f;
            size.minHeight = size.preferredHeight = 48f;
        }

        var name = CreateText("Nome", row.transform, item, 25, FontStyles.Normal, GamePalette.Ivory);
        name.alignment = TextAlignmentOptions.MidlineLeft;
        name.overflowMode = TextOverflowModes.Ellipsis;
        var nameLayout = name.gameObject.AddComponent<LayoutElement>();
        nameLayout.minWidth = nameLayout.preferredWidth = 0f;
        nameLayout.preferredHeight = 48f;
        nameLayout.flexibleWidth = 1f;
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height) =>
        SetRect(rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height));

    private static TMP_Text Entry(string name, Transform parent, string text, float size, Color color, float x, float y, float width, float height)
    {
        var label = CreateText(name, parent, text, size, FontStyles.Normal, color);
        Place(label.rectTransform, x, y, width, height);
        return label;
    }

    private static void Line(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), x, y, width, height);
        go.GetComponent<Image>().color = color;
        go.GetComponent<Image>().raycastTarget = false;
    }

    private static TMP_Text CreateText(string objectName, Transform parent, string value, float size, FontStyles style, Color color)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.font = A1ProjectFonts.Body;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
