#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CombatLockOnValidation
{
    private const string Key = "BTM.CombatLockReview";
    public const string Output = "Logs/CombatLockOnReview";
    public static bool Failed;
    static CombatLockOnValidation() => EditorApplication.playModeStateChanged += OnMode;

    [MenuItem("Beyond The Mirror/Validar lock-on (Play Mode)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("Salve as cenas antes da validação.");
                return;
            }

        if (SceneManager.GetActiveScene().name != "MenuInicial")
        {
            Debug.LogWarning("Abra MenuInicial antes da validação de combate.");
            return;
        }

        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Combat lock-on regression\n");
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    public static void RunBatch()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/MenuInicial.unity");
        Run();
    }

    private static void OnMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false))
            return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            Failed = false;
            new GameObject("CombatLockReview").AddComponent<CombatLockOnProbe>();
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            bool failed = !File.ReadAllText(Output + "/report.txt").Contains("RESULT: PASS");
            if (Application.isBatchMode)
                EditorApplication.Exit(failed ? 1 : 0);
            else
                Debug.Log("Lock-on: " + (failed ? "FAIL" : "PASS") + ". " + Output + "/report.txt");
        }
    }

    public static void Check(bool value, string message)
    {
        Failed |= !value;
        File.AppendAllText(Output + "/report.txt", (value ? "PASS: " : "FAIL: ") + message + "\n");
    }
}

public sealed class CombatLockOnProbe : MonoBehaviour
{
    private readonly Vector3 origin = new Vector3(2000, 0, 2000);
    private A1PlayerController player;
    private A1CombatLockOn combat;
    private A1CameraController orbit;
    private bool ending;
    private float deadline;
    private float originalTimeScale;

    private void Awake()
    {
        deadline = Time.realtimeSinceStartup + 40;
        originalTimeScale = Time.timeScale;
        Application.logMessageReceived += OnLog;
    }

