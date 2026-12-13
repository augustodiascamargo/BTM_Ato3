using TMPro;
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Conversas e narração do Ato 1. Toda fala aparece dentro do balão oficial (OfficialInterface):
/// com nome, a moldura com a aba (DialogoComNome); narração ou pensamento, a moldura sem aba (DialogoNarracao),
/// em itálico. Antes só as falas "ao vivo" com nome tinham moldura; o resto virava legenda solta na tela.
/// </summary>
public class MuseumDialogueUI : MonoBehaviour
{
    public enum SceneArt { None, FirstMirror, FactoryMirror, MuseumSwap, FactorySwap, Bathroom }
    public static bool IsOpen { get; private set; }

    [SerializeField, Range(10f, 100f)]
    private float charactersPerSecond = 42f;
    private GameObject canvasObject;
    private string conversationTitle;
    private float visibleCharacters;
    private int characterCount;
    private bool closing;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private CanvasGroup group;
    private Sprite emptyMirror, ethanMirror, elisaMirror;
    private CanvasGroup vignette;
    private Image mirrorImage;
    private TMP_Text identity;
    private SceneArt sceneArt;
    private bool inPerson;
    private float visualReveal;
    private TMP_Text speakerText;
    private TMP_Text lineText;
    private TMP_Text hintText;
    private RectTransform subtitleStack;
    private Image conversationFrame;
    private Sprite namedFrame, narrationFrame;
    private string[] lines;
    private int lineIndex;
    private float previousTimeScale = 1f;
    private float ignoreAdvanceUntil;
    private bool isOpen;
    private Action onClosed;

    public void Open(string speaker, string[] dialogueLines, Action closed = null, SceneArt artwork = SceneArt.None, bool inPerson = true)
    {
        if (IsOpen || A1PickupToastUI.IsOpen || PlayerInventory.IsOpen || (A1JournalUI.Instance != null && A1JournalUI.Instance.IsReading) || dialogueLines == null || dialogueLines.Length == 0)
            return;
        EnsureUI();
        lines = dialogueLines;
        onClosed = closed;
        lineIndex = 0;
        ignoreAdvanceUntil = Time.unscaledTime + 0.2f;
        conversationTitle = speaker;
        sceneArt = artwork;
        this.inPerson = inPerson && artwork == SceneArt.None;
        vignette.alpha = 0f;
        vignette.gameObject.SetActive(artwork != SceneArt.None);
        BeginLine();
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        group.alpha = 0f;
        group.interactable = true;
        group.blocksRaycasts = true;
        isOpen = true;
        IsOpen = true;
        closing = false;
    }

    private void Update()
    {
        if (!isOpen)
            return;
        group.alpha = Mathf.MoveTowards(group.alpha, closing ? 0f : 1f, Time.unscaledDeltaTime / .2f);
        visualReveal = Mathf.MoveTowards(visualReveal, 1f, Time.unscaledDeltaTime / .52f);
        vignette.alpha = group.alpha;
        float reflectionAlpha = Mathf.SmoothStep(0f, 1f, visualReveal);
        mirrorImage.color = GamePalette.Alpha(Color.white, reflectionAlpha);
        identity.color = GamePalette.Alpha(GamePalette.Ivory, reflectionAlpha);
        if (closing)
        {
            if (group.alpha <= 0f)
                FinishClose();
            return;
        }

        if (visibleCharacters < characterCount)
        {
            int previousVisible = lineText.maxVisibleCharacters;
            visibleCharacters = Mathf.Min(characterCount, visibleCharacters + Time.unscaledDeltaTime * charactersPerSecond);
            lineText.maxVisibleCharacters = Mathf.FloorToInt(visibleCharacters);
            int visible = Mathf.Min(lineText.maxVisibleCharacters, lineText.textInfo.characterCount);
            for (int i = previousVisible; i < visible; i++)
            {
                if (!char.IsLetterOrDigit(lineText.textInfo.characterInfo[i].character))
                    continue;
                GameAudio.PlayDialogueBlip();
                break;
            }

            RefreshHint();
        }

        if (Time.unscaledTime < ignoreAdvanceUntil || Keyboard.current == null)
            return;
        bool advance = Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame;
        if (!advance)
            return;
        Advance();
    }

