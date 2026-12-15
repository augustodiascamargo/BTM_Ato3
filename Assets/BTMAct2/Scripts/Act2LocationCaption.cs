using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class Act2LocationCaption : MonoBehaviour
{
    private readonly List<Bounds> rooms = new List<Bounds>();
    private readonly List<string> labels = new List<string>();
    private readonly List<float> radii = new List<float>();
    private Transform player;
    private PlayerController playerController;
    private A1PlayerController actOnePlayer;
    private float nextSearch;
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
        FindPlayer();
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
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.84f);
        rect.sizeDelta = new Vector2(850, 120);
        caption = label.GetComponent<TMP_Text>();
        caption.font = ProjectFonts.Title != null ? ProjectFonts.Title : TMP_Settings.defaultFontAsset;
        caption.fontSize = 40;
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 26f;
        caption.fontSizeMax = 40f;
        caption.alignment = TextAlignmentOptions.Center;
        caption.color = new Color(0.95f, 0.9f, 0.77f);
        caption.characterSpacing = 2f;
        caption.raycastTarget = false;
        label.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.85f);
        label.GetComponent<Shadow>().effectDistance = new Vector2(2, -2);
    }

    private void Update()
    {
        if (group == null) return;
        if (player == null)
        {
            if (Time.unscaledTime >= nextSearch) { nextSearch = Time.unscaledTime + 1f; FindPlayer(); }
            group.alpha = 0;
            return;
        }
        if (Blocked())
        {
            group.alpha = 0;
            return;
        }
        int inside = -1;
        for (int i = 0; i < rooms.Count; i++)
        {
            if (radii[i] <= 0f) continue;
            Vector3 position = player.position;
            Vector3 delta = position - rooms[i].center;
            if (rooms[i].Contains(position) &&
                delta.x * delta.x + delta.z * delta.z <= radii[i] * radii[i])
            { inside = i; break; }
        }
        if (inside < 0)
        {
            for (int i = 0; i < rooms.Count; i++)
            {
                if (radii[i] > 0f) continue;
                Vector3 position = player.position;
                if (rooms[i].Contains(position)) { inside = i; break; }
            }
        }
        if (inside != candidateRoom) { candidateRoom = inside; candidateTime = 0; }
        candidateTime += Time.deltaTime;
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

    private void FindPlayer()
    {
        playerController = Object.FindAnyObjectByType<PlayerController>();
        actOnePlayer = playerController == null ? Object.FindAnyObjectByType<A1PlayerController>() : null;
        player = playerController != null ? playerController.transform : actOnePlayer != null ? actOnePlayer.transform : null;
    }

    private bool Blocked()
    {
        if (Time.timeScale <= 0f) return true;
        if (playerController != null && !playerController.enabled) return true;
        if (actOnePlayer != null && (!actOnePlayer.enabled || A1PlayerController.IsGameplayBlocked)) return true;
        if (PickupToastUI.IsOpen || Act2Inventory.IsOpen) return true;
        if (JournalUI.Instance != null && JournalUI.Instance.IsReading) return true;
        return Act3Cards.IsPlaying || Act3CombatIntro.IsPlaying || MuseumDialogueUI.IsOpen;
    }
}
