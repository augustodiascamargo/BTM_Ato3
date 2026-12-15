using UnityEngine;
using UnityEngine.Rendering;

public static class BTMVisionCone
{
    public static readonly Color Calm = new Color(1f, 0.88f, 0.6f, 0.42f);
    public static readonly Color Watching = new Color(1f, 0.68f, 0.25f, 0.5f);
    public static readonly Color Alert = new Color(1f, 0.3f, 0.2f, 0.55f);

    private static Texture2D gradient;

    public static Material CreateMaterial(Color color)
    {
        Material template = Resources.Load<Material>("BTMComum/CampoDeVisao");
        if (template != null)
        {
            Material copy = new Material(template) { name = "Campo de visão" };
            Texture2D map = Gradient();
            if (copy.HasProperty("_BaseMap")) copy.SetTexture("_BaseMap", map);
            if (copy.HasProperty("_MainTex")) copy.SetTexture("_MainTex", map);
            copy.color = color;
            return copy;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Transparent");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material material = new Material(shader) { name = "Campo de visão" };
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
            float body = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.35f, u)) * Mathf.Lerp(0.12f, 0.28f, u);
            float rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.9f, 0.985f, u)) * 1.4f;
            float alpha = Mathf.Clamp01(Mathf.Max(body, rim));
            Color32 pixel = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            pixels[x] = pixel;
            pixels[width + x] = pixel;
        }

        gradient.SetPixels32(pixels);
        gradient.Apply(false, true);
        return gradient;
    }
}
