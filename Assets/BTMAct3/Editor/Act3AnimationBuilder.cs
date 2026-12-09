using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Monta os Animator Controllers do combate do Ato 3 a partir dos controllers que o projeto já usa
/// e das animações da Kevin Iglesias que já estão no projeto.
/// Jogador: combo esquerdo → direito → empurrão, guarda alta (defesa) e reação a dano no tronco.
/// Guarda: soco, reação a dano e morte.
/// </summary>
public static class Act3AnimationBuilder
{
    const string Folder = "Assets/BTMAct3/Animation";
    const string PlayerController = Folder + "/Act3_Jogador.controller";
    const string GuardController = Folder + "/Act3_Guarda.controller";
    const string UpperBodyMask = Folder + "/Act3_Tronco.mask";
    const string HandsMask = Folder + "/Act3_Maos.mask";
    const string MaskedPoses = "Assets/Kevin Iglesias/Human Animations/Animations/Masked Poses/";
    public const string HandLayer = "Maos";
    const string Clips = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/";
    const string FactoryScene = "Assets/BTMAct3/Scenes/Act3_Fabrica_Metalurgia.unity";
    const string PlayerRig = "Assets/BTMAct2/Prefabs/Act2_PlayerRig.prefab";
    const string GuardLocomotionGuid = "e84a2a7a6eb2ad1418fd44f775c55dd5"; // controller de locomoção original dos guardas

    [MenuItem("Beyond The Mirror/Ato 3/4. Criar animações de combate", priority = 4)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes.");
        if (!File.Exists(FactoryScene))
            throw new Exception("Rode antes 'Beyond The Mirror/Ato 3/1. Criar cena da metalurgia'.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Build();
        var scene = EditorSceneManager.OpenScene(FactoryScene, OpenSceneMode.Single);
        ApplyToOpenScene();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ACT3_ANIM_OK: animações de combate aplicadas no jogador e nos guardas.");
    }

    /// <summary>Cria (ou recria) os controllers e a máscara do tronco.</summary>
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        AvatarMask mask = BuildMask();
        BuildPlayer(mask);
        BuildGuard();
        AssetDatabase.SaveAssets();
    }

    /// <summary>Liga os controllers no jogador da cena aberta e no prefab do guarda.</summary>
    public static void ApplyToOpenScene()
    {
        RuntimeAnimatorController player = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PlayerController);
        foreach (var pc in UnityEngine.Object.FindObjectsByType<global::PlayerController>(FindObjectsInactive.Include))
        {
            Animator animator = pc.GetComponent<Animator>();
            animator.runtimeAnimatorController = player;
            EditorUtility.SetDirty(animator);
        }

