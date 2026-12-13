using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD do Ato 3 com a arte do time (Resources/HUD):
/// - canto superior esquerdo: orbe-pássaro (furtividade azul / escondida verde com Elisa, fúria vermelha com Ethan),
///   barra de vida verde e o ícone de câmera (acende quando algum guarda está vendo a jogadora);
/// - canto superior direito: espelho com a silhueta de quem está no controle e o objetivo numa caixa de madeira;
/// - combo numa caixa pequena à direita e avisos no centro.
/// O objetivo funciona como no Ato 1: o Tab mostra/esconde a caixa (antes o Tab travava a mira).
/// Quando o objetivo muda, a caixa aparece sozinha por alguns segundos e depois some.
/// A API estática é a mesma de antes, então Act3Mission, Act3Fury, Act3Character etc. não mudam.
/// </summary>
public sealed class Act3Hud : MonoBehaviour
{
    static Act3Hud instance;

    // Faixa da barra de vida dentro da imagem (medida no PNG de 2320 px: o verde vai de 211 a 2147).
    const float HealthFillStart = 0.091f;
    const float HealthFillRange = 0.834f;

    TMP_Text objectiveText;
    Image objectivePanel;
    TMP_Text objectiveHint;
    const float ObjectiveShowSeconds = 6f;
    float objectiveTimer;
    bool objectivePinned;
    bool objectiveForced;
    TMP_Text characterText;
    TMP_Text bannerText;
    TMP_Text defenseText;
    Image damageFlash;
    float damageTimer;
    CanvasGroup bannerGroup;
    float bannerTimer;
    CanvasGroup comboGroup;
    TMP_Text comboCount;
    TMP_Text comboHint;
    RectTransform comboTimer;
    float comboPop;

    Image orb;
    Image orbGlow;
    TMP_Text furyHint;
    TMP_Text statusText;
    Image healthFill;
    Image cameraIcon;
    Image portrait;
    RectTransform portraitRect;
    float portraitFlip;

    float furyValue;
    bool furyEmpowered;
    float shownHealth = 1f;
    float shownStealth = 1f;
    bool teamHudHidden;
    PlayerHealth health;
    PlayerController controller;

    static readonly Color Paper = new Color(0.93f, 0.9f, 0.82f);
    static readonly Color Gold = new Color(1f, 0.78f, 0.25f);

