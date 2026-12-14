using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class Act3Fonts
{
    static TMP_FontAsset body;
    static bool engineReady;

    public static TMP_FontAsset Title => ProjectFonts.Title;

    public static TMP_FontAsset Body
    {
        get
        {
            if (body != null)
                return body;
            body = Create("SourceSerif4-Regular");
            if (body == null)
                return TMP_Settings.defaultFontAsset;
            TMP_FontAsset italic = Create("SourceSerif4-Italic");
            TMP_FontAsset semi = Create("SourceSerif4-SemiBold");
            TMP_FontAsset semiItalic = Create("SourceSerif4-SemiBoldItalic");
            TMP_FontWeightPair[] table = body.fontWeightTable;
            if (table != null && table.Length > 7)
            {
                table[4].italicTypeface = italic;
                table[6].regularTypeface = semi;
                table[6].italicTypeface = semiItalic;
                table[7].regularTypeface = semi;
                table[7].italicTypeface = semiItalic;
            }
            if (TMP_Settings.defaultFontAsset != null)
                body.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            return body;
        }
    }

    public static void UseBody(TMP_Text text, bool outline = false)
    {
        text.font = Body;
        if (outline)
        {
            text.outlineWidth = 0.18f;
            text.outlineColor = new Color32(0, 0, 0, 210);
        }
    }

    public static void UseTitle(TMP_Text text)
    {
        text.font = Title;
    }

    static TMP_FontAsset Create(string file)
    {
        Font source = Resources.Load<Font>("Fonts/" + file);
        if (source == null)
            return null;
        if (!engineReady)
            engineReady = FontEngine.InitializeFontEngine() == FontEngineError.Success;
        if (!engineReady)
            return null;
        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, 90, 9,
            GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (asset != null)
            asset.name = file + " Runtime SDF";
        return asset;
    }
}
