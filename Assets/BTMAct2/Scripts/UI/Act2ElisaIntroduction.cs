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
        Box(canvas, "Mesa", Vector2.zero, new Vector2(2400, 1500), new Color(0.12f, 0.075f, 0.045f));
        for (int i = -5; i <= 5; i++)
            Box(canvas, "Junta_Madeira", new Vector2(i * 205, 0), new Vector2(4, 1500), new Color(0.055f, 0.032f, 0.02f));
        Box(canvas, "Capa_Diario", new Vector2(265, 60), new Vector2(575, 650), new Color(0.22f, 0.08f, 0.045f));
        for (int i = 0; i < 3; i++)
        {
            var envelope = Box(canvas, "Carta_Dobrada_" + i, new Vector2(-560 + i * 14, -80 + i * 16), new Vector2(310, 200), new Color(0.65f + i * 0.05f, 0.57f + i * 0.05f, 0.42f + i * 0.05f));
            envelope.localEulerAngles = new Vector3(0, 0, -12 + i * 4);
            Box(envelope, "Dobra", Vector2.zero, new Vector2(285, 2), new Color(0.4f, 0.32f, 0.2f));
        }
        paper = Box(canvas, "Pagina_Em_Escrita", new Vector2(160, 50), new Vector2(500, 610), new Color(0.86f, 0.79f, 0.63f));
        pageText = Label(paper, "Escrita", new Vector2(0, 80), new Vector2(410, 360), 30, new Color(0.14f, 0.09f, 0.055f));
        pageText.alignment = TextAlignmentOptions.TopLeft;
        // Plano estilizado da mão e do lápis sobre o papel, sem depender de um modelo de Elisa.
        hand = Box(canvas, "Mao_Estilizada", new Vector2(300, -60), new Vector2(75, 115), new Color(0.55f, 0.35f, 0.23f));
        hand.localEulerAngles = new Vector3(0, 0, 25);
        Box(hand, "Manga", new Vector2(10, -95), new Vector2(100, 130), new Color(0.18f, 0.19f, 0.16f));
        pen = Box(canvas, "Lapis", new Vector2(270, 0), new Vector2(9, 150), new Color(0.19f, 0.12f, 0.06f));
        pen.localEulerAngles = new Vector3(0, 0, -35);
        Box(canvas, "Faixa_Superior", new Vector2(0, 470), new Vector2(2400, 150), new Color(0.025f, 0.02f, 0.02f, 0.96f));
        Box(canvas, "Faixa_Legenda", new Vector2(0, -420), new Vector2(2400, 260), new Color(0.025f, 0.02f, 0.02f, 0.96f));
        heading = Label(canvas, "Titulo", new Vector2(0, 465), new Vector2(1550, 80), 36, new Color(0.88f, 0.77f, 0.54f));
        caption = Label(canvas, "Legenda", new Vector2(0, -390), new Vector2(1500, 140), 34, Color.white);
        instruction = Label(canvas, "Comando", new Vector2(0, -500), new Vector2(1500, 45), 23, new Color(0.85f, 0.8f, 0.68f));
        veil = Box(canvas, "Transicao", Vector2.zero, new Vector2(2400, 1500), Color.black).GetComponent<Image>();
    }

    private void ShowPage(int index)
    {
        page = index; elapsed = 0f;
        heading.text = page < 2 ? "ELISA — AS CARTAS" : page < 4 ? "ELISA — O DIÁRIO" : "ELISA — AS ENTREGAS";
        caption.text = captions[page];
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
        float x = -25 + (characters % 20) * 17;
        float y = 235 - (characters / 20) * 45;
        Vector2 point = new Vector2(x, y);
        pen.anchoredPosition = point + new Vector2(38, 0);
        hand.anchoredPosition = point + new Vector2(70, -55 + (writing ? Mathf.Sin(elapsed * 17) * 2 : 0));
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
}
