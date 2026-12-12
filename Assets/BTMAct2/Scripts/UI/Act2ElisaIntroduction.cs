using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Introdução independente de Elisa: cartas, diário e preparação da entrega.</summary>
public sealed class Act2ElisaIntroduction : MonoBehaviour
{
    [SerializeField] private GameObject playerRigPrefab;
    [SerializeField] private RuntimeAnimatorController npcController;
    public static bool SkipOnNextLoad;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSkip() { SkipOnNextLoad = false; }
    public const string ScenePath = "Assets/BTMAct2/Scenes/Segunda Parte.unity";
    private readonly string[] captions = {
        "Elisa começa a escrever cartas para os trabalhadores da fábrica.",
        "Ela quer reunir aqueles que desejam mudança e combinar o ataque à fábrica.",
        "Enquanto prepara as cartas, Elisa também inicia um diário.",
        "Nas páginas, registra seus planos e desejos. Espera que a luta seja reconhecida e traga resultados — que nada disso seja em vão.",
        "As cartas precisam chegar aos trabalhadores. Alguns levarão a mensagem para outras fábricas.",
        "Encontre os destinatários na sala das linhas e na sala das máquinas. Depois, procure o contato de outras fábricas junto ao portão de carga.",
        "O corredor do portão de carga é a área dos guardas. Observe a ronda, use as coberturas e entregue a última carta sem ser vista. Depois, volte à saída."
    };
    private TMP_Text caption, heading, instruction, pageText;
    private RectTransform pen, hand, paper;
    private Image veil;
    private int page;
    private float elapsed;
    private bool finished;
    private CursorLockMode oldLock;
    private bool oldCursor;

