using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Introdução narrativa curta da chegada de Ethan ao museu no Ato 2.</summary>
public sealed class Act2OpeningCutscene : MonoBehaviour
{
    CanvasGroup group;
    TMP_Text title;
    TMP_Text narration;
    PlayerController player;
    CameraController cameraController;
    Coroutine playback;
    bool closing;
    bool advanceRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Primeira Parte") return;
        // O cabeçalho legado não deve reaparecer quando a introdução é pulada no reinício.
        foreach (var root in scene.GetRootGameObjects())
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == "Ato2_Abertura") child.gameObject.SetActive(false);
        // A Primeira Parte começa diretamente no Corredor 3.
        return;
    }

    void Start()
    {
        GameObject oldHeading = GameObject.Find("Ato2_Abertura");
        if (oldHeading != null) oldHeading.SetActive(false);
        player = FindObjectOfType<PlayerController>();
        cameraController = FindObjectOfType<CameraController>();
        if (player != null) player.enabled = false;
        if (cameraController != null) cameraController.enabled = false;
        BuildOverlay();
        playback = StartCoroutine(Play());
    }

    void Update()
    {
        if (!closing && Input.GetKeyDown(KeyCode.Space))
            advanceRequested = true;
    }

    void Skip()
    {
        if (closing) return;
        closing = true;
        if (playback != null) StopCoroutine(playback);
        if (group != null) group.alpha = 0f;
        Finish();
    }

    void Finish()
    {
        if (player != null) player.enabled = true;
        if (cameraController != null) cameraController.enabled = true;
        Transform overlay = transform.Find("Cartela_Introducao_Ato2");
        if (overlay != null) Destroy(overlay.gameObject);
        Destroy(gameObject);
    }

    void BuildOverlay()
    {
        GameObject root = new GameObject("Cartela_Introducao_Ato2", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 3000;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        group = root.GetComponent<CanvasGroup>();
        group.alpha = 1f;

        Image background = CreateImage(root.transform, Color.black);
        RectTransform bg = background.rectTransform;
        bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one;
        bg.offsetMin = Vector2.zero; bg.offsetMax = Vector2.zero;

        title = CreateText(root.transform, "BEYOND THE MIRROR", 48f, FontStyles.Bold);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.61f);
        title.rectTransform.sizeDelta = new Vector2(1200f, 90f);
        title.alignment = TextAlignmentOptions.Center;
        title.characterSpacing = 5f;
        title.color = new Color(0.91f, 0.79f, 0.55f);

        narration = CreateText(root.transform, "", 29f, FontStyles.Normal);
        narration.rectTransform.anchorMin = narration.rectTransform.anchorMax = new Vector2(0.5f, 0.42f);
        narration.rectTransform.sizeDelta = new Vector2(1320f, 150f);
        narration.alignment = TextAlignmentOptions.Center;
        narration.enableWordWrapping = true;
        narration.color = new Color(0.93f, 0.92f, 0.87f);
    }

    IEnumerator Play()
    {
        yield return WaitOrAdvance(0.8f);
        yield return ShowCard("ATO 2", 1.7f);
        yield return ShowCard("No dia seguinte, Ethan voltou ao museu com o colar que havia escondido.", 3.2f);
        yield return ShowCard("Durante a noite, ele preparou uma lista de lugares para procurar informações. Pela lógica, começaria pela Sala das Revoltas.", 4f);
        yield return ShowCard("O roubo do artefato continua sem resposta. Os guardas observam os funcionários antigos; Ethan precisa agir sem chamar atenção.", 4f);
        yield return FadeOut(1f);
        Finish();
    }

    IEnumerator ShowCard(string copy, float duration)
    {
        narration.text = copy;
        narration.alpha = 0f;
        for (float t = 0; t < 0.55f; t += Time.unscaledDeltaTime)
        {
            narration.alpha = Mathf.Clamp01(t / 0.55f);
            yield return null;
        }
        narration.alpha = 1f;
        // Cada toque de Espaço encerra apenas esta descrição e avança para a próxima.
        advanceRequested = false;
        yield return WaitOrAdvance(duration);
    }

    IEnumerator WaitOrAdvance(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration && !advanceRequested)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        advanceRequested = false;
    }

    IEnumerator FadeOut(float duration)
    {
        float start = group.alpha;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(start, 0f, elapsed / duration);
            yield return null;
        }
        group.alpha = 0f;
    }

    static TMP_Text CreateText(Transform parent, string copy, float size, FontStyles style)
    {
        GameObject go = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = copy; text.fontSize = size; text.fontStyle = style; text.raycastTarget = false;
        return text;
    }

    static Image CreateImage(Transform parent, Color color)
    {
        GameObject go = new GameObject("Fundo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        return image;
    }
}
