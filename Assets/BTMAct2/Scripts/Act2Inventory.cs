using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Inventário simples do Ato 2 para itens de missão e objetos carregados.</summary>
public sealed class Act2Inventory : MonoBehaviour
{
    public static Act2Inventory Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.isOpen;

    [SerializeField, Min(1)] private int capacity = 8;
    private readonly List<string> items = new List<string>();
    private readonly List<string> investigationNotes = new List<string>();
    private GameObject hudRoot;
    private GameObject panel;
    private TMP_Text contents;
    private bool isOpen;
    private string objective = "";
    public void SetObjective(string value)
    {
        if (objective == value) return;
        objective = value;
        RefreshContents();
    }

    public IReadOnlyList<string> Items => items;
    public IReadOnlyList<string> InvestigationNotes => investigationNotes;

    public void RecordInvestigationNote(string note)
    {
        if (string.IsNullOrWhiteSpace(note) || investigationNotes.Contains(note)) return;
        investigationNotes.Add(note);
        RefreshContents();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        BuildHud();
        RefreshContents();
    }

    private void Update()
    {
        if (Keyboard.current == null || !(Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.iKey.wasPressedThisFrame) ||
            PickupToastUI.IsOpen || (JournalUI.Instance != null && JournalUI.Instance.IsReading))
            return;

        isOpen = !isOpen;
        panel.SetActive(isOpen);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (hudRoot != null) Destroy(hudRoot);
    }

    public bool TryAdd(string itemName, bool showMessage = true)
    {
        if (string.IsNullOrWhiteSpace(itemName)) return false;
        if (items.Count >= capacity)
        {
            PickupToastUI.Show("Inventário cheio", "Não há espaço para carregar outro objeto.");
            return false;
        }

        items.Add(itemName);
        RefreshContents();
        if (showMessage) PickupToastUI.Show("Guardado no inventário", itemName);
        return true;
    }

    public void AddStartingItem(string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName) || items.Contains(itemName)) return;
        if (items.Count >= capacity) return;
        items.Add(itemName);
        RefreshContents();
    }

    public bool Contains(string itemName) => items.Contains(itemName);

    public bool Remove(string itemName)
    {
        bool removed = items.Remove(itemName);
        if (removed) RefreshContents();
        return removed;
    }

    private void BuildHud()
    {
        hudRoot = new GameObject("HUD_Inventario_Ato2", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = hudRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        CanvasScaler scaler = hudRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject hint = new GameObject("Atalho", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        hint.transform.SetParent(hudRoot.transform, false);
        RectTransform hintRect = hint.GetComponent<RectTransform>();
        hintRect.anchorMin = hintRect.anchorMax = new Vector2(0f, 0f);
        hintRect.pivot = Vector2.zero;
        hintRect.anchoredPosition = new Vector2(24f, 20f);
        hintRect.sizeDelta = new Vector2(430f, 32f);
        TMP_Text hintText = hint.GetComponent<TMP_Text>();
        hintText.text = "[ TAB ]  INVENTÁRIO / OBJETIVO";
        hintText.font = TMP_Settings.defaultFontAsset;
        hintText.fontSize = 18f;
        hintText.fontStyle = FontStyles.Bold;
        hintText.color = new Color(0.91f, 0.79f, 0.55f);
        hintText.raycastTarget = false;

        panel = new GameObject("Painel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(hudRoot.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0f, 0f);
        panelRect.pivot = Vector2.zero;
        panelRect.anchoredPosition = new Vector2(24f, 62f);
        panelRect.sizeDelta = new Vector2(640f, 530f);
        panel.GetComponent<Image>().color = new Color(0.075f, 0.09f, 0.15f, 0.96f);

        GameObject textObject = new GameObject("Itens", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(panel.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(22f, 18f);
        textRect.offsetMax = new Vector2(-22f, -18f);
        contents = textObject.GetComponent<TMP_Text>();
        contents.font = TMP_Settings.defaultFontAsset;
        contents.fontSize = 22f;
        contents.enableAutoSizing = true;
        contents.fontSizeMin = 16f;
        contents.fontSizeMax = 22f;
        contents.color = new Color(0.95f, 0.94f, 0.89f);
        contents.textWrappingMode = TextWrappingModes.Normal;
        contents.raycastTarget = false;

        panel.SetActive(false);
    }

    private void RefreshContents()
    {
        if (contents == null) return;
        StringBuilder text = new StringBuilder("INVENTÁRIO   ").Append(items.Count).Append(" / ").Append(capacity);
        if (items.Count == 0)
        {
            text.Append("\n\nVazio");
        }
        else
        {
            for (int i = 0; i < items.Count; i++)
                text.Append("\n•  ").Append(items[i]);
        }
        text.Append("\n\nOBJETIVO ATUAL\n").Append(objective);
        if (investigationNotes.Count > 0)
        {
            text.Append("\n\nANOTAÇÕES DA SALA DAS REVOLTAS");
            foreach (string note in investigationNotes)
                text.Append("\n•  ").Append(note);
        }
        contents.text = text.ToString();
    }
}
