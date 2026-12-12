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
    private TMP_Text objectiveLabel, countLabel;
    private Button closeButton;
    private bool isOpen;
    private float previousTimeScale = 1f;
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

        SetOpen(!isOpen);
    }

    private void LateUpdate()
    {
        // Esc fecha o painel (como no Ato 1); o menu de pausa só abre com o jogo rodando.
        if (isOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetOpen(false);
    }

    /// <summary>Como no Ato 1: o tempo para com o painel aberto e o botão "Voltar ao jogo" fecha.</summary>
    private void SetOpen(bool open)
    {
        if (open == isOpen) return;
        if (open)
        {
            RefreshContents();
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = previousTimeScale;
        }
        isOpen = open;
        panel.SetActive(open);
        if (open)
        {
            BTMPaperUI.EnsureEventSystem();
            BTMPaperUI.Select(closeButton);
        }
    }

    private void OnDisable()
    {
        if (isOpen) SetOpen(false);
    }

    private void OnDestroy()
    {
        if (isOpen) Time.timeScale = previousTimeScale;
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
        // Mesma folha do inventário do Ato 1 (moldura oficial, título na fonte do menu, botão dourado).
        Canvas canvas = BTMPaperUI.CreateCanvas("HUD_Inventario_Ato2", 90);
        hudRoot = canvas.gameObject;

        TMP_Text hintText = BTMPaperUI.Text("Atalho", hudRoot.transform, "TAB  ·  OBJETIVO / INVENTÁRIO", 18f, GamePalette.Ivory, 0f, 36f);
        BTMPaperUI.Set(hintText.rectTransform, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(34f, 28f), new Vector2(440f, 36f));
        hintText.fontStyle = FontStyles.Bold;

        panel = new GameObject("PainelInventario", typeof(RectTransform));
        panel.transform.SetParent(hudRoot.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
        BTMPaperUI.Backdrop(panel.transform, .79f);
        RectTransform sheet = BTMPaperUI.Sheet(panel.transform);
        BTMPaperUI.Title(sheet, "Inventário");
        BTMPaperUI.Rule(sheet, 155f, .62f);
        BTMPaperUI.Heading(sheet, "OBJETIVO ATUAL", 181f);
        objectiveLabel = BTMPaperUI.Text("ObjetivoInventario", sheet, "", 29f, GamePalette.Ivory, 217f, 119f);
        objectiveLabel.enableAutoSizing = true;
        objectiveLabel.fontSizeMin = 20f;
        objectiveLabel.fontSizeMax = 29f;
        BTMPaperUI.Rule(sheet, 342f, .45f);
        countLabel = BTMPaperUI.Heading(sheet, "PERTENCES", 369f);
        contents = BTMPaperUI.Text("Itens", sheet, "", 24f, GamePalette.Ivory, 410f, 232f);
        contents.enableAutoSizing = true;
        contents.fontSizeMin = 15f;
        contents.fontSizeMax = 24f;
        contents.lineSpacing = 6f;
        BTMPaperUI.Rule(sheet, 655f, .45f);
        TMP_Text keys = BTMPaperUI.Text("AtalhosFecharInventario", sheet, "TAB ou ESC", 19f, GamePalette.Muted, 688f, 44f, BTMPaperUI.ContentLeft, 174f);
        keys.alignment = TextAlignmentOptions.MidlineLeft;
        closeButton = BTMPaperUI.Button(sheet, "Voltar ao jogo", 683f, () => SetOpen(false), 351f, 215f, 54f);

        panel.SetActive(false);
    }

    private void RefreshContents()
    {
        if (contents == null) return;
        objectiveLabel.text = string.IsNullOrWhiteSpace(objective) ? "Nenhum objetivo ativo." : objective;
        countLabel.text = "PERTENCES  (" + items.Count + " / " + capacity + ")";
        StringBuilder text = new StringBuilder();
        if (items.Count == 0)
            text.Append("<color=#").Append(GamePalette.MutedHex).Append(">Nenhum item coletado.</color>");
        for (int i = 0; i < items.Count; i++)
            text.Append(i > 0 ? "\n" : "").Append("•  ").Append(items[i]);
        if (investigationNotes.Count > 0)
        {
            text.Append("\n\n<size=80%><color=#").Append(GamePalette.GoldHex).Append(">ANOTAÇÕES DA SALA DAS REVOLTAS</color></size>");
            foreach (string note in investigationNotes)
                text.Append("\n•  ").Append(note);
        }
        contents.text = text.ToString();
    }
}
