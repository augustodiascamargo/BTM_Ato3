#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class CombatAnimationSetup
{
    public const string ControllerPath = "Assets/Player Animator.controller";
    private const string ClipsRoot = "Assets/Kevin Iglesias/Human Animations/Animations/";

    [MenuItem("Beyond The Mirror/Configurar animações de combate")]
    public static void Configure()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            throw new InvalidOperationException("Player Animator missing");
        Parameter(controller, "IsDead", AnimatorControllerParameterType.Bool);
        Parameter(controller, "InCombat", AnimatorControllerParameterType.Bool);
        Parameter(controller, "CombatStyle", AnimatorControllerParameterType.Float);
        var machine = controller.layers[0].stateMachine;
        var movement = machine.states.First(s => s.state.name == "Movement").state;
        var damage = State(machine, "Damage", Clip("Male", "HumanM", "CombatDamage01"));
        var death = State(machine, "Death", Clip("Male", "HumanM", "Death01"));
        ReturnToMovement(damage, movement);
        ClearTransitions(death);
        foreach (var pair in new[]
        {
            ("AttackLeft", "1H/HumanM@Attack1H01_L"),
            ("AttackRight", "1H/HumanM@Attack1H01_R"),
            ("AttackTwoHands", "2H/HumanM@Attack2H01"),
            ("AttackPolearm", "Polearm/HumanM@AttackPolearm01"),
            ("AttackShield", "Shield/HumanM@AttackShield01")
        }

        )
            ReturnToMovement(State(machine, pair.Item1, LoadClip(ClipsRoot + "Male/Combat/" + pair.Item2 + ".fbx")), movement);
        var idle = State(machine, "CombatIdle", null);
        var tree = idle.motion as BlendTree;
        if (tree == null)
        {
            tree = new BlendTree
            {
                name = "Combat stance",
                blendType = BlendTreeType.Simple1D
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            idle.motion = tree;
        }

        tree.blendParameter = "CombatStyle";
        tree.useAutomaticThresholds = false;
        tree.children = new[]
        {
            new ChildMotion
            {
                motion = Clip("Male", "HumanM", "CombatIdle01"),
                threshold = 0,
                timeScale = 1
            },
            new ChildMotion
            {
                motion = Clip("Male", "HumanM", "CombatIdle1H01", "1H/"),
                threshold = 1,
                timeScale = 1
            },
            new ChildMotion
            {
                motion = Clip("Male", "HumanM", "CombatIdle2H01", "2H/"),
                threshold = 2,
                timeScale = 1
            },
            new ChildMotion
            {
                motion = Clip("Male", "HumanM", "CombatIdlePolearm01", "Polearm/"),
                threshold = 3,
                timeScale = 1
            },
            new ChildMotion
            {
                motion = Clip("Male", "HumanM", "CombatIdle1H01", "1H/"),
                threshold = 4,
                timeScale = 1
            }
        };
        foreach (var transition in movement.transitions.Where(t => t.destinationState == idle).ToArray())
            movement.RemoveTransition(transition);
        var enter = movement.AddTransition(idle);
        Settings(enter);
        enter.AddCondition(AnimatorConditionMode.If, 0, "InCombat");
        enter.AddCondition(AnimatorConditionMode.Less, 0.05f, "Speed");
        enter.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
        enter.AddCondition(AnimatorConditionMode.IfNot, 0, "IsJumping");
        if (controller.parameters.Any(p => p.name == "IsCrouching"))
            enter.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCrouching");
        ClearTransitions(idle);
        var moving = idle.AddTransition(movement);
        Settings(moving);
        moving.AddCondition(AnimatorConditionMode.Greater, 0.05f, "Speed");
        var peaceful = idle.AddTransition(movement);
        Settings(peaceful);
        peaceful.AddCondition(AnimatorConditionMode.IfNot, 0, "InCombat");
        // Existing jump/legacy attack transitions must never pull a corpse back up.
        foreach (var transition in machine.anyStateTransitions)
            if (!transition.conditions.Any(c => c.parameter == "IsDead"))
                transition.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        const string femalePath = "Assets/Resources/CombatFemale.overrideController";
        var female = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(femalePath);
        if (female == null)
        {
            female = new AnimatorOverrideController(controller);
            AssetDatabase.CreateAsset(female, femalePath);
        }

        female.runtimeAnimatorController = controller;
        var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        female.GetOverrides(overrides);
        for (int i = 0; i < overrides.Count; i++)
        {
            string path = AssetDatabase.GetAssetPath(overrides[i].Key);
            if (!path.Contains("/Male/Combat/"))
                continue;
            var counterpart = LoadClip(path.Replace("/Male/", "/Female/").Replace("HumanM@", "HumanF@"));
            overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, counterpart);
        }

        female.ApplyOverrides(overrides);
        EditorUtility.SetDirty(female);
        AssetDatabase.SaveAssets();
        Debug.Log("Combat animations assigned: male/female attacks, stances, damage and death.");
    }

    private static void Parameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        if (!controller.parameters.Any(p => p.name == name))
            controller.AddParameter(name, type);
    }

    private static AnimationClip Clip(string sex, string prefix, string name, string folder = "") => LoadClip(ClipsRoot + sex + "/Combat/" + folder + prefix + "@" + name + ".fbx");

    private static AnimationClip LoadClip(string path)
    {
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (clip == null)
            throw new InvalidOperationException("Missing animation: " + path);
        return clip;
    }

    private static AnimatorState State(AnimatorStateMachine machine, string name, Motion motion)
    {
        var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name) ?? machine.AddState(name);
        if (motion != null)
            state.motion = motion;
        state.writeDefaultValues = true;
        return state;
    }

    private static void ClearTransitions(AnimatorState state)
    {
        foreach (var transition in state.transitions)
            state.RemoveTransition(transition);
    }

    private static void ReturnToMovement(AnimatorState state, AnimatorState movement)
    {
        ClearTransitions(state);
        var transition = state.AddTransition(movement);
        Settings(transition);
        transition.hasExitTime = true;
        transition.exitTime = 1f;
        transition.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
    }

    private static void Settings(AnimatorStateTransition transition)
    {
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = 0.08f;
        transition.canTransitionToSelf = false;
    }
}
#endif
