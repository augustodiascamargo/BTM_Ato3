using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class A1ProjectFonts
{
    private static TMP_FontAsset title;
    private static TMP_FontAsset display;
    private static TMP_FontAsset displayBold;
    private static TMP_FontAsset handwriting;
    private static TMP_FontAsset body;
    private static bool fontEngineInitialized;
    // Keep the handwritten display face for headings, use a readable face for longer text.
    public static TMP_FontAsset Body => body != null ? body : (body = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ?? TMP_Settings.defaultFontAsset);
    public static TMP_FontAsset Title => Load(ref title, "Fonts/MenuTitleFont", "Fonts/Source/IMFellFrenchCanonSC-Regular");
    public static TMP_FontAsset Display => Load(ref display, "Fonts/MenuUiFont", "Fonts/Source/AmaticSC-Regular");
    public static TMP_FontAsset DisplayBold => Load(ref displayBold, "Fonts/MenuUiBoldFont", "Fonts/Source/AmaticSC-Bold");
    public static TMP_FontAsset Handwriting => Load(ref handwriting, "Fonts/DialogueScriptFont", "Fonts/Source/ShadowsIntoLightTwo-Regular");

    private static TMP_FontAsset Load(ref TMP_FontAsset cache, string assetPath, string sourcePath)
    {
        if (cache == null)
            cache = Resources.Load<TMP_FontAsset>(assetPath);
        if (cache == null)
        {
            Font source = Resources.Load<Font>(sourcePath);
            if (source != null)
            {
                if (!fontEngineInitialized)
                    fontEngineInitialized = FontEngine.InitializeFontEngine() == FontEngineError.Success;
                if (fontEngineInitialized)
                    cache = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                if (cache != null)
                    cache.name = source.name + " Runtime SDF";
            }
        }

        return cache != null ? cache : TMP_Settings.defaultFontAsset;
    }
}
