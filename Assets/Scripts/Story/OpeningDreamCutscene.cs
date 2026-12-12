using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class OpeningDreamCutscene : MonoBehaviour
{
    internal readonly struct Shot
    {
        public readonly Vector3 Position, Focus;
        public readonly float Drift;

        public Shot(Vector3 position, Vector3 focus, float drift)
        {
            Position = position;
            Focus = focus;
            Drift = drift;
        }
    }

    private enum View { Factory, Reflection, Woman, Necklace, Departure, Morning }
    private readonly struct Page
    {
        public readonly View View;
        public readonly string Name, Text;
        public Page(View view, string name, string text) { View = view; Name = name; Text = text; }
    }
    private static readonly Page[] Pages =
    {
        new Page(View.Factory, "", "Abro os olhos lentamente. O barulho das máquinas é ensurdecedor.\nHá pessoas trabalhando por todos os lados."),
        new Page(View.Factory, "Ethan", "Quem são essas pessoas? Onde estou?"),
        new Page(View.Reflection, "", "Procuro algo familiar e percebo um pequeno espelho na minha mão. Quando o levanto, fico imóvel."),
        new Page(View.Reflection, "Ethan", "Quem é essa mulher?"),
        new Page(View.Woman, "", "Uma senhora estende a mão em minha direção. Não consigo distinguir seu rosto."),
        new Page(View.Woman, "Ethan", "Posso ajudar?"),
        new Page(View.Necklace, "Senhora", "Eu é que estou tentando ajudar você, querida."),
        new Page(View.Necklace, "Senhora", "Guarde este colar.\nSe deseja uma mudança, ele será capaz de trazê-la até você."),
        new Page(View.Departure, "", "Ela desaparece entre os trabalhadores. Aquelas palavras eram para a mulher no espelho. Agora o colar está comigo."),
        new Page(View.Morning, "", "Pisco. Quando abro os olhos, a fábrica desapareceu.\nEstou em minha própria casa.")
    };

    private Camera dreamCamera;
    private GameObject factory, morning, woman, necklace, mirror;
    private Image mirrorGlass, mirrorPortrait, fade;
    private TMP_Text title, location, speaker, caption, controls;
    private Image speechFrame;
    private Animator worker, womanAnimator;
    private Transform upperArm, forearm, hand;
    private MeshRenderer[] necklaceSurfaces;
    private Vector3 chainTopOffset;
    private Transform machinery;
    private Shot factoryShot, mirrorShot, womanShot, morningShot;
    private Vector3 workerExit, womanStart;
    private Quaternion machineryRotation;
    private bool isTransitioning, advance;
    private Coroutine dreamRoutine;
    private Page activePage;

    internal void Configure(Camera camera, GameObject factory, GameObject morning, Animator worker, Vector3 workerExit,
        Transform machinery, GameObject woman, GameObject necklace, Shot factoryShot, Shot mirrorShot, Shot womanShot, Shot morningShot)
    {
        dreamCamera = camera;
        this.factory = factory;
        this.morning = morning;
        this.worker = worker;
        this.workerExit = workerExit;
        this.machinery = machinery;
        if (machinery != null) machineryRotation = machinery.localRotation;
        this.woman = woman;
        womanAnimator = woman.GetComponent<Animator>();
        womanStart = woman.transform.position;
        this.necklace = necklace;
        necklaceSurfaces = necklace.GetComponentsInChildren<MeshRenderer>(true);
        this.factoryShot = factoryShot;
        this.mirrorShot = mirrorShot;
        this.womanShot = womanShot;
        this.morningShot = morningShot;
        BuildUI();
        SetPage(0, true);
        MoveCamera(factoryShot, 0f);
        fade.color = GamePalette.Alpha(Color.black, Application.isPlaying ? 1f : 0f);
    }

    private void Start()
    {
        StoryProgression.SetCurrentScene("A1_Sonho_Ethan");
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        dreamRoutine = StartCoroutine(PlayDream());
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (isTransitioning || keys == null) return;
        if (keys.escapeKey.wasPressedThisFrame) Skip();
        else if (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) Advance();
    }

    private void LateUpdate()
    {
        if (activePage.View != View.Woman && activePage.View != View.Necklace) return;
        if (hand == null)
        {
            if (!womanAnimator.isInitialized) return;
            upperArm = womanAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            forearm = womanAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            hand = womanAnimator.GetBoneTransform(HumanBodyBones.RightHand);
        }
        if (hand == null || upperArm == null || forearm == null) return;
        Vector3 shoulder = upperArm.position;
        float upperLength = Vector3.Distance(shoulder, forearm.position);
        float forearmLength = Vector3.Distance(forearm.position, hand.position);
        Vector3 reach = NecklacePosition(false) - shoulder;
        Vector3 reachDirection = reach.normalized;
        Vector3 elbowDirection = Vector3.ProjectOnPlane(woman.transform.right - woman.transform.up, reachDirection).normalized;
        if (reachDirection == Vector3.zero || elbowDirection == Vector3.zero || upperLength < .001f || forearmLength < .001f)
            return;

        // Keep the hand within reach and let the elbow bend down and away from the body.
        float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(upperLength - forearmLength) + .001f, upperLength + forearmLength - .001f);
        float alongReach = (upperLength * upperLength - forearmLength * forearmLength + distance * distance) / (2f * distance);
        float bend = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - alongReach * alongReach));
        Vector3 elbowTarget = shoulder + reachDirection * alongReach + elbowDirection * bend;
        Vector3 handTarget = shoulder + reachDirection * distance;
        upperArm.rotation = Quaternion.FromToRotation(forearm.position - upperArm.position, elbowTarget - upperArm.position) * upperArm.rotation;
        forearm.rotation = Quaternion.FromToRotation(hand.position - forearm.position, handTarget - forearm.position) * forearm.rotation;
        if (necklace.activeSelf)
        {
            Vector3 fingers = hand.position + (hand.position - forearm.position).normalized * .065f;
            necklace.transform.position = fingers - chainTopOffset;
        }
    }

    public void Advance()
    {
        if (!isTransitioning) advance = true;
    }

    public void Skip()
    {
        if (isTransitioning) return;
        if (dreamRoutine != null) StopCoroutine(dreamRoutine);
        StartCoroutine(ContinueToMuseum());
    }

    private IEnumerator PlayDream()
    {
        while (A1SceneTransitionController.IsRunning) yield return null;
        yield return FadeTo(0f, .85f);
        float shotAge = 0f;
        Shot shot = factoryShot;
        for (int index = 0; index < Pages.Length; index++)
        {
            bool cut = index > 0 && Pages[index].View != Pages[index - 1].View;
            bool wakes = Pages[index].View == View.Morning;
        if (cut)
                yield return FadeTo(wakes ? 1f : .88f, wakes ? .36f : .22f);
            SetPage(index, index == 0 || cut);
            if (cut)
            {
                shot = SetShot();
                shotAge = 0f;
                MoveCamera(shot, 0f);
                yield return FadeTo(0f, wakes ? .85f : .38f);
            }

            float duration = Mathf.Max(3.6f, 1.65f + activePage.Text.Length * .047f);
            float elapsed = 0f;
            while (elapsed < duration && (!advance || elapsed < .25f))
            {
                float delta = Mathf.Min(Time.unscaledDeltaTime, .075f);
                MoveCamera(shot, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(shotAge / 8f)));
                UpdateStage(elapsed, shotAge, delta);
                elapsed += delta;
                shotAge += delta;
                yield return null;
            }
            advance = false;
        }
        yield return ContinueToMuseum();
    }

    private void SetPage(int index, bool beginningShot)
    {
        activePage = Pages[index];
        bool waking = activePage.View == View.Morning;
        factory.SetActive(!waking);
        morning.SetActive(waking);
        woman.SetActive(activePage.View is View.Woman or View.Necklace or View.Departure);
        necklace.SetActive(activePage.View is View.Necklace or View.Departure);
        mirror.SetActive(activePage.View == View.Reflection);
        if (beginningShot && mirror.activeSelf)
        {
            mirrorPortrait.color = GamePalette.Alpha(Color.white, 0f);
            mirrorGlass.color = Color.white;
            mirror.transform.localScale = Vector3.one * .92f;
        }
        if (waking) GameAudio.LeaveFactoryDream();

        title.text = waking ? "Em casa" : "O sonho";
        location.text = waking ? "MANHÃ  ·  ANTES DO TURNO" : "ATO I";
        title.gameObject.SetActive(index == 0 || waking);
        location.gameObject.SetActive(title.gameObject.activeSelf);
        bool named = activePage.Name.Length > 0;
        speaker.text = activePage.Name;
        caption.text = activePage.Text;
        // Fala e narração no balão da interface, como nas conversas do museu.
        StorySubtitles.SetFramed(speechFrame, speaker, caption, named);
        controls.text = waking ? "Espaço · Ir ao museu" : "Espaço · Avançar     Esc · Pular";
    }

    private Shot SetShot()
    {
        switch (activePage.View)
        {
            case View.Reflection:
                return mirrorShot;
            case View.Woman:
                return womanShot;
            case View.Necklace:
            case View.Departure:
                bool leaving = activePage.View == View.Departure;
                Vector3 objectPosition = NecklacePosition(leaving);
                necklace.transform.SetPositionAndRotation(objectPosition,
                    Quaternion.LookRotation(womanShot.Position - objectPosition) * Quaternion.Euler(7, 180, 0));
                float highest = float.NegativeInfinity;
                foreach (var surface in necklaceSurfaces)
                {
                    var bounds = surface.bounds;
                    if (bounds.max.y <= highest) continue;
                    highest = bounds.max.y;
                    chainTopOffset = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z) - objectPosition;
                }
                return new Shot(Vector3.Lerp(womanShot.Position, objectPosition, leaving ? .14f : .39f),
                    objectPosition + Vector3.up * (leaving ? .02f : -.055f), .09f);
            case View.Morning:
                return morningShot;
            default:
                return factoryShot;
        }
    }

    private Vector3 NecklacePosition(bool received)
    {
        Vector3 towardCamera = Vector3.ProjectOnPlane(womanShot.Position - womanStart, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, towardCamera);
        Vector3 hand = womanStart + towardCamera * .36f + right * .17f + Vector3.up * 1.18f;
        return received ? Vector3.Lerp(hand, womanShot.Position - Vector3.up * .25f, .40f) : hand;
    }

    private void MoveCamera(Shot shot, float progress)
    {
        Vector3 position = shot.Position;
        Quaternion orientation = Quaternion.LookRotation(shot.Focus - position);
        position += orientation * Vector3.right * (progress - .5f) * shot.Drift;
        dreamCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(shot.Focus - position, Vector3.up));
    }

    private void UpdateStage(float elapsed, float shotAge, float delta)
    {
        if (machinery != null)
            machinery.localRotation = machineryRotation * Quaternion.AngleAxis(Time.unscaledTime * 75f, Vector3.right);
        if (factory.activeSelf)
        {
            Vector3 position = worker.transform.position;
            Vector3 remaining = workerExit - position;
            worker.transform.position = Vector3.MoveTowards(position, workerExit, .62f * delta);
            worker.SetFloat("Speed", Mathf.InverseLerp(.03f, .3f, remaining.magnitude) * .5f, .17f, delta);
        }

        if (activePage.View == View.Departure)
        {
            Vector3 away = Vector3.ProjectOnPlane(womanStart - womanShot.Position, Vector3.up).normalized;
            woman.transform.rotation = Quaternion.RotateTowards(woman.transform.rotation, Quaternion.LookRotation(away), 360f * delta);
            woman.transform.position = womanStart + away * Mathf.Clamp((elapsed - .24f) * .70f, 0f, 1.55f);
            womanAnimator.SetFloat("Speed", elapsed > .24f && elapsed < 2.45f ? .5f : 0f, .18f, delta);
        }

        if (mirror.activeSelf)
        {
            float raise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(shotAge / .6f));
            mirror.transform.localScale = Vector3.one * Mathf.Lerp(.92f, 1f, raise);
            float revealed = activePage.Name.Length > 0 ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / .52f)) : 0f;
            mirrorGlass.color = GamePalette.Alpha(Color.white, raise * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.65f, 1f, revealed))));
            mirrorPortrait.color = GamePalette.Alpha(Color.white, raise * revealed);
        }
    }

    private IEnumerator FadeTo(float end, float seconds)
    {
        float from = fade.color.a;
        for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
        {
            fade.color = GamePalette.Alpha(Color.black, Mathf.SmoothStep(from, end, elapsed / seconds));
            yield return null;
        }

        fade.color = GamePalette.Alpha(Color.black, end);
    }

    private IEnumerator ContinueToMuseum()
    {
        if (isTransitioning) yield break;
        isTransitioning = true;
        GameAudio.LeaveFactoryDream();
        yield return FadeTo(1f, .48f);
        while (A1SceneTransitionController.IsRunning) yield return null;
        StoryProgression.SetCurrentScene("A1_Museu_Turno");
        A1SceneTransitionController.LoadWithIntro("A1_Museu_Turno", fromBlack: true);
    }

    private void BuildUI()
    {
        var canvas = new GameObject("Canvas_Cutscene", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvas.transform.SetParent(factory.transform.parent, false);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 100;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;

        var black = new Color32(8, 12, 12, 251);
        MakeImage("Faixa superior", canvas.transform, new Vector2(0, .92f), Vector2.one, black);
        MakeImage("Faixa inferior", canvas.transform, Vector2.zero, new Vector2(1, .045f), black);
        location = Label("Lugar", canvas.transform, new Vector2(.071f, .83f), new Vector2(.65f, .90f), A1ProjectFonts.DisplayBold,
            38f, GamePalette.Gold, TextAlignmentOptions.BottomLeft);
        title = Label("Título", canvas.transform, new Vector2(.071f, .73f), new Vector2(.66f, .84f), A1ProjectFonts.Title,
            70f, GamePalette.Ivory, TextAlignmentOptions.TopLeft);
        location.characterSpacing = 3f;
        foreach (var label in new[] { location, title })
        {
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .75f);
            shadow.effectDistance = new Vector2(1, -2);
        }

        mirrorGlass = MakeImage("Espelho_na_Mao", canvas.transform, new Vector2(.64f, .36f), new Vector2(.94f, .88f), Color.white);
        mirrorGlass.sprite = OfficialPlayerHud.LoadSprite("Mirror");
        mirrorGlass.preserveAspect = true;
        mirror = mirrorGlass.gameObject;
        mirrorPortrait = MakeImage("Reflexo_Elisa", mirror.transform, Vector2.zero, Vector2.one, Color.white);
        mirrorPortrait.sprite = OfficialPlayerHud.LoadSprite("MirrorElisa");
        mirrorPortrait.preserveAspect = true;

        StorySubtitles.AddShade(canvas.transform);
        (speaker, caption, speechFrame) = StorySubtitles.AddFramedLines(canvas.transform, "Quem fala", "Legenda");
        controls = Label("Controles", canvas.transform, new Vector2(.06f, .019f), new Vector2(.94f, .061f), A1ProjectFonts.Body,
            18f, GamePalette.Muted, TextAlignmentOptions.Center);
        fade = MakeImage("Transição", canvas.transform, Vector2.zero, Vector2.one, Color.black);
    }

    private static Image MakeImage(string name, Transform parent, Vector2 min, Vector2 max, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        Place(image.rectTransform, min, max);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, TMP_FontAsset font,
        float size, Color color, TextAlignmentOptions alignment)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        Place(text.rectTransform, min, max);
        text.font = font;
        text.fontSize = size;
        text.enableAutoSizing = true;
        text.fontSizeMin = size * .68f;
        text.fontSizeMax = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static void Place(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
