#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CameraThrowableValidation
{
    const string Key = "BTM.CameraThrowableReview";
    public const string Report = "Logs/CameraThrowableReview/report.txt";
    public static bool Failed;

    static CameraThrowableValidation() => EditorApplication.playModeStateChanged += OnMode;

    [MenuItem("Beyond The Mirror/Elisa/Testar câmera e arremesso")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory(Path.GetDirectoryName(Report));
        File.WriteAllText(Report, "Camera obstruction after pickup, drop and throw\n");
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void OnMode(PlayModeStateChange mode)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (mode == PlayModeStateChange.EnteredPlayMode)
        {
            Failed = false;
            new GameObject("CameraThrowableProbe").AddComponent<CameraThrowableProbe>();
        }
        if (mode == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            if (Application.isBatchMode) EditorApplication.Exit(Failed ? 1 : 0);
        }
    }

    public static void Check(bool pass, string message)
    {
        Failed |= !pass;
        File.AppendAllText(Report, (pass ? "PASS: " : "FAIL: ") + message + "\n");
    }
}

public sealed class CameraThrowableProbe : MonoBehaviour
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    A1CameraController orbit;
    Vector3 pivot;
    float deadline;
    bool finished;

    void Awake()
    {
        deadline = Time.realtimeSinceStartup + 30;
        Application.logMessageReceived += OnLog;
    }

    void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            CameraThrowableValidation.Check(false, message + "\n" + stack);
    }

    void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            CameraThrowableValidation.Check(false, "Timed out");
            Finish();
        }
    }

    IEnumerator Start()
    {
        yield return null;
        // Isolate geometry, while exercising the production camera and pickup code.
        foreach (var dialogue in FindObjectsByType<MuseumDialogueUI>()) dialogue.enabled = false;
        foreach (var sequence in FindObjectsByType<A1Sequence>()) sequence.enabled = false;
        foreach (var camera in FindObjectsByType<A1CameraController>()) camera.enabled = false;
        Time.timeScale = 1;
        var actor = new GameObject("CameraReviewTarget");
        actor.transform.position = new Vector3(2000, 100, 2000);
        var view = new GameObject("CameraReviewView").AddComponent<Camera>();
        orbit = view.gameObject.AddComponent<A1CameraController>();
        orbit.target = actor.transform;
        orbit.distance = 4.5f;
        orbit.heightOffset = 1.2f;
        orbit.mouseSensitivity = 0;
        var hold = new GameObject("Hold").transform;
        hold.SetParent(actor.transform, false);
        hold.localPosition = Vector3.up;
        var pickup = actor.AddComponent<A1PlayerPickup>();
        pickup.ConfigureSceneReferences(view, actor.transform);
        typeof(A1PlayerPickup).GetField("holdPosition", Private).SetValue(pickup, hold);
        typeof(A1PlayerPickup).GetField("rotatePlayerWhileHolding", Private).SetValue(pickup, false);
        yield return null;
        orbit.enabled = false;
        pivot = actor.transform.position + Vector3.up * orbit.heightOffset;
        ResetOrbit();
        CheckDistance(true, "Unobstructed camera keeps its configured distance");

        var item = new GameObject("ReviewThrowable");
        item.tag = "Throwable";
        var body = item.AddComponent<Rigidbody>();
        body.useGravity = false;
        var shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shape.transform.SetParent(item.transform, false);
        shape.transform.localScale = Vector3.one * .25f;
        // The collider is deliberately untagged on a child of the tagged body.
        Invoke(pickup, "PickUp", body);
        item.transform.position = pivot - Vector3.forward * .7f;
        CheckDistance(true, "Held item does not obstruct the camera");
        Invoke(pickup, "PerformThrow");
        CameraThrowableValidation.Check(item.transform.parent == null && !body.isKinematic,
            "Real throw detaches the item and enables physics");
        bool stable = true;
        float minimumDistance = orbit.distance;
        for (int i = -4; i <= 4; i++)
        {
            body.position = pivot - Vector3.forward * .7f + Vector3.right * i * .15f;
            float measured = Measure();
            minimumDistance = Mathf.Min(minimumDistance, measured);
            stable &= Mathf.Abs(measured - orbit.distance) < .01f;
        }
        CameraThrowableValidation.Check(stable, "Released item crossing camera boom preserves distance; minimum " + minimumDistance.ToString("F3"));
        body.isKinematic = true;
        body.position = pivot - Vector3.forward * .7f;
        CheckDistance(true, "Settled throwable child collider does not cause zoom");

        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = pivot - Vector3.forward * 2f;
        wall.transform.localScale = new Vector3(4, 4, .2f);
        ResetOrbit();
        float wallDistance = Measure();
        CameraThrowableValidation.Check(wallDistance > 1f && wallDistance < 2f,
            "Wall behind throwable still retracts camera to wall, not item: " + wallDistance.ToString("F3"));
        wall.SetActive(false);
        item.tag = "Untagged";
        ResetOrbit();
        CheckDistance(false, "Ordinary rigidbody obstacle still blocks camera");
        item.tag = "Throwable";
        body.isKinematic = false;
        Invoke(pickup, "PickUp", body);
        Invoke(pickup, "DropHeldObject");
        body.position = pivot - Vector3.forward * .7f;
        ResetOrbit();
        CheckDistance(true, "Dropped item does not cause zoom");
        Finish();
    }

    void ResetOrbit()
    {
        orbit.transform.rotation = Quaternion.identity;
        orbit.SyncOrbitToCurrentTransform();
    }

    float Measure()
    {
        Physics.SyncTransforms();
        orbit.SendMessage("LateUpdate");
        return Vector3.Distance(pivot, orbit.transform.position);
    }

    void CheckDistance(bool unobstructed, string label)
    {
        float actual = Measure();
        CameraThrowableValidation.Check(unobstructed ? Mathf.Abs(actual - orbit.distance) < .01f : actual < 1f,
            label + ": " + actual.ToString("F3"));
    }

    static void Invoke(A1PlayerPickup pickup, string method, params object[] arguments) =>
        typeof(A1PlayerPickup).GetMethod(method, Private).Invoke(pickup, arguments);

    void Finish()
    {
        if (finished) return;
        finished = true;
        File.AppendAllText(CameraThrowableValidation.Report, CameraThrowableValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }

    void OnDestroy() => Application.logMessageReceived -= OnLog;
}
#endif