        foreach (string path in Act3Builder.GuardPrefabPaths)
        {
            if (!File.Exists(path)) continue;
            GameObject guard = PrefabUtility.LoadPrefabContents(path);
            try
            {
                EnemyModelAnimator model = guard.GetComponent<EnemyModelAnimator>();
                if (model != null)
                {
                    SerializedObject so = new SerializedObject(model);
                    so.FindProperty("locomotionController").objectReferenceValue =
                        AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(GuardController);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                PrefabUtility.SaveAsPrefabAsset(guard, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(guard);
            }
        }
    }

    // ------------------------------------------------------------------
    static AvatarMask BuildMask()
    {
        AssetDatabase.DeleteAsset(UpperBodyMask);
        AvatarMask mask = new AvatarMask();
        AvatarMaskBodyPart[] upper =
        {
            AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.RightArm,
            AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers, AvatarMaskBodyPart.LeftHandIK, AvatarMaskBodyPart.RightHandIK
        };
        foreach (AvatarMaskBodyPart part in Enum.GetValues(typeof(AvatarMaskBodyPart)))
            if (part != AvatarMaskBodyPart.LastBodyPart)
                mask.SetHumanoidBodyPartActive(part, upper.Contains(part));
        AssetDatabase.CreateAsset(mask, UpperBodyMask);
        return mask;
    }

    static void BuildPlayer(AvatarMask mask)
    {
        GameObject rig = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerRig);
        global::PlayerController pc = rig != null ? rig.GetComponentInChildren<global::PlayerController>(true) : null;
        RuntimeAnimatorController source = pc != null ? pc.GetComponent<Animator>().runtimeAnimatorController : null;
        if (source == null)
            throw new Exception("Não achei o Animator Controller do jogador em " + PlayerRig + ".");
        AnimatorController c = CopyController(AssetDatabase.GetAssetPath(source), PlayerController);

        AddParameter(c, "AttackIndex", AnimatorControllerParameterType.Int);
        AddParameter(c, "Block", AnimatorControllerParameterType.Bool);
        AddParameter(c, "Hit", AnimatorControllerParameterType.Trigger);

        // Combo na camada base: o soco que já existia vira o 1º golpe.
        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState first = sm.states.Select(s => s.state)
            .FirstOrDefault(s => s.motion != null && s.motion.name.Contains("Attack1H01_L"));
        if (first == null)
            throw new Exception("O controller do jogador não tem o estado de ataque (Attack1H01_L).");

        AddComboState(sm, first, "Golpe_Direito", Clip("1H/HumanM@Attack1H01_R"), 1, new Vector3(0f, 70f, 0f));
        AddComboState(sm, first, "Empurrao", Clip("Shield/HumanM@AttackShield01"), 2, new Vector3(0f, 140f, 0f));
        foreach (AnimatorStateTransition t in IncomingTransitions(sm, first))
            t.AddCondition(AnimatorConditionMode.Equals, 0, "AttackIndex");

        // Camada do tronco: guarda alta e reação a dano por cima da locomoção.
        c.AddLayer("Combate_Tronco");
        AnimatorControllerLayer[] layers = c.layers;
        AnimatorControllerLayer upper = layers[layers.Length - 1];
        upper.avatarMask = mask;
        upper.defaultWeight = 1f;
        upper.iKPass = true;
        upper.blendingMode = AnimatorLayerBlendingMode.Override;
        layers[0].iKPass = true;

        AnimatorStateMachine usm = upper.stateMachine;
        AnimatorState empty = usm.AddState("Vazio");
        usm.defaultState = empty;
        AnimatorState guard = usm.AddState("Defesa", new Vector3(300f, 0f, 0f));
        guard.motion = Clip("HumanM@CombatIdle01");
        AnimatorState hurt = usm.AddState("Dano", new Vector3(300f, 120f, 0f));
        hurt.motion = Clip("HumanM@CombatDamage01");

        AnimatorStateTransition t1 = empty.AddTransition(guard);
        Setup(t1, 0.08f).AddCondition(AnimatorConditionMode.If, 0, "Block");
        AnimatorStateTransition t2 = guard.AddTransition(empty);
        Setup(t2, 0.12f).AddCondition(AnimatorConditionMode.IfNot, 0, "Block");
        AnimatorStateTransition t3 = usm.AddAnyStateTransition(hurt);
        Setup(t3, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Hit");
        t3.canTransitionToSelf = true;
        AnimatorStateTransition t4 = hurt.AddTransition(empty);
        t4.hasExitTime = true;
        t4.exitTime = 0.8f;
        t4.duration = 0.15f;

        c.layers = layers;
        MoveAttacksToUpperBody(c);
        AddHandLayer(c);
        EditorUtility.SetDirty(c);
    }

    /// <summary>
    /// Atualiza só a camada das mãos no controller do jogador que já existe (sem recriar o resto).
    /// </summary>
    [MenuItem("Beyond The Mirror/Ato 3/4b. Atualizar controller do jogador (mãos e golpes)", priority = 5)]
    public static void UpdateHandLayer()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes.");
        AnimatorController c = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerController);
        if (c == null)
            throw new Exception("Rode antes 'Beyond The Mirror/Ato 3/4. Criar animações de combate'.");
        MoveAttacksToUpperBody(c);
        AddHandLayer(c);
        AssetDatabase.SaveAssets();
        Debug.Log("ACT3_ANIM_OK: golpes no tronco e camada das mãos (punho / segurar) atualizados.");
    }

    /// <summary>
    /// Camada só dos dedos, por cima de tudo: HandPose 0 = mão da animação, 1 = punho fechado (defesa e socos),
    /// 2 = agarrando um objeto. Usa as poses mascaradas da Kevin Iglesias.
    /// </summary>
    static void AddHandLayer(AnimatorController c)
    {
        AddParameter(c, "HandPose", AnimatorControllerParameterType.Int);

        AnimatorControllerLayer[] existing = c.layers;
        for (int i = existing.Length - 1; i >= 0; i--)
            if (existing[i].name == HandLayer)
                c.RemoveLayer(i);

        c.AddLayer(HandLayer);
        AnimatorControllerLayer[] layers = c.layers;
        AnimatorControllerLayer hands = layers[layers.Length - 1];
        hands.avatarMask = BuildHandsMask();
        hands.defaultWeight = 1f;
        hands.blendingMode = AnimatorLayerBlendingMode.Override;

        AnimatorStateMachine sm = hands.stateMachine;
        AnimatorState free = sm.AddState("Livre");
        sm.defaultState = free;
        AnimatorState fist = sm.AddState("Punho", new Vector3(300f, -60f, 0f));
        fist.motion = MaskedClip("Human@HandsClosed01");
        AnimatorState grip = sm.AddState("Segurar", new Vector3(300f, 60f, 0f));
        grip.motion = MaskedClip("Human@ObjectGripHands01");

        AnimatorState[] byPose = { free, fist, grip };
        for (int pose = 0; pose < byPose.Length; pose++)
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(byPose[pose]);
            Setup(t, 0.1f).AddCondition(AnimatorConditionMode.Equals, pose, "HandPose");
            t.canTransitionToSelf = false;
        }
        c.layers = layers;
        EditorUtility.SetDirty(c);
    }

    /// <summary>
    /// Os golpes (combo esquerdo, direito, empurrão) tocam só no tronco e nos braços (camada "Combate_Tronco"):
    /// as pernas seguem parado/andar. As animações de espada da Kevin Iglesias abrem uma base larga, que
    /// esticava a saia longa da Elisa feito uma lona; e assim também dá para socar andando.
    /// Pode rodar de novo: recria os estados de golpe da camada do tronco.
    /// </summary>
    static void MoveAttacksToUpperBody(AnimatorController c)
    {
        AnimatorControllerLayer[] layers = c.layers;
        int upperIndex = Array.FindIndex(layers, l => l.name == "Combate_Tronco");
        if (upperIndex < 0)
            throw new Exception("O controller do jogador não tem a camada Combate_Tronco.");

        // Golpes da camada base: guarda o clipe de cada índice do combo e tira as entradas/estados.
        AnimatorStateMachine baseSm = layers[0].stateMachine;
        var clips = new Motion[3];
        foreach (AnimatorStateTransition t in baseSm.anyStateTransitions.ToArray())
        {
            if (t.destinationState == null || !t.conditions.Any(k => k.parameter == "Attack"))
                continue;
            AnimatorCondition index = t.conditions.FirstOrDefault(k => k.parameter == "AttackIndex");
            int i = Mathf.Clamp(Mathf.RoundToInt(index.threshold), 0, 2);
            clips[i] = t.destinationState.motion;
            AnimatorState state = t.destinationState;
            baseSm.RemoveAnyStateTransition(t);
            baseSm.RemoveState(state);
        }

        AnimatorStateMachine upper = layers[upperIndex].stateMachine;
        // Já movidos antes: reaproveita os clipes que estão no tronco.
        string[] names = { "Golpe_Esquerdo", "Golpe_Direito", "Empurrao" };
        for (int i = 0; i < names.Length; i++)
        {
            ChildAnimatorState old = upper.states.FirstOrDefault(s => s.state.name == names[i]);
            if (old.state != null)
            {
                clips[i] ??= old.state.motion;
                foreach (AnimatorStateTransition t in upper.anyStateTransitions.Where(t => t.destinationState == old.state).ToArray())
                    upper.RemoveAnyStateTransition(t);
                upper.RemoveState(old.state);
            }
        }
        clips[0] ??= Clip("1H/HumanM@Attack1H01_L");
        clips[1] ??= Clip("1H/HumanM@Attack1H01_R");
        clips[2] ??= Clip("Shield/HumanM@AttackShield01");

        AnimatorState empty = upper.states.First(s => s.state.name == "Vazio").state;
        for (int i = 0; i < names.Length; i++)
        {
            AnimatorState state = upper.AddState(names[i], new Vector3(600f, -80f + i * 70f, 0f));
            state.motion = clips[i];
            AnimatorStateTransition into = upper.AddAnyStateTransition(state);
            Setup(into, 0.06f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
            into.AddCondition(AnimatorConditionMode.Equals, i, "AttackIndex");
            into.canTransitionToSelf = true;
            AnimatorStateTransition back = state.AddTransition(empty);
            back.hasExitTime = true;
            back.exitTime = 0.78f;
            back.duration = 0.12f;
        }
        c.layers = layers;
        EditorUtility.SetDirty(c);
    }

    static AvatarMask BuildHandsMask()
    {
        AssetDatabase.DeleteAsset(HandsMask);
        AvatarMask mask = new AvatarMask();
        foreach (AvatarMaskBodyPart part in Enum.GetValues(typeof(AvatarMaskBodyPart)))
            if (part != AvatarMaskBodyPart.LastBodyPart)
                mask.SetHumanoidBodyPartActive(part, part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers);
        AssetDatabase.CreateAsset(mask, HandsMask);
        return mask;
    }

    static AnimationClip MaskedClip(string name)
    {
        string path = MaskedPoses + name + ".fbx";
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview"));
        if (clip == null)
            throw new Exception("Pose não encontrada: " + path);
        return clip;
    }

    static void BuildGuard()
    {
        string source = AssetDatabase.GUIDToAssetPath(GuardLocomotionGuid);
        if (string.IsNullOrEmpty(source))
            throw new Exception("Não achei o controller de locomoção dos guardas (GUID " + GuardLocomotionGuid + ").");
        AnimatorController c = CopyController(source, GuardController);
        AddParameter(c, "Attack", AnimatorControllerParameterType.Trigger);
        AddParameter(c, "Hit", AnimatorControllerParameterType.Trigger);
        AddParameter(c, "Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState locomotion = sm.defaultState;

        AnimatorState attack = sm.AddState("Ataque", new Vector3(300f, -80f, 0f));
        attack.motion = Clip("1H/HumanM@Attack1H01_R");
        AnimatorStateTransition a = sm.AddAnyStateTransition(attack);
        Setup(a, 0.08f).AddCondition(AnimatorConditionMode.If, 0, "Attack");
        a.canTransitionToSelf = false;
        Back(attack, locomotion, 0.9f);

        AnimatorState hurt = sm.AddState("Dano", new Vector3(300f, 0f, 0f));
        hurt.motion = Clip("HumanM@CombatDamage01");
        AnimatorStateTransition h = sm.AddAnyStateTransition(hurt);
        Setup(h, 0.05f).AddCondition(AnimatorConditionMode.If, 0, "Hit");
        h.canTransitionToSelf = true;
        Back(hurt, locomotion, 0.85f);

        AnimatorState death = sm.AddState("Morte", new Vector3(300f, 80f, 0f));
        death.motion = Clip("HumanM@Death01");
        AnimatorStateTransition d = sm.AddAnyStateTransition(death);
        Setup(d, 0.1f).AddCondition(AnimatorConditionMode.If, 0, "Die");
        d.canTransitionToSelf = false;

        EditorUtility.SetDirty(c);
    }

    // ------------------------------------------------------------------
    static AnimatorController CopyController(string from, string to)
    {
        AssetDatabase.DeleteAsset(to);
        if (!AssetDatabase.CopyAsset(from, to))
            throw new Exception("Não consegui copiar " + from + " para " + to + ".");
        return AssetDatabase.LoadAssetAtPath<AnimatorController>(to);
    }

    static void AddParameter(AnimatorController c, string name, AnimatorControllerParameterType type)
    {
        if (c.parameters.All(p => p.name != name))
            c.AddParameter(name, type);
    }

    static AnimationClip Clip(string relative)
    {
        string path = Clips + relative + ".fbx";
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview"));
        if (clip == null)
            throw new Exception("Animação não encontrada: " + path);
        return clip;
    }

    static AnimatorStateTransition Setup(AnimatorStateTransition t, float duration)
    {
        t.hasExitTime = false;
        t.duration = duration;
        return t;
    }

    static void Back(AnimatorState from, AnimatorState to, float exitTime)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = true;
        t.exitTime = exitTime;
        t.duration = 0.15f;
    }

    static AnimatorStateTransition[] IncomingTransitions(AnimatorStateMachine sm, AnimatorState target)
    {
        return sm.anyStateTransitions.Where(t => t.destinationState == target)
            .Concat(sm.states.SelectMany(s => s.state.transitions).Where(t => t.destinationState == target))
            .ToArray();
    }

    /// <summary>Novo golpe do combo com as mesmas entradas e saídas do golpe original, escolhido por AttackIndex.</summary>
    static void AddComboState(AnimatorStateMachine sm, AnimatorState original, string name, AnimationClip clip, int index, Vector3 offset)
    {
        ChildAnimatorState child = sm.states.First(s => s.state == original);
        AnimatorState state = sm.AddState(name, child.position + offset);
        state.motion = clip;
        state.speed = original.speed;

        foreach (AnimatorStateTransition into in sm.anyStateTransitions.Where(t => t.destinationState == original).ToArray())
            CopyTransition(into, sm.AddAnyStateTransition(state), index);
        foreach (ChildAnimatorState other in sm.states.ToArray())
            foreach (AnimatorStateTransition into in other.state.transitions.Where(t => t.destinationState == original).ToArray())
                CopyTransition(into, other.state.AddTransition(state), index);

        foreach (AnimatorStateTransition outgoing in original.transitions)
        {
            AnimatorStateTransition copy = outgoing.isExit ? state.AddExitTransition()
                : outgoing.destinationState != null ? state.AddTransition(outgoing.destinationState)
                : null;
            if (copy != null)
                CopyTransition(outgoing, copy, -1);
        }
    }

    static void CopyTransition(AnimatorStateTransition from, AnimatorStateTransition to, int attackIndex)
    {
        to.hasExitTime = from.hasExitTime;
        to.exitTime = from.exitTime;
        to.duration = from.duration;
        to.hasFixedDuration = from.hasFixedDuration;
        to.offset = from.offset;
        to.canTransitionToSelf = from.canTransitionToSelf;
        to.interruptionSource = from.interruptionSource;
        foreach (AnimatorCondition condition in from.conditions)
            if (condition.parameter != "AttackIndex")
                to.AddCondition(condition.mode, condition.threshold, condition.parameter);
        if (attackIndex >= 0)
            to.AddCondition(AnimatorConditionMode.Equals, attackIndex, "AttackIndex");
    }
}
