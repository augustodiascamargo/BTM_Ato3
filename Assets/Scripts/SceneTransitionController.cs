using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransitionController : MonoBehaviour
{
    private static SceneTransitionController instance;

    private CanvasGroup canvasGroup;
    private RectTransform topBar;
    private RectTransform bottomBar;
    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private string destinationScene;

    public static void LoadWithIntro(string sceneName)
    {
        if (instance != null)
            return;

        GameObject transitionObject = new GameObject("TransicaoCinematografica");
        instance = transitionObject.AddComponent<SceneTransitionController>();
        instance.destinationScene = sceneName;
        instance.StartCoroutine(instance.PlayTransition());
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        BuildOverlay();
    }

    private void BuildOverlay()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;

        GameObject background = CreateImage("Escurecimento", transform, Color.black);
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        topBar = CreateBar("FaixaSuperior", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        bottomBar = CreateBar("FaixaInferior", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        titleText = CreateText("TituloCartela", "FÁBRICA AURORA", 52f,
            ProjectFonts.Title, new Color(0.949f, 0.929f, 0.8f, 0f));
        SetCenteredRect(titleText.rectTransform, new Vector2(0f, 18f), new Vector2(1100f, 90f));
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.fontStyle = FontStyles.Bold;
        titleText.characterSpacing = 3f;

        subtitleText = CreateText("SubtituloCartela", "ARQUIVO 04   •   O OUTRO LADO DO ESPELHO", 22f,
            ProjectFonts.DisplayBold, new Color(0.84f, 0.75f, 0.57f, 0f));
        SetCenteredRect(subtitleText.rectTransform, new Vector2(0f, -42f), new Vector2(1100f, 48f));
        subtitleText.alignment = TextAlignmentOptions.Center;
        subtitleText.characterSpacing = 2f;
    }

    private IEnumerator PlayTransition()
    {
        yield return FadeAndBars(0f, 1f, 0.7f, 0f, 54f);

        AsyncOperation load = SceneManager.LoadSceneAsync(destinationScene, LoadSceneMode.Single);
        if (load != null)
        {
            while (!load.isDone)
                yield return null;
        }

        titleText.color = new Color(0.949f, 0.929f, 0.8f, 1f);
        subtitleText.color = new Color(0.84f, 0.75f, 0.57f, 1f);
        yield return new WaitForSecondsRealtime(1.15f);
        yield return FadeAndBars(1f, 0f, 1.05f, 54f, 0f);

        instance = null;
        Destroy(gameObject);
    }

    private IEnumerator FadeAndBars(float fromAlpha, float toAlpha, float duration,
        float fromBarHeight, float toBarHeight)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            canvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
            canvasGroup.blocksRaycasts = canvasGroup.alpha > .01f;
            SetBarHeight(topBar, Mathf.Lerp(fromBarHeight, toBarHeight, t), true);
            SetBarHeight(bottomBar, Mathf.Lerp(fromBarHeight, toBarHeight, t), false);
            yield return null;
        }

        canvasGroup.alpha = toAlpha;
        canvasGroup.blocksRaycasts = toAlpha > .01f;
        SetBarHeight(topBar, toBarHeight, true);
        SetBarHeight(bottomBar, toBarHeight, false);
    }

    private RectTransform CreateBar(string name, Vector2 anchor, Vector2 pivot)
    {
        GameObject bar = CreateImage(name, transform, Color.black);
        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = new Vector2(1920f, 0f);
        return rect;
    }

    private static void SetBarHeight(RectTransform rect, float height, bool top)
    {
        if (rect == null) return;
        rect.sizeDelta = new Vector2(1920f, height);
        rect.anchoredPosition = Vector2.zero;
    }

    private TMP_Text CreateText(string objectName, string value, float size,
        TMP_FontAsset font, Color color)
    {
        GameObject textObject = new GameObject(objectName,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(transform, false);
        TMP_Text text = textObject.GetComponent<TMP_Text>();
        text.font = font != null ? font : TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    private static GameObject CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(objectName,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return imageObject;
    }

    private static void SetCenteredRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