    public void Advance()
    {
        if (!isOpen || closing || Time.unscaledTime < ignoreAdvanceUntil)
            return;
        if (visibleCharacters < characterCount)
        {
            GameAudio.StopDialogueBlip();
            visibleCharacters = characterCount;
            lineText.maxVisibleCharacters = characterCount;
            RefreshHint();
            return;
        }

        lineIndex++;
        if (lineIndex >= lines.Length)
            Close();
        else
        {
            BeginLine();
        }
    }

    private void Close()
    {
        GameAudio.StopDialogueBlip();
        closing = true;
    }

    private void FinishClose()
    {
        group.interactable = false;
        group.blocksRaycasts = false;
        isOpen = false;
        IsOpen = false;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        Action callback = onClosed;
        onClosed = null;
        callback?.Invoke();
    }

    private void BeginLine()
    {
        GameAudio.StopDialogueBlip();
        string line = lines[lineIndex];
        int separator = line.IndexOf(" — ", StringComparison.Ordinal);
        bool hasSpeaker = separator > 0;
        // Nome em maiúsculas na aba, como nos Atos 2 e 3.
        speakerText.text = (hasSpeaker ? line.Substring(0, separator) : conversationTitle ?? "").ToUpperInvariant();
        speakerText.gameObject.SetActive(hasSpeaker);
        lineText.text = hasSpeaker ? line.Substring(separator + 3) : line;
        lineText.fontStyle = hasSpeaker ? FontStyles.Normal : FontStyles.Italic;
        SetLineLayout(namedFrame != null, hasSpeaker);
        lineText.maxVisibleCharacters = int.MaxValue;
        if (!conversationFrame.gameObject.activeSelf)
            LayoutRebuilder.ForceRebuildLayoutImmediate(subtitleStack);
        lineText.ForceMeshUpdate();
        characterCount = lineText.textInfo.characterCount;
        visibleCharacters = 0;
        lineText.maxVisibleCharacters = 0;
        SetSceneArt();
        RefreshHint();
    }

    private void SetLineLayout(bool framed, bool hasSpeaker)
    {
        RectTransform parent = framed ? conversationFrame.rectTransform : subtitleStack;
        if (framed)
        {
            // Narração usa a moldura sem aba e o texto ocupa um pouco mais de altura.
            Sprite frame = hasSpeaker || narrationFrame == null ? namedFrame : narrationFrame;
            if (conversationFrame.sprite != frame)
                conversationFrame.sprite = frame;
            Vector2 min = hasSpeaker ? new Vector2(.087f, .255f) : new Vector2(.087f, .21f);
            Vector2 max = hasSpeaker ? new Vector2(.913f, .712f) : new Vector2(.913f, .76f);
            if (lineText.transform.parent == parent && lineText.rectTransform.anchorMin == min)
                return;
            if (lineText.transform.parent == parent)
            {
                StorySubtitles.Place(lineText.rectTransform, min, max);
                return;
            }
        }
        else if (lineText.transform.parent == parent)
            return;

        conversationFrame.gameObject.SetActive(framed);
        speakerText.transform.SetParent(parent, false);
        lineText.transform.SetParent(parent, false);
        speakerText.enableAutoSizing = lineText.enableAutoSizing = framed;
        // Texto centralizado na moldura, como nas conversas dos Atos 2 e 3 (Act3DialogBox).
        lineText.alignment = TextAlignmentOptions.Center;
        speakerText.alignment = TextAlignmentOptions.Center;
        if (framed)
        {
            StorySubtitles.Place(speakerText.rectTransform, new Vector2(.157f, .788f), new Vector2(.414f, .912f));
            StorySubtitles.Place(lineText.rectTransform, hasSpeaker ? new Vector2(.087f, .255f) : new Vector2(.087f, .21f),
                hasSpeaker ? new Vector2(.913f, .712f) : new Vector2(.913f, .76f));
            Canvas.ForceUpdateCanvases();
        }
        else
        {
            speakerText.fontSize = 21f;
            lineText.fontSize = 35f;
        }
    }

