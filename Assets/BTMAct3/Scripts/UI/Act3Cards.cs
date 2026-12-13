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
    Act3DialogBox box;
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

        for (int index = 0; index < lines.Length; index++)
        {
            string raw = lines[index];
            string speaker = "";
            string text = raw;
            int split = raw.IndexOf('|');
            if (split > 0)
            {
                speaker = raw.Substring(0, split).Trim();
                text = raw.Substring(split + 1).Trim();
            }

            // Letra a letra, com a mesma dica e o mesmo som das conversas dos Atos 1 e 2.
            box.Show(speaker, text, false, true);
            box.Group.alpha = 1f;
            yield return Hold(Mathf.Clamp(2.2f + text.Length * 0.035f, 2.6f, 7f) + text.Length / Act3DialogBox.CharactersPerSecond,
                index == lines.Length - 1);
        }
        GameAudio.StopDialogueBlip();

        box.Group.alpha = 0f;
        yield return Fade(1f, 0f, 0.45f);

        IsPlaying = false;
        Time.timeScale = 1f;
        ResumeGameplay();
        Action callback = onDone;
        Destroy(gameObject);
        callback?.Invoke();
    }

    IEnumerator Hold(float seconds, bool last = false)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            box.Tick(Time.unscaledDeltaTime);
            box.RefreshHint(last);
            bool skip = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
            if (skip && elapsed > 0.2f)
            {
                // Primeiro toque mostra a fala inteira; o segundo avança.
                if (box.Revealing) { box.RevealAll(); box.RefreshHint(last); elapsed = Mathf.Min(elapsed, seconds - 1.5f); }
                else break;
            }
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
        titleText.font = Act3Fonts.Title;
        titleText.characterSpacing = 6f;
        // Caixa de diálogo ornamentada (arte do time) na parte de baixo, como no Exemplos/Fábrica.png.
        box = Act3DialogBox.Create(transform, 1480f, 40f, 34f, Act3DialogBox.StyleSpeaker, Act3DialogBox.StyleLine);
        box.Group.alpha = 0f;
    }

    TMP_Text Text(string name, float size, Vector2 anchor, Vector2 sizeDelta, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);
        TMP_Text text = go.GetComponent<TMP_Text>();
        text.font = Act3Fonts.Body;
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
