using TMPro;
using UnityEngine;

public static class A1ProjectFonts
{
    private static TMP_FontAsset body;
    public static TMP_FontAsset Body => body != null ? body : (body = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ?? TMP_Settings.defaultFontAsset);
    public static TMP_FontAsset Title => ProjectFonts.Title;
    public static TMP_FontAsset Display => ProjectFonts.Display;
    public static TMP_FontAsset DisplayBold => ProjectFonts.DisplayBold;
    public static TMP_FontAsset Handwriting => ProjectFonts.Handwriting;
}
