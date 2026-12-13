using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Qualidade gráfica do jogo (Baixa / Média / Alta), escolhida em Configurações no menu inicial.
/// Na primeira vez escolhe sozinha pelo hardware (placa de vídeo integrada → Baixa).
/// Mexe na resolução interna, nas sombras, no SSAO, no antisserrilhado e nas texturas.
/// No Editor a troca vale numa cópia temporária do asset do URP (o asset do projeto não é gravado) e o original
/// volta ao sair do Play. Antes a opção não fazia nada no Editor e parecia quebrada.
/// </summary>
public static class BTMGraphicsQuality
{
    public const string PrefKey = "BM.Qualidade";
    public static readonly string[] Names = { "Baixa", "Média", "Alta" };

    struct Original
    {
        public float renderScale, shadowDistance;
        public int cascades, mainResolution, extraResolution;
        public bool softShadows, extraShadows;
    }

    static Original original;
    static bool captured;
    static Runner runner;

    public static int Level { get; private set; } = 2;
    public static string LevelName => Names[Level];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        int saved = PlayerPrefs.GetInt(PrefKey, -1);
        Apply(saved >= 0 ? saved : Detect(), false);
        if (runner == null)
        {
            var go = new GameObject("BTM_QualidadeGrafica") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<Runner>();
        }
    }

    /// <summary>Palpite inicial: pouca memória de vídeo (integrada) ou de sistema → qualidade menor.</summary>
    static int Detect()
    {
        int vram = SystemInfo.graphicsMemorySize, ram = SystemInfo.systemMemorySize;
        if (vram < 2500 || ram < 6000 || SystemInfo.processorCount <= 2) return 0;
        if (vram < 5000 || SystemInfo.processorCount <= 4) return 1;
        return 2;
    }

    public static void Cycle() => Apply((Level + 1) % Names.Length, true);

    public static void Apply(int level, bool save)
    {
        Level = Mathf.Clamp(level, 0, Names.Length - 1);
        if (save)
        {
            PlayerPrefs.SetInt(PrefKey, Level);
            PlayerPrefs.Save();
        }
        ApplyPipeline();
        ApplyCamera(Camera.main);
    }

    static RenderPipelineAsset editorCopy, editorQualityAsset;
    static float editorLodBias;
    static int editorMipLimit;

    /// <summary>Asset em que a qualidade é aplicada: o do jogo na build; no Editor, uma cópia só desta sessão de Play.</summary>
    static RenderPipelineAsset Target()
    {
        var current = GraphicsSettings.currentRenderPipeline;
        if (!Application.isEditor || current == null) return current;
        if (editorCopy == null)
        {
            editorQualityAsset = QualitySettings.renderPipeline;
            editorLodBias = QualitySettings.lodBias;
            editorMipLimit = QualitySettings.globalTextureMipmapLimit;
            editorCopy = UnityEngine.Object.Instantiate(current);
            editorCopy.name = current.name + " (cópia do Play)";
            editorCopy.hideFlags = HideFlags.DontSave;
            QualitySettings.renderPipeline = editorCopy;
            Application.quitting += RestoreEditorAsset;
        }
        return editorCopy;
    }

    static void RestoreEditorAsset()
    {
        Application.quitting -= RestoreEditorAsset;
        QualitySettings.renderPipeline = editorQualityAsset;
        QualitySettings.lodBias = editorLodBias;
        QualitySettings.globalTextureMipmapLimit = editorMipLimit;
        if (editorCopy != null) UnityEngine.Object.DestroyImmediate(editorCopy);
        editorCopy = null;
        captured = false;
    }

    static void ApplyPipeline()
    {
        var asset = Target();
        if (asset == null) return;
        try
        {
            if (!captured)
            {
                original = new Original
                {
                    renderScale = Get<float>(asset, "m_RenderScale", 1f),
                    shadowDistance = Get<float>(asset, "m_ShadowDistance", 50f),
                    cascades = Get<int>(asset, "m_ShadowCascadeCount", 4),
                    mainResolution = Get<int>(asset, "m_MainLightShadowmapResolution", 2048),
                    extraResolution = Get<int>(asset, "m_AdditionalLightsShadowmapResolution", 2048),
                    softShadows = Get<bool>(asset, "m_SoftShadowsSupported", true),
                    extraShadows = Get<bool>(asset, "m_AdditionalLightShadowsSupported", true)
                };
                captured = true;
            }

            switch (Level)
            {
                case 0:
                    Set(asset, "m_RenderScale", Mathf.Min(original.renderScale, 0.72f));
                    Set(asset, "m_ShadowDistance", Mathf.Min(original.shadowDistance, 22f));
                    Set(asset, "m_ShadowCascadeCount", 1);
                    Set(asset, "m_MainLightShadowmapResolution", Mathf.Min(original.mainResolution, 1024));
                    Set(asset, "m_AdditionalLightsShadowmapResolution", Mathf.Min(original.extraResolution, 512));
                    Set(asset, "m_SoftShadowsSupported", false);
                    Set(asset, "m_AdditionalLightShadowsSupported", false);
                    break;
                case 1:
                    Set(asset, "m_RenderScale", Mathf.Min(original.renderScale, 0.87f));
                    Set(asset, "m_ShadowDistance", Mathf.Min(original.shadowDistance, 32f));
                    Set(asset, "m_ShadowCascadeCount", Mathf.Min(original.cascades, 2));
                    Set(asset, "m_MainLightShadowmapResolution", Mathf.Min(original.mainResolution, 2048));
                    Set(asset, "m_AdditionalLightsShadowmapResolution", Mathf.Min(original.extraResolution, 1024));
                    Set(asset, "m_SoftShadowsSupported", original.softShadows);
                    Set(asset, "m_AdditionalLightShadowsSupported", original.extraShadows);
                    break;
                default:
                    Set(asset, "m_RenderScale", original.renderScale);
                    Set(asset, "m_ShadowDistance", original.shadowDistance);
                    Set(asset, "m_ShadowCascadeCount", original.cascades);
                    Set(asset, "m_MainLightShadowmapResolution", original.mainResolution);
                    Set(asset, "m_AdditionalLightsShadowmapResolution", original.extraResolution);
                    Set(asset, "m_SoftShadowsSupported", original.softShadows);
                    Set(asset, "m_AdditionalLightShadowsSupported", original.extraShadows);
                    break;
            }

            // Os dados do renderizador são compartilhados com o asset do projeto: no Editor o SSAO fica como está.
            if (!Application.isEditor) SetAmbientOcclusion(asset, Level >= 2);
            QualitySettings.lodBias = Level == 0 ? 0.7f : Level == 1 ? 1.2f : 2f;
            QualitySettings.globalTextureMipmapLimit = Level == 0 ? 1 : 0;
        }
        catch (Exception error)
        {
            Debug.LogWarning("[Qualidade] Não foi possível aplicar a qualidade gráfica: " + error.Message);
        }
    }

    // O SSAO é o efeito mais caro do renderizador: só fica ligado na qualidade Alta.
    static void SetAmbientOcclusion(object asset, bool active)
    {
        if (!(Field(asset, "m_RendererDataList")?.GetValue(asset) is Array renderers)) return;
        foreach (object data in renderers)
        {
            if (data == null) continue;
            var features = data.GetType().GetProperty("rendererFeatures", BindingFlags.Public | BindingFlags.Instance)?.GetValue(data) as System.Collections.IList;
            if (features == null) continue;
            foreach (object feature in features)
            {
                if (feature == null || feature.GetType().Name.IndexOf("AmbientOcclusion", StringComparison.Ordinal) < 0) continue;
                feature.GetType().GetMethod("SetActive", BindingFlags.Public | BindingFlags.Instance)?.Invoke(feature, new object[] { active });
            }
        }
    }

    static void ApplyCamera(Camera camera)
    {
        if (camera == null || Level >= 2) return;
        var data = camera.GetComponent<UniversalAdditionalCameraData>();
        if (data == null) return;
        data.antialiasing = Level == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.Low;
    }

    static FieldInfo Field(object target, string name)
    {
        for (Type type = target.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (field != null) return field;
        }
        return null;
    }

    static T Get<T>(object target, string name, T fallback)
    {
        object value = Field(target, name)?.GetValue(target);
        if (value == null) return fallback;
        if (value is T typed) return typed;
        try { return (T)Convert.ChangeType(value, typeof(T)); } catch { return fallback; }
    }

    static void Set(object target, string name, object value)
    {
        FieldInfo field = Field(target, name);
        if (field == null) return;
        field.SetValue(target, field.FieldType.IsEnum
            ? Enum.ToObject(field.FieldType, Convert.ToInt32(value))
            : Convert.ChangeType(value, field.FieldType));
    }

    /// <summary>Reaplica o antisserrilhado depois que cada cena configura a própria câmera.</summary>
    sealed class Runner : MonoBehaviour
    {
        void OnEnable() => SceneManager.sceneLoaded += Loaded;
        void OnDisable() => SceneManager.sceneLoaded -= Loaded;
        void Loaded(Scene scene, LoadSceneMode mode) => StartCoroutine(AfterSetup());

        IEnumerator AfterSetup()
        {
            yield return null;
            yield return null;
            ApplyCamera(Camera.main);
        }
    }
}