    public static Act3Hud Get()
    {
        if (instance == null)
            instance = new GameObject("Act3_HUD").AddComponent<Act3Hud>();
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        Build();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    /// <summary>Mostra/esconde a HUD inteira (a apresentação de combate esconde durante a cena).</summary>
    public static void SetVisible(bool visible)
    {
        if (instance != null && instance.TryGetComponent(out Canvas canvas))
            canvas.enabled = visible;
    }

    /// <summary>
    /// Troca o objetivo. Texto novo aparece por alguns segundos; depois só com o Tab.
    /// alwaysShow deixa a caixa fixa na tela (ex.: "Pressione R para tentar de novo").
    /// </summary>
    public static void SetObjective(string text, bool alwaysShow = false)
    {
        Act3Hud hud = Get();
        text = text ?? "";
        if (hud.objectiveText.text != text)
            hud.objectiveTimer = ObjectiveShowSeconds;
        hud.objectiveText.text = text;
        hud.objectiveForced = alwaysShow;
        hud.UpdateObjectiveBox();
    }

    void UpdateObjectiveBox()
    {
        bool hasText = !string.IsNullOrEmpty(objectiveText.text);
        bool cutscene = Act3Cards.IsPlaying || Act3CombatIntro.IsPlaying;
        // Tab: mesmo atalho do Ato 1 (lá abre o painel de objetivo/inventário).
        if (!cutscene && Input.GetKeyDown(KeyCode.Tab))
        {
            objectivePinned = !objectivePinned;
            objectiveTimer = 0f;
        }
        if (objectiveTimer > 0f)
            objectiveTimer -= Time.unscaledDeltaTime;
        bool show = hasText && (objectivePinned || objectiveForced || objectiveTimer > 0f);
        if (objectivePanel.gameObject.activeSelf != show)
            objectivePanel.gameObject.SetActive(show);
        if (objectiveHint != null)
            objectiveHint.text = hasText && !cutscene ? (show ? "TAB  ·  ESCONDER OBJETIVO" : "TAB  ·  OBJETIVO") : "";
    }

    public static void SetCharacter(string name, Color color)
    {
        Act3Hud hud = Get();
        bool ethan = name.ToUpperInvariant().StartsWith("ETHAN");
        Sprite next = Sprite(ethan ? "Indicador_Ethan" : "Indicador_Elisa");
        if (hud.portrait.sprite != next)
        {
            hud.portrait.sprite = next;
            hud.portraitFlip = 1f; // gira o espelho quando a alma troca de corpo
        }
        hud.characterText.text = ethan ? "ETHAN" : "ELISA";
        hud.characterText.color = color;
    }

    public static void SetFury(float value, bool empowered)
    {
        Act3Hud hud = Get();
        hud.furyValue = Mathf.Clamp01(value);
        hud.furyEmpowered = empowered;
    }

    public static void SetDefense(int remaining, int max, bool broken, bool active)
    {
        Act3Hud hud = Get();
        if (broken)
        {
            hud.defenseText.text = "<color=#E0503A>DEFESA QUEBRADA</color>";
            return;
        }
        string pips = "<color=#E8E2D0>" + new string('I', Mathf.Max(0, remaining)) + "</color><color=#555555>" +
                      new string('I', Mathf.Max(0, max - remaining)) + "</color>";
        hud.defenseText.text = (active ? "<color=#9FC8FF>DEFENDENDO</color>  " : "DEFESA  ") + "<b>" + pips + "</b>";
    }

    /// <summary>Contador de combo (Act3FreeFlow): número, tempo restante (0 a 1) e dica do especial.</summary>
    public static void SetCombo(int count, float timeLeft, string hint, bool changed)
    {
        Act3Hud hud = Get();
        hud.comboGroup.alpha = count >= 2 ? 1f : Mathf.MoveTowards(hud.comboGroup.alpha, 0f, Time.unscaledDeltaTime * 3f);
        if (count >= 2)
            hud.comboCount.text = "×" + count;
        hud.comboTimer.anchorMax = new Vector2(Mathf.Clamp01(timeLeft), 1f);
        hud.comboHint.text = hint;
        if (changed && count >= 2)
            hud.comboPop = 1f;
        hud.comboCount.color = count >= 8 ? Gold : count >= 5 ? new Color(1f, 0.6f, 0.3f) : Paper;
    }

    public static void Flash(string text, float seconds = 2.5f)
    {
        Act3Hud hud = Get();
        hud.bannerText.text = text;
        hud.bannerTimer = seconds;
        hud.bannerGroup.alpha = 1f;
    }

    public static void DamageFlash(float strength = 0.35f)
    {
        Act3Hud hud = Get();
        hud.damageTimer = 0.35f;
        Color c = hud.damageFlash.color;
        c.a = strength;
        hud.damageFlash.color = c;
    }

    void Update()
    {
        UpdateTopLeft();
        UpdatePortrait();
        UpdateObjectiveBox();

        if (comboPop > 0f)
        {
            comboPop = Mathf.Max(0f, comboPop - Time.unscaledDeltaTime * 5f);
            comboCount.rectTransform.localScale = Vector3.one * (1f + 0.35f * comboPop);
        }
        if (damageTimer > 0f)
        {
            damageTimer -= Time.unscaledDeltaTime;
            Color c = damageFlash.color;
            c.a = Mathf.Max(0f, c.a - Time.unscaledDeltaTime * 1.2f);
            damageFlash.color = c;
        }
        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.unscaledDeltaTime;
            bannerGroup.alpha = Mathf.Clamp01(bannerTimer / 0.6f);
        }
    }

