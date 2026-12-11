#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class CrouchAnimationSetup
{
    public const string AssetPath = "Assets/ThirdParty/Quaternius/Crouch/UAL1_Standard.fbx";

    [MenuItem("Beyond The Mirror/Configurar animações de agachamento")]
    public static void Configure()
    {
        var importer = AssetImporter.GetAtPath(AssetPath) as ModelImporter;
        if (importer == null)
            throw new InvalidOperationException("Missing Quaternius FBX");
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.bakeAxisConversion = true;
        importer.importAnimation = true;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        var clips = importer.defaultClipAnimations.Where(c => c.name.IndexOf("Crouch", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        if (clips.Length != 2)
            throw new InvalidOperationException("Expected crouch idle/walk clips: " + string.Join(", ", clips.Select(c => c.name)));
        foreach (var clip in clips)
        {
            clip.loopTime = true;
            clip.loopPose = true;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            clip.heightFromFeet = false;
        }

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        var imported = AssetDatabase.LoadAllAssetsAtPath(AssetPath);
        var avatar = imported.OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException("Quaternius humanoid avatar is invalid");
        var idleClip = imported.OfType<AnimationClip>().First(c => c.name.Contains("Crouch") && c.name.Contains("Idle"));
        var walkClip = imported.OfType<AnimationClip>().First(c => c.name.Contains("Crouch") && c != idleClip && !c.name.StartsWith("__preview__"));
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CombatAnimationSetup.ControllerPath);
        if (!controller.parameters.Any(p => p.name == "IsCrouching"))
            controller.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
        if (!controller.parameters.Any(p => p.name == "CrouchSpeed"))
            controller.AddParameter("CrouchSpeed", AnimatorControllerParameterType.Float);
        var machine = controller.layers[0].stateMachine;
        var movement = machine.states.First(s => s.state.name == "Movement").state;
        var combat = machine.states.First(s => s.state.name == "CombatIdle").state;
        var crouch = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == "Crouch") ?? machine.AddState("Crouch", new Vector3(560, 380));
        crouch.iKOnFeet = true;
        var tree = crouch.motion as BlendTree;
        if (tree == null)
        {
            tree = new BlendTree
            {
                name = "Crouch locomotion",
                blendType = BlendTreeType.Simple1D
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            crouch.motion = tree;
        }

        tree.blendParameter = "CrouchSpeed";
        tree.useAutomaticThresholds = false;
        tree.children = new[]
        {
            new ChildMotion
            {
                motion = idleClip,
                threshold = 0,
                timeScale = 1
            },
            new ChildMotion
            {
                motion = walkClip,
                threshold = 1,
                timeScale = 1
            }
        };
        foreach (var source in new[]
        {
            movement,
            combat
        }

        )
        {
            foreach (var old in source.transitions.Where(t => t.destinationState == crouch).ToArray())
                source.RemoveTransition(old);
            var enter = source.AddTransition(crouch);
            Blend(enter);
            enter.AddCondition(AnimatorConditionMode.If, 0, "IsCrouching");
            enter.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
            enter.AddCondition(AnimatorConditionMode.IfNot, 0, "IsJumping");
        }

        foreach (var enter in movement.transitions.Where(t => t.destinationState == combat))
            if (!enter.conditions.Any(c => c.parameter == "IsCrouching"))
                enter.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCrouching");
        foreach (var old in crouch.transitions)
            crouch.RemoveTransition(old);
        var exit = crouch.AddTransition(movement);
        Blend(exit);
        exit.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCrouching");
        exit.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Crouch ready: " + idleClip.name + " / " + walkClip.name + "; humanoid retargeting enabled.");
    }

    private static void Blend(AnimatorStateTransition transition)
    {
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = 0.2f;
        transition.canTransitionToSelf = false;
        transition.interruptionSource = TransitionInterruptionSource.SourceThenDestination;
    }
}
#endif
