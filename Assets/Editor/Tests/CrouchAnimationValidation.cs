#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CrouchAnimationValidation
{
    private const string Key = "BTM.CrouchReview";
    public const string Output = "Logs/CrouchReview";
    public static bool Failed;
    static CrouchAnimationValidation() => EditorApplication.playModeStateChanged += OnMode;

    public static void RunBatch()
    {
        CrouchAnimationSetup.Configure();
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Quaternius crouch integration\n");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    private static void OnMode(PlayModeStateChange mode)
    {
        if (!SessionState.GetBool(Key, false))
            return;
        if (mode == PlayModeStateChange.EnteredPlayMode)
        {
            Failed = false;
            new GameObject("CrouchReview").AddComponent<CrouchAnimationProbe>();
        }

        if (mode == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            if (Application.isBatchMode)
                EditorApplication.Exit(File.ReadAllText(Output + "/report.txt").Contains("RESULT: PASS") ? 0 : 1);
        }
    }

    public static void Check(bool success, string text)
    {
        Failed |= !success;
        File.AppendAllText(Output + "/report.txt", (success ? "PASS: " : "FAIL: ") + text + "\n");
    }
}

public sealed class CrouchAnimationProbe : MonoBehaviour
{
    private bool ending;
    private float deadline;
    private Camera view;

    private void Awake()
    {
        deadline = Time.realtimeSinceStartup + 60;
        Application.logMessageReceived += OnLog;
    }

    private void OnLog(string message, string stack, LogType type)
    {
        if (stack != null && stack.Contains("UnityEditor.Search.SearchDatabase"))
            return;
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            CrouchAnimationValidation.Check(false, message + "\n" + stack);
    }

    private void Update()
    {
        if (!ending && Time.realtimeSinceStartup > deadline)
        {
            CrouchAnimationValidation.Check(false, "Timeout");
            Finish();
        }
    }

    private IEnumerator Start()
    {
        Time.timeScale = 1;
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.transform.position = new Vector3(0, -0.15f, 0);
        ground.transform.localScale = new Vector3(20, 0.3f, 20);
        view = new GameObject("ReviewCamera").AddComponent<Camera>();
        view.tag = "MainCamera";
        view.transform.position = new Vector3(3.6f, 2.4f, 5.6f);
        view.transform.LookAt(new Vector3(0, 0.95f, 0));
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(0.10f, 0.12f, 0.16f);
        var light = new GameObject("ReviewLight").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 2;
        light.transform.rotation = Quaternion.Euler(45, -30, 0);
        RenderSettings.ambientLight = Color.gray;
        var players = new[]
        {
            Actor("HumanM", -0.85f),
            Actor("HumanF", 0.85f)
        };
        yield return new WaitForSeconds(0.5f);
        var heads = players.Select(p => p.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position.y).ToArray();
        Capture("standing");
        foreach (var player in players)
            Check(player.TrySetCrouching(true), player.name + " accepts crouch");
        yield return new WaitForSeconds(0.65f);
        for (int i = 0; i < players.Length; i++)
        {
            var player = players[i];
            var animator = player.GetComponent<Animator>();
            float head = animator.GetBoneTransform(HumanBodyBones.Head).position.y;
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Crouch"), player.name + " enters crouch locomotion");
            Check(
                head < heads[i] - 0.2f,
                player.name + " head lowers through skeletal animation: " + heads[i].ToString("F2") + " -> " + head.ToString("F2"));
            Check(
                Mathf.Abs(player.GetComponent<CharacterController>().height - player.crouchingHeight) < 0.02f,
                player.name + " crouch collider matches");
            Check(
                player.transform.localScale == Vector3.one && player.GetComponentsInChildren<Transform>().All(t => Mathf.Abs(t.localScale.y - 1) < 0.01f),
                player.name + " skeleton is not compressed");
        }

        Capture("crouch-idle");
        // Sample full walking cycles on both target avatars, without input simulation.
        foreach (var player in players)
        {
            player.enabled = false;
            player.GetComponent<Animator>().SetFloat("CrouchSpeed", 1);
        }

        yield return new WaitForSeconds(0.4f);
        foreach (var player in players)
        {
            var clips = player.GetComponent<Animator>().GetCurrentAnimatorClipInfo(0);
            Check(
                clips.Any(c => c.weight > 0.9f && c.clip.name.Contains("Crouch") && !c.clip.name.Contains("Idle")),
                player.name + " crouch walk clip plays");
        }

        Capture("crouch-walk");
        foreach (var player in players)
            player.enabled = true;
        yield return null;
        var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ceiling.transform.position = new Vector3(0, 1.85f, 0);
        ceiling.transform.localScale = new Vector3(4, 0.4f, 3);
        Physics.SyncTransforms();
        foreach (var player in players)
            Check(!player.TrySetCrouching(false) && player.IsCrouching, player.name + " cannot stand through low ceiling");
        ceiling.SetActive(false);
        Physics.SyncTransforms();
        foreach (var player in players)
            Check(player.TrySetCrouching(false), player.name + " stands without colliding with own capsule");
        yield return new WaitForSeconds(0.6f);
        foreach (var player in players)
            Check(
                player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Movement"),
                player.name + " returns to normal locomotion");
        foreach (var player in players)
            player.TrySetCrouching(true);
        yield return new WaitForSeconds(0.4f);
        foreach (var player in players)
        {
            typeof(A1PlayerController).GetMethod("TryAttack", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player, null);
            Check(!player.IsCrouching, player.name + " stands safely for existing attack");
        }

        yield return new WaitForSeconds(0.15f);
        foreach (var player in players)
            Check(
                player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Base Layer.AttackLeft"),
                player.name + " existing combat still plays");
        foreach (var player in players)
        {
            player.TrySetCrouching(true);
            player.GetComponent<CombatAnimationDriver>().PlayDeath();
        }

        yield return new WaitForSeconds(0.3f);
        foreach (var player in players)
            Check(
                player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Death"),
                player.name + " crouch cannot override death");
        Finish();
    }

    private static A1PlayerController Actor(string name, float x)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Kevin Iglesias/Human Animations/Models/" + name + "_Model.fbx");
        var actor = Instantiate(model);
        actor.name = name;
        actor.transform.position = new Vector3(x, 0.02f, 0);
        var animator = actor.GetComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CombatAnimationSetup.ControllerPath);
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var controller = actor.AddComponent<CharacterController>();
        controller.height = 2;
        controller.center = Vector3.up;
        controller.radius = 0.3f;
        foreach (var mesh in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = name == "HumanM" ? new Color(.6f, .72f, .82f) : new Color(.85f, .66f, .45f);
            mesh.sharedMaterials = mesh.sharedMaterials.Select(m => material).ToArray();
        }

        return actor.AddComponent<A1PlayerController>();
    }

    private void Capture(string name)
    {
        var target = new RenderTexture(960, 640, 24);
        view.targetTexture = target;
        view.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        var image = new Texture2D(960, 640, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 960, 640), 0, 0);
        image.Apply();
        File.WriteAllBytes(CrouchAnimationValidation.Output + "/" + name + ".png", image.EncodeToPNG());
        view.targetTexture = null;
        RenderTexture.active = previous;
        Destroy(image);
        target.Release();
        Destroy(target);
    }

    private static void Check(bool success, string text) => CrouchAnimationValidation.Check(success, text);

    private void Finish()
    {
        if (ending)
            return;
        ending = true;
        File.AppendAllText(CrouchAnimationValidation.Output + "/report.txt", CrouchAnimationValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }

    private void OnDestroy() => Application.logMessageReceived -= OnLog;
}
#endif