    private void Start()
    {
        Time.timeScale = 1f;
        oldLock = Cursor.lockState; oldCursor = Cursor.visible;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = false;
        var cameraObject = new GameObject("Camera_Introducao_Elisa");
        cameraObject.transform.SetParent(transform, false);
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.035f, 0.025f, 0.02f);
        camera.cullingMask = 0;
        Build();
        ShowPage(0);
        if (SkipOnNextLoad) { SkipOnNextLoad = false; StartGameplay(); }
    }

    private Act3DialogBox speechBox;
    private readonly System.Collections.Generic.List<Texture2D> generated = new System.Collections.Generic.List<Texture2D>();

    private void Build()
    {
        var canvasObject = new GameObject("Mesa_Cartas_Diario", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.GetComponent<Canvas>().sortingOrder = 1000;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        Transform canvas = canvasObject.transform;

        // Mesa, diário, envelopes, folha e lápis com texturas geradas aqui (madeira, couro, papel envelhecido,
        // lacre), no lugar dos retângulos de cor chapada. Nenhum arquivo de arte novo é necessário.
        Art(canvas, "Mesa", Vector2.zero, new Vector2(2400, 1500), WoodTexture(), Color.white);
        Art(canvas, "Sombra_Diario", new Vector2(281, 32), new Vector2(560, 610), SoftShadowTexture(), new Color(0, 0, 0, 0.55f));
        Art(canvas, "Capa_Diario", new Vector2(265, 110), new Vector2(530, 590), LeatherTexture(), Color.white);
        for (int i = 0; i < 3; i++)
        {
            Art(canvas, "Sombra_Carta_" + i, new Vector2(-548 + i * 14, 20 + i * 16), new Vector2(330, 220), SoftShadowTexture(), new Color(0, 0, 0, 0.45f))
                .localEulerAngles = new Vector3(0, 0, -12 + i * 4);
            var envelope = Art(canvas, "Carta_Dobrada_" + i, new Vector2(-560 + i * 14, 34 + i * 16), new Vector2(310, 200), EnvelopeTexture(i), Color.white);
            envelope.localEulerAngles = new Vector3(0, 0, -12 + i * 4);
        }
        Art(canvas, "Sombra_Pagina", new Vector2(176, 92), new Vector2(470, 550), SoftShadowTexture(), new Color(0, 0, 0, 0.6f));
        paper = Art(canvas, "Pagina_Em_Escrita", new Vector2(160, 110), new Vector2(440, 520), PaperTexture(), Color.white);
        pageText = Label(paper, "Escrita", new Vector2(0, 10), new Vector2(360, 440), 36, new Color(0.13f, 0.09f, 0.07f, 0.93f));
        pageText.font = ProjectFonts.Handwriting != null ? ProjectFonts.Handwriting : pageText.font;
        pageText.alignment = TextAlignmentOptions.TopLeft;
        pageText.lineSpacing = -8f;
        pageText.enableAutoSizing = true;
        pageText.fontSizeMin = 24f;
        pageText.fontSizeMax = 36f;
        // Lápis com a ponta (pivô) no fim do texto que está sendo escrito; "hand" é a sombra dele na mesa.
        Sprite pencil = PencilSprite();
        hand = Art(canvas, "Sombra_Lapis", Vector2.zero, new Vector2(16, 210), pencil, new Color(0, 0, 0, 0.32f));
        hand.pivot = new Vector2(0.5f, 0f);
        hand.localEulerAngles = new Vector3(0, 0, -38);
        pen = Art(canvas, "Lapis", Vector2.zero, new Vector2(16, 210), pencil, Color.white);
        pen.pivot = new Vector2(0.5f, 0f);
        pen.localEulerAngles = new Vector3(0, 0, -35);
        Art(canvas, "Vinheta", Vector2.zero, new Vector2(2400, 1500), VignetteTexture(), Color.white);

        // Título no estilo das telas do Ato 3 (fonte IM Fell, fio de bronze) e legenda na caixa de diálogo da HUD.
        Art(canvas, "Faixa_Superior", new Vector2(0, 450), new Vector2(2400, 260), GradientTexture(true), Color.white);
        heading = Label(canvas, "Titulo", new Vector2(0, 470), new Vector2(1550, 80), 46, new Color(0.91f, 0.79f, 0.55f));
        heading.font = ProjectFonts.Title != null ? ProjectFonts.Title : heading.font;
        heading.characterSpacing = 6f;
        Box(canvas, "Fio_Bronze", new Vector2(0, 425), new Vector2(420, 2), new Color(0.84f, 0.67f, 0.4f, 0.85f));
        Art(canvas, "Faixa_Legenda", new Vector2(0, -420), new Vector2(2400, 360), GradientTexture(false), Color.white);
        speechBox = Act3DialogBox.Create(canvas, 1120f, 46f, 32f, new Color(0.91f, 0.79f, 0.55f), new Color(0.93f, 0.92f, 0.87f));
        caption = speechBox.Line;
        instruction = Label(canvas, "Comando", new Vector2(0, -520), new Vector2(1500, 34), 19, new Color(0.85f, 0.8f, 0.68f, 0.8f));
        instruction.font = Act3Fonts.Body != null ? Act3Fonts.Body : instruction.font;
        instruction.characterSpacing = 2f;
        veil = Box(canvas, "Transicao", Vector2.zero, new Vector2(2400, 1500), Color.black).GetComponent<Image>();
    }

    private void ShowPage(int index)
    {
        page = index; elapsed = 0f;
        heading.text = page < 2 ? "ELISA — AS CARTAS" : page < 4 ? "ELISA — O DIÁRIO" : "ELISA — AS ENTREGAS";
        speechBox.Show(null, captions[page], true);
        instruction.text = (page == captions.Length - 1 ? "[ESPAÇO] COMEÇAR AS ENTREGAS" : "[ESPAÇO] CONTINUAR") + "   " + (page + 1) + "/" + captions.Length;
#if UNITY_EDITOR
        instruction.text += "   •   F5: jogar   •   F6: prévia do encerramento";
#endif
        // Texto descritivo baseado no roteiro; destinatários e conteúdo exato das cartas ficam por definir.
        pageText.text = page < 2 ? "Aos trabalhadores\n\nPor mudança.\nPor um futuro melhor." : page < 4
            ? "Diário\n\nPlanos e desejos.\nQue nossa luta seja reconhecida.\nQue tudo isso traga resultados."
            : "Entregas\n\nSala das máquinas\nSala das linhas\nOutras fábricas\n\nPortão de carga: não ser vista.";
        pageText.maxVisibleCharacters = 0;
    }

    private void Update()
    {
        if (caption == null) return;
#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame)
        {
            finished = true;
            foreach (Transform child in transform)
                if (child.GetComponent<Camera>() == null) child.gameObject.SetActive(false);
            new GameObject("Previa_Elisa_Sete_Dias_Depois", typeof(RectTransform)).AddComponent<Act2ElisaAfterLetters>();
            enabled = false;
            return;
        }
        if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame) { StartGameplay(); return; }
#endif
        elapsed += Time.unscaledDeltaTime;
        veil.color = new Color(0, 0, 0, 1f - Mathf.Clamp01(elapsed / 0.45f));
        if (finished)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) ShowPageAndRestart();
            return;
        }
        int characters = Mathf.Min(pageText.text.Length, Mathf.FloorToInt(elapsed * 19f));
        pageText.maxVisibleCharacters = characters;
        bool writing = characters < pageText.text.Length;
        // A ponta do lápis segue o último caractere visível (posição real do TextMeshPro na folha).
        Vector3 tip = paper.TransformPoint(new Vector3(-150f, 200f, 0f));
        TMP_TextInfo info = pageText.textInfo;
        if (characters > 0 && info != null && info.characterCount >= characters)
            tip = pageText.rectTransform.TransformPoint(info.characterInfo[characters - 1].bottomRight);
        float lift = writing ? 0f : 10f;
        pen.position = tip + pen.lossyScale.x * new Vector3(0f, lift + (writing ? Mathf.Sin(elapsed * 17) * 1.5f : 0f), 0f);
        hand.position = tip + pen.lossyScale.x * new Vector3(9f + lift, -7f - lift, 0f);
        if (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame || elapsed < 0.15f) return;
        if (page + 1 < captions.Length) ShowPage(page + 1);
        else
        {
            StartGameplay();
        }
    }

    private void StartGameplay()
    {
        if (finished) return;
        if (playerRigPrefab == null || npcController == null)
        {
            instruction.text = "Referências da gameplay ausentes na cena. Confira o componente de introdução.";
            Debug.LogError("Elisa: prefab do jogador ou controller dos NPCs ausente.", this);
            return;
        }
        finished = true;
        foreach (Transform child in transform) child.gameObject.SetActive(false);
        var factory = new GameObject("Segunda_Parte_Fabrica_Provisoria").AddComponent<Act2FactoryGameplay>();
        factory.Begin(playerRigPrefab, npcController);
        enabled = false;
    }

    private void ShowPageAndRestart() { finished = false; ShowPage(0); }
    private void OnDestroy()
    {
        foreach (Texture2D texture in generated)
            if (texture != null) Destroy(texture);
        // Após a passagem à gameplay, o controlador do jogador é dono do cursor.
        if (!finished) { Cursor.lockState = oldLock; Cursor.visible = oldCursor; }
    }

    private static RectTransform Box(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        go.GetComponent<Image>().color = color; go.GetComponent<Image>().raycastTarget = false;
        return rect;
    }

    private static TMP_Text Label(Transform parent, string name, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        var text = go.GetComponent<TMP_Text>();
        text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ?? TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize; text.color = color;
        text.alignment = TextAlignmentOptions.Center; text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    // ---------- Texturas geradas para a mesa de Elisa ----------

    private RectTransform Art(Transform parent, string name, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        RectTransform rect = Box(parent, name, position, size, color);
        rect.GetComponent<Image>().sprite = sprite;
        return rect;
    }

    private RectTransform Art(Transform parent, string name, Vector2 position, Vector2 size, Texture2D texture, Color color)
    {
        return Art(parent, name, position, size, ToSprite(texture, new Vector2(0.5f, 0.5f)), color);
    }

    private Sprite ToSprite(Texture2D texture, Vector2 pivot)
    {
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, 100f);
    }

    private Texture2D Paint(int width, int height, System.Func<float, float, int, int, Color> shade)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "Elisa_Mesa_Gerada"
        };
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = shade((x + 0.5f) / width, (y + 0.5f) / height, x, y);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        generated.Add(texture);
        return texture;
    }

    private static float Noise(float x, float y, float scale, float seed)
    {
        return Mathf.PerlinNoise(x * scale + seed, y * scale + seed * 1.7f);
    }

    private Texture2D WoodTexture()
    {
        return Paint(640, 400, (u, v, x, y) =>
        {
            int plank = Mathf.FloorToInt(v * 5f);
            float pv = v * 5f - plank;
            float grain = Mathf.PerlinNoise(u * 3f + plank * 11.3f, pv * 26f + plank * 3.1f);
            float rings = Mathf.Sin((grain * 9f + u * 2.5f) * Mathf.PI) * 0.5f + 0.5f;
            float t = Mathf.Lerp(grain, rings, 0.45f) + (plank % 2 == 0 ? 0.06f : -0.04f);
            Color c = Color.Lerp(new Color(0.12f, 0.07f, 0.04f), new Color(0.27f, 0.16f, 0.09f), t);
            float seam = Mathf.Min(pv, 1f - pv);
            if (seam < 0.012f) c *= 0.45f;
            return c;
        });
    }

    private Texture2D LeatherTexture()
    {
        return Paint(212, 236, (u, v, x, y) =>
        {
            float n = Noise(u, v, 22f, 4f) * 0.6f + Noise(u, v, 70f, 9f) * 0.4f;
            Color c = Color.Lerp(new Color(0.2f, 0.06f, 0.035f), new Color(0.33f, 0.11f, 0.06f), n);
            if (u < 0.07f) c *= 0.62f;                                   // lombada
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            if (edge < 0.012f) c *= 0.55f;
            bool stitch = Mathf.Abs(edge - 0.045f) < 0.004f && u > 0.07f && ((x + y) / 4) % 2 == 0;
            if (stitch) c = new Color(0.6f, 0.45f, 0.28f);
            c.a = 1f;
            return c;
        });
    }

    private Texture2D PaperTexture()
    {
        return Paint(264, 312, (u, v, x, y) =>
        {
            float fine = Noise(u, v, 90f, 2f);
            float stain = Noise(u, v, 4f, 7f);
            Color c = Color.Lerp(new Color(0.84f, 0.77f, 0.62f), new Color(0.93f, 0.88f, 0.75f), fine * 0.35f + 0.55f);
            c = Color.Lerp(c, new Color(0.72f, 0.6f, 0.42f), Mathf.Clamp01(stain - 0.55f) * 0.9f);
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            c = Color.Lerp(new Color(0.66f, 0.53f, 0.36f), c, Mathf.SmoothStep(0f, 1f, edge / 0.06f));
            c.a = 1f;
            return c;
        });
    }

    private Texture2D EnvelopeTexture(int index)
    {
        float tone = index * 0.03f;
        return Paint(248, 160, (u, v, x, y) =>
        {
            Color c = Color.Lerp(new Color(0.78f + tone, 0.7f + tone, 0.54f + tone), new Color(0.86f + tone, 0.79f + tone, 0.63f + tone),
                Noise(u, v, 60f, index * 5f));
            // Aba em "V": do canto de cima até o centro, onde fica o lacre.
            float flapY = 1f - Mathf.Abs(u - 0.5f) * 1.1f;
            if (v > flapY) c *= 0.93f;
            if (Mathf.Abs(v - flapY) < 0.012f) c *= 0.72f;
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            if (edge < 0.015f) c *= 0.8f;
            Vector2 d = new Vector2((u - 0.5f) * 248f, (v - 0.45f) * 160f);
            float r = d.magnitude;
            if (r < 19f)
            {
                c = Color.Lerp(new Color(0.55f, 0.07f, 0.06f), new Color(0.36f, 0.03f, 0.03f), Mathf.InverseLerp(10f, 19f, r));
                if (r > 6f && r < 8f) c *= 0.75f;
                if (d.x < -3f && d.y > 3f && r < 13f && r > 9f) c = Color.Lerp(c, Color.white, 0.25f);
            }
            c.a = 1f;
            return c;
        });
    }

    private Texture2D SoftShadowTexture()
    {
        return Paint(64, 64, (u, v, x, y) =>
        {
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            return new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, edge / 0.22f));
        });
    }

    private Texture2D VignetteTexture()
    {
        return Paint(256, 160, (u, v, x, y) =>
        {
            float d = new Vector2((u - 0.5f) * 1.6f, (v - 0.5f) * 1.6f).magnitude;
            return new Color(0f, 0f, 0f, Mathf.SmoothStep(0.45f, 1.25f, d) * 0.85f);
        });
    }

    private Texture2D GradientTexture(bool top)
    {
        return Paint(4, 128, (u, v, x, y) =>
        {
            float t = top ? v : 1f - v;
            return new Color(0.02f, 0.015f, 0.012f, Mathf.SmoothStep(0f, 1f, t) * 0.92f);
        });
    }

    private Sprite PencilSprite()
    {
        Texture2D texture = Paint(16, 224, (u, v, x, y) =>
        {
            float py = y;                                   // 0 = ponta
            float half = py < 34f ? Mathf.Lerp(0.5f, 7.5f, py / 34f) : 7.5f;
            float dx = Mathf.Abs(x + 0.5f - 8f);
            if (dx > half) return new Color(0, 0, 0, 0);
            Color c;
            if (py < 10f) c = new Color(0.16f, 0.16f, 0.17f);                       // grafite
            else if (py < 34f) c = new Color(0.82f, 0.66f, 0.45f);                  // madeira apontada
            else if (py < 192f) c = dx < 2.5f ? new Color(0.86f, 0.62f, 0.15f) : new Color(0.7f, 0.47f, 0.1f);
            else if (py < 208f) c = ((int)py % 4 < 2) ? new Color(0.72f, 0.72f, 0.7f) : new Color(0.52f, 0.52f, 0.5f);
            else c = new Color(0.78f, 0.45f, 0.45f);                                // borracha
            c.a = 1f;
            return c;
        });
        return ToSprite(texture, new Vector2(0.5f, 0f));
    }
}
