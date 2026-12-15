using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class BTMCombatControls
{
    public static readonly (string key, string action)[] Act1 =
    {
        ("CLIQUE ESQ.", "Atacar"), ("CLIQUE DIR.", "Defender"), ("Q + DIREÇÃO", "Esquivar"),
        ("BOTÃO DO MEIO", "Travar mira"), ("R", "Fúria (barra cheia)")
    };

    public static readonly (string key, string action)[] Act3 =
    {
        ("CLIQUE ESQ.", "Atacar / saltar"), ("CLIQUE DIR.", "Defender / contra-atacar"), ("Q + DIREÇÃO", "Esquivar"),
        ("F", "Golpe especial"), ("BOTÃO DO MEIO", "Travar mira"), ("R", "Fúria (barra cheia)")
    };

    public static GameObject ShowList((string key, string action)[] rows, Func<bool> active, Func<bool> hidden = null)
    {
        const float width = 318f, rowHeight = 30f, top = 40f;
        var canvas = BTMPaperUI.CreateCanvas("Comandos_Combate_Lista", 840);
        var root = new GameObject("Lista_Comandos", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        root.transform.SetParent(canvas.transform, false);
        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-28f, 28f);
        rect.sizeDelta = new Vector2(width, top + rows.Length * rowHeight + 12f);
        var background = root.GetComponent<Image>();
        background.color = GamePalette.Alpha(GamePalette.Ink, .58f);
        background.raycastTarget = false;
        Line(rect, 1f, GamePalette.Alpha(GamePalette.Gold, .55f));

        var heading = Label(rect, "COMANDOS", 18f, GamePalette.Alpha(GamePalette.Gold, .9f), A1ProjectFonts.Title);
        heading.alignment = TextAlignmentOptions.Left;
        heading.characterSpacing = 4f;
        Corner(heading.rectTransform, new Vector2(16f, -8f), new Vector2(width - 32f, 26f));

        for (int i = 0; i < rows.Length; i++)
        {
            float y = -top - i * rowHeight;
            var cap = new GameObject("Tecla_" + rows[i].key, typeof(RectTransform), typeof(Image));
            cap.transform.SetParent(rect, false);
            var capRect = cap.GetComponent<RectTransform>();
            Corner(capRect, new Vector2(16f, y - 3f), new Vector2(112f, rowHeight - 7f));
            var capImage = cap.GetComponent<Image>();
            capImage.color = GamePalette.Alpha(GamePalette.Gold, .85f);
            capImage.raycastTarget = false;
            var key = Label(capRect, rows[i].key, 13f, GamePalette.PaperInk, A1ProjectFonts.Body);
            key.fontStyle = FontStyles.Bold;
            key.rectTransform.anchorMin = Vector2.zero; key.rectTransform.anchorMax = Vector2.one;
            key.rectTransform.offsetMin = new Vector2(4f, 0f); key.rectTransform.offsetMax = new Vector2(-4f, 0f);

            var action = Label(rect, rows[i].action, 17f, GamePalette.Ivory, A1ProjectFonts.Body);
            action.alignment = TextAlignmentOptions.Left;
            Corner(action.rectTransform, new Vector2(140f, y), new Vector2(width - 152f, rowHeight));
        }

        var group = root.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;
        canvas.gameObject.AddComponent<Runner>().StartCoroutine(Follow(canvas.gameObject, group, active, hidden));
        return canvas.gameObject;
    }

    static IEnumerator Follow(GameObject canvas, CanvasGroup group, Func<bool> active, Func<bool> hidden)
    {
        while (canvas != null && active())
        {
            bool show = Time.timeScale > 0.01f && (hidden == null || !hidden());
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            yield return null;
        }
        for (float a = group.alpha; a > 0f; a -= Time.unscaledDeltaTime * 2f)
        {
            group.alpha = a;
            yield return null;
        }
        UnityEngine.Object.Destroy(canvas);
    }

    static void Corner(RectTransform r, Vector2 position, Vector2 size)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = position;
        r.sizeDelta = size;
    }

    public static (CanvasGroup group, RectTransform timer) Create(Transform parent, string title, (string key, string action)[] rows)
    {
        const float width = 1180f, height = 196f;
        var root = new GameObject("Comandos_Combate", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        root.transform.SetParent(parent, false);
        var rect = root.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.pivot = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -86f);
        rect.sizeDelta = new Vector2(width, height);
        var background = root.GetComponent<Image>();
        background.color = GamePalette.Alpha(GamePalette.Ink, .94f);
        background.raycastTarget = false;
        Line(rect, 1f, GamePalette.Alpha(GamePalette.Gold, .8f));
        Line(rect, 0f, GamePalette.Alpha(GamePalette.Gold, .35f));

        var heading = Label(rect, title.ToUpperInvariant(), 34f, GamePalette.Warning, A1ProjectFonts.Title);
        Place(heading.rectTransform, new Vector2(0f, -16f), new Vector2(width - 60f, 46f));
        heading.characterSpacing = 3f;

        float slot = (width - 60f) / rows.Length;
        for (int i = 0; i < rows.Length; i++)
        {
            float x = -((width - 60f) * .5f) + slot * (i + .5f);
            var cap = new GameObject("Tecla_" + rows[i].key, typeof(RectTransform), typeof(Image));
            cap.transform.SetParent(rect, false);
            var capRect = cap.GetComponent<RectTransform>();
            float capWidth = Mathf.Min(slot - 18f, Mathf.Max(64f, rows[i].key.Length * 15f + 28f));
            Place(capRect, new Vector2(x, -78f), new Vector2(capWidth, 44f));
            var capImage = cap.GetComponent<Image>();
            capImage.color = GamePalette.Gold;
            capImage.raycastTarget = false;
            var key = Label(capRect, rows[i].key, 20f, GamePalette.PaperInk, A1ProjectFonts.Body);
            key.fontStyle = FontStyles.Bold;
            key.rectTransform.anchorMin = Vector2.zero; key.rectTransform.anchorMax = Vector2.one;
            key.rectTransform.offsetMin = new Vector2(6f, 0f); key.rectTransform.offsetMax = new Vector2(-6f, 0f);

            var action = Label(rect, rows[i].action, 23f, GamePalette.Ivory, A1ProjectFonts.Body);
            Place(action.rectTransform, new Vector2(x, -130f), new Vector2(slot - 8f, 50f));
        }

        var bar = new GameObject("Tempo", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(rect, false);
        var barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = Vector2.zero;
        barRect.anchorMax = Vector2.right;
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = new Vector2(0f, 4f);
        var timer = bar.GetComponent<Image>();
        timer.color = GamePalette.Copper;
        timer.raycastTarget = false;

        var group = root.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        return (group, barRect);
    }

    public static void ShowFor(float seconds, string title, (string key, string action)[] rows)
    {
        var canvas = BTMPaperUI.CreateCanvas("Comandos_Combate_Tela", 850);
        var (group, timer) = Create(canvas.transform, title, rows);
        canvas.gameObject.AddComponent<Runner>().StartCoroutine(Fade(canvas.gameObject, group, timer, seconds));
    }

    static IEnumerator Fade(GameObject canvas, CanvasGroup group, RectTransform timer, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Clamp01(t / .25f) * Mathf.Clamp01((seconds - t) / .5f);
            timer.anchorMax = new Vector2(1f - t / seconds, 0f);
            yield return null;
        }
        UnityEngine.Object.Destroy(canvas);
    }

    sealed class Runner : MonoBehaviour { }

    static void Line(RectTransform parent, float y, Color color)
    {
        var go = new GameObject("Fio", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0f, y); r.anchorMax = new Vector2(1f, y);
        r.pivot = new Vector2(.5f, y);
        r.sizeDelta = new Vector2(0f, 2f);
        r.anchoredPosition = Vector2.zero;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    static void Place(RectTransform r, Vector2 position, Vector2 size)
    {
        r.anchorMin = r.anchorMax = new Vector2(.5f, 1f);
        r.pivot = new Vector2(.5f, 1f);
        r.anchoredPosition = position;
        r.sizeDelta = size;
    }

    static TMP_Text Label(RectTransform parent, string value, float size, Color color, TMP_FontAsset font)
    {
        var label = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        label.transform.SetParent(parent, false);
        if (font != null) label.font = font;
        label.text = value;
        label.fontSize = size;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .65f;
        label.fontSizeMax = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }
}
