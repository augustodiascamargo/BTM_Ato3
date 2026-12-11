using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

public static class WorldSignText
{
    public static void Fit(TextMeshPro text, Vector2 area)
    {
        text.font = A1ProjectFonts.Body;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = area;
        text.enableAutoSizing = true;
        text.fontSizeMin = .5f;
        text.fontSizeMax = 32f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        text.renderer.shadowCastingMode = ShadowCastingMode.Off;
        text.renderer.receiveShadows = false;
    }
}
