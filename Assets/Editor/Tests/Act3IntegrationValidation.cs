#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Act3IntegrationValidation
{
    const string Key = "BTM.Act3IntegrationValidation";
    public const string Report = "Logs/Act3IntegrationReview.txt";
    public static bool Failed;
    static Act3IntegrationValidation() => EditorApplication.playModeStateChanged += OnMode;

    public static void RunBatch()
    {
        Directory.CreateDirectory("Logs");
        File.WriteAllText(Report, "Integration of received combat scripts\n");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void OnMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false))
            return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            Failed = false;
            new GameObject("Act3IntegrationProbe").AddComponent<Act3IntegrationProbe>();
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            if (Application.isBatchMode)
                EditorApplication.Exit(File.ReadAllText(Report).Contains("RESULT: PASS") ? 0 : 1);
        }
    }

    public static void Check(bool value, string message)
    {
        Failed |= !value;
        File.AppendAllText(Report, (value ? "PASS: " : "FAIL: ") + message + "\n");
    }
}

public sealed class Act3IntegrationProbe : MonoBehaviour
{
    bool ending;
    float deadline;
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    void Awake()
    {
        deadline = Time.realtimeSinceStartup + 45;
        Application.logMessageReceived += OnLog;
    }

    void OnLog(string message, string stack, LogType type)
    {
        if (stack != null && stack.Contains("UnityEditor.Search.SearchDatabase"))
        {
            File.AppendAllText(Act3IntegrationValidation.Report, "NOTE: Editor search-index error, unrelated to gameplay: " + message + "\n");
            return;
        }

        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Act3IntegrationValidation.Check(false, message + "\n" + stack);
    }

    void Update()
    {
        if (!ending && Time.realtimeSinceStartup > deadline)
        {
            Check(false, "Timeout");
            Finish();
        }
    }

