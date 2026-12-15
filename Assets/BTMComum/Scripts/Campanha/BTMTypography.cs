using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class BTMTypography : MonoBehaviour
{
    static BTMTypography instance;
    readonly Dictionary<TMP_Text, Object> applied = new Dictionary<TMP_Text, Object>();
    TMP_FontAsset title, body, handwriting;
    Font legacyBody;
    float nextScan;
    float fastUntil;

    public static TMP_FontAsset Title => ProjectFonts.Title;
    public static TMP_FontAsset Body => Act3Fonts.Body;
    public static TMP_FontAsset Handwriting => ProjectFonts.Handwriting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("Tipografia");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BTMTypography>();
    }

    void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        fastUntil = Time.unscaledTime + 1.5f;
    }

    void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        applied.Clear();
        fastUntil = Time.unscaledTime + 1.5f;
    }

    void LateUpdate()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + (Time.unscaledTime < fastUntil ? 0f : 0.25f);
        if (title == null) title = Title;
        if (body == null) body = Body;
        if (handwriting == null) handwriting = Handwriting;
        if (legacyBody == null) legacyBody = Resources.Load<Font>("Fonts/SourceSerif4-Regular");
        if (body == null) return;

        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            if (text == null) continue;
            TMP_FontAsset current = text.font;
            if (applied.TryGetValue(text, out Object last) && last == current) continue;
            TMP_FontAsset wanted = Pick(current);
            if (wanted != null && wanted != current)
            {
                bool condensed = current != null && current.name.IndexOf("Amatic", System.StringComparison.OrdinalIgnoreCase) >= 0;
                Material before = text.fontSharedMaterial;
                bool styled = before != null && current != null && before != current.material;
                text.font = wanted;
                Rebind(text, before, styled, wanted);
                if (condensed && !text.enableAutoSizing)
                {
                    text.fontSizeMax = text.fontSize;
                    text.fontSizeMin = Mathf.Max(8f, text.fontSize * 0.55f);
                    text.enableAutoSizing = true;
                }
            }
            applied[text] = text.font;
        }

        if (legacyBody == null) return;
        foreach (UnityEngine.UI.Text text in FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include))
        {
            if (text == null || text.font == legacyBody) continue;
            if (text.font != null && text.font.name.IndexOf("Shadows", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
            text.font = legacyBody;
        }
    }

    static readonly string[] StyleFloats =
    {
        "_OutlineWidth", "_OutlineSoftness", "_FaceDilate", "_UnderlayOffsetX", "_UnderlayOffsetY",
        "_UnderlayDilate", "_UnderlaySoftness"
    };
    static readonly string[] StyleColors = { "_OutlineColor", "_UnderlayColor", "_FaceColor" };
    static readonly string[] StyleKeywords = { "OUTLINE_ON", "UNDERLAY_ON", "UNDERLAY_INNER" };

    static void Rebind(TMP_Text text, Material before, bool styled, TMP_FontAsset font)
    {
        if (font == null || font.material == null) return;
        text.fontSharedMaterial = font.material;
        if (!styled || before == null) return;
        Material instance = text.fontMaterial;
        if (instance == null) return;
        foreach (string name in StyleFloats)
            if (before.HasProperty(name) && instance.HasProperty(name)) instance.SetFloat(name, before.GetFloat(name));
        foreach (string name in StyleColors)
            if (before.HasProperty(name) && instance.HasProperty(name)) instance.SetColor(name, before.GetColor(name));
        foreach (string keyword in StyleKeywords)
            if (before.IsKeywordEnabled(keyword)) instance.EnableKeyword(keyword);
        text.SetMaterialDirty();
        text.SetVerticesDirty();
    }

    TMP_FontAsset Pick(TMP_FontAsset current)
    {
        if (current == null) return body;
        if (current == title || current == body || current == handwriting) return current;
        string name = current.name;
        if (Has(name, "Shadows") || Has(name, "DialogueScript")) return handwriting != null ? handwriting : current;
        if (Has(name, "IMFell") || Has(name, "IM Fell") || Has(name, "MenuTitle")) return title != null ? title : current;
        if (Has(name, "SourceSerif")) return current;
        if (Has(name, "Amatic") || Has(name, "MenuUi"))
            return Has(name, "Bold") && title != null ? title : body;
        return body;
    }

    static bool Has(string name, string part) => name.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0;
}
