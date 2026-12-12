using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Visual comum do campo de visão das câmeras de segurança (Atos 1 e 2):
/// um feixe vermelho translúcido que nasce quase invisível na lente, fica mais
/// denso com a distância e termina numa borda mais clara onde a câmera "enxerga".
/// </summary>
public static class BTMVisionCone
{
    // Vermelho calmo: a câmera está só varrendo a sala.
    public static readonly Color Calm = new Color(0.95f, 0.16f, 0.12f, 0.26f);
    // Laranja-avermelhado: a câmera está vendo o jogador.
    public static readonly Color Watching = new Color(1f, 0.36f, 0.1f, 0.38f);
    // Vermelho forte: alarme.
    public static readonly Color Alert = new Color(1f, 0.04f, 0.03f, 0.52f);

    private static Texture2D gradient;

    public static Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Transparent");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material material = new Material(shader) { name = "Campo de visão (vermelho)" };
        material.SetOverrideTag("RenderType", "Transparent");
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 0f);
        if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_SrcBlendAlpha")) material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        if (material.HasProperty("_DstBlendAlpha")) material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)RenderQueue.Transparent;

        Texture2D texture = Gradient();
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        material.color = color;
        return material;
    }

    /// <summary>UV do cone: u = distância relativa (0 na lente, 1 na ponta do alcance).</summary>
    public static Vector2[] BuildUVs(int segments, int rings)
    {
        Vector2[] uv = new Vector2[1 + segments * rings];
        uv[0] = Vector2.zero;
        for (int ring = 0; ring < rings; ring++)
        {
            float fraction = (ring + 1f) / rings;
            for (int segment = 0; segment < segments; segment++)
                uv[1 + ring * segments + segment] = new Vector2(fraction, (float)segment / segments);
        }
        return uv;
    }

    private static Texture2D Gradient()
    {
        if (gradient != null) return gradient;

        const int width = 128;
        gradient = new Texture2D(width, 2, TextureFormat.RGBA32, false)
        {
            name = "Gradiente do campo de visão",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };

        Color32[] pixels = new Color32[width * 2];
        for (int x = 0; x < width; x++)
        {
            float u = x / (width - 1f);
            // Some perto da lente, cresce com a distância e acende na borda final.
            float body = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.35f, u)) * Mathf.Lerp(0.45f, 0.85f, u);
            float rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 0.97f, u));
            float alpha = Mathf.Clamp01(Mathf.Max(body, rim));
            byte light = (byte)Mathf.RoundToInt(Mathf.Lerp(200f, 255f, rim));
            Color32 pixel = new Color32(255, light, light, (byte)Mathf.RoundToInt(alpha * 255f));
            pixels[x] = pixel;
            pixels[width + x] = pixel;
        }

        gradient.SetPixels32(pixels);
        gradient.Apply(false, true);
        return gradient;
    }
}
