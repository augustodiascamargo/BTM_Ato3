#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ModalLifecycleValidation
{
    private const string Key = "BTM.ModalLifecycleValidation";
    public const string Report = "Logs/ModalLifecycleReview/report.txt";
    public static bool Failed;

    static ModalLifecycleValidation() => EditorApplication.playModeStateChanged += OnMode;

    [MenuItem("Beyond The Mirror/Validar pausas e paineis (Play Mode)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
            SceneManager.GetActiveScene().isDirty || string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
        {
            Debug.LogWarning("Abra uma unica cena salva antes da validacao de paineis.");
            return;
        }
        SessionState.SetString(Key + ".Scene", SceneManager.GetActiveScene().path);
        RunBatch();
    }

    public static void RunBatch()
    {
        Directory.CreateDirectory("Logs/ModalLifecycleReview");
        File.WriteAllText(Report, "Modal lifecycle regression\n");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    private static void OnMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false))
            return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            Failed = false;
            new GameObject("ModalLifecycleProbe").AddComponent<ModalLifecycleProbe>();
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            if (Application.isBatchMode)
                EditorApplication.Exit(File.ReadAllText(Report).Contains("RESULT: PASS") ? 0 : 1);
            else
            {
                string scene = SessionState.GetString(Key + ".Scene", "");
                if (!string.IsNullOrEmpty(scene))
                    EditorSceneManager.OpenScene(scene);
                Debug.Log("Modal lifecycle: " + Report);
            }
        }
    }

    public static void Check(bool pass, string message)
    {
        Failed |= !pass;
        File.AppendAllText(Report, (pass ? "PASS: " : "FAIL: ") + message + "\n");
    }
}

public sealed class ModalLifecycleProbe : MonoBehaviour
{
    private bool finished;
    private float deadline;

    private void Awake()
    {
        deadline = Time.realtimeSinceStartup + 30f;
        Application.logMessageReceived += OnLog;
    }

    private void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            ModalLifecycleValidation.Check(false, message + "\n" + stack);
    }

    private void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            Check(false, "Validation completed before timeout");
            Finish();
        }
    }

    private IEnumerator Start()
    {
        Time.timeScale = 0.5f;
        var actor = new GameObject("InventoryOwner");
        var inventory = actor.AddComponent<PlayerInventory>();
        Invoke(inventory, "SetOpen", true);
        Check(PlayerInventory.IsOpen && Time.timeScale == 0f, "Inventory pauses gameplay");
        var duplicate = new GameObject("DuplicateInventory").AddComponent<PlayerInventory>();
        yield return null;
        Check(duplicate == null && Time.timeScale == 0f, "Rejected duplicate cannot release the owner's pause");
        // Reset the scale after a failure so each case exercises its own lifecycle.
        Time.timeScale = 0f;
        inventory.enabled = false;
        Check(!PlayerInventory.IsOpen && Time.timeScale == 0.5f, "Disabling inventory closes it and restores the previous speed");
        inventory.enabled = true;
        Invoke(inventory, "SetOpen", false);
        Time.timeScale = 0.5f;
        Invoke(inventory, "SetOpen", true);
        Invoke(inventory, "SetOpen", true);
        Invoke(inventory, "SetOpen", false);
        Check(!PlayerInventory.IsOpen && Time.timeScale == 0.5f, "Repeated open does not overwrite the saved speed");
        Time.timeScale = 0f;
        Invoke(inventory, "SetOpen", true);
        Check(!PlayerInventory.IsOpen, "Inventory cannot open over an existing pause");
        Invoke(inventory, "SetOpen", false);
        Time.timeScale = 0.5f;
        Invoke(inventory, "SetOpen", true);
        var canvas = GameObject.Find("InventarioDoJogador");
        Destroy(canvas);
        yield return null;
        Destroy(actor);
        yield return null;
        Check(Time.timeScale == 0.5f, "Destroyed UI cannot strand the inventory pause");
        Time.timeScale = 1f;
        actor = new GameObject("InventoryCleanupOwner");
        inventory = actor.AddComponent<PlayerInventory>();
        canvas = GameObject.Find("InventarioDoJogador");
        Destroy(actor);
        yield return null;
        yield return null;
        Check(canvas == null, "Destroying inventory also removes its generated canvas");
        if (canvas != null)
            Destroy(canvas);

        Time.timeScale = 0.5f;
        A1PickupToastUI.Show("Regression", "Disable while the reading panel is opening.");
        var toast = FindAnyObjectByType<A1PickupToastUI>();
        Check(A1PickupToastUI.IsOpen && Time.timeScale == 0f, "Reading panel pauses gameplay");
        toast.enabled = false;
        Check(!A1PickupToastUI.IsOpen && Time.timeScale == 0.5f, "Disabling reading component releases its pause");
        Check(!toast.transform.Find("PainelLeitura").gameObject.activeSelf, "Disabled reading component hides its panel");
        Destroy(toast.gameObject);
        yield return null;
        Time.timeScale = 0.5f;
        A1PickupToastUI.Show("Regression", "Close and deactivate mid-animation.");
        toast = FindAnyObjectByType<A1PickupToastUI>();
        Invoke(toast, "Close");
        toast.gameObject.SetActive(false);
        Check(!A1PickupToastUI.IsOpen && Time.timeScale == 0.5f, "Deactivation during close cannot leave gameplay paused");
        toast.gameObject.SetActive(true);
        A1PickupToastUI.Show("Regression", "Reopened after deactivation.");
        Check(A1PickupToastUI.IsOpen && Time.timeScale == 0f, "Reading panel can reopen after deactivation");
        Invoke(toast, "Close");
        yield return new WaitForSecondsRealtime(0.4f);
        Check(!A1PickupToastUI.IsOpen && Time.timeScale == 0.5f, "Reopened reading panel closes normally");
        Destroy(toast.gameObject);
        yield return null;
        Finish();
    }

    private static void Invoke(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);

    private static void Check(bool pass, string message) => ModalLifecycleValidation.Check(pass, message);

    private void Finish()
    {
        if (finished)
            return;
        finished = true;
        Time.timeScale = 1f;
        File.AppendAllText(ModalLifecycleValidation.Report, ModalLifecycleValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }

    private void OnDestroy() => Application.logMessageReceived -= OnLog;
}
#endif
