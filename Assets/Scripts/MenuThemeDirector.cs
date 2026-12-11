using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Constrói o menu vintage do jogo e aplica seus estilos visuais.</summary>
public static class MenuThemeDirector
{
    private const string MenuSceneName = "MenuInicial";
    private const string ArtworkName = "MenuGameficado";
    private static readonly Color CanvasCream = new Color(0.949f, 0.929f, 0.8f, 1f);
    private static readonly Color Slate = new Color(0.286f, 0.298f, 0.365f, 1f);
    private static readonly Color Panel = new Color(0.286f, 0.298f, 0.365f, 0.97f);
    private static readonly Color Gold = new Color(0.835f, 0.753f, 0.529f, 1f);
    private static readonly Color TextBrown = CanvasCream;
    // Keep secondary copy subdued, but bright enough to read on the slate panels.
    private static readonly Color MutedBrown = new Color(0.93f, 0.91f, 0.82f, 1f);
    private static TMP_FontAsset titleFont;
    private static TMP_FontAsset bodyFont;
    private static Sprite backgroundSprite;

    // Jogo completo: o menu é montado pelo A1MenuThemeDirector (menu do Ato 1, com Novo jogo/Continuar).
    // Este fica só como referência; não se registra mais.
    private static void RegisterSceneListener()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == MenuSceneName)
            BuildMenu();
    }

    private static void BuildMenu()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null)
            return;

        Transform canvas = canvasObject.transform;
        if (canvas.Find(ArtworkName) != null)
            return;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        Transform existingTitle = canvas.Find("TextoTitulo");
        TMP_Text originalTitle = existingTitle != null ? existingTitle.GetComponent<TMP_Text>() : null;
        Transform oldBackground = canvas.Find("Image");
        if (oldBackground != null) oldBackground.gameObject.SetActive(false);
        if (existingTitle != null) existingTitle.gameObject.SetActive(false);
        HideOldObject(canvas, "BotaoJogar");
        HideOldObject(canvas, "BotaoConfig");
        HideOldObject(canvas, "BotaoSair");
        HideOldObject(canvas, "PainelConfigs");

        TMP_FontAsset fallbackFont = originalTitle != null ? originalTitle.font : TMP_Settings.defaultFontAsset;
        titleFont = ProjectFonts.Title;
        if (titleFont == null) titleFont = fallbackFont;
        bodyFont = ProjectFonts.Display;
        if (bodyFont == null) bodyFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (bodyFont == null) bodyFont = FindButtonFont(canvas, "BotaoJogar");
        if (titleFont == null) titleFont = TMP_Settings.defaultFontAsset;
        if (bodyFont == null) bodyFont = TMP_Settings.defaultFontAsset;

        GameObject rootObject = new GameObject(ArtworkName, typeof(RectTransform));
        RectTransform root = rootObject.GetComponent<RectTransform>();
        root.SetParent(canvas, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        root.SetAsFirstSibling();
        BuildBackdrop(root);

        BotaoJogar actions = new GameObject("AcoesMenu").AddComponent<BotaoJogar>();
        actions.transform.SetParent(root, false);
        BuildBrandPanel(root);
        BuildMainPanel(root, actions);
        BuildSettingsPanel(root, actions);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AudioListener.volume = PlayerPrefs.GetFloat("BM.Volume", 0.8f);
        ApplySavedDisplaySettings();
    }

    private static void HideOldObject(Transform parent, string objectName)
    {
        Transform item = parent.Find(objectName);
        if (item != null) item.gameObject.SetActive(false);
    }

    private static TMP_FontAsset FindButtonFont(Transform canvas, string buttonName)
    {
        Transform button = canvas.Find(buttonName);
        TMP_Text text = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
        return text != null ? text.font : TMP_Settings.defaultFontAsset;
    }

    private static void BuildBackdrop(Transform parent)
    {
        Image background = CreateImage("FundoAreia", parent, CanvasCream,
            Vector2.zero, new Vector2(1920f, 1080f));
        SetStretch(background.rectTransform);
        background.raycastTarget = false;
        Texture2D artwork = Resources.Load<Texture2D>("MenuFrameBackdrop");
        if (backgroundSprite == null && artwork != null)
            backgroundSprite = Sprite.Create(artwork,
                new Rect(0f, 0f, artwork.width, artwork.height), new Vector2(0.5f, 0.5f), 100f);
        background.sprite = backgroundSprite;
        background.preserveAspect = false;
    }

    private static void BuildBrandPanel(Transform root)
    {
        RectTransform panel = CreatePanel("AssinaturaDoJogo", root, new Vector2(0f, 245f),
            new Vector2(900f, 600f), Color.clear);

        TMP_Text title = CreateText("TituloPrincipal", panel,
            "BEYOND\n<size=52%>THE</size>\nMIRROR", new Vector2(0f, 40f),
            new Vector2(820f, 500f), 108f, Slate, FontStyles.Normal,
            TextAlignmentOptions.Center, 0.8f);
        title.lineSpacing = -3f;
        title.gameObject.AddComponent<MenuTitleAnimator>().RestartAnimation();

        Image rule = CreateImage("LinhaOrnamental", panel,
            new Color(Slate.r, Slate.g, Slate.b, 0.28f), new Vector2(0f, -220f),
            new Vector2(280f, 1.5f));
        rule.raycastTarget = false;
    }

    private static void BuildMainPanel(Transform root, BotaoJogar actions)
    {
        RectTransform panel = CreatePanel("MenuPrincipal", root, new Vector2(0f, -235f),
            new Vector2(640f, 390f), Color.clear);

        CreateMenuButton(panel, "NovoJogo", "Novo jogo", "",
            new Vector2(0f, 145f), true, actions.Jogar, true, new Vector2(500f, 68f), 30f);
        bool hasSave = PlayerPrefs.GetInt(BotaoJogar.SaveKey, 0) == 1;
        CreateMenuButton(panel, "ContinuarJogo", "Continuar", "",
            new Vector2(0f, 65f), false, actions.Continuar, hasSave, new Vector2(500f, 68f), 27f);
        CreateMenuButton(panel, "AbrirConfiguracoes", "Configurações",
            "", new Vector2(0f, -15f), false,
            actions.AbrirConfiguracoes, true, new Vector2(500f, 68f), 27f);
        CreateMenuButton(panel, "SairDoJogo", "Sair",
            "", new Vector2(0f, -95f), false, actions.Sair, true, new Vector2(500f, 68f), 27f);
    }

    private static void BuildSettingsPanel(Transform root, BotaoJogar actions)
    {
        RectTransform panel = CreatePanel("Configuracoes", root, new Vector2(0f, 0f),
            new Vector2(700f, 770f), Panel);
        panel.gameObject.SetActive(false);
        AddBorder(panel, 1f, new Color(Gold.r, Gold.g, Gold.b, 0.38f));
        CreateText("TituloConfiguracoes", panel, "CONFIGURAÇÕES",
            new Vector2(0f, 307f), new Vector2(600f, 64f), 46f, TextBrown,
            FontStyles.Bold, TextAlignmentOptions.Center, 0.4f);
        CreateText("DescricaoConfiguracoes", panel, "AJUSTE SUA EXPERIÊNCIA",
            new Vector2(0f, 265f), new Vector2(600f, 40f), 23f, CanvasCream,
            FontStyles.Bold, TextAlignmentOptions.Center, 0.2f);

        BuildSlider(panel, "Volume", "VOLUME GERAL", new Vector2(0f, 170f),
            PlayerPrefs.GetFloat("BM.Volume", 0.8f), 0f, 1f, value =>
            {
                AudioListener.volume = value;
                PlayerPrefs.SetFloat("BM.Volume", value);
            }, value => Mathf.RoundToInt(value * 100f) + "%");

        BuildSlider(panel, "Sensibilidade", "SENSIBILIDADE DA CÂMERA",
            new Vector2(0f, 48f), PlayerPrefs.GetFloat("BM.MouseSensitivity", 1f),
            0.3f, 2f, value => PlayerPrefs.SetFloat("BM.MouseSensitivity", value),
            value => value.ToString("0.0") + "x");

        bool fullscreen = PlayerPrefs.GetInt("BM.Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        BuildToggle(panel, "TelaCheia", "TELA CHEIA", new Vector2(0f, -78f),
            fullscreen, value =>
            {
                Screen.fullScreen = value;
                PlayerPrefs.SetInt("BM.Fullscreen", value ? 1 : 0);
            });

        Button resolutionButton = CreateMenuButton(panel, "Resolucao",
            "RESOLUÇÃO", CurrentResolutionLabel(), new Vector2(0f, -175f), false,
            actions.CycleResolution, true, new Vector2(560f, 78f), 30f);
        TMP_Text resolutionValue = resolutionButton.transform.Find("Detalhe").GetComponentInChildren<TMP_Text>();
        actions.SetResolutionLabel(resolutionValue);

        CreateMenuButton(panel, "VoltarMenu", "VOLTAR",
            "RETORNAR AO MENU", new Vector2(0f, -294f), true,
            actions.FecharConfiguracoes, true, new Vector2(560f, 78f), 30f);
    }

    private static Button CreateMenuButton(Transform parent, string name, string label,
        string detail, Vector2 position, bool primary, UnityEngine.Events.UnityAction action,
        bool interactable = true, Vector2? customSize = null, float fontSize = 27f)
    {
        Vector2 size = customSize ?? new Vector2(500f, 96f);
        RectTransform rect = CreateRect(name, parent, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        Color normal = primary ? new Color(0.286f, 0.298f, 0.365f, 0.94f)
            : new Color(0.286f, 0.298f, 0.365f, 0.72f);
        image.color = normal;
        image.raycastTarget = true;

        Image accent = CreateImage("Acento", rect, primary ? Gold :
            new Color(Gold.r, Gold.g, Gold.b, primary ? 0.95f : 0.55f),
            new Vector2(-size.x * 0.5f + 7f, 0f), new Vector2(4f, size.y - 24f));
        accent.raycastTarget = false;

        bool hasDetail = !string.IsNullOrWhiteSpace(detail);
        // Keep a deliberate gap between the action and its description. The old
        // 52%/41% columns overlapped, which became visible with the narrower fonts.
        Vector2 labelPosition = hasDetail ? new Vector2(-size.x * 0.25f, 5f) : Vector2.zero;
        Vector2 labelSize = hasDetail
            ? new Vector2(size.x * 0.44f, 48f)
            : new Vector2(size.x - 70f, 58f);
        TextAlignmentOptions labelAlignment = hasDetail
            ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        TMP_Text main = CreateText("Rotulo", rect, label, labelPosition,
            labelSize, fontSize, interactable ? TextBrown :
            new Color(TextBrown.r, TextBrown.g, TextBrown.b, 0.48f), FontStyles.Bold,
            labelAlignment, 0.1f);
        TMP_Text sub = CreateText("Detalhe", rect, detail, new Vector2(size.x * 0.28f, 4f),
            new Vector2(size.x * 0.34f, 34f), 20f, interactable ? MutedBrown :
            new Color(MutedBrown.r, MutedBrown.g, MutedBrown.b, 0.4f), FontStyles.Normal,
            TextAlignmentOptions.Right, 0.1f);
        sub.gameObject.SetActive(hasDetail);

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.interactable = interactable;
        button.onClick.AddListener(action);
        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = primary ? new Color(0.38f, 0.4f, 0.48f, 0.98f)
            : new Color(0.34f, 0.35f, 0.42f, 0.92f);
        colors.pressedColor = new Color(0.24f, 0.17f, 0.27f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.286f, 0.298f, 0.365f, 0.32f);
        button.colors = colors;

        BotaoHover hover = rect.gameObject.AddComponent<BotaoHover>();
        hover.texto = main as TextMeshProUGUI;
        hover.ApplyMenuStyle(fontSize, fontSize + 2f, main.color);
        sub.raycastTarget = false;
        return button;
    }

    private static void BuildSlider(Transform parent, string name, string label,
        Vector2 position, float initial, float min, float max,
        UnityEngine.Events.UnityAction<float> onChanged, System.Func<float, string> display)
    {
        RectTransform row = CreateRect(name + "Linha", parent, position, new Vector2(560f, 98f));
        CreateText(name + "Rotulo", row, label, new Vector2(-155f, 25f),
            new Vector2(330f, 40f), 26f, TextBrown, FontStyles.Bold,
            TextAlignmentOptions.Left, 0.2f);
        TMP_Text valueText = CreateText(name + "Valor", row, display(initial),
            new Vector2(230f, 25f), new Vector2(90f, 40f), 25f, CanvasCream,
            FontStyles.Bold, TextAlignmentOptions.Right, 0.1f);

        RectTransform sliderRect = CreateRect(name + "Controle", row,
            new Vector2(0f, -15f), new Vector2(520f, 22f));
        Image track = sliderRect.gameObject.AddComponent<Image>();
        track.color = new Color(0.18f, 0.19f, 0.24f, 1f);
        track.raycastTarget = true;

        Image fill = CreateImage("Preenchimento", sliderRect,
            new Color(0.835f, 0.753f, 0.529f, 1f), Vector2.zero, Vector2.zero);
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(1f, 1f);
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);

        RectTransform handleRect = CreateRect("Ponteiro", sliderRect, Vector2.zero,
            new Vector2(24f, 30f));
        Image handle = handleRect.gameObject.AddComponent<Image>();
        handle.color = CanvasCream;
        Slider slider = sliderRect.gameObject.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = false;
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.value = Mathf.Clamp(initial, min, max);
        slider.onValueChanged.AddListener(value =>
        {
            valueText.text = display(value);
            onChanged(value);
            PlayerPrefs.Save();
        });
    }

    private static void BuildToggle(Transform parent, string name, string label,
        Vector2 position, bool initial, UnityEngine.Events.UnityAction<bool> onChanged)
    {
        RectTransform row = CreateRect(name + "Linha", parent, position, new Vector2(500f, 62f));
        CreateText(name + "Rotulo", row, label, new Vector2(-110f, 0f),
            new Vector2(290f, 48f), 25f, TextBrown, FontStyles.Bold,
            TextAlignmentOptions.Left, 0.2f);
        RectTransform boxRect = CreateRect(name + "Caixa", row, new Vector2(200f, 0f),
            new Vector2(38f, 38f));
        Image box = boxRect.gameObject.AddComponent<Image>();
        box.color = new Color(0.18f, 0.19f, 0.24f, 1f);
        Image check = CreateImage("Marcado", boxRect, new Color(0.835f, 0.753f, 0.529f, 1f),
            Vector2.zero, new Vector2(20f, 20f));
        Toggle toggle = boxRect.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = box;
        toggle.graphic = check;
        toggle.isOn = initial;
        toggle.onValueChanged.AddListener(value =>
        {
            onChanged(value);
            PlayerPrefs.Save();
        });
    }

    private static RectTransform CreatePanel(string name, Transform parent, Vector2 position,
        Vector2 size, Color color)
    {
        RectTransform rect = CreateRect(name, parent, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static void AddBorder(RectTransform parent, float thickness, Color color)
    {
        Outline outline = parent.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(thickness, -thickness);
    }

    private static TMP_Text CreateText(string name, Transform parent, string value,
        Vector2 position, Vector2 size, float fontSize, Color color, FontStyles style,
        TextAlignmentOptions alignment, float characterSpacing)
    {
        RectTransform rect = CreateRect(name, parent, position, size);
        rect.gameObject.AddComponent<RectMask2D>();
        RectTransform textRect = CreateRect("Texto", rect, Vector2.zero, Vector2.zero);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(5f, 2f);
        textRect.offsetMax = new Vector2(-5f, -2f);
        TextMeshProUGUI text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = name == "TituloPrincipal" ? titleFont
            : name == "Rotulo" ? ProjectFonts.DisplayBold : bodyFont;
        if (text.font == null) text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.characterSpacing = characterSpacing;
        text.raycastTarget = false;
        text.enableAutoSizing = true;
        // Permit long localized labels to shrink enough to stay inside their
        // own field instead of clipping at the old 72% minimum.
        text.fontSizeMin = Mathf.Max(10f, fontSize * 0.64f);
        text.fontSizeMax = fontSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }

    private static Image CreateImage(string name, Transform parent, Color color,
        Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform CreateRect(string name, Transform parent,
        Vector2 position, Vector2 size)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void SetStretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static string CurrentResolutionLabel()
    {
        return Screen.width + " × " + Screen.height;
    }

    private static void ApplySavedDisplaySettings()
    {
        bool fullscreen = PlayerPrefs.GetInt("BM.Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        int width = PlayerPrefs.GetInt("BM.Width", Screen.width);
        int height = PlayerPrefs.GetInt("BM.Height", Screen.height);
        Screen.SetResolution(width, height, fullscreen);
    }
}

