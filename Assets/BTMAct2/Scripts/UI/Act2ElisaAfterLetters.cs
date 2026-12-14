using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class Act2ElisaAfterLetters : MonoBehaviour
{
    private CanvasGroup fade;
    private TMP_Text title, speech, hint;
    private GameObject mirror;
    private Sprite oval;
    private Texture2D ovalTexture;
    private bool complete;
    private RectTransform sheet;
    private RectTransform reflection;
    private Image glassImage;
    private Sprite elisaMirror, ethanMirror;
    private float speakerPulse;
    private float mirrorTime;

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
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.65f;
        fade = gameObject.AddComponent<CanvasGroup>(); fade.alpha = 0;
        BTMPaperUI.Backdrop(transform, 1f);

        sheet = BTMPaperUI.Sheet(transform, "Folha_Fim_Ato2");
        title = BTMPaperUI.Title(sheet, "");
        BTMPaperUI.Rule(sheet, 155f, .62f);
        speech = BTMPaperUI.Text("Fala", sheet, "", 30f, GamePalette.Ivory, 190f, 450f);
        speech.alignment = TextAlignmentOptions.TopLeft;
        speech.enableAutoSizing = true; speech.fontSizeMin = 20f; speech.fontSizeMax = 30f;
        BTMPaperUI.Rule(sheet, 655f, .35f);
        hint = BTMPaperUI.Text("Comando", sheet, "", 19f, GamePalette.Muted, 680f, 60f);
        hint.alignment = TextAlignmentOptions.Center;
        hint.characterSpacing = 2f;

        mirror = new GameObject("Espelho_De_Mao", typeof(RectTransform));
        mirror.transform.SetParent(transform, false);
        var rect = mirror.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = new Vector2(-430, 20);
        Sprite art = Resources.Load<Sprite>("HUD/Indicador_Espelho");
        var glow = Panel("Brilho", mirror.transform, Vector2.zero, new Vector2(520, 560), GamePalette.Alpha(GamePalette.Gold, .08f));
        glow.sprite = Oval();
        var glass = Panel("Reflexo", mirror.transform, Vector2.zero, new Vector2(390, 425), Color.white);
        if (art != null) { glass.sprite = art; glass.preserveAspect = true; }
        else { glass.sprite = Oval(); glass.color = new Color(0.25f, 0.4f, 0.48f); }
        reflection = glass.rectTransform;
        glassImage = glass;
        elisaMirror = OfficialPlayerHud.LoadSprite("MirrorElisa");
        ethanMirror = OfficialPlayerHud.LoadSprite("MirrorEthan");
        var caption = BTMPaperUI.Text("Objeto", mirror.transform, "ESPELHO DE MÃO", 19f, GamePalette.Gold, 0f, 30f, 0f, 420f);
        BTMPaperUI.Set(caption.rectTransform, Vector2.one * .5f, Vector2.one * .5f, Vector2.one * .5f, new Vector2(0, -260), new Vector2(420, 30));
        caption.alignment = TextAlignmentOptions.Center;
        caption.characterSpacing = 3f;
        mirror.SetActive(false);
    }

    private Sprite Oval()
    {
        if (oval != null) return oval;
        ovalTexture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        var pixels = new Color[128 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f));
                pixels[y * 128 + x] = new Color(1, 1, 1, Mathf.Clamp01((63 - distance) / 24f));
            }
        ovalTexture.SetPixels(pixels); ovalTexture.Apply();
        oval = Sprite.Create(ovalTexture, new Rect(0, 0, 128, 128), Vector2.one * 0.5f);
        return oval;
    }

    private void Layout(bool conversation)
    {
        sheet.anchoredPosition = new Vector2(conversation ? 300f : 0f, 0f);
        mirror.SetActive(conversation);
    }

    private IEnumerator Sequence()
    {
        Layout(false);
        title.text = "CARTAS ENTREGUES";
        speech.text = "As três cartas chegaram aos destinatários.\nElisa saiu da área dos guardas sem ser vista.";
        hint.text = "ESPAÇO  ·  CONTINUAR";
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
        Layout(true);
        for (int i = 0; i < lines.Length; i++)
        {
            title.text = speakers[i]; speech.text = lines[i];
            bool ethan = speakers[i] == "ETHAN";
            title.color = ethan ? new Color(0.65f, 0.82f, 0.94f) : GamePalette.Gold;
            ShowSpeaker(ethan);
            hint.text = "ESPAÇO  ·  PRÓXIMA FALA   " + (i + 1) + "/" + lines.Length;
            yield return WaitForAdvance();
        }
        Layout(false);
        title.color = GamePalette.Ivory;
        title.text = "SEGUNDA PARTE CONCLUÍDA";
        speech.text = "Cartas entregues. Contato com Ethan restabelecido.\n\nO colar deve permanecer com Ethan. Se houver uma troca, Elisa ficará no posto dele.\n\nO ataque à fábrica será na noite seguinte.";
        hint.text = "ESPAÇO  ·  ATO 3        R  ·  REJOGAR AS ENTREGAS";
        complete = true;
    }

    private const string NextActScene = "Act3_Fabrica_Metalurgia";

    private void ShowSpeaker(bool ethan)
    {
        Sprite face = ethan ? ethanMirror : elisaMirror;
        if (glassImage == null || face == null || glassImage.sprite == face) return;
        glassImage.sprite = face;
        glassImage.color = Color.white;
        glassImage.preserveAspect = true;
        reflection.sizeDelta = new Vector2(420, 460);
        speakerPulse = 1f;
    }

    private IEnumerator WaitForAdvance()
    {
        yield return null;
        while (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame) yield return null;
    }

    private void Update()
    {
        if (mirror != null && mirror.activeSelf)
        {
            mirrorTime += Time.unscaledDeltaTime;
            speakerPulse = Mathf.MoveTowards(speakerPulse, 0f, Time.unscaledDeltaTime * 3f);
            reflection.localScale = Vector3.one * (1f + Mathf.Sin(mirrorTime * 1.8f) * 0.012f + speakerPulse * speakerPulse * 0.05f);
            if (glassImage != null) glassImage.color = Color.Lerp(Color.white, new Color(1f, 1f, 1f, 0.35f), speakerPulse * speakerPulse);
        }
        if (!complete || Keyboard.current == null) return;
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

    private void OnDestroy()
    {
        if (oval != null) Destroy(oval);
        if (ovalTexture != null) Destroy(ovalTexture);
    }
}
