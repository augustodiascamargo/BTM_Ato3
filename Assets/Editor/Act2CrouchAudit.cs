using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public static class Act2CrouchAudit
{
    [MenuItem("Beyond The Mirror/Ato 2/Diagnosticar caminhada agachada")]
    public static void Audit()
    {
        var log = new StringBuilder();
        try
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Player Animator.controller");
            foreach (var state in controller.layers[0].stateMachine.states.Where(s => s.state.name.Contains("Crouch")))
                log.AppendLine("State=" + state.state.name + " motion=" + (state.state.motion == null ? "NULL" : state.state.motion.name));
            var clips = AssetDatabase.LoadAllAssetsAtPath("Assets/BTMAct2/Animations/UniversalAnimationLibrary/UAL1_Standard.fbx").OfType<AnimationClip>();
            foreach (var clip in clips.Where(c => c.name.Contains("Crouch") && !c.name.StartsWith("__preview__")))
            {
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip, out string guid, out long id);
                log.AppendLine("Clip=" + clip.name + " id=" + id + " length=" + clip.length + " human=" + clip.humanMotion + " loop=" + clip.isLooping);
                var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BTMAct2/Prefabs/Act2_PlayerRig.prefab"));
                var animator = go.GetComponentInChildren<Animator>();
                var graph = PlayableGraph.Create("CrouchAudit");
                try
                {
                    var playable = AnimationClipPlayable.Create(graph, clip);
                    playable.SetApplyFootIK(false);
                    AnimationPlayableOutput.Create(graph, "Pose", animator).SetSourcePlayable(playable);
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual); graph.Play();
                    for (int i = 0; i < 10; i++)
                    {
                        playable.SetTime(clip.length * i / 4f); graph.Evaluate(0);
                        log.AppendLine("t=" + i + " leftLeg=" + animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg).localEulerAngles +
                            " rightLeg=" + animator.GetBoneTransform(HumanBodyBones.RightLowerLeg).localEulerAngles);
                    }
                }
                finally { graph.Destroy(); UnityEngine.Object.DestroyImmediate(go); }
            }
            foreach (var player in UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include))
            {
                var animator = player.GetComponent<Animator>();
                log.AppendLine("ScenePlayer=" + player.name + " controller=" + animator.runtimeAnimatorController.name + " enabled=" + player.enabled);
                if (EditorApplication.isPlaying)
                    log.AppendLine("LIVE state=" + animator.GetCurrentAnimatorStateInfo(0).shortNameHash + " speed=" + animator.speed +
                        " crouchSpeed=" + animator.GetFloat("CrouchSpeed") + " clips=" + string.Join(",", animator.GetCurrentAnimatorClipInfo(0).Select(c => c.clip.name)));
            }
        }
        catch (Exception exception) { log.AppendLine(exception.ToString()); }
        Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/CrouchAudit.txt", log.ToString());
        Debug.Log("CROUCH_AUDIT: " + log);
    }
}
