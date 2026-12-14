using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BTMLoadingScreen : MonoBehaviour
{
    public static bool IsLoading => instance != null;

    static BTMLoadingScreen instance;

    const float FadeSeconds = 0.45f;
    const float MinimumSeconds = 1.2f;

    static readonly Color Parchment = new Color(0.93f, 0.9f, 0.82f);
    static readonly Color Bronze = new Color(0.72f, 0.55f, 0.36f);

    string scene;
    CanvasGroup group;
    RectTransform barFill;
    TMP_Text title, subtitle, status;

    public static void Load(string sceneNameOrPath, string titleText, string subtitleText = "")
    {
        if (instance != null || string.IsNullOrEmpty(sceneNameOrPath))
            return;
        if (!Application.CanStreamedLevelBeLoaded(sceneNameOrPath))
        {
            Debug.LogError("BTMLoadingScreen: a cena '" + sceneNameOrPath + "' não está no Build Settings.");
            return;
        }
        var go = new GameObject("Tela_De_Carregamento");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BTMLoadingScreen>();
        instance.scene = sceneNameOrPath;
        instance.Build(titleText, subtitleText);
        instance.StartCoroutine(instance.Run());
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    IEnumerator Run()
    {
        for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / FadeSeconds;
            Animate(0f);
            yield return null;
        }
        group.alpha = 1f;
        Time.timeScale = 1f;

        ThreadPriority previousPriority = Application.backgroundLoadingPriority;
        Application.backgroundLoadingPriority = ThreadPriority.High;
        float started = Time.unscaledTime;
        AsyncOperation load = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        if (load == null)
        {
            Application.backgroundLoadingPriority = previousPriority;
            Destroy(gameObject);
            yield break;
        }
        load.allowSceneActivation = false;
        float shown = 0f;
        while (load.progress < 0.9f || Time.unscaledTime - started < MinimumSeconds)
        {
            shown = Mathf.MoveTowards(shown, Mathf.Clamp01(load.progress / 0.9f) * 0.9f, Time.unscaledDeltaTime * 1.5f);
            Animate(shown);
            yield return null;
        }
        status.text = "Preparando a cena…";
        Animate(0.95f);
        yield return null;
        load.allowSceneActivation = true;
        while (!load.isDone)
        {
            Animate(0.95f);
            yield return null;
        }
        Application.backgroundLoadingPriority = previousPriority;

        Animate(1f);
        for (int i = 0; i < 3; i++)
            yield return null;
#if UNITY_EDITOR
        for (float wait = 0f; wait < 20f && UnityEditor.ShaderUtil.anythingCompiling; wait += Time.unscaledDeltaTime)
        {
            Animate(1f);
            yield return null;
        }
#endif
        for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / FadeSeconds;
            yield return null;
        }
        Destroy(gameObject);
    }

    void Animate(float progress)
    {
        barFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
        if (progress < 0.95f)
        {
            int dots = 1 + (int)(Time.unscaledTime * 2.5f) % 3;
            status.text = "Carregando" + new string('.', dots);
        }
        status.alpha = 0.6f + 0.4f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f));
    }

    void Build(string titleText, string subtitleText)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        Image back = Panel("Fundo", transform, Color.black);
        Stretch(back.rectTransform);

        title = Text("Titulo", 72f, ProjectFonts.Title, Parchment, new Vector2(0.5f, 0.56f), new Vector2(1400f, 110f));
        title.text = titleText;
        title.characterSpacing = 8f;
        Image rule = Panel("Fio", transform, Bronze);
        Place(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(420f, 2f));
        subtitle = Text("Subtitulo", 28f, ProjectFonts.Title, Bronze, new Vector2(0.5f, 0.46f), new Vector2(1400f, 50f));
        subtitle.text = (subtitleText ?? "").ToUpperInvariant();
        subtitle.characterSpacing = 6f;

        Image track = Panel("Barra", transform, new Color(1f, 1f, 1f, 0.12f));
        Place(track.rectTransform, new Vector2(0.5f, 0.16f), new Vector2(620f, 4f));
        Image fill = Panel("Progresso", track.transform, Bronze);
        barFill = fill.rectTransform;
        barFill.anchorMin = Vector2.zero;
        barFill.anchorMax = new Vector2(0f, 1f);
        barFill.offsetMin = barFill.offsetMax = Vector2.zero;
        status = Text("Estado", 22f, Act3Fonts.Body, Parchment, new Vector2(0.5f, 0.12f), new Vector2(620f, 36f));
        status.text = "Carregando";
    }

    TMP_Text Text(string name, float size, TMP_FontAsset font, Color color, Vector2 anchor, Vector2 box)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        RectTransform r = text.rectTransform;
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = box;
        r.anchoredPosition = Vector2.zero;
        return text;
    }

    static Image Panel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = name == "Fundo";
        return image;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