    void UpdateTopLeft()
    {
        if (health == null)
        {
            health = FindAnyObjectByType<PlayerHealth>();
            if (health != null)
                health.TryGetComponent(out controller);
        }
        HideTeamHealthPanel();

        // Vida: a parte verde é uma imagem "Filled" por cima da moldura vazia.
        float life = health != null && health.MaxHealth > 0f ? Mathf.Clamp01(health.CurrentHealth / health.MaxHealth) : 1f;
        shownHealth = Mathf.MoveTowards(shownHealth, life, Time.unscaledDeltaTime * 1.5f);
        healthFill.fillAmount = life <= 0f && shownHealth <= 0.001f ? 0f : HealthFillStart + shownHealth * HealthFillRange;

        bool ethan = Act3Character.Instance != null && Act3Character.Instance.Current == Act3Character.Who.Ethan;
        float detection = FactoryGuardAI.HighestDetection(out bool seen);

        if (ethan)
        {
            // Ethan: orbe de fúria; quando a fúria está ativa ele brilha pulsando.
            orb.sprite = Step("Orbe_Furia", furyValue);
            cameraIcon.enabled = false;
            bool ready = Act3Fury.Instance != null && Act3Fury.Instance.Ready;
            float pulse = furyEmpowered ? 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f)
                : ready ? 0.3f + 0.25f * Mathf.Sin(Time.unscaledTime * 4f) : 0f;
            orbGlow.color = new Color(1f, 0.55f, 0.2f, Mathf.Max(0f, pulse));
            furyHint.text = "";
            statusText.text = BTMHudStatus.Fury(furyValue, ready, furyEmpowered,
                Act3Fury.Instance != null ? Act3Fury.Instance.ActivateKey.ToString() : "R");
            statusText.color = BTMHudStatus.FuryColor(ready, furyEmpowered);
        }
        else
        {
            // Elisa: orbe de furtividade (cheio = ninguém desconfia). Agachada e sem ser vista, fica verde.
            shownStealth = Mathf.MoveTowards(shownStealth, 1f - detection, Time.unscaledDeltaTime * 2f);
            bool hidden = controller != null && controller.IsCrouching && !seen;
            orb.sprite = Step(hidden ? "Orbe_Escondida" : "Orbe_Furtividade", shownStealth);
            cameraIcon.enabled = true;
            furyHint.text = "";
            statusText.text = BTMHudStatus.Stealth(seen ? Mathf.Max(detection, 0.03f) : detection);
            statusText.color = BTMHudStatus.StealthColor(seen ? Mathf.Max(detection, 0.03f) : detection);
            cameraIcon.sprite = Sprite(seen ? "Camera_Ligada" : "Camera_Desligada");
            orbGlow.color = seen ? new Color(1f, 0.15f, 0.1f, 0.25f + 0.2f * Mathf.Sin(Time.unscaledTime * 10f)) : Color.clear;
        }
    }

    void UpdatePortrait()
    {
        if (portraitFlip <= 0f)
            return;
        portraitFlip = Mathf.Max(0f, portraitFlip - Time.unscaledDeltaTime * 2f);
        float y = Mathf.Abs(Mathf.Cos(portraitFlip * Mathf.PI));
        portraitRect.localScale = new Vector3(Mathf.Max(0.05f, y), 1f, 1f);
    }

    /// <summary>Esconde só a moldura e o painel de vida do script do time (o resto, como o dano na tela, continua).</summary>
    void HideTeamHealthPanel()
    {
        if (teamHudHidden)
            return;
        GameObject teamHud = GameObject.Find("HealthHUD");
        if (teamHud == null)
            return;
        foreach (Transform child in teamHud.transform)
            if (child.name == "MolduraDaVida" || child.name == "PainelDeVida")
                child.gameObject.SetActive(false);
        teamHudHidden = true;
    }

    static Sprite Step(string prefix, float value)
    {
        int step = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(value) * 4f), 0, 4) * 25;
        return Sprite(prefix + "_" + step);
    }

    static readonly System.Collections.Generic.Dictionary<string, Sprite> cache =
        new System.Collections.Generic.Dictionary<string, Sprite>();

    static Sprite Sprite(string name)
    {
        if (!cache.TryGetValue(name, out Sprite sprite) || sprite == null)
        {
            sprite = Resources.Load<Sprite>("HUD/" + name);
            cache[name] = sprite;
        }
        return sprite;
    }

    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Flash vermelho ao levar dano (fica atrás de todo o resto).
        damageFlash = Panel("Flash_Dano", transform, new Color(0.75f, 0.05f, 0.03f, 0f));
        Stretch(damageFlash.rectTransform, 0f);
        damageFlash.rectTransform.offsetMin = damageFlash.rectTransform.offsetMax = Vector2.zero;

        // --- Canto superior esquerdo: barra de vida, orbe e câmera (como no Exemplos/Fábrica.png).
        Image healthBack = Art("Vida", transform, "Vida_Vazia");
        Place(healthBack.rectTransform, new Vector2(0f, 1f), new Vector2(178f, -52f), new Vector2(790f, 92f));
        healthFill = Art("Preenchimento", healthBack.transform, "Vida_Cheia");
        Stretch(healthFill.rectTransform, 0f);
        healthFill.rectTransform.offsetMin = healthFill.rectTransform.offsetMax = Vector2.zero;
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillAmount = 1f;

        orbGlow = Panel("Brilho_Orbe", transform, Color.clear);
        orbGlow.sprite = GlowSprite();
        Place(orbGlow.rectTransform, new Vector2(0f, 1f), new Vector2(42f, -26f), new Vector2(150f, 150f));
        orb = Art("Orbe", transform, "Orbe_Furtividade_100");
        Place(orb.rectTransform, new Vector2(0f, 1f), new Vector2(14f, -18f), new Vector2(205f, 159f));

        // Câmera embaixo do orbe e o estado ("DISCRETO", "FÚRIA · 40%"...) ao lado, como nos Atos 1 e 2.
        cameraIcon = Art("Camera", transform, "Camera_Desligada");
        Place(cameraIcon.rectTransform, new Vector2(0f, 1f), new Vector2(64f, -170f), new Vector2(104f, 80f));
        statusText = Label(transform, "", 21f, TextAlignmentOptions.MidlineLeft);
        Place(statusText.rectTransform, new Vector2(0f, 1f), new Vector2(214f, -122f), new Vector2(560f, 32f));
        BTMHudStatus.Style(statusText);

        furyHint = Label(transform, "", 17f, TextAlignmentOptions.Center);
        Place(furyHint.rectTransform, new Vector2(0f, 1f), new Vector2(14f, -176f), new Vector2(205f, 26f));
        furyHint.color = new Color(1f, 0.78f, 0.45f);
        furyHint.characterSpacing = 3f;
        furyHint.outlineWidth = 0.2f;
        furyHint.outlineColor = new Color32(0, 0, 0, 220);

        defenseText = Label(transform, "", 18f, TextAlignmentOptions.Left);
        Place(defenseText.rectTransform, new Vector2(0f, 1f), new Vector2(350f, -150f), new Vector2(450f, 28f));
        defenseText.outlineWidth = 0.2f;
        defenseText.outlineColor = new Color32(0, 0, 0, 200);

        // --- Canto superior direito: espelho com a silhueta e, embaixo, o objetivo na caixa de madeira.
        portrait = Art("Espelho", transform, "Indicador_Elisa");
        portraitRect = portrait.rectTransform;
        Place(portraitRect, new Vector2(1f, 1f), new Vector2(-40f, -20f), new Vector2(165f, 180f));
        portraitRect.pivot = new Vector2(0.5f, 1f);
        portraitRect.anchoredPosition = new Vector2(-40f - 82.5f, -20f);
        characterText = Label(transform, "ELISA", 18f, TextAlignmentOptions.Center);
        Place(characterText.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -200f), new Vector2(165f, 26f));
        characterText.font = Act3Fonts.Title;
        characterText.characterSpacing = 4f;
        characterText.outlineWidth = 0.2f;
        characterText.outlineColor = new Color32(0, 0, 0, 220);

        objectivePanel = Art("Objetivo", transform, "Caixa_Grande");
        objectivePanel.type = Image.Type.Sliced;
        objectivePanel.pixelsPerUnitMultiplier = 4.5f;
        Place(objectivePanel.rectTransform, new Vector2(1f, 1f), new Vector2(-226f, -24f), new Vector2(600f, 150f));
        objectiveText = Label(objectivePanel.transform, "", 22f, TextAlignmentOptions.MidlineLeft);
        Stretch(objectiveText.rectTransform, 0f);
        objectiveText.rectTransform.offsetMin = new Vector2(44f, 30f);
        objectiveText.rectTransform.offsetMax = new Vector2(-44f, -30f);
        objectiveText.enableAutoSizing = true;
        objectiveText.fontSizeMin = 15f;
        objectiveText.fontSizeMax = 22f;
        objectivePanel.gameObject.SetActive(false);
        // Atalho no canto inferior esquerdo, como no Ato 1 ("TAB · OBJETIVO / INVENTÁRIO").
        objectiveHint = Label(transform, "", 18f, TextAlignmentOptions.Left);
        Place(objectiveHint.rectTransform, new Vector2(0f, 0f), new Vector2(28f, 22f), new Vector2(520f, 30f));
        objectiveHint.fontStyle = FontStyles.Bold;
        objectiveHint.characterSpacing = 2f;
        objectiveHint.color = new Color(0.91f, 0.79f, 0.55f);
        objectiveHint.outlineWidth = 0.2f;
        objectiveHint.outlineColor = new Color32(0, 0, 0, 220);

        // --- Combo (lado direito, no meio da tela) numa caixa pequena.
        GameObject comboRoot = new GameObject("Combo", typeof(RectTransform), typeof(CanvasGroup));
        comboRoot.transform.SetParent(transform, false);
        comboGroup = comboRoot.GetComponent<CanvasGroup>();
        comboGroup.alpha = 0f;
        comboGroup.blocksRaycasts = false;
        Place((RectTransform)comboRoot.transform, new Vector2(1f, 0.55f), new Vector2(-40f, 0f), new Vector2(300f, 220f));
        Image comboBox = Art("Caixa", comboRoot.transform, "Caixa_Pequena");
        comboBox.type = Image.Type.Sliced;
        comboBox.pixelsPerUnitMultiplier = 4.5f;
        Stretch(comboBox.rectTransform, 0f);
        comboBox.rectTransform.offsetMin = comboBox.rectTransform.offsetMax = Vector2.zero;
        TMP_Text comboLabel = Label(comboRoot.transform, "COMBO", 20f, TextAlignmentOptions.Center);
        Place(comboLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(240f, 26f));
        comboLabel.characterSpacing = 6f;
        comboLabel.font = Act3Fonts.Title;
        comboCount = Label(comboRoot.transform, "", 70f, TextAlignmentOptions.Center);
        Place(comboCount.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(240f, 80f));
        comboCount.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        comboCount.rectTransform.anchoredPosition = new Vector2(0f, -98f);
        comboCount.font = Act3Fonts.Title;
        comboCount.outlineWidth = 0.15f;
        comboCount.outlineColor = new Color32(0, 0, 0, 220);
        Image timerTrack = Panel("Tempo", comboRoot.transform, new Color(1f, 1f, 1f, 0.15f));
        Place(timerTrack.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(200f, 5f));
        Image timerFill = Panel("Preenchimento", timerTrack.transform, Paper);
        comboTimer = timerFill.rectTransform;
        comboTimer.anchorMin = Vector2.zero;
        comboTimer.anchorMax = Vector2.one;
        comboTimer.offsetMin = comboTimer.offsetMax = Vector2.zero;
        comboHint = Label(comboRoot.transform, "", 18f, TextAlignmentOptions.Center);
        Place(comboHint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -152f), new Vector2(240f, 40f));
        comboHint.color = Gold;
        comboHint.fontStyle = FontStyles.Bold;
        comboHint.enableAutoSizing = true;
        comboHint.fontSizeMin = 12f;
        comboHint.fontSizeMax = 18f;

        // --- Aviso central.
        GameObject bannerRoot = new GameObject("Aviso", typeof(RectTransform), typeof(CanvasGroup));
        bannerRoot.transform.SetParent(transform, false);
        bannerGroup = bannerRoot.GetComponent<CanvasGroup>();
        bannerGroup.alpha = 0f;
        bannerGroup.blocksRaycasts = false;
        Place((RectTransform)bannerRoot.transform, new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1200f, 80f));
        bannerText = Label(bannerRoot.transform, "", 34f, TextAlignmentOptions.Center);
        Stretch(bannerText.rectTransform, 0f);
        bannerText.fontStyle = FontStyles.Bold;
        bannerText.outlineWidth = 0.2f;
        bannerText.outlineColor = new Color32(0, 0, 0, 220);
    }

    static Sprite glowSprite;
    /// <summary>Mancha radial suave para o brilho do orbe (vermelho quando é vista, laranja na fúria).</summary>
    static Sprite GlowSprite()
    {
        if (glowSprite != null)
            return glowSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        glowSprite = UnityEngine.Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return glowSprite;
    }

    static Image Art(string name, Transform parent, string sprite)
    {
        Image image = Panel(name, parent, Color.white);
        image.sprite = Sprite(sprite);
        image.preserveAspect = true;
        return image;
    }

    static Image Panel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static TMP_Text Label(Transform parent, string text, float size, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text label = go.GetComponent<TMP_Text>();
        label.font = Act3Fonts.Body;
        label.text = text;
        label.fontSize = size;
        label.color = Paper;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        return label;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    static void Stretch(RectTransform rect, float padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding * 0.5f);
        rect.offsetMax = new Vector2(-padding, -padding * 0.5f);
    }
}
