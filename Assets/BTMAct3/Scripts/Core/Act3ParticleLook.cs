using UnityEngine;

/// <summary>
/// Material de partícula compartilhado: textura redonda e suave, transparente.
/// Sem isso o URP desenha cada partícula como um quadrado opaco.
/// </summary>
public static class Act3ParticleLook
{
    static Texture2D soft;

    static Texture2D Soft()
    {
        if (soft != null) return soft;
        const int n = 64;
        soft = new Texture2D(n, n, TextureFormat.RGBA32, false);
        soft.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                soft.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        soft.Apply();
        return soft;
    }

    /// <summary>additive = brilho (faíscas); senão mistura por alfa (fumaça).</summary>
    public static Material Make(Color color, bool additive)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        Material m = new Material(shader);
        m.SetTexture("_BaseMap", Soft());
        m.SetTexture("_MainTex", Soft());
        // A cor vem da partícula (startColor); aqui fica branco para não escurecer duas vezes.
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (additive) m.EnableKeyword("_BLENDMODE_ADD"); else m.EnableKeyword("_ALPHABLEND_ON");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }

    /// <summary>Some aos poucos no fim da vida (em vez de sumir de uma vez).</summary>
    public static void Fade(ParticleSystem ps, float startAlpha, bool grow)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(startAlpha, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        if (grow)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.6f));
        }
    }
}
