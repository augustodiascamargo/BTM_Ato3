using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Passagem de sete dias e acordo pelo espelho de mão, após as cartas.</summary>
public sealed class Act2ElisaAfterLetters : MonoBehaviour
{
    private CanvasGroup fade;
    private TMP_Text title, speech, hint;
    private GameObject mirror;
    private Sprite oval;
    private Texture2D ovalTexture;
    private bool complete;
    private Image dialoguePanel;
    private RectTransform reflection;
    private float mirrorTime;

    // Redação baseada nos acontecimentos aprovados. O plano detalhado do ataque não foi definido.
    private readonly string[] speakers = { "ELISA", "ELISA", "ELISA", "ETHAN", "ETHAN", "ELISA", "ELISA" };
    private readonly string[] lines = {
        "Ethan, passaram-se os sete dias que combinamos. O ataque à fábrica será amanhã à noite.",
        "Eu esperava que você assumisse o controle do meu corpo. Mas ainda não sei ao certo como a troca funciona.",
        "Fique com o colar por perto a todo momento. Se ele é a nossa conexão, precisa estar com você.",
        "Estarei no turno da noite. Vou fazer o possível.",
        "Mas, se trocarmos de corpo, preciso que você permaneça no meu posto. Não podemos levantar suspeitas.",
        "Está bem, Ethan. Se eu assumir o seu corpo, vou me manter no seu posto.",
        "Então estamos combinados. O ataque será amanhã à noite."
    };

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = false;
        Build();
        StartCoroutine(Sequence());
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 2500;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        fade = gameObject.AddComponent<CanvasGroup>(); fade.alpha = 0;
        var background = Panel("Fundo", transform, Vector2.zero, Vector2.zero, new Color(0.025f, 0.03f, 0.045f));
        var bgRect = background.rectTransform;
        bgRect.anchorMin = Vector2.zero; bgRect.anchorMax = Vector2.one; bgRect.offsetMin = bgRect.offsetMax = Vector2.zero;
        Panel("Linha_Superior", transform, new Vector2(0, 315), new Vector2(1510, 2), new Color(0.56f, 0.46f, 0.3f));
        dialoguePanel = Panel("Painel_Dialogo", transform, new Vector2(235, 20), new Vector2(1110, 440), new Color(0.07f, 0.09f, 0.12f));
        dialoguePanel.gameObject.SetActive(false);
        title = Text("Titulo", new Vector2(0, 385), new Vector2(1500, 100), 48, new Color(0.9f, 0.8f, 0.59f));
        speech = Text("Fala", new Vector2(235, 20), new Vector2(1020, 340), 38, Color.white);
        hint = Text("Comando", new Vector2(0, -430), new Vector2(1500, 70), 25, new Color(0.8f, 0.8f, 0.8f));
        mirror = new GameObject("Espelho_De_Mao", typeof(RectTransform));
        mirror.transform.SetParent(transform, false);
        var rect = mirror.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = new Vector2(-580, 30);
        ovalTexture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        var pixels = new Color[128 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f));
                pixels[y * 128 + x] = new Color(1, 1, 1, Mathf.Clamp01(63 - distance));
            }
        ovalTexture.SetPixels(pixels); ovalTexture.Apply();
        oval = Sprite.Create(ovalTexture, new Rect(0, 0, 128, 128), Vector2.one * 0.5f);
        Panel("Cabo", mirror.transform, new Vector2(0, -210), new Vector2(45, 200), new Color(0.51f, 0.35f, 0.15f));
        Panel("Moldura", mirror.transform, Vector2.zero, new Vector2(300, 370), new Color(0.69f, 0.5f, 0.24f)).sprite = oval;
        var glass = Panel("Reflexo", mirror.transform, Vector2.zero, new Vector2(265, 335), new Color(0.25f, 0.4f, 0.48f));
        glass.sprite = oval;
        reflection = glass.rectTransform;
        Panel("Brilho", mirror.transform, new Vector2(-60, 48), new Vector2(22, 170), new Color(0.7f, 0.85f, 0.9f, 0.22f)).rectTransform.localEulerAngles = new Vector3(0, 0, -18);
        var caption = Text("Objeto", new Vector2(-580, -330), new Vector2(420, 50), 24, new Color(0.85f, 0.81f, 0.7f));
        caption.text = "ESPELHO DE MÃO";
        caption.transform.SetParent(mirror.transform, false);
        caption.rectTransform.anchoredPosition = new Vector2(0, -350);
        mirror.SetActive(false);
    }

    private IEnumerator Sequence()
    {
        title.text = "CARTAS ENTREGUES";
        speech.rectTransform.anchoredPosition = Vector2.zero;
        speech.text = "As três cartas chegaram aos destinatários.\nElisa saiu da área dos guardas sem ser vista.";
        hint.text = "[ESPAÇO] CONTINUAR";
        for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime)
        { fade.alpha = Mathf.Clamp01(t / 0.6f); yield return null; }
        fade.alpha = 1;
        yield return WaitForAdvance();
        title.text = "O DIÁRIO DE ELISA";
        speech.text = "Em seu diário, Elisa registra a esperança de que a luta por mudança seja reconhecida e traga resultados.\n\nEla deseja que nada disso seja em vão.";
        yield return WaitForAdvance();
        title.text = "SETE DIAS DEPOIS";
        speech.text = "Elisa volta a falar com Ethan pelo espelho de mão.";
        yield return WaitForAdvance();
        speech.rectTransform.anchoredPosition = new Vector2(235, 20);
        mirror.SetActive(true);
        dialoguePanel.gameObject.SetActive(true);
        for (int i = 0; i < lines.Length; i++)
        {
            title.text = speakers[i]; speech.text = lines[i];
            bool ethan = speakers[i] == "ETHAN";
            title.color = ethan ? new Color(0.65f, 0.82f, 0.94f) : new Color(0.9f, 0.8f, 0.59f);
            dialoguePanel.color = ethan ? new Color(0.055f, 0.105f, 0.16f) : new Color(0.12f, 0.095f, 0.065f);
            hint.text = "[ESPAÇO] PRÓXIMA FALA   " + (i + 1) + "/" + lines.Length;
            yield return WaitForAdvance();
        }
        mirror.SetActive(false);
        dialoguePanel.gameObject.SetActive(false);
        speech.rectTransform.anchoredPosition = Vector2.zero;
        title.color = new Color(0.9f, 0.8f, 0.59f);
        title.text = "SEGUNDA PARTE CONCLUÍDA";
        speech.text = "Cartas entregues. Contato com Ethan restabelecido.\n\nO colar deve permanecer com Ethan. Se houver uma troca, Elisa ficará no posto dele.\n\nO ataque à fábrica será na noite seguinte.";
        hint.text = "[ESPAÇO] CONTINUAR — ATO 3     [R] REJOGAR AS ENTREGAS";
        complete = true;
    }

    private const string NextActScene = "Act3_Fabrica_Metalurgia";

    private IEnumerator WaitForAdvance()
    {
        // Consome o comando atual: uma pressão avança somente uma cartela ou fala.
        yield return null;
        while (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame) yield return null;
    }

    private void Update()
    {
        if (mirror != null && mirror.activeSelf)
        {
            mirrorTime += Time.unscaledDeltaTime;
            reflection.localScale = Vector3.one * (1f + Mathf.Sin(mirrorTime * 1.8f) * 0.012f);
        }
        if (!complete || Keyboard.current == null) return;
        // Jogo completo: o fim do Ato 2 segue para o ataque à fábrica (Ato 3).
        if (Keyboard.current.spaceKey.wasPressedThisFrame && Application.CanStreamedLevelBeLoaded(NextActScene))
        {
            Time.timeScale = 1;
            BTMLoadingScreen.Load(NextActScene, "Ato 3", "A noite do ataque");
            return;
        }
        bool replayMission = Keyboard.current.rKey.wasPressedThisFrame;
        bool replayIntroduction = Keyboard.current.enterKey.wasPressedThisFrame;
        if (!replayMission && !replayIntroduction) return;
        Act2ElisaIntroduction.SkipOnNextLoad = replayMission;
        Time.timeScale = 1;
        SceneManager.LoadScene(Act2ElisaIntroduction.ScenePath);
    }

    private Image Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        return image;
    }

    private TMP_Text Text(string name, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(transform, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.anchoredPosition = position; rect.sizeDelta = size;
        var text = go.GetComponent<TMP_Text>();
        text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ?? TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize; text.color = color; text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false;
        return text;
    }

    private void OnDestroy()
    {
        if (oval != null) Destroy(oval);
        if (ovalTexture != null) Destroy(ovalTexture);
    }
}
