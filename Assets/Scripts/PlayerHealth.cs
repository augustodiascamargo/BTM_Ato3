using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>Vida do jogador e HUD de combate criado em tempo de execução.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(0f)] private float hitFlashDuration = 0.22f;

    private float currentHealth;
    private Image healthFill;
    private Image healthTrail;
    private Image healthAccent;
    private Image healthTipGlow;
    private Image healthTipCore;
    private RectTransform healthTrackRect;
    private static Sprite healthPanelSprite;
    private Image damageFlash;
    private TMP_Text healthValue;
    private float displayedHealthRatio = 1f;
    private float trailHealthRatio = 1f;
    private float flashTimer;
    private bool gameOverShown;
    private Color targetHealthColor = new Color(0.82f, 0.58f, 0.27f, 1f);

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDead => currentHealth <= 0f;
    public void CaptureForAct2()
    {
        currentHealth = 0;
        GetComponent<Act2OfficialHUD>()?.Captured();
        RefreshHUD();
    }

    private void Awake()
    {
        currentHealth = maxHealth;
        if (SceneManager.GetActiveScene().name == "Primeira Parte" || SceneManager.GetActiveScene().name == "Segunda Parte")
            gameObject.AddComponent<Act2OfficialHUD>();
        BuildHUD();
        RefreshHUD();
    }

    private void Update()
    {
        float targetRatio = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        displayedHealthRatio = Mathf.MoveTowards(displayedHealthRatio, targetRatio, 0.95f * Time.unscaledDeltaTime);
        trailHealthRatio = Mathf.MoveTowards(trailHealthRatio, targetRatio, 0.28f * Time.unscaledDeltaTime);
        if (healthFill != null)
        {
            SetVisibleFill(healthFill, displayedHealthRatio);
            healthFill.color = Color.Lerp(healthFill.color, targetHealthColor, 4f * Time.unscaledDeltaTime);
        }
        if (healthTrail != null)
            SetVisibleFill(healthTrail, trailHealthRatio);

        UpdateHealthBarEffects(targetRatio);

        if (flashTimer <= 0f || damageFlash == null)
            return;

        flashTimer -= Time.unscaledDeltaTime;
        Color color = damageFlash.color;
        color.a = Mathf.Lerp(0f, 0.28f, Mathf.Clamp01(flashTimer / hitFlashDuration));
        damageFlash.color = color;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        flashTimer = hitFlashDuration;
        if (damageFlash != null)
            damageFlash.color = new Color(0.62f, 0.035f, 0.025f, 0.28f);

        RefreshHUD();

        if (IsDead)
        {
            PlayerController playerController = GetComponent<PlayerController>();
            if (playerController != null)
                playerController.enabled = false;

            ShowGameOver("Você foi derrotado");
        }
    }

    public void TriggerSecurityGameOver()
    {
        if (IsDead || gameOverShown)
            return;

        currentHealth = 0f;
        RefreshHUD();
        PlayerController playerController = GetComponent<PlayerController>();
        if (playerController != null)
            playerController.enabled = false;

        ShowGameOver("Você foi detectado pelas câmeras de segurança");
    }

    private void BuildHUD()
    {
        // A primeira fase do Ato 2 é furtiva e não possui combate; não mostrar a vida herdada.
        if (SceneManager.GetActiveScene().name == "Primeira Parte" || SceneManager.GetActiveScene().name == "Segunda Parte") return;
        GameObject canvasObject = new GameObject("HealthHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        damageFlash = CreateImage("DanoNaTela", canvasObject.transform, new Color(0.62f, 0.035f, 0.025f, 0f));
        RectTransform flashRect = damageFlash.rectTransform;
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = Vector2.zero;
        flashRect.offsetMax = Vector2.zero;
        damageFlash.raycastTarget = false;

        GameObject panelFrame = new GameObject("MolduraDaVida", typeof(RectTransform), typeof(Image));
        panelFrame.transform.SetParent(canvasObject.transform, false);
        RectTransform frameRect = panelFrame.GetComponent<RectTransform>();
        frameRect.anchorMin = frameRect.anchorMax = new Vector2(0f, 1f);
        frameRect.pivot = new Vector2(0f, 1f);
        frameRect.anchoredPosition = new Vector2(34f, -32f);
        frameRect.sizeDelta = new Vector2(458f, 140f);
        Image frameImage = panelFrame.GetComponent<Image>();
        ApplyPanelShape(frameImage);
        frameImage.color = new Color(0.84f, 0.75f, 0.57f, 0.92f);
        frameImage.raycastTarget = false;

        GameObject panelObject = new GameObject("PainelDeVida", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(34f, -32f);
        panelRect.sizeDelta = new Vector2(450f, 132f);
        panelRect.anchoredPosition = new Vector2(34f, -32f);
        panelRect.sizeDelta = new Vector2(450f, 132f);
        panelRect.anchoredPosition = new Vector2(38f, -36f);
        Image panelImage = panelObject.GetComponent<Image>();
        ApplyPanelShape(panelImage);
        panelImage.color = new Color(0.11f, 0.14f, 0.22f, 0.98f);
        panelImage.raycastTarget = false;

        healthAccent = CreateImage("FileteDourado", panelObject.transform, new Color(0.84f, 0.75f, 0.57f, 1f));
        SetRect(healthAccent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 0f));

        TMP_Text title = CreateText("TituloVida", panelObject.transform, "INTEGRIDADE", 20f, FontStyles.Bold, new Color(0.91f, 0.82f, 0.62f, 1f));
        SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(27f, -18f), new Vector2(250f, 34f));
        title.alignment = TextAlignmentOptions.Left;
        title.characterSpacing = 2f;

        healthValue = CreateText("ValorVida", panelObject.transform, "100 / 100", 20f, FontStyles.Bold, new Color(0.98f, 0.97f, 0.91f, 1f));
        SetRect(healthValue.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -17f), new Vector2(140f, 34f));
        healthValue.alignment = TextAlignmentOptions.Right;

        Image trackFrame = CreateImage("ContornoDoTrilho", panelObject.transform, new Color(0.84f, 0.75f, 0.57f, 0.7f));
        SetRect(trackFrame.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(27f, 35f), new Vector2(-52f, 28f));

        Image track = CreateImage("TrilhoDaVida", panelObject.transform, new Color(0.075f, 0.085f, 0.12f, 1f));
        SetRect(track.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(27f, 35f), new Vector2(-54f, 22f));
        healthTrackRect = track.rectTransform;
        track.gameObject.AddComponent<RectMask2D>();

        healthTrail = CreateImage("RastroDaVida", track.transform, new Color(0.42f, 0.16f, 0.11f, 1f));
        ConfigureFill(healthTrail);

        healthFill = CreateImage("PreenchimentoDaVida", track.transform, new Color(0.84f, 0.75f, 0.57f, 1f));
        ConfigureFill(healthFill);

        healthTipGlow = CreateImage("BrilhoDaVida", track.transform, new Color(1f, 0.91f, 0.68f, 0.48f));
        healthTipGlow.rectTransform.sizeDelta = new Vector2(22f, 30f);
        healthTipCore = CreateImage("PontaDaVida", track.transform, new Color(1f, 0.97f, 0.84f, 0.95f));
        healthTipCore.rectTransform.sizeDelta = new Vector2(3f, 22f);

        TMP_Text hint = CreateText("LegendaVida", panelObject.transform, "AMEAÇA PRÓXIMA", 14f, FontStyles.Bold, new Color(0.78f, 0.81f, 0.87f, 1f));
        SetRect(hint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(28f, 4f), new Vector2(-54f, 18f));
        hint.alignment = TextAlignmentOptions.Left;
        hint.characterSpacing = 1.4f;
    }

    private static void ConfigureFill(Image fill)
    {
        fill.type = Image.Type.Simple;
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.pivot = new Vector2(0f, 0.5f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
    }

    private static void ApplyPanelShape(Image image)
    {
        if (healthPanelSprite == null)
            healthPanelSprite = CreateChamferedPanelSprite();

        image.sprite = healthPanelSprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
    }

    private static Sprite CreateChamferedPanelSprite()
    {
        const int width = 512;
        const int height = 150;
        const float cut = 18f;
        const int samplesPerAxis = 4;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "HealthHudChamferedPanel";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.HideAndDontSave;

        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int insideSamples = 0;
                for (int sy = 0; sy < samplesPerAxis; sy++)
                {
                    for (int sx = 0; sx < samplesPerAxis; sx++)
                    {
                        float px = x + (sx + 0.5f) / samplesPerAxis;
                        float py = y + (sy + 0.5f) / samplesPerAxis;
                        bool inside = true;
                        if (px < cut && py < cut) inside = px + py >= cut;
                        else if (px > width - cut && py < cut) inside = (width - px) + py >= cut;
                        else if (px < cut && py > height - cut) inside = px + (height - py) >= cut;
                        else if (px > width - cut && py > height - cut) inside = (width - px) + (height - py) >= cut;
                        if (inside) insideSamples++;
                    }
                }

                float alpha = insideSamples / (float)(samplesPerAxis * samplesPerAxis);
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
    }

    private static void SetVisibleFill(Image fill, float amount)
    {
        RectTransform fillRect = fill.rectTransform;
        Vector3 scale = fillRect.localScale;
        scale.x = Mathf.Clamp01(amount);
        fillRect.localScale = scale;
    }

    private void UpdateHealthBarEffects(float targetRatio)
    {
        if (healthTrackRect == null || healthTipGlow == null || healthTipCore == null)
            return;

        float width = healthTrackRect.rect.width;
        float tipX = -width * 0.5f + width * displayedHealthRatio;
        healthTipGlow.rectTransform.anchoredPosition = new Vector2(tipX, 0f);
        healthTipCore.rectTransform.anchoredPosition = new Vector2(tipX, 0f);

        bool visible = displayedHealthRatio > 0.015f;
        healthTipGlow.enabled = visible;
        healthTipCore.enabled = visible;
        if (!visible)
            return;

        float pulse = (Mathf.Sin(Time.unscaledTime * 5.5f) + 1f) * 0.5f;
        bool critical = targetRatio <= 0.25f;
        Color warm = new Color(1f, 0.91f, 0.68f, 0.48f);
        Color danger = new Color(1f, 0.24f, 0.18f, critical ? 0.42f + pulse * 0.3f : 0.18f);
        healthTipGlow.color = Color.Lerp(warm, danger, critical ? 0.8f : 0f);
        healthTipCore.color = critical
            ? Color.Lerp(new Color(1f, 0.84f, 0.62f, 0.9f), new Color(1f, 0.34f, 0.24f, 1f), pulse)
            : new Color(1f, 0.97f, 0.84f, 0.95f);

        if (healthAccent != null)
            healthAccent.color = critical
                ? Color.Lerp(new Color(0.84f, 0.75f, 0.57f, 1f), new Color(0.9f, 0.2f, 0.16f, 1f), pulse * 0.65f)
                : new Color(0.84f, 0.75f, 0.57f, 1f);
    }

    private void RefreshHUD()
    {
        if (healthFill == null)
            return;

        float ratio = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        targetHealthColor = ratio > 0.55f
            ? new Color(0.84f, 0.75f, 0.57f, 1f)
            : ratio > 0.25f
                ? new Color(0.92f, 0.36f, 0.16f, 1f)
                : new Color(0.78f, 0.12f, 0.1f, 1f);

        healthValue.text = $"{Mathf.CeilToInt(currentHealth)} / {Mathf.CeilToInt(maxHealth)}";
    }

    private void ShowGameOver(string reason)
    {
        if (gameOverShown)
            return;

        gameOverShown = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        GameObject overlayObject = new GameObject("TelaGameOver", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas overlayCanvas = overlayObject.GetComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 1000;

        CanvasScaler scaler = overlayObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Image backdrop = CreateImage("FundoGameOver", overlayObject.transform, new Color(0.012f, 0.016f, 0.019f, 1f));
        RectTransform backdropRect = backdrop.rectTransform;
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;
        backdrop.raycastTarget = true;

        GameObject card = new GameObject("CartaoGameOver", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(overlayObject.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(720f, 330f);
        card.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.05f, 1f);

        Image accent = CreateImage("FileteGameOver", card.transform, new Color(0.73f, 0.12f, 0.09f, 1f));
        SetRect(accent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(7f, 0f));

        TMP_Text title = CreateText("TituloGameOver", card.transform, "FIM DE JOGO", 44f, FontStyles.Bold, new Color(0.9f, 0.26f, 0.2f, 1f));
        SetRect(title.rectTransform, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 70f));
        title.alignment = TextAlignmentOptions.Center;
        title.characterSpacing = 3f;

        TMP_Text message = CreateText("MensagemGameOver", card.transform, reason, 30f, FontStyles.Normal, new Color(0.96f, 0.95f, 0.9f, 1f));
        SetRect(message.rectTransform, new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 54f));
        message.alignment = TextAlignmentOptions.Center;

        TMP_Text hint = CreateText("DicaGameOver", card.transform, "Reinicie a cena para tentar novamente", 20f, FontStyles.Bold, new Color(0.82f, 0.84f, 0.82f, 1f));
        SetRect(hint.rectTransform, new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 36f));
        hint.alignment = TextAlignmentOptions.Center;

        Canvas[] existingCanvases = FindObjectsOfType<Canvas>(true);
        foreach (Canvas existingCanvas in existingCanvases)
        {
            if (existingCanvas != overlayCanvas)
                existingCanvas.enabled = false;
        }
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        child.transform.SetParent(parent, false);
        Image image = child.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, float size, FontStyles style, Color color)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        child.transform.SetParent(parent, false);
        TextMeshProUGUI text = child.GetComponent<TextMeshProUGUI>();
        text.font = name == "TituloGameOver" ? ProjectFonts.Title
            : name == "TituloVida" || name == "ValorVida" || name == "LegendaVida"
                ? ProjectFonts.DisplayBold : ProjectFonts.Display;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
