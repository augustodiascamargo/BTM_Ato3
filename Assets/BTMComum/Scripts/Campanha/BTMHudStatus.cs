using TMPro;
using UnityEngine;

/// <summary>
/// Texto de estado ao lado do orbe da HUD, igual nos três atos: "DISCRETO", "SENDO OBSERVADO · 40%",
/// "DETECTADO" (furtividade) ou "FÚRIA · 60%", "FÚRIA PRONTA · APERTE R", "FÚRIA ATIVA" (combate).
/// Usa a fonte de título do jogo (IM Fell) com contorno escuro; antes era uma fonte simples e só existia no Ato 1.
/// </summary>
public static class BTMHudStatus
{
    public static readonly Color Calm = GamePalette.Ivory;
    public static readonly Color Watched = GamePalette.Warning;
    public static readonly Color Detected = new Color(0.93f, 0.36f, 0.27f);

    public static string Stealth(float exposure) =>
        exposure >= 1f ? "DETECTADO"
        : exposure > .02f ? "SENDO OBSERVADO  ·  " + Mathf.CeilToInt(Mathf.Clamp01(exposure) * 100f) + "%"
        : "DISCRETO";

    public static Color StealthColor(float exposure) => exposure >= 1f ? Detected : exposure > .02f ? Watched : Calm;

    public static string Fury(float charge, bool ready, bool active, string key) =>
        active ? "FÚRIA ATIVA" : ready ? "FÚRIA PRONTA  ·  APERTE " + key : "FÚRIA  ·  " + Mathf.RoundToInt(Mathf.Clamp01(charge) * 100f) + "%";

    public static Color FuryColor(bool ready, bool active) => active ? GamePalette.Gold : ready ? Watched : Calm;

    public static void Style(TMP_Text label, float size = 21f)
    {
        if (label == null) return;
        if (A1ProjectFonts.Title != null) label.font = A1ProjectFonts.Title;
        label.fontSize = size;
        label.fontStyle = FontStyles.Normal;
        label.characterSpacing = 3f;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.outlineWidth = 0.18f;
        label.outlineColor = new Color32(0, 0, 0, 210);
        label.raycastTarget = false;
    }
}
