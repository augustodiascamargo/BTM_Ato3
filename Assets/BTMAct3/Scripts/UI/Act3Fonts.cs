using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Fontes da interface do Ato 3, seguindo o guia de tipografia do jogo:
/// - <see cref="Title"/>: IM Fell French Canon SC (títulos, nomes, números grandes) — vem de <see cref="ProjectFonts.Title"/>;
/// - <see cref="Body"/>: Source Serif 4 (objetivos, falas, avisos). Itálico e negrito usam os arquivos de verdade
///   (tabela de pesos do TMP), não o itálico/negrito "falso" inclinado.
/// As fontes ficam em Resources/Fonts e viram TMP dinâmicas na primeira vez que são pedidas.
/// </summary>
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
            // Peso 400 (normal) e 700 (<b>/Bold) — o negrito usa o seminegrito, que é mais elegante no tamanho da HUD.
            TMP_FontWeightPair[] table = body.fontWeightTable;
            if (table != null && table.Length > 7)
            {
                table[4].italicTypeface = italic;
                table[6].regularTypeface = semi;
                table[6].italicTypeface = semiItalic;
                table[7].regularTypeface = semi;
                table[7].italicTypeface = semiItalic;
            }
            // Símbolos que a Source Serif não tem (setas, marcas) caem na fonte padrão.
            if (TMP_Settings.defaultFontAsset != null)
                body.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            return body;
        }
    }

    /// <summary>Aplica a fonte de corpo e um contorno leve para ler sobre o cenário escuro ou claro.</summary>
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
