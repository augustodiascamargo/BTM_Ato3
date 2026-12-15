using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class A1SceneTransitionController : MonoBehaviour
{
    private static A1SceneTransitionController instance;
    private CanvasGroup canvasGroup;
    private RectTransform topBar;
    private RectTransform bottomBar;
    private TMP_Text titleText;
    private TMP_Text subtitleText;
    private string destinationScene;

    internal static bool IsRunning => instance != null;

    public static bool LoadWithIntro(string sceneName, bool fromBlack = false)
    {
        if (instance != null)
            return false;
        GameObject transitionObject = new GameObject("TransicaoCinematografica");
        instance = transitionObject.AddComponent<A1SceneTransitionController>();
        instance.destinationScene = sceneName;
        instance.SetSceneCaption(sceneName);
        instance.StartCoroutine(instance.PlayTransition(fromBlack));
        return true;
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
        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.raycastTarget = true;
        RectTransform backgroundRect = backgroundImage.rectTransform;
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;
        topBar = CreateBar("FaixaSuperior", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        bottomBar = CreateBar("FaixaInferior", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        titleText = CreateText("TituloCartela", "Fábrica Aurora", 52f, A1ProjectFonts.Title, GamePalette.Alpha(GamePalette.Ivory, 0));
        SetCenteredRect(titleText.rectTransform, new Vector2(0f, 18f), new Vector2(1100f, 90f));
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.fontStyle = FontStyles.Bold;
        titleText.characterSpacing = 3f;
        subtitleText = CreateText(
            "SubtituloCartela",
            "Beyond the Mirror",
            22f,
            A1ProjectFonts.Body,
            GamePalette.Alpha(GamePalette.Gold, 0));
        SetCenteredRect(subtitleText.rectTransform, new Vector2(0f, -42f), new Vector2(1100f, 48f));
        subtitleText.alignment = TextAlignmentOptions.Center;
        subtitleText.characterSpacing = 0f;
    }

    private IEnumerator PlayTransition(bool fromBlack)
    {
        if (fromBlack)
            canvasGroup.alpha = 1f;
        else
            yield return FadeAndBars(0f, 1f, 0.7f, 0f, 54f);
        AsyncOperation load = SceneManager.LoadSceneAsync(destinationScene, LoadSceneMode.Single);
        if (load != null)
        {
            while (!load.isDone)
                yield return null;
        }

        titleText.color = GamePalette.Ivory;
        subtitleText.color = GamePalette.Gold;
        yield return new WaitForSecondsRealtime(1.15f);
        yield return FadeAndBars(1f, 0f, 1.05f, 54f, 0f);
        instance = null;
        Destroy(gameObject);
    }

    private void SetSceneCaption(string sceneName)
    {
        switch (System.IO.Path.GetFileNameWithoutExtension(sceneName))
        {
            case "A1_Museu_Turno":
                titleText.text = "Museu";
                subtitleText.text = "Turno da manhã";
                break;
            case "A1_Museu_Infiltracao":
                titleText.text = "Museu";
                subtitleText.text = "Alguns minutos depois";
                break;
            case "A1_Fabrica_Turno":
                titleText.text = "Fábrica Aurora";
                subtitleText.text = "Elisa · Pouco antes";
                break;
            case "A1_Museu_Desfecho":
                titleText.text = "Museu";
                subtitleText.text = "Fim do turno";
                break;
            case "A1_Sonho_Ethan":
                titleText.text = "BEYOND THE MIRROR";
                subtitleText.text = "Ato 1 · O sonho";
                break;
            case "Primeira Parte":
                titleText.text = "Museu";
                subtitleText.text = "Ato 2 · O dia seguinte";
                break;
            case "Segunda Parte":
                titleText.text = "Fábrica têxtil";
                subtitleText.text = "Ato 2 · Elisa";
                break;
            case "Act3_Fabrica_Metalurgia":
                titleText.text = "Metalúrgica";
                subtitleText.text = "Ato 3 · A noite do ataque";
                break;
            default:
                titleText.text = "BEYOND THE MIRROR";
                subtitleText.text = "";
                break;
        }
    }

    private IEnumerator FadeAndBars(float fromAlpha, float toAlpha, float duration, float fromBarHeight, float toBarHeight)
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
        if (rect == null)
            return;
        rect.sizeDelta = new Vector2(1920f, height);
        rect.anchoredPosition = Vector2.zero;
    }

    private TMP_Text CreateText(string objectName, string value, float size, TMP_FontAsset font, Color color)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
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
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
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
