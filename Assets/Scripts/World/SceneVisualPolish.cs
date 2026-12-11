using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// O perfil pertence à cena; o asset compartilhado da renderização não é alterado.
[DisallowMultipleComponent]
public sealed class SceneVisualPolish : MonoBehaviour
{
    private enum Interior { None, Museum, Factory }
    private VolumeProfile profile;

    public static void Apply(GameObject owner, bool night, bool dream = false) => Apply(owner, night, dream, Interior.None);

    public static void ApplyInterior(GameObject owner, bool museum) => Apply(owner, true, false, museum ? Interior.Museum : Interior.Factory);

    private static void Apply(GameObject owner, bool night, bool dream, Interior interior)
    {
        if (owner.GetComponent<SceneVisualPolish>() != null)
            return;
        var polish = owner.AddComponent<SceneVisualPolish>();
        polish.Configure(night, dream, interior);
    }

    private void Configure(bool night, bool dream, Interior interior)
    {
        SetAmbientLight(night, dream, interior);
        bool inside = interior != Interior.None;
        bool hasSun = false;
        foreach (var light in FindObjectsByType<Light>())
        {
            if (light.type != LightType.Directional)
                continue;
            hasSun = true;
            SetShadows(light, inside);
        }

        if (!hasSun && !dream)
        {
            var sunObject = new GameObject(inside ? "Luz_Ambiente_Fabrica" : "Luz_Luar_Patio");
            sunObject.transform.SetParent(transform, false);
            sunObject.transform.rotation = Quaternion.Euler(38, -35, 0);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(.72f, .81f, 1f);
            sun.intensity = inside ? .64f : 1.2f;
            SetShadows(sun, inside);
            RenderSettings.sun = sun;
        }

        ConfigureCameraAndVolume(night, dream, interior);
    }

    private static void SetShadows(Light light, bool inside)
    {
        light.shadows = LightShadows.Soft;
        light.shadowStrength = inside ? .58f : .75f;
        light.shadowBias = .035f;
        light.shadowNormalBias = .22f;
    }

    private static void SetAmbientLight(bool night, bool dream, Interior interior)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = night ? new Color(.44f, .49f, .59f) : new Color(.67f, .66f, .63f);
        RenderSettings.ambientEquatorColor = night ? new Color(.29f, .33f, .41f) : new Color(.49f, .46f, .40f);
        RenderSettings.ambientGroundColor = night ? new Color(.17f, .20f, .26f) : new Color(.28f, .25f, .22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = night ? new Color(.12f, .16f, .23f) : new Color(.34f, .34f, .33f);
        RenderSettings.fogDensity = dream ? .013f : night ? .006f : .003f;
        switch (interior)
        {
            case Interior.Museum:
                RenderSettings.ambientSkyColor = new Color(.46f, .51f, .60f);
                RenderSettings.ambientEquatorColor = new Color(.38f, .41f, .47f);
                RenderSettings.ambientGroundColor = new Color(.25f, .26f, .31f);
                RenderSettings.fogColor = new Color(.13f, .16f, .21f);
                RenderSettings.fogDensity = .004f;
                break;
            case Interior.Factory:
                RenderSettings.ambientSkyColor = new Color(.43f, .47f, .56f);
                RenderSettings.ambientEquatorColor = new Color(.38f, .37f, .40f);
                RenderSettings.ambientGroundColor = new Color(.24f, .22f, .23f);
                RenderSettings.fogColor = new Color(.15f, .155f, .18f);
                RenderSettings.fogDensity = .005f;
                break;
        }
    }

    private void ConfigureCameraAndVolume(bool night, bool dream, Interior interior)
    {
        var camera = Camera.main;
        if (camera != null)
        {
            camera.allowHDR = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
        }

        var volumeObject = new GameObject("Atmosfera_Cinematografica");
        volumeObject.transform.SetParent(transform, false);
        var volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 20;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = profile;
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var bloom = profile.Add<Bloom>();
        bloom.threshold.Override(1.1f);
        bloom.intensity.Override(dream ? .22f : .12f);
        bloom.scatter.Override(.55f);
        var color = profile.Add<ColorAdjustments>();
        color.postExposure.Override(interior == Interior.Museum ? .29f : interior == Interior.Factory ? .48f : night ? .65f : .4f);
        color.contrast.Override(interior == Interior.None ? 3f : 7f);
        color.saturation.Override(interior == Interior.None ? -7f : -10f);
        var vignette = profile.Add<Vignette>();
        vignette.intensity.Override(dream ? .14f : interior == Interior.None ? .09f : .12f);
        vignette.smoothness.Override(.5f);
    }

    private void OnDestroy()
    {
        if (profile == null)
            return;
        foreach (var component in profile.components)
            Destroy(component);
        Destroy(profile);
    }
}