    private void SetSceneArt()
    {
        if (sceneArt == SceneArt.None) return;
        (Sprite sprite, string label) = sceneArt switch
        {
            SceneArt.FirstMirror => lineIndex < 2 ? (emptyMirror, "") : (elisaMirror, ""),
            SceneArt.FactoryMirror => (ethanMirror, ""),
            SceneArt.MuseumSwap => lineIndex == 0 ? (ethanMirror, "") : (elisaMirror, "ELISA NO CORPO DE ETHAN"),
            SceneArt.FactorySwap => lineIndex < 3 ? (null, "") : (ethanMirror, "ETHAN NO CORPO DE ELISA"),
            SceneArt.Bathroom => (ethanMirror, "O REFLEXO DE ETHAN"),
            _ => (null, "")
        };
        if (mirrorImage.sprite != sprite || lineIndex == 0)
        {
            visualReveal = 0f;
            mirrorImage.color = Color.clear;
            identity.color = Color.clear;
        }
        vignette.gameObject.SetActive(sprite != null);
        mirrorImage.sprite = sprite;
        identity.text = label;
    }

    private void RefreshHint()
    {
        hintText.text = visibleCharacters < characterCount ? Act3DialogBox.HintReveal
            : lineIndex + 1 < lines.Length ? Act3DialogBox.HintNext : Act3DialogBox.HintClose;
    }

    private void OnDisable()
    {
        if (!isOpen)
            return;
        GameAudio.StopDialogueBlip();
        isOpen = false;
        IsOpen = false;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        onClosed = null;
        if (group != null)
        {
            group.alpha = 0;
            group.blocksRaycasts = false;
            vignette.alpha = 0f;
        }
    }

    private void OnDestroy()
    {
        if (canvasObject != null)
            Destroy(canvasObject);
    }

