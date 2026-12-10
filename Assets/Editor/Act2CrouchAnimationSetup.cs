using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class Act2CrouchAnimationSetup
{
    private const string ModelPath = "Assets/BTMAct2/Animations/UniversalAnimationLibrary/UAL1_Standard.fbx";
    [InitializeOnLoadMethod]
    private static void QueueSetup()
    {
        EditorApplication.delayCall += SetupWhenReady;
    }

    private static void SetupWhenReady()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        { EditorApplication.delayCall += SetupWhenReady; return; }
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Player Animator.controller");
        if (controller == null || !System.IO.File.Exists(ModelPath)) return;
        if (controller.layers[0].stateMachine.states.Any(s => s.state.name == "UAL_CrouchWalk" &&
            s.state.motion is AnimationClip clip && clip.name == "Armature|Crouch_Fwd_Loop")) return;
        if (SessionState.GetBool("Act2CrouchWalkSetupAttempted", false)) return;
        SessionState.SetBool("Act2CrouchWalkSetupAttempted", true);
        try { Setup(); }
        catch (Exception error) { Debug.LogError("Falha ao configurar agachamento UAL: " + error); }
    }
    [MenuItem("Beyond The Mirror/Ato 2/Configurar animacao de agachar")]
    public static void Setup()
    {
        AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.SaveAndReimport();
        var clips = importer.defaultClipAnimations;
        foreach (var clip in clips)
        {
            if (!clip.name.Contains("Crouch")) continue;
            clip.loopTime = true;
            clip.loopPose = true;
            clip.lockRootRotation = true;
            clip.lockRootPositionXZ = true;
            clip.lockRootHeightY = true;
        }
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        var assets = AssetDatabase.LoadAllAssetsAtPath(ModelPath);
        var avatar = assets.OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman) throw new Exception("UAL: avatar humanoide inválido.");
        // O FBX também expõe __preview__ com o mesmo sufixo: nunca usar esses clipes no jogo.
        var idle = assets.OfType<AnimationClip>().FirstOrDefault(c => c.name == "Armature|Crouch_Idle_Loop");
        var walk = assets.OfType<AnimationClip>().FirstOrDefault(c => c.name == "Armature|Crouch_Fwd_Loop");
        if (idle == null || walk == null || !idle.humanMotion || !walk.humanMotion)
            throw new Exception("UAL: clipes de agachamento humanoides ausentes.");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Player Animator.controller");
        if (!controller.parameters.Any(p => p.name == "IsCrouching")) controller.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
        if (!controller.parameters.Any(p => p.name == "CrouchSpeed")) controller.AddParameter("CrouchSpeed", AnimatorControllerParameterType.Float);
        var machine = controller.layers[0].stateMachine;
        var movement = machine.states.Select(s => s.state).First(s => s.name == "Movement");
        var crouch = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "UAL_Crouch");
        if (crouch == null) crouch = machine.AddState("UAL_Crouch", new Vector3(600, 200));
        var blend = crouch.motion as BlendTree;
        if (blend == null)
        {
            blend = new BlendTree { name = "UAL_Agachar_Parado_Andando" };
            AssetDatabase.AddObjectToAsset(blend, controller);
        }
        blend.blendType = BlendTreeType.Simple1D;
        blend.blendParameter = "CrouchSpeed"; blend.useAutomaticThresholds = false;
        blend.children = new[] {
            new ChildMotion { motion = idle, threshold = 0, timeScale = 1 },
            new ChildMotion { motion = walk, threshold = 1, timeScale = 1 }
        };
        crouch.motion = idle; crouch.iKOnFeet = false;
        var moving = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "UAL_CrouchWalk");
        if (moving == null) moving = machine.AddState("UAL_CrouchWalk", new Vector3(850, 200));
        moving.motion = walk; moving.iKOnFeet = false; moving.speed = 1f;
        if (!crouch.transitions.Any(t => t.destinationState == moving))
        {
            var startWalking = crouch.AddTransition(moving); startWalking.hasExitTime = false; startWalking.duration = 0.1f;
            startWalking.AddCondition(AnimatorConditionMode.If, 0, "IsCrouching");
            startWalking.AddCondition(AnimatorConditionMode.Greater, 0.05f, "CrouchSpeed");
            var stopWalking = moving.AddTransition(crouch); stopWalking.hasExitTime = false; stopWalking.duration = 0.12f;
            stopWalking.AddCondition(AnimatorConditionMode.Less, 0.03f, "CrouchSpeed");
            var standUp = moving.AddTransition(movement); standUp.hasExitTime = false; standUp.duration = 0.18f;
            standUp.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCrouching");
        }
        if (!movement.transitions.Any(t => t.destinationState == crouch))
        {
            var enter = movement.AddTransition(crouch); enter.hasExitTime = false; enter.duration = 0.18f;
            enter.AddCondition(AnimatorConditionMode.If, 0, "IsCrouching");
        }
        if (!crouch.transitions.Any(t => t.destinationState == movement))
        {
            var leave = crouch.AddTransition(movement); leave.hasExitTime = false; leave.duration = 0.18f;
            leave.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCrouching");
        }
        EditorUtility.SetDirty(controller); EditorUtility.SetDirty(blend);
        AssetDatabase.SaveAssets();
        Debug.Log("ACT2_CROUCH_READY: humanoid=" + avatar.isHuman + "; idle=" + idle.name + "; walk=" + walk.name);
    }
}