    IEnumerator Start()
    {
        Time.timeScale = 1;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Kevin Iglesias/Human Animations/Models/HumanF_Model.fbx");
        var actor = Instantiate(model);
        var animator = actor.GetComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CombatAnimationSetup.ControllerPath);
        animator.applyRootMotion = false;
        var capsule = actor.AddComponent<CharacterController>();
        capsule.height = 2;
        capsule.center = Vector3.up;
        capsule.radius = 0.3f;
        var player = actor.AddComponent<A1PlayerController>();
        player.gravity = 0;
        var pickup = actor.AddComponent<A1PlayerPickup>();
        var health = actor.AddComponent<A1PlayerHealth>();
        var view = new GameObject("ReviewCamera").AddComponent<Camera>();
        view.tag = "MainCamera";
        view.transform.SetPositionAndRotation(new Vector3(0, 2, -5), Quaternion.Euler(10, 0, 0));
        yield return null;
        yield return null;
        var fury = actor.GetComponent<FuryMeter>();
        var combo = actor.GetComponent<A1Act3Combat>();
        var aim = actor.GetComponent<A1Act3AimFacing>();
        A1Act3Character.Ensure(actor);
        foreach (Type component in new[]
        {
            typeof(A1Act3Character),
            typeof(A1Act3Defense),
            typeof(A1Act3Dodge),
            typeof(A1Act3Fury),
            typeof(A1Act3Combat),
            typeof(A1Act3AimFacing),
            typeof(A1Act3LockOn),
            typeof(A1CombatLockOn),
            typeof(FuryMeter)
        }

        )
            Check(actor.GetComponents(component).Length == 1, "Exactly one " + component.Name + " installed");
        Check(
            player.attackDamage == 35 && player.attackRadius == 1.5f && player.walkSpeed == 3,
            "Existing damage, range and movement attributes preserved");
        Set(player, "<IsDefending>k__BackingField", true);
        Vector3 front = actor.transform.position + actor.transform.forward * 2;
        Vector3 back = actor.transform.position - actor.transform.forward * 2;
        Check(!actor.GetComponent<A1Act3Defense>().TryBlock(back) && player.BlockedHits == 0, "Rear hit bypasses guard");
        Check(player.TryBlockIncomingHit(front) && player.BlockedHits == 1, "First frontal hit blocked");
        Check(player.TryBlockIncomingHit(front), "Second frontal hit blocked");
        Check(player.TryBlockIncomingHit(front) && player.IsDefenseBroken && !player.IsDefending, "Third hit blocked and guard breaks");
        Check(!player.TryBlockIncomingHit(front), "Broken guard lets subsequent hits through");
        Set(player, "defenseBrokenUntil", 0f);
        Set(player, "blockedHits", 2);
        Set(player, "lastBlockedAt", Time.time - 5f);
        yield return null;
        Check(player.BlockedHits == 0, "Guard recovers after four seconds without a block");
        float hp = health.CurrentHealth;
        Vector3 before = actor.transform.position;
        Vector3 backward = -actor.transform.forward;
        Check(actor.GetComponent<A1Act3Dodge>().TryDodge(Vector3.zero), "Stationary dodge starts");
        health.TakeDamage(1);
        Check(health.CurrentHealth == hp && actor.GetComponent<A1Act3Dodge>().IsInvulnerable, "Dodge prevents damage");
        Check(!player.TryDodge(Vector3.forward), "Dodge cooldown rejects another request");
        yield return new WaitForSeconds(0.4f);
        Check(Vector3.Dot(actor.transform.position - before, backward) > 0.5f, "Stationary dodge moves backward");
        Check(!player.IsDodgeInvulnerable, "Invulnerability expires");
        health.TakeDamage(1);
        Check(health.CurrentHealth == hp - 1, "Damage resumes after dodge");
        float chargeAfterDamage = fury.Charge;
        yield return new WaitForSeconds(0.6f);
        Check(Mathf.Approximately(fury.Charge, chargeAfterDamage), "Fury does not fill by itself over time");
        // O clip real de dano pode durar mais que o intervalo mínimo de verificação acima.
        yield return new WaitUntil(() => !actor.GetComponent<CombatAnimationDriver>().IsReacting);
        fury.AddHitBonus();
        Check(Mathf.Abs(fury.Charge - chargeAfterDamage - 0.1f) < 0.001f, "Actual hit adds ten percent (same as Act 3)");
        fury.AddStealthBonus(0.5f);
        Check(Mathf.Abs(fury.Charge - chargeAfterDamage - 0.6f) < 0.001f, "Stealth bonus adds fifty percent");
        fury.AddStealthBonus(1f);
        yield return null;
        yield return null;
        // Igual ao Ato 3: cheia, a fúria espera o jogador (R) e não desce sozinha.
        Check(fury.IsReady && !fury.IsEmpowered && fury.Charge >= 1f, "Full fury waits for the player instead of activating by itself");
        Check(fury.TryActivate() && fury.IsEmpowered && player.IsFuryBuffActive, "Activating full fury empowers the punches");
        float activeCharge = fury.Charge;
        fury.AddHitBonus();
        Check(fury.Charge == activeCharge, "Hits cannot refill active fury");
        var enemyObject = new GameObject("ReviewEnemy");
        enemyObject.transform.position = actor.transform.position + Vector3.forward * 1.5f;
        var enemyBody = enemyObject.AddComponent<CapsuleCollider>();
        enemyBody.height = 2;
        enemyBody.center = Vector3.up;
        enemyBody.radius = 0.3f;
        var enemy = enemyObject.AddComponent<A1EnemyHealth>();
        enemy.SetMaxHealth(1000);
        actor.transform.rotation = Quaternion.Euler(0, 90, 0);
        Physics.SyncTransforms();
        Attack(player);
        Check(
            enemy.CurrentHealth == 930 && Vector3.Dot(actor.transform.forward, Vector3.forward) > 0.99f,
            "Camera aim aligns accepted punch and fury doubles its damage");
        Check(combo.ComboIndex == 0, "Combo starts at left punch");
        Call(player, "TryAttack");
        Check(combo.ComboIndex == 0 && enemy.CurrentHealth == 930, "Rejected cooldown click cannot advance combo or deal damage");
        yield return new WaitForSeconds(0.7f);
        Attack(player);
        Check(combo.ComboIndex == 1, "Second accepted attack advances combo");
        yield return new WaitForSeconds(0.7f);
        Attack(player);
        Check(combo.LastWasFinisher, "Third accepted attack is finisher");
        yield return new WaitForSeconds(0.12f);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.AttackTwoHands"), "Finisher uses existing two-hand animation");
        var held = new GameObject("HeldObject").AddComponent<Rigidbody>();
        held.isKinematic = true;
        Set(pickup, "heldBody", held);
        float enemyHp = enemy.CurrentHealth;
        Attack(player);
        Set(player, "<IsDefending>k__BackingField", true);
        Check(enemy.CurrentHealth == enemyHp && !player.TryBlockIncomingHit(front), "Carrying object prevents punches and blocks");
        Set(pickup, "heldBody", null);
        Set(player, "<IsDefending>k__BackingField", false);
        Time.timeScale = 0;
        Attack(player);
        Check(!player.TryDodge(Vector3.forward) && enemy.CurrentHealth == enemyHp, "Pause blocks attacks and dodges");
        Time.timeScale = 1;
        Set(fury, "buffEndsAt", Time.time - 1f);
        Set(player, "furyBuffUntil", Time.time - 1f);
        yield return null;
        Check(!fury.IsEmpowered && fury.Charge == 0, "Expired fury empties the bar");
        actor.GetComponent<A1Act3Character>().Apply(A1Act3Character.Who.Ethan, false);
        Check(
            !player.CanFight && actor.GetComponent<A1Act3Character>().Current == A1Act3Character.Who.Ethan,
            "Existing Ethan stealth role is preserved");
        actor.GetComponent<A1Act3Character>().Apply(A1Act3Character.Who.Elisa, false);
        Check(player.CanFight, "Elisa combat restored through character adapter");
        player.enabled = false;
        Check(!player.TryDodge(Vector3.forward) && !player.IsDodgeInvulnerable, "Cutscene-disabled controller cannot dodge or retain immunity");
        Finish();
    }

    static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);

    static void Call(object target, string name) => target.GetType().GetMethod(name, Private).Invoke(target, null);

    static void Attack(A1PlayerController player)
    {
        Set(player, "nextAttackTime", 0f);
        Call(player, "TryAttack");
    }

    static void Check(bool value, string message) => Act3IntegrationValidation.Check(value, message);

    void Finish()
    {
        if (ending)
            return;
        ending = true;
        Time.timeScale = 1;
        File.AppendAllText(Act3IntegrationValidation.Report, Act3IntegrationValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }

    void OnDestroy() => Application.logMessageReceived -= OnLog;
}
#endif
