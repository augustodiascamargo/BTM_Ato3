using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Apresentação de entrada em combate, sóbria como o resto do jogo: o tempo para, a câmera passa devagar pelos
/// guardas e depois pelo herói, com o nome em letras de época (IM Fell, a fonte dos títulos), um fio de bronze e
/// barras de cinema finas. Cortes por um escurecer rápido; no fim tudo some enquanto a câmera volta para trás do jogador.
/// Os personagens continuam animando (Animator em tempo não escalado) enquanto o resto fica parado.
/// Espaço, Enter ou clique pulam. Uso: Act3CombatIntro.Play(...) e espere IsPlaying ficar falso (ou use onDone).
/// Serve para todos os atos: a versão com Transform é usada no combate da fábrica do Ato 1 (A1FactoryTurnIntro),
/// para a entrada em combate ter a mesma cara do Ato 3. As outras HUDs (de qualquer ato) somem durante a cena.
/// </summary>
public sealed class Act3CombatIntro : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    const float EnemySeconds = 2.0f, HeroSeconds = 1.7f, ReturnSeconds = 0.9f;

    Transform hero;
    readonly List<Transform> enemies = new List<Transform>();
    string heroName, heroSubtitle, enemyName, enemySubtitle;
    Action onDone;

    Camera cam;
    Vector3 gameplayPosition;
    Quaternion gameplayRotation;
    float previousTimeScale;
    readonly List<Behaviour> paused = new List<Behaviour>();
    readonly List<(Animator animator, AnimatorUpdateMode mode)> animators = new List<(Animator, AnimatorUpdateMode)>();
    bool skip;

    // Tela
    RectTransform topBar, bottomBar, rule;
    Image dip, vignette;
    TMP_Text nameText, captionText;
    CanvasGroup titleGroup;
    RectTransform titleRoot;
    float titleTime, barsShown;
    bool rightSide;

    static readonly Color Parchment = new Color(0.93f, 0.9f, 0.82f);
    static readonly Color Bronze = new Color(0.72f, 0.55f, 0.36f);

    /// <summary>Toca a apresentação. Sem câmera ou sem inimigos vivos, chama onDone na hora.</summary>
    public static void Play(Transform hero, IEnumerable<FactoryGuardAI> foes, string heroName, string heroSubtitle,
        string enemyName, string enemySubtitle, Action onDone = null)
    {
        var alive = new List<Transform>();
        foreach (FactoryGuardAI f in foes)
            if (f != null && !f.IsDead)
                alive.Add(f.transform);
        Play(hero, alive, heroName, heroSubtitle, enemyName, enemySubtitle, onDone);
    }

    /// <summary>Mesma apresentação com os inimigos como Transform (Atos 1 e 2, que não usam FactoryGuardAI).</summary>
    public static void Play(Transform hero, IEnumerable<Transform> foes, string heroName, string heroSubtitle,
        string enemyName, string enemySubtitle, Action onDone = null)
    {
        var intro = new GameObject("Act3_Apresentacao_Combate").AddComponent<Act3CombatIntro>();
        intro.hero = hero;
        foreach (Transform f in foes)
            if (f != null && f.gameObject.activeInHierarchy)
                intro.enemies.Add(f);
        intro.heroName = heroName;
        intro.heroSubtitle = heroSubtitle;
        intro.enemyName = enemyName;
        intro.enemySubtitle = enemySubtitle;
        intro.onDone = onDone;
    }

    void Start()
    {
        cam = Camera.main;
        if (cam == null || hero == null || enemies.Count == 0)
        {
            Finish();
            return;
        }
        IsPlaying = true;
        gameplayPosition = cam.transform.position;
        gameplayRotation = cam.transform.rotation;
        // Se um "hit stop" estiver no meio (tempo quase parado), volta para o normal no fim.
        previousTimeScale = Time.timeScale >= 0.5f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        Pause();
        Act3Hud.SetVisible(false);
        SetOtherHud(false);
        Build();
        StartCoroutine(Run());
    }

    void OnDestroy()
    {
        if (IsPlaying)
        {
            IsPlaying = false;
            Time.timeScale = previousTimeScale;
            Resume();
            SetOtherHud(true);
        }
    }

    // ------------------------------------------------------------------ roteiro
    IEnumerator Run()
    {
        // 1) Os inimigos: o guarda mais perto do herói e quem está junto dele, com a câmera deslizando de lado.
        List<Transform> featured = Featured();
        Vector3 focus = Vector3.zero;
        foreach (Transform e in featured) focus += Chest(e);
        focus /= featured.Count;
        float spread = 0f;
        foreach (Transform e in featured) spread = Mathf.Max(spread, Vector3.Distance(Flat(e.position), Flat(focus)));
        Vector3 toHero = Flat(hero.position - focus);
        if (toHero.sqrMagnitude < 0.01f) toHero = -hero.forward;
        // De frente para os guardas (do lado do herói), um pouco de lado.
        Vector3 viewDir = BestDirection(focus, Quaternion.Euler(0f, 25f, 0f) * toHero.normalized, 2.4f + spread * 1.3f, out float viewDist);
        Vector3 side = Vector3.Cross(Vector3.up, viewDir).normalized;
        Vector3 a = Clear(focus, focus + viewDir * viewDist + side * 0.9f + Vector3.up * 0.15f);
        Vector3 b = Clear(focus, focus + viewDir * (viewDist * 0.8f) - side * 0.9f - Vector3.up * 0.2f);
        Show(enemyName, enemySubtitle, right: false);
        yield return Shot(EnemySeconds, t =>
        {
            cam.transform.position = Vector3.Lerp(a, b, Ease(t));
            cam.transform.rotation = Quaternion.LookRotation(focus + Vector3.up * 0.1f - cam.transform.position);
        });

        // 2) O herói: plano baixo, de frente, aproximando.
        Vector3 heroFocus = Chest(hero) + Vector3.up * 0.15f;
        Vector3 heroDir = BestDirection(heroFocus, Flat(hero.forward).normalized, 2.3f, out float heroDist);
        Vector3 heroSide = Vector3.Cross(Vector3.up, heroDir).normalized;
        Vector3 h0 = Clear(heroFocus, heroFocus + heroDir * heroDist + heroSide * 0.6f - Vector3.up * 0.35f);
        Vector3 h1 = Clear(heroFocus, heroFocus + heroDir * (heroDist * 0.7f) + heroSide * 0.2f - Vector3.up * 0.25f);
        yield return Dip();
        Show(heroName, heroSubtitle, right: true);
        yield return Shot(HeroSeconds, t =>
        {
            cam.transform.position = Vector3.Lerp(h0, h1, Ease(t));
            cam.transform.rotation = Quaternion.LookRotation(heroFocus - cam.transform.position);
        });

        // 3) Tudo some devagar e a câmera volta para trás do jogador.
        Vector3 c0 = cam.transform.position;
        Quaternion r0 = cam.transform.rotation;
        float textAlpha = titleGroup.alpha;
        yield return Shot(ReturnSeconds, t =>
        {
            float e = Ease(t);
            cam.transform.position = Vector3.Lerp(c0, gameplayPosition, e);
            cam.transform.rotation = Quaternion.Slerp(r0, gameplayRotation, e);
            titleGroup.alpha = textAlpha * (1f - Mathf.Clamp01(t * 2.5f));
            SetBars(1f - e);
            vignette.color = new Color(0f, 0f, 0f, 1f - e);
        }, skippable: false, animate: false);

        Finish();
    }

    /// <summary>Corte: escurece rápido e clareia já no plano seguinte.</summary>
    IEnumerator Dip()
    {
        for (float t = 0f; t < 0.14f; t += Time.unscaledDeltaTime)
        {
            dip.color = new Color(0f, 0f, 0f, t / 0.14f);
            titleGroup.alpha = 1f - t / 0.14f;
            yield return null;
        }
        dip.color = Color.black;
        fadeIn = true;
    }

    IEnumerator Shot(float seconds, Action<float> step, bool skippable = true, bool animate = true)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            if (skippable && (skip || SkipPressed()))
            {
                skip = true;
                yield break;
            }
            step(t / seconds);
            if (animate) Animate();
            yield return null;
        }
        step(1f);
    }

    void Finish()
    {
        if (cam != null)
            cam.transform.SetPositionAndRotation(gameplayPosition, gameplayRotation);
        if (IsPlaying)
        {
            IsPlaying = false;
            Time.timeScale = previousTimeScale;
            Resume();
            Act3Hud.SetVisible(true);
            SetOtherHud(true);
        }
        Action callback = onDone;
        onDone = null;
        Destroy(gameObject);
        callback?.Invoke();
    }

    readonly List<Canvas> hiddenCanvases = new List<Canvas>();

    /// <summary>
    /// Esconde as outras HUDs na tela durante a cena (a do Ato 3, a oficial do Ato 1, o aviso de arremesso do time...)
    /// e mostra de novo só as que ela mesma escondeu.
    /// </summary>
    void SetOtherHud(bool visible)
    {
        if (!visible)
        {
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c != null && c.enabled && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject != gameObject)
                {
                    c.enabled = false;
                    hiddenCanvases.Add(c);
                }
            return;
        }
        foreach (Canvas c in hiddenCanvases)
            if (c != null)
                c.enabled = true;
        hiddenCanvases.Clear();
    }

    static bool SkipPressed() =>
        Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);

    static float Ease(float t) => t * t * (3f - 2f * t);
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    /// <summary>Guarda mais perto do herói e até mais dois a 5 m dele.</summary>
    List<Transform> Featured()
    {
        Transform nearest = enemies[0];
        foreach (Transform e in enemies)
            if ((e.position - hero.position).sqrMagnitude < (nearest.position - hero.position).sqrMagnitude)
                nearest = e;
        var list = new List<Transform> { nearest };
        foreach (Transform e in enemies)
            if (e != nearest && list.Count < 3 && (e.position - nearest.position).sqrMagnitude < 25f)
                list.Add(e);
        return list;
    }

    /// <summary>Altura do peito pelo osso da cabeça (os modelos têm alturas diferentes).</summary>
    static Vector3 Chest(Transform character)
    {
        Animator an = character.GetComponentInChildren<Animator>();
        Transform head = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Head) : null;
        return head != null ? head.position - Vector3.up * 0.3f : character.position + Vector3.up * 1.2f;
    }

    /// <summary>Entre algumas direções perto da preferida, escolhe a que tem mais espaço livre (sem parede na frente).</summary>
    static Vector3 BestDirection(Vector3 focus, Vector3 preferred, float wanted, out float distance)
    {
        Vector3 best = preferred;
        float bestScore = -1f;
        distance = wanted;
        foreach (float angle in new[] { 0f, 30f, -30f, 60f, -60f, 100f, -100f, 180f })
        {
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * preferred;
            float free = Physics.SphereCast(focus, 0.25f, dir, out RaycastHit hit, wanted, ~0, QueryTriggerInteraction.Ignore) && !IsCharacter(hit.collider)
                ? hit.distance - 0.3f : wanted;
            float score = Mathf.Min(free, wanted) - Mathf.Abs(angle) * 0.004f;
            if (score > bestScore)
            {
                bestScore = score;
                best = dir;
                distance = Mathf.Max(1.2f, Mathf.Min(free, wanted));
            }
        }
        return best.normalized;
    }

    /// <summary>Puxa a câmera para perto do foco se houver parede no caminho.</summary>
    static Vector3 Clear(Vector3 focus, Vector3 wanted)
    {
        Vector3 d = wanted - focus;
        if (Physics.SphereCast(focus, 0.2f, d.normalized, out RaycastHit hit, d.magnitude, ~0, QueryTriggerInteraction.Ignore) && !IsCharacter(hit.collider))
            return focus + d.normalized * Mathf.Max(0.8f, hit.distance - 0.25f);
        return wanted;
    }

    static bool IsCharacter(Collider c) =>
        c.GetComponentInParent<FactoryGuardAI>() != null || c.GetComponentInParent<PlayerController>() != null ||
        c.GetComponentInParent<A1EnemyAI>() != null || c.GetComponentInParent<A1PlayerController>() != null ||
        c.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() != null ||
        c.GetComponentInParent<CharacterController>() != null || c.attachedRigidbody != null;

    // ------------------------------------------------------------------ pausa
    void Pause()
    {
        foreach (Behaviour behaviour in FindObjectsByType<Behaviour>(FindObjectsSortMode.None))
        {
            if (behaviour == null || !behaviour.enabled)
                continue;
            // Ato 3 / Ato 2 (scripts do time) e as cópias isoladas do Ato 1 (prefixo A1).
            if (behaviour is PlayerController || behaviour is PlayerPickup || behaviour is CameraController ||
                behaviour is Act3Dodge || behaviour is PlayerInteraction || behaviour is Act3FreeFlow ||
                behaviour is Act3Defense || behaviour is Act3LockOn ||
                behaviour is A1PlayerController || behaviour is A1PlayerPickup || behaviour is A1PlayerInteraction ||
                behaviour is A1CameraController || behaviour is A1ThirdPersonCamera || behaviour is A1CombatLockOn ||
                behaviour is A1Act3AimFacing)
            {
                behaviour.enabled = false;
                paused.Add(behaviour);
            }
        }
        // Quem aparece na apresentação continua respirando/em guarda mesmo com o tempo parado.
        var actors = new List<Transform>(enemies) { hero };
        foreach (Transform t in actors)
            foreach (Animator an in t.GetComponentsInChildren<Animator>())
            {
                animators.Add((an, an.updateMode));
                an.updateMode = AnimatorUpdateMode.UnscaledTime;
            }
    }

    void Resume()
    {
        foreach (Behaviour behaviour in paused)
            if (behaviour != null)
                behaviour.enabled = true;
        paused.Clear();
        foreach (var (an, mode) in animators)
            if (an != null)
                an.updateMode = mode;
        animators.Clear();
        // A câmera do time recalcula a órbita a partir de onde ela está (não dá um salto).
        if (cam != null && cam.TryGetComponent(out CameraController follow))
            follow.SyncOrbitToCurrentTransform();
        if (cam != null && cam.TryGetComponent(out A1CameraController followA1))
            followA1.SyncOrbitToCurrentTransform();
    }

    // ------------------------------------------------------------------ tela
    bool fadeIn;

    void Show(string title, string caption, bool right)
    {
        nameText.text = title;
        captionText.text = caption.ToUpperInvariant();
        rightSide = right;
        TextAlignmentOptions align = right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
        nameText.alignment = captionText.alignment = align;
        Vector2 anchor = right ? new Vector2(0.93f, 0.19f) : new Vector2(0.07f, 0.19f);
        titleRoot.anchorMin = titleRoot.anchorMax = anchor;
        titleRoot.pivot = new Vector2(right ? 1f : 0f, 0f);
        rule.anchorMin = rule.anchorMax = rule.pivot = new Vector2(right ? 1f : 0f, 0f);
        titleTime = 0f;
        titleGroup.alpha = 0f;
    }

    void Animate()
    {
        float dt = Time.unscaledDeltaTime;
        barsShown = Mathf.MoveTowards(barsShown, 1f, dt * 2.5f);
        SetBars(Ease(barsShown));
        vignette.color = new Color(0f, 0f, 0f, Ease(barsShown));
        if (fadeIn)
        {
            Color d = dip.color;
            d.a = Mathf.MoveTowards(d.a, 0f, dt * 5f);
            dip.color = d;
            if (d.a <= 0f) fadeIn = false;
        }

        // Nome: aparece devagar, subindo poucos pixels; o fio de bronze se desenha logo depois.
        titleTime += dt;
        float a = Ease(Mathf.Clamp01((titleTime - 0.15f) / 0.6f));
        titleGroup.alpha = a;
        nameText.rectTransform.anchoredPosition = new Vector2(0f, 40f - 10f * (1f - a));
        float line = Ease(Mathf.Clamp01((titleTime - 0.3f) / 0.7f));
        rule.sizeDelta = new Vector2(420f * line, 2f);
        nameText.characterSpacing = Mathf.Lerp(14f, 10f, a);
    }

    void SetBars(float amount)
    {
        float h = 0.085f * amount;
        topBar.anchorMin = new Vector2(0f, 1f - h);
        bottomBar.anchorMax = new Vector2(1f, h);
    }

    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2950;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        vignette = Panel("Vinheta", transform, Color.clear);
        vignette.sprite = VignetteSprite();
        Stretch(vignette.rectTransform);
        topBar = Panel("Barra_Cima", transform, Color.black).rectTransform;
        Stretch(topBar);
        bottomBar = Panel("Barra_Baixo", transform, Color.black).rectTransform;
        Stretch(bottomBar);
        SetBars(0f);

        GameObject title = new GameObject("Titulo", typeof(RectTransform), typeof(CanvasGroup));
        title.transform.SetParent(transform, false);
        titleGroup = title.GetComponent<CanvasGroup>();
        titleGroup.alpha = 0f;
        titleRoot = (RectTransform)title.transform;
        titleRoot.sizeDelta = new Vector2(900f, 130f);

        TMP_FontAsset font = ProjectFonts.Title;
        nameText = Text("Nome", title.transform, 64f, font, Parchment);
        RectTransform nr = nameText.rectTransform;
        nr.anchorMin = new Vector2(0f, 0f);
        nr.anchorMax = new Vector2(1f, 0f);
        nr.pivot = new Vector2(0.5f, 0f);
        nr.sizeDelta = new Vector2(0f, 80f);
        nr.anchoredPosition = new Vector2(0f, 40f);

        GameObject ruleGo = new GameObject("Fio", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ruleGo.transform.SetParent(title.transform, false);
        Image ruleImage = ruleGo.GetComponent<Image>();
        ruleImage.color = Bronze;
        ruleImage.raycastTarget = false;
        rule = ruleImage.rectTransform;
        rule.anchoredPosition = new Vector2(0f, 34f);
        rule.sizeDelta = new Vector2(0f, 2f);

        captionText = Text("Legenda", title.transform, 24f, font, Bronze);
        RectTransform cr = captionText.rectTransform;
        cr.anchorMin = new Vector2(0f, 0f);
        cr.anchorMax = new Vector2(1f, 0f);
        cr.pivot = new Vector2(0.5f, 1f);
        cr.sizeDelta = new Vector2(0f, 34f);
        cr.anchoredPosition = new Vector2(0f, 28f);
        captionText.characterSpacing = 6f;

        dip = Panel("Corte", transform, Color.clear);
        Stretch(dip.rectTransform);
    }

    static Sprite vignetteSprite;
    /// <summary>Escurece as bordas da tela (centro transparente).</summary>
    static Sprite VignetteSprite()
    {
        if (vignetteSprite != null)
            return vignetteSprite;
        const int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
                float a = Mathf.SmoothStep(0.6f, 1.4f, d) * 0.6f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        vignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        return vignetteSprite;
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

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static TMP_Text Text(string name, Transform parent, float size, TMP_FontAsset font, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }
}
