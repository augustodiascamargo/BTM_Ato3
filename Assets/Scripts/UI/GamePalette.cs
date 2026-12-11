using UnityEngine;

/// <summary>Interface colours drawn from the game's antique mirror and brass frame.</summary>
public static class GamePalette
{
    public static readonly Color Ink = new Color32(16, 28, 24, 255);
    public static readonly Color MirrorGreen = new Color32(32, 59, 50, 255);
    public static readonly Color RaisedGreen = new Color32(49, 78, 64, 255);
    public static readonly Color Gold = new Color32(200, 170, 110, 255);
    public static readonly Color GoldPressed = new Color32(184, 151, 91, 255);
    public static readonly Color Ivory = new Color32(238, 229, 208, 255);
    public static readonly Color Muted = new Color32(184, 193, 175, 255);
    public static readonly Color Paper = new Color32(222, 208, 172, 255);
    public static readonly Color PaperInk = new Color32(36, 53, 46, 255);
    public static readonly Color Copper = new Color32(166, 83, 71, 255);
    public static readonly Color Warning = new Color32(229, 170, 146, 255);

    public static Color Alpha(Color colour, float alpha)
    {
        colour.a = alpha;
        return colour;
    }

    public static string GoldHex => ColorUtility.ToHtmlStringRGB(Gold);
    public static string MutedHex => ColorUtility.ToHtmlStringRGB(Muted);
}
