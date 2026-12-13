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
        // Fundo noturno da cidade cobrindo a tela inteira (antes era um papel bege com molduras).
        Image matte = viewport.gameObject.AddComponent<Image>();
        matte.color = new Color(0.035f, 0.035f, 0.045f);
        matte.raycastTarget = false;
        viewport.gameObject.AddComponent<RectMask2D>();
        BuildCityBackdrop(viewport);
        RectTransform artwork = CreateRect("Composicao", viewport, Vector2.zero, new Vector2(2020f, 1238f));
        artwork.anchorMin = artwork.anchorMax = new Vector2(0.5f, 1f);
        artwork.pivot = new Vector2(0.5f, 1f);
        artwork.gameObject.AddComponent<MirrorMenuLayout>().Refresh();
        BuildBackdrop(artwork);
        // O vidro do espelho ornamentado (HUD/Indicador_Espelho) fica no centro da composição.
        RectTransform glass = CreateRect("InterfaceEspelho", artwork, Vector2.zero, new Vector2(400f, 700f));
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

    // Medidas do vidro em HUD/Indicador_Espelho (1366 × 1488): centro (698, 760), raios 338 × 444 px.
    private static readonly Vector2 MirrorSize = new Vector2(1248f, 1359f);
    private static readonly Vector2 GlassOffsetInMirror = new Vector2(0.011f, -0.011f);
    private static readonly Vector2 GlassRadius = new Vector2(309f, 405f);
    private static Sprite glassShadeSprite;

    private static void BuildCityBackdrop(RectTransform viewport)
    {
        Texture2D city = Resources.Load<Texture2D>("MenuTitleBackdrop");
        if (city == null) return;
        if (backgroundSprite == null)
            backgroundSprite = Sprite.Create(city, new Rect(0, 0, city.width, city.height), new Vector2(0.5f, 0.5f));
        Image photo = CreateImage("Cidade", viewport, new Color(0.62f, 0.6f, 0.62f), Vector2.zero, Vector2.zero);
        photo.sprite = backgroundSprite;
        Stretch(photo.rectTransform);
        AspectRatioFitter fitter = photo.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = (float)city.width / city.height;
        // Escurece as bordas para o espelho ser o centro da tela.
        Image vignette = CreateImage("Vinheta", viewport, new Color(0f, 0f, 0f, 0.78f), Vector2.zero, Vector2.zero);
        vignette.sprite = SoftEllipse(true);
        Stretch(vignette.rectTransform);
    }

    private static void BuildBackdrop(Transform parent)
    {
        Sprite mirrorSprite = Resources.Load<Sprite>("HUD/Indicador_Espelho");
        if (mirrorSprite == null) return;
        Vector2 offset = new Vector2(-GlassOffsetInMirror.x * MirrorSize.x, -GlassOffsetInMirror.y * MirrorSize.y);
        Image shadow = CreateImage("SombraEspelho", parent, new Color(0f, 0f, 0f, 0.55f), offset + new Vector2(14f, -18f), MirrorSize * 1.02f);
        shadow.sprite = mirrorSprite;
        Image mirror = CreateImage("Espelho", parent, Color.white, offset, MirrorSize);
        mirror.sprite = mirrorSprite;
        // Vidro escurecido: o texto marfim fica legível e o espelho parece refletir a noite.
        Image shade = CreateImage("VidroEscuro", parent, new Color(0.02f, 0.03f, 0.04f, 0.72f), Vector2.zero, GlassRadius * 2f - new Vector2(6f, 6f));
        shade.sprite = SoftEllipse(false);
    }

    /// <summary>Elipse suave gerada em código: cheia no centro (vidro) ou vazia no centro (vinheta).</summary>
    private static Sprite SoftEllipse(bool inverted)
    {
        if (!inverted && glassShadeSprite != null) return glassShadeSprite;
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = inverted
                    ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.35f, d))
                    : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, d)) * 0.75f - (d > 1f ? 1f : 0f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        if (!inverted) glassShadeSprite = sprite;
        return sprite;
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
        CreateButton(panel, "SairDoJogo", "Sair", y - 174f, actions.Sair, 210f, 28f);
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
        // Lista com as resoluções que o monitor aceita (Screen.resolutions): clica e escolhe, em vez de ir trocando uma a uma.
        RectTransform list = BuildResolutionList(panel.parent, actions);
        Button resolution = CreateButton(panel, "Resolucao", Screen.width + " × " + Screen.height + "  ▾", -179f, () => OpenResolutionList(list, actions), 300, 28);
        actions.SetResolutionLabel(resolution.GetComponentInChildren<TMP_Text>());
        // Qualidade gráfica (BTMGraphicsQuality): Baixa para computadores mais fracos.
        TMP_Text qualityLabel = null;
        Button quality = CreateButton(panel, "QualidadeGrafica", "Gráficos: " + BTMGraphicsQuality.LevelName, -232f, () =>
        {
            BTMGraphicsQuality.Cycle();
            if (qualityLabel != null) qualityLabel.text = "Gráficos: " + BTMGraphicsQuality.LevelName;
        }, 300, 28);
        qualityLabel = quality.GetComponentInChildren<TMP_Text>();
        CreateButton(panel, "VoltarMenu", "Voltar", -292f, actions.FecharConfiguracoes, 210, 28);
        panel.gameObject.SetActive(false);
    }

    /// <summary>
    /// Painel com a lista rolável das resoluções do monitor (da maior para a menor). Escolher uma aplica na hora,
    /// grava em BM.Width/BM.Height e volta para as configurações.
    /// </summary>
    private static RectTransform BuildResolutionList(Transform root, A1BotaoJogar actions)
    {
        RectTransform panel = CreateRect("ListaResolucoes", root, Vector2.zero, new Vector2(400, 700));
        CreateText("TituloResolucoes", panel, "Resolução", new Vector2(0, 242), new Vector2(300, 60), 40);
        CreateRule(panel, 196f);

        RectTransform viewport = CreateRect("Rolagem", panel, new Vector2(0, -10), new Vector2(300, 360));
        Image viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.25f);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = CreateRect("Conteudo", viewport, Vector2.zero, new Vector2(300, 0));
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 0f);
        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;

        var resolutions = A1BotaoJogar.AvailableResolutions();
        const float row = 46f;
        for (int i = 0; i < resolutions.Count; i++)
        {
            Resolution r = resolutions[i];
            Button option = CreateButton(content, "Resolucao_" + r.width + "x" + r.height, r.width + " × " + r.height, 0f, () =>
            {
                actions.ApplyResolution(r);
                actions.MostrarPainel("Configuracoes");
            }, 280, 24);
            RectTransform optionRect = option.GetComponent<RectTransform>();
            optionRect.anchorMin = optionRect.anchorMax = new Vector2(0.5f, 1f);
            optionRect.pivot = new Vector2(0.5f, 1f);
            optionRect.sizeDelta = new Vector2(280, row - 6f);
            optionRect.anchoredPosition = new Vector2(0f, -6f - i * row);
        }
        content.sizeDelta = new Vector2(0f, resolutions.Count * row + 6f);

        CreateButton(panel, "VoltarConfiguracoes", "Voltar", -255f, () => actions.MostrarPainel("Configuracoes"), 210, 28);
        panel.gameObject.SetActive(false);
        return panel;
    }

    private static void OpenResolutionList(RectTransform list, A1BotaoJogar actions)
    {
        if (list == null) return;
        actions.MostrarPainel("ListaResolucoes");
        // Leva a lista até a resolução atual.
        ScrollRect scroll = list.GetComponentInChildren<ScrollRect>();
        if (scroll == null) return;
        var resolutions = A1BotaoJogar.AvailableResolutions();
        int index = resolutions.FindIndex(r => r.width == Screen.width && r.height == Screen.height);
        Canvas.ForceUpdateCanvases();
        if (index >= 0 && resolutions.Count > 1)
            scroll.verticalNormalizedPosition = 1f - index / (float)(resolutions.Count - 1);
    }

    private static void BuildCreditsPanel(Transform root, A1BotaoJogar actions)
    {
        RectTransform panel = CreateRect("Creditos", root, Vector2.zero, new Vector2(400, 700));
        CreateText("TituloCreditos", panel, "Créditos", new Vector2(0, 242), new Vector2(340, 66), 46);
        CreateRule(panel, 190f);
        // Equipe do Beyond the Mirror. Cada nome numa linha (o validador do menu exige linha única dentro do vidro).
        TMP_Text devs = CreateText("DesenvolvedoresRotulo", panel, "Desenvolvedores", new Vector2(0, 178), new Vector2(300, 34), 26);
        devs.color = Gold;
        string[] developers = { "Augusto Dias", "Enrique Ferreira", "Igor Justino" };
        for (int i = 0; i < developers.Length; i++)
            CreateText("Desenvolvedor" + (i + 1), panel, developers[i], new Vector2(0, 144 - i * 32), new Vector2(320, 30), 25);
        TMP_Text artists = CreateText("ArtistasRotulo", panel, "Artistas", new Vector2(0, 32), new Vector2(300, 34), 26);
        artists.color = Gold;
        string[] artistNames = { "Augusto Dias", "Ingryd Vitoria", "Matheus Pellegrinelli", "Nathalia Brunelli", "Rafael Rodrigues" };
        for (int i = 0; i < artistNames.Length; i++)
            CreateText("Artista" + (i + 1), panel, artistNames[i], new Vector2(0, -2 - i * 32), new Vector2(320, 30), 25);
        CreateText("Motor", panel, "Feito com Unity · Fonte IM FELL", new Vector2(0, -184), new Vector2(330, 28), 19);
        CreateButton(panel, "VoltarMenu", "Voltar", -262f, actions.FecharConfiguracoes, 210, 28);
        panel.gameObject.SetActive(false);
    }

    private static Button CreateButton(Transform parent, string name, string label, float y, UnityEngine.Events.UnityAction action, float width = 350f, float fontSize = 30f)
    {
        RectTransform rect = CreateRect(name, parent, new Vector2(0, y), new Vector2(width, 50));
        Image plate = rect.gameObject.AddComponent<Image>();
        TMP_Text text = CreateText("Rotulo", rect, label, Vector2.zero, new Vector2(width - 40, 44), fontSize);
        Button button = rect.gameObject.AddComponent<Button>();
        // Placa de madeira com moldura de cobre (BTMButtonSkin), a mesma da pausa e das telas de derrota.
        BTMButtonSkin.Apply(button, plate, text, 50f);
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
            // Janela sem borda em tela cheia ou janela comum, mantendo a resolução escolhida.
            Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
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
        int width = PlayerPrefs.GetInt("BM.Width", Screen.width), height = PlayerPrefs.GetInt("BM.Height", Screen.height);
        // Resolução gravada que o monitor atual não aceita (trocou de monitor): fica na atual.
        if (!A1BotaoJogar.AvailableResolutions().Exists(r => r.width == width && r.height == height))
        {
            width = Screen.width;
            height = Screen.height;
        }
        Screen.SetResolution(width, height, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }
}
