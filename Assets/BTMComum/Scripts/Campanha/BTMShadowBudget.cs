using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Limita quantas luzes pontuais/spot projetam sombra. O museu do Ato 1 e as lâmpadas do Ato 3 ligavam sombra
/// suave em todas, o atlas de 2048 não cabia ("Reduced additional punctual light shadows resolution...") e o
/// jogo pesava em PCs fracos. As luzes mais fortes ficam com sombra; as outras continuam acesas, sem sombra.
/// Uma luz pontual ocupa 6 fatias do atlas e um spot, 1.
/// </summary>
public sealed class BTMShadowBudget : MonoBehaviour
{
    // Abaixo do limite em que o URP começa a reduzir a resolução (o aviso citava 24 mapas).
    const int MaxSlicesHigh = 16;
    const int MaxSlicesLow = 6;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        var go = new GameObject("Orcamento_De_Sombras");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<BTMShadowBudget>();
    }

    IEnumerator Start()
    {
        // As cenas montam a iluminação em corrotinas nos primeiros quadros/segundos: aplica algumas vezes.
        yield return null;
        Apply();
        yield return new WaitForSecondsRealtime(1f);
        Apply();
        yield return new WaitForSecondsRealtime(3f);
        Apply();
    }

    public static void Apply()
    {
        bool low = BTMGraphicsQuality.Level <= 0; // "Baixa" no menu: menos sombras
        // Um atlas de 2048 comporta 4 mapas na resolução alta: as luzes mais fortes ficam nítidas,
        // as seguintes entram na resolução baixa do URP (cabem muitas) e o resto fica sem sombra.
        int sharpBudget = low ? 0 : 4;
        int totalBudget = low ? MaxSlicesLow : MaxSlicesHigh;
        var candidates = new List<Light>();
        foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.type != LightType.Directional && l.shadows != LightShadows.None && l.enabled)
                candidates.Add(l);
        // Mais fortes e de maior alcance primeiro.
        candidates.Sort((a, b) => (b.intensity * b.range).CompareTo(a.intensity * a.range));
        int sharp = 0, used = 0;
        foreach (Light l in candidates)
        {
            int cost = l.type == LightType.Point ? 6 : 1;
            if (used + cost > totalBudget)
            {
                l.shadows = LightShadows.None;
                continue;
            }
            used += cost;
            bool keepSharp = sharp + cost <= sharpBudget;
            if (keepSharp) sharp += cost;
            else SetLowTier(l);
        }
    }

    static readonly System.Reflection.FieldInfo TierField = typeof(UniversalAdditionalLightData).GetField(
        "m_AdditionalLightsShadowResolutionTier", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    /// <summary>Resolução "baixa" das sombras extras do URP (o campo só tem leitura pública).</summary>
    static void SetLowTier(Light light)
    {
        var data = light.GetComponent<UniversalAdditionalLightData>();
        if (data == null) data = light.gameObject.AddComponent<UniversalAdditionalLightData>();
        TierField?.SetValue(data, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
    }
}
