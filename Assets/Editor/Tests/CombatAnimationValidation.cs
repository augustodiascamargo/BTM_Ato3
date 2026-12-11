#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CombatAnimationValidation
{
    private const string Key = "BTM.CombatAnimationValidation";
    public const string Report = "Logs/CombatAnimationReview.txt";
    public static bool Failed;
    static CombatAnimationValidation() => EditorApplication.playModeStateChanged += OnMode;

    public static void RunBatch()
    {
        CombatAnimationSetup.Configure();
        Directory.CreateDirectory("Logs");
        File.WriteAllText(Report, "Combat animation integration\n");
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
            new GameObject("CombatAnimationProbe").AddComponent<CombatAnimationProbe>();
        }

        if (mode == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            bool passed = File.ReadAllText(Report).Contains("RESULT: PASS");
            if (Application.isBatchMode)
                EditorApplication.Exit(passed ? 0 : 1);
        }
    }

    public static void Check(bool success, string message)
    {
        Failed |= !success;
        File.AppendAllText(Report, (success ? "PASS: " : "FAIL: ") + message + "\n");
    }
}

public sealed class CombatAnimationProbe : MonoBehaviour
{
    private bool ending;
    private float deadline;

    private void Awake()
    {
        deadline = Time.realtimeSinceStartup + 50;
        Application.logMessageReceived += OnLog;
    }

    private void OnLog(string message, string stack, LogType type)
    {
        // Unity's editor search index in a reused validation project is unrelated to gameplay.
        if (stack != null && stack.Contains("UnityEditor.Search.SearchDatabase"))
        {
            File.AppendAllText(CombatAnimationValidation.Report, "NOTE: Editor search-index error: " + message + "\n");
            return;
        }

        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            CombatAnimationValidation.Check(false, message + "\n" + stack);
    }

    private void Update()
    {
        if (!ending && Time.realtimeSinceStartup > deadline)
        {
            CombatAnimationValidation.Check(false, "Validation timeout");
            Finish();
        }
    }

    private IEnumerator Start()
    {
        Time.timeScale = 1;
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CombatAnimationSetup.ControllerPath);
        var female = Resources.Load<AnimatorOverrideController>("CombatFemale");
        var combatClips = controller.animationClips.Where(c => AssetDatabase.GetAssetPath(c).Contains("/Combat/")).Distinct().ToArray();
        Check(combatClips.Length == 11, "All 11 male combat clips assigned");
        Check(
            female != null && combatClips.All(c => female[c] != null && female[c].name.StartsWith("HumanF@")),
            "All 11 female combat counterparts assigned");
        Check(!combatClips.First(c => c.name.EndsWith("Death01")).isLooping, "Death does not loop");
        var actor = Actor("HumanM");
        var animator = actor.GetComponent<Animator>();
        var driver = CombatAnimationDriver.Ensure(actor);
        yield return null;
        foreach (CombatAnimationStyle style in Enum.GetValues(typeof(CombatAnimationStyle)))
        {
            driver.Style = style;
            driver.SetCombat(true);
            animator.Play("Base Layer.Movement", 0, 0);
            yield return new WaitForSeconds(0.15f);
            Check(State(animator, "CombatIdle"), style + " combat stance");
            driver.PlayAttack();
            yield return new WaitForSeconds(0.12f);
            string expected = style == CombatAnimationStyle.TwoHands ? "AttackTwoHands" : style == CombatAnimationStyle.Polearm ? "AttackPolearm" : style == CombatAnimationStyle.Shield ? "AttackShield" : style == CombatAnimationStyle.OneHand ? "AttackRight" : "AttackLeft";
            Check(State(animator, expected), style + " attack starts with assigned clip");
            driver.PlayDamage();
            yield return new WaitForSeconds(0.1f);
            Check(State(animator, "Damage"), style + " attack interrupted by damage");
            yield return new WaitUntil(() => !driver.IsReacting);
            yield return new WaitForSeconds(0.15f);
        }

        var femaleActor = Actor("HumanF");
        var femaleDriver = CombatAnimationDriver.Ensure(femaleActor);
        yield return null;
        Check(femaleActor.GetComponent<Animator>().runtimeAnimatorController == female, "Female body selects female clips automatically");
        femaleDriver.PlayDamage();
        yield return new WaitForSeconds(0.15f);
        Check(
            femaleActor.GetComponent<Animator>().GetCurrentAnimatorClipInfo(0).Any(c => c.clip.name == "HumanF@CombatDamage01"),
            "Female damage clip plays");
        float femaleDeath = femaleDriver.PlayDeath();
        yield return new WaitForSeconds(femaleDeath);
        Check(State(femaleActor.GetComponent<Animator>(), "Death"), "Female death holds its final pose");
        var enemy = actor.AddComponent<A1EnemyHealth>();
        enemy.TakeDamage(10);
        yield return new WaitForSeconds(0.1f);
        Check(State(animator, "Damage") && enemy.CurrentHealth == 90, "Enemy nonlethal damage reacts");
        enemy.TakeDamage(1000);
        yield return new WaitForSeconds(0.15f);
        Check(enemy.IsDead && animator.enabled && State(animator, "Death"), "Dead enemy keeps Animator enabled during fall");
        Check(!enemy.DeathAnimationComplete, "Campaign waits for the fall before opening the post-combat dialogue");
        animator.SetTrigger("Attack");
        animator.SetBool("IsJumping", true);
        yield return new WaitForSeconds(0.25f);
        Check(State(animator, "Death"), "Attack and jump cannot interrupt death");
        yield return new WaitForSeconds(2f);
        Check(actor == null, "Enemy despawns after fall and hold");
        var player = Actor("HumanM");
        player.AddComponent<CharacterController>();
        var movement = player.AddComponent<A1PlayerController>();
        movement.gravity = 0;
        var health = player.AddComponent<A1PlayerHealth>();
        yield return null;
        health.TakeDamage(1);
        yield return new WaitForSeconds(0.1f);
        Check(State(player.GetComponent<Animator>(), "Damage"), "Player nonlethal hit reacts");
        health.TakeDamage(1000);
        yield return new WaitForSeconds(0.15f);
        Check(
            health.IsDead && !movement.enabled && Time.timeScale == 1 && State(player.GetComponent<Animator>(), "Death"),
            "Player dies with controls disabled while fall remains visible");
        yield return new WaitForSecondsRealtime(2f);
        Check(Time.timeScale == 0 && GameObject.Find("TelaGameOver") != null, "Game over pauses only after death animation");
        Finish();
    }

    private static GameObject Actor(string body)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Kevin Iglesias/Human Animations/Models/" + body + "_Model.fbx");
        var actor = Instantiate(model);
        var animator = actor.GetComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CombatAnimationSetup.ControllerPath);
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return actor;
    }

    private static bool State(Animator animator, string state) => animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer." + state);

    private static void Check(bool value, string message) => CombatAnimationValidation.Check(value, message);

    private void Finish()
    {
        if (ending)
            return;
        ending = true;
        Time.timeScale = 1;
        File.AppendAllText(CombatAnimationValidation.Report, CombatAnimationValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }

    private void OnDestroy() => Application.logMessageReceived -= OnLog;
}
#endif
