using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Animações extras da cutscene feitas a partir das da Kevin Iglesias.
/// "Levantar" = Death01 (cair) tocada de trás para frente e mais devagar, com alguns segundos deitado no começo.
/// </summary>
public static class CutsceneClips
{
    const string Folder = "Assets/BTMAct3/Animation/Cutscene";
    const string Death = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@Death01.fbx";

    public static AnimationClip GetUp(float lyingSeconds = 2.5f, float slow = 2.2f)
    {
        string path = Folder + "/Ethan_Levantar.anim";
        AnimationClip source = AssetDatabase.LoadAllAssetsAtPath(Death).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview"));
        if (source == null)
            throw new System.Exception("Animação não encontrada: " + Death);
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/BTMAct3/Animation", "Cutscene");

        var clip = new AnimationClip { name = "Ethan_Levantar", frameRate = source.frameRate };
        float length = source.length * slow;
        foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
            var keys = new Keyframe[curve.length + 1];
            // Deitado: o último quadro do Death01 parado durante lyingSeconds.
            Keyframe last = curve.keys[curve.length - 1];
            keys[0] = new Keyframe(0f, last.value, 0f, 0f);
            for (int i = 0; i < curve.length; i++)
            {
                Keyframe k = curve.keys[curve.length - 1 - i];
                // Tempo invertido; as tangentes trocam de lado e de sinal.
                // Tempo invertido e esticado ("slow" vezes mais lento): tangentes trocam de sinal e encolhem.
                keys[i + 1] = new Keyframe(lyingSeconds + (length - k.time * slow), k.value, -k.outTangent / slow, -k.inTangent / slow);
            }
            AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(keys));
        }
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        // Tudo "Bake Into Pose": o personagem levanta no lugar; quem posiciona é a trilha "Mover ator".
        settings.loopBlendOrientation = true;
        settings.loopBlendPositionY = true;
        settings.loopBlendPositionXZ = true;
        settings.keepOriginalOrientation = true;
        settings.keepOriginalPositionY = true;
        settings.keepOriginalPositionXZ = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    public static AnimationClip Kevin(string relative)
    {
        string path = "Assets/Kevin Iglesias/Human Animations/Animations/" + relative + ".fbx";
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
    }
}
