using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Legenda de chegada; os limites das salas não adicionam colisores.</summary>
public sealed class Act2LocationCaption : MonoBehaviour
{
    private readonly List<Bounds> rooms = new List<Bounds>();
    private readonly List<string> labels = new List<string>();
    private readonly List<float> radii = new List<float>();
    private PlayerController player;
    private CanvasGroup group;
    private TMP_Text caption;
    private int currentRoom = -1;
    private int candidateRoom = -1;
    private float candidateTime;
    private float elapsed = 10f;
    private const float FadeIn = 0.6f, Hold = 1.4f, FadeOut = 0.8f;

    public void AddRoom(string label, Bounds bounds)
    {
        labels.Add(label);
        rooms.Add(bounds);
        radii.Add(0f);
    }

    public void AddCircularRoom(string label, Vector3 center, float radius, float height)
    {
        AddRoom(label, new Bounds(center, new Vector3(radius * 2f, height, radius * 2f)));
        radii[radii.Count - 1] = radius;
    }

    private void Start()
    {
        player = Object.FindFirstObjectByType<PlayerController>();
        GameObject ui = new GameObject("Legenda_Local", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(CanvasGroup));
        ui.transform.SetParent(transform, false);
        Canvas canvas = ui.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        CanvasScaler scaler = ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        group = ui.GetComponent<CanvasGroup>();
        group.alpha = 0;
        group.interactable = false;
        group.blocksRaycasts = false;
        GameObject label = new GameObject("NomeDoLocal", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(Shadow));
        label.transform.SetParent(ui.transform, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        // Nomes longos ficam abaixo do conjunto de vida, sem alcançar o espelho à direita.
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.84f);
        rect.sizeDelta = new Vector2(850, 120);
        caption = label.GetComponent<TMP_Text>();
        caption.font = ProjectFonts.DisplayBold != null ? ProjectFonts.DisplayBold : TMP_Settings.defaultFontAsset;
        caption.fontSize = 48;
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 32f;
        caption.fontSizeMax = 48f;
        caption.alignment = TextAlignmentOptions.Center;
        caption.color = new Color(0.95f, 0.9f, 0.77f);
        caption.characterSpacing = 2f;
        caption.raycastTarget = false;
        label.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.85f);
        label.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
    }

    private void Update()
    {
        if (player == null || group == null) return;
        // Aguarda a introdução e não consome a legenda durante leituras.
        if (!player.enabled || PickupToastUI.IsOpen || Act2Inventory.IsOpen ||
            (JournalUI.Instance != null && JournalUI.Instance.IsReading))
        {
            group.alpha = 0;
            return;
        }
        int inside = -1;
        // A rotunda sempre vence qualquer faixa de corredor que encoste nela.
        // Isso evita que a entrada sul apareça como outro corredor antes de
        // o jogador alcançar o centro da Sala das Revoltas.
        for (int i = 0; i < rooms.Count; i++)
        {
            if (radii[i] <= 0f) continue;
            Vector3 position = player.transform.position;
            Vector3 delta = position - rooms[i].center;
            if (rooms[i].Contains(position) &&
                delta.x * delta.x + delta.z * delta.z <= radii[i] * radii[i])
            { inside = i; break; }
        }
        if (inside >= 0)
        {
            // já encontramos a Sala das Revoltas; não deixe uma faixa retangular
            // de corredor sobrescrever a legenda.
        }
        else
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                if (radii[i] > 0f) continue;
                Vector3 position = player.transform.position;
                if (rooms[i].Contains(position)) { inside = i; break; }
            }
        }
        if (inside != candidateRoom) { candidateRoom = inside; candidateTime = 0; }
        candidateTime += Time.deltaTime;
        // Uma margem nas portas e uma breve permanência evitam piscar ao cruzar limites.
        if (inside >= 0 && inside != currentRoom && candidateTime >= 0.25f)
        {
            bool changedName = currentRoom < 0 || labels[currentRoom] != labels[inside];
            currentRoom = inside;
            if (changedName)
            {
                caption.text = labels[inside];
                elapsed = 0;
            }
        }
        elapsed += Time.deltaTime;
        group.alpha = elapsed < FadeIn ? Mathf.SmoothStep(0, 1, elapsed / FadeIn)
            : elapsed < FadeIn + Hold ? 1
            : 1 - Mathf.SmoothStep(0, 1, (elapsed - FadeIn - Hold) / FadeOut);
    }
}
