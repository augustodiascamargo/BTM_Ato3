using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>HUD do Ato 3: objetivo, personagem controlado, barra de fúria e avisos centrais.</summary>
public sealed class Act3Hud : MonoBehaviour
{
    static Act3Hud instance;

    TMP_Text objectiveText;
    TMP_Text characterText;
    TMP_Text bannerText;
    Image furyFill;
    TMP_Text furyLabel;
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

    static readonly Color Paper = new Color(0.93f, 0.9f, 0.82f);
    static readonly Color FuryColor = new Color(0.78f, 0.27f, 0.18f);
    static readonly Color FuryFullColor = new Color(1f, 0.78f, 0.25f);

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

    public static void SetObjective(string text) => Get().objectiveText.text = text;

    public static void SetCharacter(string name, Color color)
    {
        Act3Hud hud = Get();
        hud.characterText.text = name;
        hud.characterText.color = color;
    }

    public static void SetFury(float value, bool empowered)
    {
        Act3Hud hud = Get();
        hud.furyFill.fillAmount = Mathf.Clamp01(value);
        hud.furyFill.color = empowered ? FuryFullColor : FuryColor;
        hud.furyLabel.text = empowered ? "FÚRIA ATIVA" : "FÚRIA";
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
        Color c = count >= 8 ? FuryFullColor : count >= 5 ? new Color(1f, 0.6f, 0.3f) : Paper;
        hud.comboCount.color = c;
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
        if (bannerTimer <= 0f)
            return;
        bannerTimer -= Time.unscaledDeltaTime;
        bannerGroup.alpha = Mathf.Clamp01(bannerTimer / 0.6f);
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

        // Objetivo no canto superior direito.
        Image objectivePanel = Panel("Objetivo", transform, new Color(0.08f, 0.1f, 0.14f, 0.82f));
        Place(objectivePanel.rectTransform, new Vector2(1f, 1f), new Vector2(-36f, -36f), new Vector2(560f, 104f));
        objectiveText = Label(objectivePanel.transform, "", 24f, TextAlignmentOptions.Left);
        Stretch(objectiveText.rectTransform, 22f);

        // Personagem e fúria abaixo da vida (a vida fica em 34,-32 com 140 de altura).
        characterText = Label(transform, "", 26f, TextAlignmentOptions.Left);
        Place(characterText.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -182f), new Vector2(450f, 36f));
        characterText.fontStyle = FontStyles.Bold;

        Image furyTrack = Panel("Furia", transform, new Color(0.08f, 0.1f, 0.14f, 0.9f));
        Place(furyTrack.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -222f), new Vector2(450f, 22f));
        furyFill = Panel("Preenchimento", furyTrack.transform, FuryColor);
        Stretch(furyFill.rectTransform, 3f);
        furyFill.type = Image.Type.Filled;
        furyFill.fillMethod = Image.FillMethod.Horizontal;
        furyFill.fillAmount = 0f;
        furyFill.sprite = WhiteSprite();
        furyLabel = Label(furyTrack.transform, "FÚRIA", 15f, TextAlignmentOptions.Center);
        Stretch(furyLabel.rectTransform, 0f);

        defenseText = Label(transform, "", 18f, TextAlignmentOptions.Left);
        Place(defenseText.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -252f), new Vector2(450f, 28f));

        // Combo (lado direito, no meio da tela).
        GameObject comboRoot = new GameObject("Combo", typeof(RectTransform), typeof(CanvasGroup));
        comboRoot.transform.SetParent(transform, false);
        comboGroup = comboRoot.GetComponent<CanvasGroup>();
        comboGroup.alpha = 0f;
        comboGroup.blocksRaycasts = false;
        Place((RectTransform)comboRoot.transform, new Vector2(1f, 0.55f), new Vector2(-60f, 0f), new Vector2(300f, 170f));
        TMP_Text comboLabel = Label(comboRoot.transform, "COMBO", 20f, TextAlignmentOptions.Right);
        Place(comboLabel.rectTransform, new Vector2(1f, 1f), new Vector2(0f, -84f), new Vector2(300f, 26f));
        comboLabel.characterSpacing = 6f;
        comboCount = Label(comboRoot.transform, "", 76f, TextAlignmentOptions.Right);
        Place(comboCount.rectTransform, new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(300f, 84f));
        comboCount.rectTransform.pivot = new Vector2(1f, 0.5f);
        comboCount.fontStyle = FontStyles.Bold;
        comboCount.outlineWidth = 0.15f;
        comboCount.outlineColor = new Color32(0, 0, 0, 220);
        Image timerTrack = Panel("Tempo", comboRoot.transform, new Color(1f, 1f, 1f, 0.15f));
        Place(timerTrack.rectTransform, new Vector2(1f, 1f), new Vector2(0f, -116f), new Vector2(220f, 5f));
        Image timerFill = Panel("Preenchimento", timerTrack.transform, Paper);
        comboTimer = timerFill.rectTransform;
        comboTimer.anchorMin = Vector2.zero;
        comboTimer.anchorMax = Vector2.one;
        comboTimer.offsetMin = comboTimer.offsetMax = Vector2.zero;
        comboHint = Label(comboRoot.transform, "", 22f, TextAlignmentOptions.Right);
        Place(comboHint.rectTransform, new Vector2(1f, 1f), new Vector2(0f, -128f), new Vector2(300f, 32f));
        comboHint.color = FuryFullColor;
        comboHint.fontStyle = FontStyles.Bold;

        // Aviso central.
        GameObject bannerRoot = new GameObject("Aviso", typeof(RectTransform), typeof(CanvasGroup));
        bannerRoot.transform.SetParent(transform, false);
        bannerGroup = bannerRoot.GetComponent<CanvasGroup>();
        bannerGroup.alpha = 0f;
        bannerGroup.blocksRaycasts = false;
        Place((RectTransform)bannerRoot.transform, new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1200f, 80f));
        bannerText = Label(bannerRoot.transform, "", 34f, TextAlignmentOptions.Center);
        Stretch(bannerText.rectTransform, 0f);
        bannerText.fontStyle = FontStyles.Bold;
    }

    static Sprite whiteSprite;
    static Sprite WhiteSprite()
    {
        if (whiteSprite == null)
            whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
        return whiteSprite;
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
        label.font = TMP_Settings.defaultFontAsset;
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
