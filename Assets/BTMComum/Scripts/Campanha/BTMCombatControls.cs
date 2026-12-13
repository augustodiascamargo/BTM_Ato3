using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cartão de comandos de combate igual nos Atos 1 e 3: título, teclas em "teclinhas" douradas e a ação de cada uma.
/// Substitui a faixa escura com uma linha só ("Mouse esq. · Atacar ...") do Ato 1, e o Ato 3, que não mostrava
/// os comandos em lugar nenhum.
/// </summary>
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

    /// <summary>Monta o cartão dentro de <paramref name="parent"/>. Devolve o grupo (para sumir) e a barra de tempo.</summary>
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
        // Fio dourado em cima e embaixo, como as réguas das folhas de inventário.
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

    /// <summary>Mostra o cartão por alguns segundos (tela própria, sem travar o jogo) e some sozinho.</summary>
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
        Object.Destroy(canvas);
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
