using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cutscene em cartelas (texto sobre tela escura), no mesmo estilo da abertura do Ato 2.
/// Cada linha pode ser "Fala" (narração) ou "Personagem|Fala".
/// Espaço, Enter ou clique avançam a cartela.
/// </summary>
public sealed class Act3Cards : MonoBehaviour
{
    public static bool IsPlaying { get; private set; }

    string title;
    string[] lines;
    Action onDone;
    float backgroundAlpha;

    CanvasGroup group;
    TMP_Text titleText;
    TMP_Text speakerText;
    TMP_Text lineText;
    readonly List<Behaviour> paused = new List<Behaviour>();

    public static void Play(string title, string[] lines, Action onDone, bool opaque = true)
    {
        Act3Cards cards = new GameObject("Act3_Cutscene").AddComponent<Act3Cards>();
        cards.title = title;
        cards.lines = lines ?? Array.Empty<string>();
        cards.onDone = onDone;
        cards.backgroundAlpha = opaque ? 1f : 0.55f;
    }

    void Start()
    {
        IsPlaying = true;
        Time.timeScale = 0f;
        PauseGameplay();
        Build();
        StartCoroutine(Run());
    }

    void OnDestroy()
    {
        if (IsPlaying)
        {
            IsPlaying = false;
            Time.timeScale = 1f;
        }
    }

    void PauseGameplay()
    {
        foreach (Behaviour behaviour in FindObjectsByType<Behaviour>(FindObjectsSortMode.None))
        {
            if (!behaviour.enabled)
                continue;
            if (behaviour is PlayerController || behaviour is PlayerPickup || behaviour is CameraController ||
                behaviour is Act3Dodge || behaviour is PlayerInteraction)
            {
                behaviour.enabled = false;
                paused.Add(behaviour);
            }
        }
    }

    void ResumeGameplay()
    {
        foreach (Behaviour behaviour in paused)
            if (behaviour != null)
                behaviour.enabled = true;
        paused.Clear();
    }

    IEnumerator Run()
    {
        yield return Fade(0f, 1f, 0.45f);

        if (!string.IsNullOrEmpty(title))
        {
            titleText.text = title;
            yield return Hold(1.6f);
            titleText.text = "";
        }

        foreach (string raw in lines)
        {
            string speaker = "";
            string text = raw;
            int split = raw.IndexOf('|');
            if (split > 0)
            {
                speaker = raw.Substring(0, split).Trim();
                text = raw.Substring(split + 1).Trim();
            }

            speakerText.text = speaker.ToUpperInvariant();
            lineText.text = text;
            lineText.fontStyle = string.IsNullOrEmpty(speaker) ? FontStyles.Italic : FontStyles.Normal;
            yield return Hold(Mathf.Clamp(2.2f + text.Length * 0.035f, 2.6f, 7f));
        }

        speakerText.text = "";
        lineText.text = "";
        yield return Fade(1f, 0f, 0.45f);

        IsPlaying = false;
        Time.timeScale = 1f;
        ResumeGameplay();
        Action callback = onDone;
        Destroy(gameObject);
        callback?.Invoke();
    }

    IEnumerator Hold(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            bool skip = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
            if (skip && elapsed > 0.35f)
                break;
            yield return null;
        }
        yield return null;
    }

    IEnumerator Fade(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        group.alpha = to;
    }

    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 3000;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        GameObject bg = new GameObject("Fundo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bg.transform.SetParent(transform, false);
        Image image = bg.GetComponent<Image>();
        image.color = new Color(0.02f, 0.025f, 0.035f, backgroundAlpha);
        image.raycastTarget = false;
        RectTransform bgRect = image.rectTransform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = bgRect.offsetMax = Vector2.zero;

        titleText = Text("Titulo", 52f, new Vector2(0.5f, 0.6f), new Vector2(1400f, 100f), new Color(0.91f, 0.79f, 0.55f));
        titleText.fontStyle = FontStyles.Bold;
        titleText.characterSpacing = 6f;
        speakerText = Text("Personagem", 26f, new Vector2(0.5f, 0.5f), new Vector2(1300f, 50f), new Color(0.91f, 0.79f, 0.55f));
        speakerText.fontStyle = FontStyles.Bold;
        speakerText.characterSpacing = 4f;
        lineText = Text("Fala", 32f, new Vector2(0.5f, 0.38f), new Vector2(1320f, 220f), new Color(0.93f, 0.92f, 0.87f));

        TMP_Text hint = Text("Dica", 17f, new Vector2(0.5f, 0.06f), new Vector2(900f, 40f), new Color(1f, 1f, 1f, 0.45f));
        hint.text = "Espaço / clique para avançar";
    }

    TMP_Text Text(string name, float size, Vector2 anchor, Vector2 sizeDelta, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = sizeDelta;
        return text;
    }
}
