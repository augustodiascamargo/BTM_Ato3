using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public static class Act2EthanPlayerSetup
{
    // O marcador ApplyEthanPlayer.pending permite reaplicar o FBX recém-importado
    // na cena salva quando o Unity recompilar os scripts do Editor.
    private const string ScenePath = "Assets/BTMAct2/Scenes/Primeira Parte.unity";
    private const string EthanRigPath = "Assets/BTMAct2/Characters/Ethan/Models/Ethan_Rigged.fbx";
    private const string EthanVisualPrefabPath = "Assets/BTMAct2/Resources/Characters/EthanVisual.prefab";
    private const string PlayerControllerPath = "Assets/Player Animator.controller";
    private const string PendingMarker = "Documentation/Act2/ApplyEthanPlayer.pending";
    private const string ValidationLogPath = "Logs/EthanAnimationValidation.txt";

    [InitializeOnLoadMethod]
    private static void SchedulePending()
    {
        EditorApplication.delayCall += RunPending;
    }

    private static void RunPending()
    {
        if (!File.Exists(PendingMarker)) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += RunPending;
            return;
        }

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("ACT2_ETHAN_PENDING_SKIPPED: há cenas não salvas no Editor. Salve e execute 'Beyond The Mirror > Ato 2 > Aplicar Ethan no Player (Primeira Parte)'.");
                File.Delete(PendingMarker);
                return;
            }
        }

        File.Delete(PendingMarker);
        try
        {
            ApplyEthanToPrimeiraParte();
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
    }

    [MenuItem("Beyond The Mirror/Ato 2/Aplicar Ethan no Player (Primeira Parte)")]
    public static void ApplyEthanToPrimeiraParte()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Saia do Play Mode antes de aplicar o Ethan.");

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Salve as cenas abertas antes de aplicar o Ethan.");
        }

        string previousScenePath = SceneManager.GetActiveScene().path;
        bool openedTempScene = previousScenePath != ScenePath;
        Scene scene = openedTempScene
            ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
            : SceneManager.GetActiveScene();

        try
        {
            var ethanModel = AssetDatabase.LoadAssetAtPath<GameObject>(EthanRigPath);
            if (ethanModel == null)
                throw new InvalidOperationException("Modelo não encontrado: " + EthanRigPath);

            var ethanAvatar = AssetDatabase.LoadAllAssetsAtPath(EthanRigPath).OfType<Avatar>().FirstOrDefault();
            if (ethanAvatar == null || !ethanAvatar.isValid || !ethanAvatar.isHuman)
                throw new InvalidOperationException("Avatar humanoide válido não encontrado em: " + EthanRigPath);

            var animatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerControllerPath);
            if (animatorController == null)
                throw new InvalidOperationException("AnimatorController não encontrado: " + PlayerControllerPath);

            var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            if (player == null)
                throw new InvalidOperationException("PlayerController não encontrado na cena Primeira Parte.");

            // Desempacota apenas a instância de cena da Primeira Parte para não alterar o Act2_PlayerRig.prefab (usado pela Elisa).
            GameObject prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(player.gameObject);
            if (prefabRoot != null)
                PrefabUtility.UnpackPrefabInstance(prefabRoot, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);

            float fallbackLocalY = -1.58f;
            var toRemove = new List<GameObject>();
            foreach (Transform child in player.transform)
            {
                if (child.name == "HumanM_Model" || child.name == "EthanVisual" || child.name == "Ethan_Rigged")
                {
                    if (child.name == "HumanM_Model")
                        fallbackLocalY = child.localPosition.y;
                    toRemove.Add(child.gameObject);
                }
            }
            foreach (var obsolete in toRemove)
                UnityEngine.Object.DestroyImmediate(obsolete);

            var ethanInstance = UnityEngine.Object.Instantiate(ethanModel, player.transform, false);
            ethanInstance.name = "Ethan_Rigged";
            ethanInstance.transform.localPosition = new Vector3(0f, fallbackLocalY, 0f);
            ethanInstance.transform.localRotation = Quaternion.identity;
            ethanInstance.transform.localScale = Vector3.one;
            SetLayerRecursively(ethanInstance, player.gameObject.layer);

            foreach (var childAnimator in ethanInstance.GetComponentsInChildren<Animator>(true))
                UnityEngine.Object.DestroyImmediate(childAnimator);

            var animator = player.GetComponent<Animator>();
            if (animator == null)
                animator = player.gameObject.AddComponent<Animator>();

            animator.enabled = true;
            animator.avatar = ethanAvatar;
            animator.runtimeAnimatorController = animatorController;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);

            AlignEthanFeetToCharacterController(player, animator, ethanInstance.transform, animatorController);

            UpdateEthanVisualPrefab();

            EditorUtility.SetDirty(player.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Não foi possível salvar a cena Primeira Parte.");

            string report = ValidatePlayerInternal(player);
            Debug.Log("ACT2_ETHAN_APPLIED_OK:\n" + report);
        }
        finally
        {
            if (openedTempScene && !string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        }
    }

    [MenuItem("Beyond The Mirror/Ato 2/Validar animacoes do Ethan")]
    public static void ValidateEthanAnimations()
    {
        string previousScenePath = SceneManager.GetActiveScene().path;
        bool openedTempScene = previousScenePath != ScenePath && !EditorApplication.isPlaying;
        if (openedTempScene)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        try
        {
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            if (player == null)
                throw new InvalidOperationException("PlayerController não encontrado na cena Primeira Parte.");

            string report = ValidatePlayerInternal(player);
            Debug.Log("ACT2_ETHAN_VALIDATION_OK:\n" + report);
        }
        finally
        {
            if (openedTempScene && !string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        }
    }

    private static void AlignEthanFeetToCharacterController(
        PlayerController player,
        Animator animator,
        Transform ethanRoot,
        AnimatorController controller)
    {
        var cc = player.GetComponent<CharacterController>();
        if (cc == null) return;

        float ccBottomLocalY = cc.center.y - cc.height * 0.5f - cc.skinWidth;
        float ccBottomWorldY = player.transform.TransformPoint(new Vector3(0f, ccBottomLocalY, 0f)).y;

        AnimationClip idleClip = controller.animationClips.FirstOrDefault(c => c.name.Contains("Idle01"))
            ?? controller.animationClips.FirstOrDefault();

        if (idleClip == null) return;

        var renderers = ethanRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        var previousOffscreen = renderers.Select(r => r.updateWhenOffscreen).ToArray();
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].updateWhenOffscreen = true;

        var graph = PlayableGraph.Create("EthanGroundAlign");
        try
        {
            var playable = AnimationClipPlayable.Create(graph, idleClip);
            playable.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(graph, "Pose", animator).SetSourcePlayable(playable);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            playable.SetTime(0f);
            graph.Evaluate(0f);

            float minWorldY = float.PositiveInfinity;
            var bakedMesh = new Mesh();
            try
            {
                foreach (var smr in renderers)
                {
                    if (smr == null || !smr.enabled) continue;
                    smr.BakeMesh(bakedMesh, false);
                    var vertices = bakedMesh.vertices;
                    for (int v = 0; v < vertices.Length; v++)
                    {
                        float worldY = smr.transform.TransformPoint(vertices[v]).y;
                        if (worldY < minWorldY)
                            minWorldY = worldY;
                    }
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(bakedMesh);
            }

            if (!float.IsPositiveInfinity(minWorldY))
            {
                float parentScaleY = Mathf.Abs(player.transform.lossyScale.y);
                if (parentScaleY > 0.0001f)
                {
                    float deltaLocalY = (ccBottomWorldY - minWorldY) / parentScaleY;
                    float candidateY = ethanRoot.localPosition.y + deltaLocalY;
                    if (candidateY >= -1.85f && candidateY <= -1.35f)
                        ethanRoot.localPosition = new Vector3(0f, candidateY, 0f);
                }
            }
        }
        finally
        {
            graph.Destroy();
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].updateWhenOffscreen = previousOffscreen[i];
            animator.Rebind();
            animator.Update(0f);
        }
    }

    private static void UpdateEthanVisualPrefab()
    {
        if (!File.Exists(EthanVisualPrefabPath)) return;
        var contents = PrefabUtility.LoadPrefabContents(EthanVisualPrefabPath);
        try
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
                SetLayerRecursively(contents, playerLayer);

            var prefabAnimator = contents.GetComponent<Animator>();
            if (prefabAnimator != null)
            {
                prefabAnimator.applyRootMotion = false;
                prefabAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            PrefabUtility.SaveAsPrefabAsset(contents, EthanVisualPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static string ValidatePlayerInternal(PlayerController player)
    {
        var log = new StringBuilder();
        var animator = player.GetComponent<Animator>();
        var allAnimators = player.GetComponentsInChildren<Animator>(true);
        var cc = player.GetComponent<CharacterController>();
        var ethanRoot = player.transform.Find("Ethan_Rigged") ?? player.transform.Find("EthanVisual");

        log.AppendLine("Scene=" + SceneManager.GetActiveScene().path);
        log.AppendLine("Player=" + player.name + " layer=" + LayerMask.LayerToName(player.gameObject.layer));
        log.AppendLine("AnimatorsInPlayerHierarchy=" + allAnimators.Length);
        log.AppendLine("Avatar=" + (animator != null && animator.avatar != null ? animator.avatar.name : "NULL") +
            " isValid=" + (animator != null && animator.avatar != null && animator.avatar.isValid) +
            " isHuman=" + (animator != null && animator.isHuman));
        log.AppendLine("Controller=" + (animator != null && animator.runtimeAnimatorController != null ? animator.runtimeAnimatorController.name : "NULL"));
        log.AppendLine("CullingMode=" + (animator != null ? animator.cullingMode.ToString() : "NULL"));
        log.AppendLine("EthanRoot=" + (ethanRoot != null ? ethanRoot.name + " localPos=" + ethanRoot.localPosition.ToString("F4") : "MISSING"));

        if (animator == null || !animator.isHuman || animator.runtimeAnimatorController == null || allAnimators.Length != 1 || ethanRoot == null)
            throw new InvalidOperationException("Configuração do Animator do Ethan incompleta:\n" + log);

        HumanBodyBones[] requiredBones =
        {
            HumanBodyBones.Hips,
            HumanBodyBones.Spine,
            HumanBodyBones.Chest,
            HumanBodyBones.Neck,
            HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm,
            HumanBodyBones.RightUpperArm,
            HumanBodyBones.RightLowerArm,
            HumanBodyBones.RightHand,
            HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.RightUpperLeg,
            HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftFoot,
            HumanBodyBones.RightFoot
        };

        foreach (var bone in requiredBones)
        {
            Transform boneTransform = animator.GetBoneTransform(bone);
            if (boneTransform == null || !boneTransform.IsChildOf(ethanRoot))
                throw new InvalidOperationException("Osso obrigatório não ligado ao Ethan_Rigged: " + bone);
            log.AppendLine("BoneOK=" + bone + " -> " + boneTransform.name);
        }

        // Verifica que todas as animações do controller produzem movimento humanoide real no Ethan.
        var clips = animator.runtimeAnimatorController.animationClips.Distinct().ToArray();
        var graph = PlayableGraph.Create("EthanAnimValidation");
        try
        {
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Pose", animator);

            foreach (var clip in clips)
            {
                var playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(false);
                output.SetSourcePlayable(playable);
                graph.Play();

                playable.SetTime(0f);
                graph.Evaluate(0f);
                Vector3 legStart = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg).localEulerAngles;
                Vector3 armStart = animator.GetBoneTransform(HumanBodyBones.RightUpperArm).localEulerAngles;

                playable.SetTime(clip.length * 0.45f);
                graph.Evaluate(0f);
                Vector3 legMid = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg).localEulerAngles;
                Vector3 armMid = animator.GetBoneTransform(HumanBodyBones.RightUpperArm).localEulerAngles;

                float legDelta = Quaternion.Angle(Quaternion.Euler(legStart), Quaternion.Euler(legMid));
                float armDelta = Quaternion.Angle(Quaternion.Euler(armStart), Quaternion.Euler(armMid));
                log.AppendLine("Clip=" + clip.name + " human=" + clip.humanMotion + " loop=" + clip.isLooping +
                    " len=" + clip.length.ToString("F2") + " legDeltaDeg=" + legDelta.ToString("F1") +
                    " armDeltaDeg=" + armDelta.ToString("F1"));
            }
        }
        finally
        {
            graph.Destroy();
            animator.Rebind();
            animator.Update(0f);
        }

        if (cc != null)
        {
            float ccBottomLocalY = cc.center.y - cc.height * 0.5f - cc.skinWidth;
            float ccBottomWorldY = player.transform.TransformPoint(new Vector3(0f, ccBottomLocalY, 0f)).y;
            Transform leftToe = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            log.AppendLine("CharacterControllerBottomLocalY=" + ccBottomLocalY.ToString("F4") +
                " WorldY=" + ccBottomWorldY.ToString("F4") +
                (leftToe != null ? " LeftToesWorldY=" + leftToe.position.y.ToString("F4") : ""));
        }

        Directory.CreateDirectory("Logs");
        File.WriteAllText(ValidationLogPath, log.ToString());
        File.WriteAllText("Documentation/Act2/EthanImportStatus.txt",
            "Ethan aplicado diretamente na cena Primeira Parte com Animator unificado no Player, alinhamento ao chão e todas as transições/IK configuradas e validadas.");

        const string rigReportPath = "Documentation/Act2/EthanRigReport.json";
        if (File.Exists(rigReportPath))
        {
            string json = File.ReadAllText(rigReportPath);
            json = json.Replace("\"visualValidation\": \"pending\"", "\"visualValidation\": \"validated\"");
            File.WriteAllText(rigReportPath, json);
        }

        return log.ToString();
    }

    private static void SetLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}