    private void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            CombatLockOnValidation.Check(false, message + "\n" + stack);
    }

    private void Update()
    {
        if (!ending && Time.realtimeSinceStartup > deadline)
        {
            CombatLockOnValidation.Check(false, "Timeout");
            Finish();
        }
    }

    private IEnumerator Start()
    {
        // Every object is temporary Play Mode state; no scenes/checkpoints are saved.
        Time.timeScale = 1;
        if (Camera.main != null)
            Camera.main.tag = "Untagged";
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.transform.position = origin - Vector3.up * 0.5f;
        ground.transform.localScale = new Vector3(40, 1, 40);
        var actor = new GameObject("LockReviewPlayer");
        actor.transform.position = origin;
        var body = actor.AddComponent<CharacterController>();
        body.height = 2;
        body.center = Vector3.up;
        body.radius = 0.35f;
        var animator = actor.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Player Animator.controller");
        player = actor.AddComponent<A1PlayerController>();
        player.gravity = 0;
        var view = new GameObject("LockReviewCamera").AddComponent<Camera>();
        view.tag = "MainCamera";
        view.transform.SetPositionAndRotation(origin + new Vector3(0, 2.7f, -5), Quaternion.Euler(14, 0, 0));
        orbit = view.gameObject.AddComponent<A1CameraController>();
        orbit.target = actor.transform;
        yield return null;
        combat = actor.GetComponent<A1CombatLockOn>();
        Check(combat != null, "Existing PlayerController installs lock-on automatically");
        A1EnemyHealth left = Enemy("Left", new Vector3(0, 0, 1.8f));
        A1EnemyHealth center = Enemy("Center", new Vector3(0.9f, 0, 2.2f));
        Physics.SyncTransforms();
        Attack();
        Check(
            combat.Target == left && left.CurrentHealth == 65 && center.CurrentHealth == 100,
            "First hit locks its actual victim and damages only one enemy");
        combat.TryLock(center);
        Attack();
        Check(center.CurrentHealth == 65 && left.CurrentHealth == 65, "Selected target takes priority over a closer overlapping enemy");
        center.transform.position = origin + Vector3.forward * 8;
        Physics.SyncTransforms();
        Attack();
        Check(center.CurrentHealth == 65 && left.CurrentHealth == 65, "Out-of-reach locked target causes a miss, not damage to another enemy");
        left.transform.position = origin + new Vector3(-2, 0, 5);
        center.transform.position = origin + new Vector3(0, 0, 5);
        A1EnemyHealth right = Enemy("Right", new Vector3(2, 0, 5));
        A1EnemyHealth behind = Enemy("Behind", new Vector3(0, 0, -9));
        A1EnemyHealth protectedEnemy = Enemy("Protected", new Vector3(0, 0, 3));
        protectedEnemy.SetStoryProtected(true);
        // Protected actors still have real colliders; place it off the target sight lines.
        protectedEnemy.transform.position = origin + new Vector3(4, 0, 3);
        Physics.SyncTransforms();
        combat.Release();
        combat.ToggleLock();
        Check(combat.Target == center, "Manual lock chooses visible central enemy");
        combat.CycleTarget(1);
        Check(combat.Target == right, "Positive scroll selects enemy to the right");
        combat.CycleTarget(-1);
        Check(combat.Target == center, "Negative scroll reverses selection");
        combat.CycleTarget(-1);
        Check(combat.Target == left, "Negative scroll selects enemy to the left");
        combat.CycleTarget(-1);
        Check(combat.Target == right, "Cycling wraps without selecting protected or off-screen enemies");
        Check(!combat.TryLock(protectedEnemy), "Story-protected actors cannot be locked");
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = origin + new Vector3(1, 1.5f, 2.5f);
        wall.transform.localScale = new Vector3(0.9f, 3, 0.25f);
        Physics.SyncTransforms();
        combat.Release();
        Check(!combat.TryLock(right), "Walls block acquisition");
        wall.SetActive(false);
        combat.TryLock(center);
        Time.timeScale = 0;
        combat.CycleTarget(1);
        Attack();
        Check(combat.Target == null && center.CurrentHealth == 65, "Pause suspends target commands and attacks");
        Time.timeScale = 1;
        Check(combat.Target == center, "Target resumes after pause");
        var inventory = actor.AddComponent<PlayerInventory>();
        Invoke(inventory, "SetOpen", true);
        combat.CycleTarget(1);
        Check(combat.Target == null, "Inventory hides and suspends lock-on");
        Invoke(inventory, "SetOpen", false);
        Check(combat.Target == center, "Closing inventory preserves the selected enemy");
        player.SetCharacterRole(A1PlayerCharacterRole.Ethan);
        Check(combat.Target == null && !combat.TryLock(center), "Ethan cannot lock or retain combat targets");
        player.SetCharacterRole(A1PlayerCharacterRole.Elisa);
        combat.TryLock(center);
        player.enabled = false;
        Check(combat.Target == null, "Disabling player for a cutscene releases lock");
        player.enabled = true;
        combat.TryLock(center);
        center.TakeDamage(1000);
        combat.Tick();
        Check(combat.Target != null && combat.Target != center, "Dead target transfers to a living visible enemy");
        A1EnemyHealth disappearing = combat.Target;
        disappearing.gameObject.SetActive(false);
        combat.Tick();
        Check(combat.Target != disappearing, "Deactivated target is released/replaced");
        disappearing.gameObject.SetActive(true);
        combat.TryLock(left);
        left.transform.position = origin + Vector3.forward * 30;
        Physics.SyncTransforms();
        combat.Tick();
        Check(combat.Target != left, "Target beyond break range is released/replaced");
        left.transform.position = origin + new Vector3(-2, 0, 5);
        Physics.SyncTransforms();
        combat.TryLock(right);
        wall.SetActive(true);
        Physics.SyncTransforms();
        yield return new WaitForSeconds(0.55f);
        Check(combat.Target != right, "Persistent occlusion releases/replaces target after grace interval");
        wall.SetActive(false);
        combat.TryLock(right);
        yield return new WaitForSeconds(0.3f);
        Check(
            Vector3.Dot(player.transform.forward, (right.transform.position - actor.transform.position).normalized) > 0.95f,
            "Player faces locked enemy before attacks");
        Vector3 pivot = actor.transform.position + Vector3.up * orbit.heightOffset;
        wall.transform.position = pivot - orbit.transform.forward * 2;
        wall.transform.localScale = new Vector3(6, 6, 0.25f);
        wall.SetActive(true);
        Physics.SyncTransforms();
        Invoke(orbit, "LateUpdate");
        Check(
            orbit.enabled && Vector3.Distance(pivot, orbit.transform.position) < 2,
            "Lock-on retains camera sphere-cast collision against walls");
        Quaternion lockedRotation = orbit.transform.rotation;
        combat.Release();
        Invoke(orbit, "LateUpdate");
        Check(Quaternion.Angle(lockedRotation, orbit.transform.rotation) < 1, "Unlock preserves displayed camera orbit without snapping");
        wall.SetActive(false);
        combat.TryLock(right);
        Invoke(combat, "LateUpdate");
        Check(GameObject.Find("Marcador_Mira") != null, "Locked target has a visible marker");
        Destroy(right.gameObject);
        yield return null;
        combat.Tick();
        Check(combat.Target != right, "Destroyed Unity target does not leave a stale lock");
        Destroy(actor);
        yield return null;
        yield return null;
        Check(GameObject.Find("Marcador_Mira") == null, "Destroying player also cleans up the marker");
        Finish();
    }

    private A1EnemyHealth Enemy(string name, Vector3 position)
    {
        var actor = new GameObject("LockReview" + name);
        actor.transform.position = origin + position;
        var collider = actor.AddComponent<CapsuleCollider>();
        collider.height = 2;
        collider.center = Vector3.up;
        collider.radius = 0.35f;
        return actor.AddComponent<A1EnemyHealth>();
    }

    private void Attack()
    {
        typeof(A1PlayerController).GetField("nextAttackTime", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, 0f);
        Invoke(player, "TryAttack");
    }

    private static void Invoke(object obj, string method, params object[] args) => obj.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj, args);

    private static void Check(bool value, string message) => CombatLockOnValidation.Check(value, message);

    private void Finish()
    {
        if (ending)
            return;
        ending = true;
        Time.timeScale = originalTimeScale;
        File.AppendAllText(CombatLockOnValidation.Output + "/report.txt", CombatLockOnValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }

    private void OnDestroy() => Application.logMessageReceived -= OnLog;
}
#endif
