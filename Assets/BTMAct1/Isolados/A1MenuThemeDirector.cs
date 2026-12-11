using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class A1MenuThemeDirector
{
    private const string ArtworkName = "MenuGameficado";
    private static readonly Color Ivory = GamePalette.Ivory;
    private static readonly Color Gold = GamePalette.Gold;
    private static TMP_FontAsset menuFont;
    private static Sprite backgroundSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneListener()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MenuInicial")
            BuildMenu();
    }

    private static void BuildMenu()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null || canvasObject.transform.Find(ArtworkName) != null)
            return;
        Transform canvas = canvasObject.transform;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2020f, 1238f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        foreach (string oldName in new[]
        {
            "Image",
            "TextoTitulo",
            "BotaoJogar",
            "BotaoConfig",
            "BotaoSair",
            "PainelConfigs"
        }

        )
        {
            Transform old = canvas.Find(oldName);
            if (old != null)
                old.gameObject.SetActive(false);
        }

        menuFont = A1ProjectFonts.Title;
        RectTransform viewport = CreateRect(ArtworkName, canvas, Vector2.zero, Vector2.zero);
        Stretch(viewport);
        // Exposed only beyond the photograph on very wide displays.
        Image matte = viewport.gameObject.AddComponent<Image>();
        matte.color = new Color(0.19f, 0.16f, 0.10f);
        matte.raycastTarget = false;
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform artwork = CreateRect("Composicao", viewport, Vector2.zero, new Vector2(2020f, 1238f));
        artwork.anchorMin = artwork.anchorMax = new Vector2(0.5f, 1f);
        artwork.pivot = new Vector2(0.5f, 1f);
        artwork.gameObject.AddComponent<MirrorMenuLayout>().Refresh();
        BuildBackdrop(artwork);
        // Measured from the supplied 2020 x 1238 image: glass centre (1000, 540).
        RectTransform glass = CreateRect("InterfaceEspelho", artwork, new Vector2(-10f, 79f), new Vector2(400f, 700f));
        A1BotaoJogar actions = new GameObject("AcoesMenu").AddComponent<A1BotaoJogar>();
        actions.transform.SetParent(glass, false);
        BuildMainPanel(glass, actions);
        BuildSettingsPanel(glass, actions);
        BuildCreditsPanel(glass, actions);
        actions.MostrarPainel("MenuPrincipal");
        if (Application.isPlaying)
        {
            Image fade = CreateImage("EntradaDoMenu", viewport, Color.black, Vector2.zero, Vector2.zero);
            Stretch(fade.rectTransform);
            fade.gameObject.AddComponent<MirrorMenuFadeIn>().Play(glass.gameObject.AddComponent<CanvasGroup>());
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        AudioListener.volume = PlayerPrefs.GetFloat("BM.Volume", 0.8f);
        if (Application.isPlaying)
            ApplySavedDisplaySettings();
    }

    private static void BuildBackdrop(Transform parent)
    {
        Image background = CreateImage("Fotografia", parent, Color.white, Vector2.zero, new Vector2(2020f, 1238f));
        Texture2D artwork = Resources.Load<Texture2D>("MenuFrameBackdrop");
        if (backgroundSprite == null && artwork != null)
            backgroundSprite = Sprite.Create(artwork, new Rect(0, 0, artwork.width, artwork.height), new Vector2(0.5f, 0.5f));
        background.sprite = backgroundSprite;
        background.preserveAspect = true;
    }

    private static void BuildMainPanel(Transform root, A1BotaoJogar actions)
    {
        RectTransform panel = CreateRect("MenuPrincipal", root, Vector2.zero, new Vector2(400f, 700f));
        // Three intentional title lines, each an independent non-wrapping text field.
        TMP_Text beyond = CreateText("TituloBeyond", panel, "Beyond", new Vector2(0, 235), new Vector2(360, 100), 88);
        TMP_Text the = CreateText("TituloThe", panel, "the", new Vector2(0, 145), new Vector2(230, 68), 57);
        TMP_Text mirror = CreateText("TituloMirror", panel, "Mirror", new Vector2(0, 55), new Vector2(410, 100), 88);
        if (Application.isPlaying)
            foreach (TMP_Text line in new[]
            {
                beyond,
                the,
                mirror
            }

            )
                line.gameObject.AddComponent<A1MenuTitleAnimator>();
        bool hasSave = PlayerPrefs.GetInt(A1BotaoJogar.SaveKey, 0) == 1;
        float y = -68f;
        if (hasSave)
        {
            CreateButton(panel, "ContinuarJogo", "Continuar", y, actions.Continuar);
            y -= 58f;
        }
        CreateButton(panel, "NovoJogo", hasSave ? "Novo jogo" : "Jogar", y, actions.Jogar);

        CreateButton(panel, "AbrirCreditos", "Créditos", y - 58f, actions.AbrirCreditos);
        CreateButton(panel, "AbrirConfiguracoes", "Configurações", y - 116f, actions.AbrirConfiguracoes);
        CreateButton(panel, "SairDoJogo", "Sair", y - 174f, actions.Sair, 210f, 30f);
    }

    private static void BuildSettingsPanel(Transform root, A1BotaoJogar actions)
    {
        RectTransform panel = CreateRect("Configuracoes", root, Vector2.zero, new Vector2(400, 700));
        CreateText("TituloConfiguracoes", panel, "Configurações", new Vector2(0, 242), new Vector2(350, 66), 42);
        CreateRule(panel, 190f);
        BuildSlider(
            panel,
            "Volume",
            "Volume",
            125f,
            PlayerPrefs.GetFloat("BM.Volume", 0.8f),
            0,
            1,
            value =>
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat("BM.Volume", value);
        },
            value => Mathf.RoundToInt(value * 100) + "%");
        BuildSlider(
            panel,
            "Sensibilidade",
            "Sensibilidade",
            20f,
            PlayerPrefs.GetFloat("BM.MouseSensitivity", 1f),
            0.3f,
            2f,
            value => PlayerPrefs.SetFloat("BM.MouseSensitivity", value),
            value => value.ToString("0.0") + "x");
        BuildToggle(panel, PlayerPrefs.GetInt("BM.Fullscreen", Screen.fullScreen ? 1 : 0) == 1);
        CreateText("ResolucaoRotulo", panel, "Resolução", new Vector2(0, -135), new Vector2(320, 40), 28);
        Button resolution = CreateButton(panel, "Resolucao", Screen.width + " × " + Screen.height, -179f, actions.CycleResolution, 300, 30);
        actions.SetResolutionLabel(resolution.GetComponentInChildren<TMP_Text>());
        CreateButton(panel, "VoltarMenu", "Voltar", -275f, actions.FecharConfiguracoes, 210, 32);
        panel.gameObject.SetActive(false);
    }

    private static void BuildCreditsPanel(Transform root, A1BotaoJogar actions)
    {
        RectTransform panel = CreateRect("Creditos", root, Vector2.zero, new Vector2(400, 700));
        CreateText("TituloCreditos", panel, "Créditos", new Vector2(0, 242), new Vector2(340, 66), 46);
        CreateRule(panel, 190f);
        CreateText("Jogo", panel, "Beyond the Mirror", new Vector2(0, 114), new Vector2(380, 55), 36);
        CreateText("MotorRotulo", panel, "Desenvolvido com", new Vector2(0, 24), new Vector2(340, 44), 25);
        CreateText("Motor", panel, "Unity", new Vector2(0, -20), new Vector2(340, 48), 35);
        CreateText("FonteRotulo", panel, "Tipografia", new Vector2(0, -102), new Vector2(340, 40), 25);
        CreateText("Fonte", panel, "IM FELL · Igino Marini", new Vector2(0, -147), new Vector2(350, 48), 28);
        CreateButton(panel, "VoltarMenu", "Voltar", -275f, actions.FecharConfiguracoes, 210, 32);
        panel.gameObject.SetActive(false);
    }

    private static Button CreateButton(Transform parent, string name, string label, float y, UnityEngine.Events.UnityAction action, float width = 350f, float fontSize = 38f)
    {
        RectTransform rect = CreateRect(name, parent, new Vector2(0, y), new Vector2(width, 54));
        Image hitArea = rect.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;
        TMP_Text text = CreateText("Rotulo", rect, label, Vector2.zero, new Vector2(width - 16, 54), fontSize);
        Button button = rect.gameObject.AddComponent<Button>();
        // The label grows inside the mirror; the hit area stays stable.
        button.targetGraphic = text;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = Gold;
        colors.pressedColor = GamePalette.GoldPressed;
        colors.fadeDuration = 0.14f;
        button.colors = colors;
        rect.gameObject.AddComponent<MirrorMenuButtonHover>();
        button.onClick.AddListener(GameAudio.PlayMenuClick);
        button.onClick.AddListener(action);
        return button;
    }

    private static void BuildSlider(Transform parent, string name, string label, float y, float initial, float min, float max, UnityEngine.Events.UnityAction<float> onChanged, System.Func<float, string> display)
    {
        RectTransform row = CreateRect(name + "Linha", parent, new Vector2(0, y), new Vector2(350, 86));
        CreateText(name + "Rotulo", row, label, new Vector2(-48, 21), new Vector2(254, 44), 30, TextAlignmentOptions.Left);
        TMP_Text valueText = CreateText(name + "Valor", row, display(initial), new Vector2(135, 21), new Vector2(80, 44), 27, TextAlignmentOptions.Right);
        RectTransform sliderRect = CreateRect(name + "Controle", row, new Vector2(0, -23), new Vector2(350, 32));
        Image hitArea = sliderRect.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;
        CreateImage("Trilho", sliderRect, GamePalette.Alpha(GamePalette.Ivory, .22f), Vector2.zero, new Vector2(330, 3));
        RectTransform fillArea = CreateRect("AreaPreenchimento", sliderRect, Vector2.zero, new Vector2(330, 3));
        Image fill = CreateImage("Preenchimento", fillArea, Gold, Vector2.zero, Vector2.zero);
        Stretch(fill.rectTransform);
        RectTransform handleArea = CreateRect("AreaPonteiro", sliderRect, Vector2.zero, new Vector2(330, 24));
        Image handle = CreateImage("Ponteiro", handleArea, Ivory, Vector2.zero, new Vector2(10, 20));
        Slider slider = sliderRect.gameObject.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.SetValueWithoutNotify(Mathf.Clamp(initial, min, max));
        slider.onValueChanged.AddListener(value =>
        {
            valueText.text = display(value);
            onChanged(value);
            GameAudio.PlayMenuAdjustment();
            PlayerPrefs.Save();
        });
    }

    private static void BuildToggle(Transform parent, bool initial)
    {
        RectTransform row = CreateRect("TelaCheiaLinha", parent, new Vector2(0, -75), new Vector2(350, 48));
        Image hitArea = row.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;
        CreateText("TelaCheiaRotulo", row, "Tela cheia", new Vector2(-35, 0), new Vector2(280, 44), 30, TextAlignmentOptions.Left);
        Image box = CreateImage("Caixa", row, GamePalette.Alpha(GamePalette.Ivory, .25f), new Vector2(155, 0), new Vector2(28, 28));
        Image check = CreateImage("Marcado", box.transform, Gold, Vector2.zero, new Vector2(16, 16));
        Toggle toggle = row.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = box;
        toggle.graphic = check;
        toggle.SetIsOnWithoutNotify(initial);
        toggle.onValueChanged.AddListener(value =>
        {
            GameAudio.PlayMenuClick();
            Screen.fullScreen = value;
            PlayerPrefs.SetInt("BM.Fullscreen", value ? 1 : 0);
            PlayerPrefs.Save();
        });
    }

    private static void CreateRule(Transform parent, float y)
    {
        CreateImage("Divisor", parent, new Color(Gold.r, Gold.g, Gold.b, 0.5f), new Vector2(0, y), new Vector2(110, 1));
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        RectTransform rect = CreateRect(name, parent, position, size);
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = menuFont != null ? menuFont : TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.color = Ivory;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.margin = new Vector4(3, 2, 3, 2);
        text.enableAutoSizing = true;
        text.fontSizeMin = fontSize * 0.65f;
        text.fontSizeMax = fontSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Truncate;
        return text;
    }

    private static Image CreateImage(string name, Transform parent, Color color, Vector2 position, Vector2 size)
    {
        Image image = CreateRect(name, parent, position, size).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void ApplySavedDisplaySettings()
    {
        bool fullscreen = PlayerPrefs.GetInt("BM.Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        Screen.SetResolution(PlayerPrefs.GetInt("BM.Width", Screen.width), PlayerPrefs.GetInt("BM.Height", Screen.height), fullscreen);
    }
}
