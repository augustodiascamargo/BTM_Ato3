using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Aviso de interação discreto: um selo redondo com a tecla ("E") flutuando em cima do objeto,
/// uma palavra curta embaixo (ex.: "Sabotar") e um anel que enche quando a ação é de segurar.
/// Quem quer mostrar o aviso chama <see cref="Request"/> a cada quadro; vence o pedido mais perto do jogador.
/// Sem pedidos no quadro, o selo some suavemente.
/// </summary>
// Depois da câmera, da colisão (50) e do tremor (Act3Juice, 1000): projeta com a câmera final do quadro.
[DefaultExecutionOrder(1100)]
public sealed class Act3InteractMarker : MonoBehaviour
{
    static Act3InteractMarker instance;

    static readonly Color Parchment = new Color(0.93f, 0.9f, 0.82f);
    static readonly Color Bronze = new Color(0.72f, 0.55f, 0.36f);
    static readonly Color Ink = new Color(0.07f, 0.075f, 0.09f, 0.82f);

    RectTransform root;
    CanvasGroup group;
    Image ring;
    Image progress;
    TMP_Text key;
    TMP_Text label;

    // Pedido escolhido neste quadro.
    bool hasRequest;
    Vector3 point;
    string text;
    string keyText;
    float fill;
    float bestDistance;
    // O que está sendo mostrado (continua no lugar enquanto o selo some).
    Vector3 shownPoint;
    float pop;

    /// <summary>
    /// Pede o aviso neste quadro. <paramref name="hold"/> entre 0 e 1 desenha o anel de "segurar"; negativo, sem anel.
    /// </summary>
    public static void Request(Vector3 worldPoint, string action, float hold = -1f, string keyName = "E")
    {
        if (Act3Cards.IsPlaying || Act3CombatIntro.IsPlaying)
            return;
        Act3InteractMarker m = Get();
        float distance = float.MaxValue;
        GameObject player = PlayerObject();
        if (player != null)
            distance = (worldPoint - player.transform.position).sqrMagnitude;
        if (m.hasRequest && distance >= m.bestDistance)
            return;
        m.hasRequest = true;
        m.bestDistance = distance;
        m.point = worldPoint;
        m.text = action;
        m.keyText = keyName;
        m.fill = hold;
    }

    /// <summary>Tecla do selo à mostra no último quadro (null sem selo). Usado pelos validadores.</summary>
    public static string ShownKey { get; private set; }

    static GameObject cachedPlayer;
    static GameObject PlayerObject()
    {
        if (cachedPlayer == null)
            cachedPlayer = GameObject.FindGameObjectWithTag("Player");
        return cachedPlayer;
    }

    static Act3InteractMarker Get()
    {
        if (instance == null)
            instance = new GameObject("Act3_AvisoInteracao").AddComponent<Act3InteractMarker>();
        return instance;
    }

    void Awake()
    {
        instance = this;
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 24;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject r = new GameObject("Selo", typeof(RectTransform), typeof(CanvasGroup));
        r.transform.SetParent(transform, false);
        root = (RectTransform)r.transform;
        root.anchorMin = root.anchorMax = Vector2.zero;
        root.sizeDelta = new Vector2(56f, 56f);
        group = r.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        Sprite disc = CircleSprite(64, 0f);
        Sprite band = CircleSprite(64, 0.8f);

        Image back = MakeImage("Fundo", disc, Ink, 46f);
        ring = MakeImage("Aro", band, new Color(Bronze.r, Bronze.g, Bronze.b, 0.75f), 50f);
        progress = MakeImage("Progresso", band, Parchment, 50f);
        progress.type = Image.Type.Filled;
        progress.fillMethod = Image.FillMethod.Radial360;
        progress.fillOrigin = (int)Image.Origin360.Top;
        progress.fillClockwise = true;
        progress.fillAmount = 0f;
        back.transform.SetAsFirstSibling();

        key = MakeText("Tecla", Act3Fonts.Title, 30f, Parchment);
        key.rectTransform.sizeDelta = new Vector2(56f, 56f);
        key.rectTransform.anchoredPosition = new Vector2(0f, 1f);

        label = MakeText("Acao", Act3Fonts.Body, 19f, Parchment);
        label.rectTransform.sizeDelta = new Vector2(260f, 30f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -44f);
        label.characterSpacing = 3f;
        label.fontStyle = FontStyles.Bold;
        label.outlineWidth = 0.18f;
        label.outlineColor = new Color(0f, 0f, 0f, 0.85f);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        bool show = hasRequest && cam != null;
        ShownKey = show ? keyText : null;
        if (show)
        {
            if (group.alpha <= 0.01f)
                pop = 0f;
            shownPoint = point;
            key.text = keyText;
            label.text = string.IsNullOrEmpty(text) ? "" : text.ToUpperInvariant();
            bool holding = fill >= 0f;
            progress.enabled = holding;
            progress.fillAmount = Mathf.MoveTowards(progress.fillAmount, holding ? Mathf.Clamp01(fill) : 0f, Time.unscaledDeltaTime * 6f);
        }

        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        pop = Mathf.MoveTowards(pop, 1f, Time.unscaledDeltaTime * 5f);
        float pressed = show && fill > 0f ? 0.94f : 1f;
        root.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, 1f - (1f - pop) * (1f - pop)) * pressed;

        if (cam != null && group.alpha > 0f)
        {
            Vector3 sp = cam.WorldToScreenPoint(shownPoint);
            // Objeto fora da tela (ou atrás da câmera): o selo não gruda na borda, só some.
            bool onScreen = sp.z > 0.1f && sp.x > 0f && sp.x < Screen.width && sp.y > 0f && sp.y < Screen.height;
            if (!onScreen)
                group.alpha = 0f;
            else
            {
                float s = root.lossyScale.x > 0f ? root.lossyScale.x : 1f;
                sp.x = Mathf.Clamp(sp.x, 60f * s, Screen.width - 60f * s);
                sp.y = Mathf.Clamp(sp.y, 70f * s, Screen.height - 50f * s);
                // Leve balanço vertical para chamar o olho sem piscar.
                sp.y += Mathf.Sin(Time.unscaledTime * 2.2f) * 3f * s;
                root.position = new Vector3(sp.x, sp.y, 0f);
            }
        }

        hasRequest = false;
        bestDistance = float.MaxValue;
    }

    Image MakeImage(string name, Sprite sprite, Color color, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(root, false);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.rectTransform.sizeDelta = new Vector2(size, size);
        return img;
    }

    TMP_Text MakeText(string name, TMP_FontAsset font, float size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(root, false);
        TMP_Text t = go.GetComponent<TMP_Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>Círculo cheio (inner = 0) ou anel (inner = fração do raio onde começa), com borda suave.</summary>
    static Sprite CircleSprite(int size, float inner)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) * 0.5f;
        float outer = c;
        float innerR = inner * c;
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(outer - d);
                if (inner > 0f)
                    a *= Mathf.Clamp01(d - innerR);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