    private void EnsureUI()
    {
        if (group != null)
            return;
        canvasObject = new GameObject("Canvas_Dialogo_Museu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 160;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;
        CreateSceneArtwork();
        GameObject panel = new GameObject("Legendas_Dialogo", typeof(RectTransform), typeof(CanvasGroup));
        panel.transform.SetParent(canvasObject.transform, false);
        StorySubtitles.Place(panel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        group = panel.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        StorySubtitles.AddShade(panel.transform);
        CreateConversationFrame(panel.transform);
        (speakerText, lineText) = StorySubtitles.AddLines(panel.transform, "Nome", "Fala");
        subtitleStack = (RectTransform)lineText.transform.parent;
        speakerText.fontSizeMin = 16f;
        speakerText.fontSizeMax = 29f;
        lineText.fontSizeMin = 21f;
        lineText.fontSizeMax = 34f;
        // Mesmas fontes e cores das conversas dos Atos 2 e 3: nome em IM Fell na aba, fala em Source Serif.
        speakerText.font = Act3Fonts.Title;
        speakerText.fontStyle = FontStyles.Normal;
        speakerText.characterSpacing = 4f;
        speakerText.color = Act3DialogBox.StyleSpeaker;
        lineText.font = Act3Fonts.Body;
        lineText.color = Act3DialogBox.StyleLine;
        hintText = StorySubtitles.MakeText("Instrucao", panel.transform, Act3Fonts.Body, 18f, Act3DialogBox.StyleHint);
        Place(hintText.rectTransform, new Vector2(.23f, .022f), new Vector2(.77f, .069f));
        if (namedFrame != null)
        {
            // A dica fica no canto de baixo da moldura, no mesmo lugar dos Atos 2 e 3.
            hintText.transform.SetParent(conversationFrame.transform, false);
            hintText.rectTransform.anchorMin = new Vector2(.5f, .02f);
            hintText.rectTransform.anchorMax = new Vector2(.92f, .15f);
            hintText.rectTransform.offsetMin = hintText.rectTransform.offsetMax = Vector2.zero;
            hintText.alignment = TextAlignmentOptions.BottomRight;
        }
        hintText.enableAutoSizing = true;
        hintText.fontSizeMin = 13f;
        hintText.fontSizeMax = 18f;
        hintText.textWrappingMode = TextWrappingModes.NoWrap;
        hintText.raycastTarget = true;
        var trigger = hintText.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var click = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerClick };
        click.callback.AddListener(data =>
        {
            if (data is UnityEngine.EventSystems.PointerEventData pointer && pointer.button == UnityEngine.EventSystems.PointerEventData.InputButton.Left)
                Advance();
        });
        trigger.triggers.Add(click);
    }

    private void CreateConversationFrame(Transform parent)
    {
        var host = new GameObject("Área da conversa", typeof(RectTransform)).GetComponent<RectTransform>();
        host.SetParent(parent, false);
        StorySubtitles.Place(host, new Vector2(.11f, .064f), new Vector2(.89f, .333f));

        conversationFrame = new GameObject("Moldura_Oficial", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter)).GetComponent<Image>();
        conversationFrame.transform.SetParent(host, false);
        namedFrame = Resources.Load<Sprite>("OfficialInterface/DialogoComNome");
        narrationFrame = Resources.Load<Sprite>("OfficialInterface/DialogoNarracao");
        conversationFrame.sprite = namedFrame;
        conversationFrame.raycastTarget = false;
        var fitter = conversationFrame.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        if (conversationFrame.sprite != null)
            fitter.aspectRatio = conversationFrame.sprite.rect.width / conversationFrame.sprite.rect.height;
        conversationFrame.gameObject.SetActive(false);
    }

    private void CreateSceneArtwork()
    {
        emptyMirror = OfficialPlayerHud.LoadSprite("Mirror");
        ethanMirror = OfficialPlayerHud.LoadSprite("MirrorEthan");
        elisaMirror = OfficialPlayerHud.LoadSprite("MirrorElisa");
        var backdrop = new GameObject("Cena do espelho", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        backdrop.transform.SetParent(canvasObject.transform, false);
        Place(backdrop.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        backdrop.GetComponent<RectTransform>().offsetMin = backdrop.GetComponent<RectTransform>().offsetMax = Vector2.zero;
        var shade = backdrop.GetComponent<Image>();
        shade.color = new Color32(8, 17, 15, 108);
        shade.raycastTarget = false;
        vignette = backdrop.GetComponent<CanvasGroup>();
        vignette.alpha = 0f;
        vignette.blocksRaycasts = false;
        vignette.interactable = false;
        var image = new GameObject("Reflexo oficial", typeof(RectTransform), typeof(Image));
        image.transform.SetParent(backdrop.transform, false);
        mirrorImage = image.GetComponent<Image>();
        mirrorImage.preserveAspect = true;
        mirrorImage.raycastTarget = false;
        Place(mirrorImage.rectTransform, new Vector2(.345f, .40f), new Vector2(.655f, .89f));
        identity = StorySubtitles.MakeText("Identidade no reflexo", backdrop.transform, A1ProjectFonts.DisplayBold, 32f, GamePalette.Ivory);
        Place(identity.rectTransform, new Vector2(.1f, .345f), new Vector2(.9f, .405f));
        backdrop.SetActive(false);
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = new Vector2(8f, 0f);
        rect.offsetMax = new Vector2(-8f, 0f);
    }
}
