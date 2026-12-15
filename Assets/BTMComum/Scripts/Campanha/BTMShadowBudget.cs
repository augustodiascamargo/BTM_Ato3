using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public sealed class BTMShadowBudget : MonoBehaviour
{
    const int MaxSlicesHigh = 10;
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
        yield return null;
        Apply();
        yield return new WaitForSecondsRealtime(1f);
        Apply();
        yield return new WaitForSecondsRealtime(3f);
        Apply();
    }

    public static void Apply()
    {
        bool low = BTMGraphicsQuality.Level <= 0;
        int sharpBudget = low ? 0 : BTMGraphicsQuality.Level >= 2 ? 3 : 2;
        int totalBudget = low ? MaxSlicesLow : MaxSlicesHigh;
        var candidates = new List<Light>();
        foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.type != LightType.Directional && l.shadows != LightShadows.None && l.enabled)
                candidates.Add(l);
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
            SetSoftness(l, keepSharp && BTMGraphicsQuality.Level >= 2 ? SoftShadowQuality.Medium : SoftShadowQuality.Low);
        }
    }

    static readonly System.Reflection.FieldInfo TierField = typeof(UniversalAdditionalLightData).GetField(
        "m_AdditionalLightsShadowResolutionTier", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    static void SetLowTier(Light light)
    {
        var data = light.GetComponent<UniversalAdditionalLightData>();
        if (data == null) data = light.gameObject.AddComponent<UniversalAdditionalLightData>();
        TierField?.SetValue(data, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);
    }

    static void SetSoftness(Light light, SoftShadowQuality quality)
    {
        var data = light.GetComponent<UniversalAdditionalLightData>();
        if (data == null) data = light.gameObject.AddComponent<UniversalAdditionalLightData>();
        data.softShadowQuality = quality;
    }
}
