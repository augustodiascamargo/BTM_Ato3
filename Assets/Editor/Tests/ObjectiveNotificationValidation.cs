using System.Collections;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ObjectiveNotificationValidation
{
    private const string Key = "BTM.ObjectiveNotificationValidation";
    public const string Output = "Logs/ObjectiveNotificationReview";
    public static bool Failed;
    static ObjectiveNotificationValidation() => EditorApplication.playModeStateChanged += OnMode;

    public static void RunBatch()
    {
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Objective notification and inventory integration\n");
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
            new GameObject("ObjectiveNotificationProbe").AddComponent<ObjectiveNotificationProbe>();
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            if (Application.isBatchMode)
                EditorApplication.Exit(File.ReadAllText(Output + "/report.txt").Contains("RESULT: PASS") ? 0 : 1);
        }
    }

    public static void Check(bool pass, string message)
    {
        Failed |= !pass;
        File.AppendAllText(Output + "/report.txt", (pass ? "PASS: " : "FAIL: ") + message + "\n");
    }
}

// Exercises the same campaign objective API without saving campaign progress or opening dialogue.
public sealed class ObjectiveValidationSequence : A1Sequence
{
    protected override Beat[] CreateBeats() => new[]
    {
        new Beat("test", "Entre no museu e encontre o supervisor.", "ETHAN")
    };

    protected override void Start() => SetObjective(beats[0].Objective);

    public void ChangeObjective(string text) => SetObjective(text);
}

public sealed class ObjectiveNotificationProbe : MonoBehaviour
{
    private bool finished;
    private float deadline;

    private void Awake()
    {
        deadline = Time.realtimeSinceStartup + 40;
        Application.logMessageReceived += OnLog;
    }

    private void OnDestroy() => Application.logMessageReceived -= OnLog;

    private void OnLog(string message, string stack, LogType type)
    {
        if (stack != null && stack.Contains("UnityEditor.Search.SearchDatabase"))
        {
            File.AppendAllText(ObjectiveNotificationValidation.Output + "/report.txt", "NOTE: Editor search-index issue: " + message + "\n");
            return;
        }

        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            Check(false, message + "\n" + stack);
    }

    private void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            Check(false, "Timeout");
            Finish();
        }
    }

    private static void Check(bool pass, string message) => ObjectiveNotificationValidation.Check(pass, message);

    private static void Open(PlayerInventory inventory, bool value) => typeof(PlayerInventory).GetMethod("SetOpen", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(inventory, new object[] { value });

    private IEnumerator Start()
    {
        Time.timeScale = 1;
        var flow = new GameObject("Flow").AddComponent<A1GameFlowManager>();
        var inventory = new GameObject("Player").AddComponent<PlayerInventory>();
        inventory.AddItem("Chave do galpão");
        var card = GameObject.Find("PopupObjetivoPrototipo").GetComponent<CanvasGroup>();
        yield return new WaitForSecondsRealtime(.6f);
        Check(card.alpha > .95f, "Initial objective appears");
        Check(card.GetComponentsInChildren<UnityEngine.UI.Image>().Length == 0, "Popup has no mission frame, background or progress bar");
        Check(card.GetComponentsInChildren<TMP_Text>().Length == 1, "Popup contains only the objective text");
        Check(card.GetComponent<RectTransform>().anchoredPosition.y <= -270, "Popup appears below the mirror");
        CaptureCanvas(card.GetComponentInParent<Canvas>(), "Popup", 1920, 1080);
        CaptureCanvas(card.GetComponentInParent<Canvas>(), "Popup-1366", 1366, 768);
        Open(inventory, true);
        yield return null;
        yield return null;
        var objective = GameObject.Find("ObjetivoInventario").GetComponent<TMP_Text>();
        Check(objective.text == flow.CurrentObjective && Time.timeScale == 0, "Tab inventory shows current objective and pauses gameplay");
        Check(
            GameObject.Find("ItensInventario").GetComponent<TMP_Text>().text.Contains("Chave do galpão"),
            "Objective does not replace collected items");
        Check(card.alpha == 0, "Notification stays hidden above inventory");
        yield return new WaitForSecondsRealtime(5.2f);
        Open(inventory, false);
        yield return new WaitForSecondsRealtime(.3f);
        Check(card.alpha > .95f, "Reading inventory does not consume notification time");
        yield return new WaitForSecondsRealtime(2.6f);
        Check(card.alpha == 0, "Notification disappears after three gameplay seconds");
        Open(inventory, true);
        yield return null;
        Check(objective.text == flow.CurrentObjective, "Objective remains in inventory after notification disappears");
        Open(inventory, false);
        yield return new WaitForSecondsRealtime(.3f);
        Check(card.alpha == 0, "Closing inventory does not replay an expired notification");
        A1GameFlowManager.MarkJournalRead();
        yield return new WaitForSecondsRealtime(.5f);
        Check(card.alpha > .95f, "New objective triggers another brief notification");
        Open(inventory, true);
        Check(
            objective.text == flow.CurrentObjective && objective.text.Contains("bilhete"),
            "Inventory updates to the next prototype objective");
        Open(inventory, false);
        Destroy(flow.gameObject);
        Destroy(GameObject.Find("HUDObjetivos"));
        yield return null;
        var campaign = new GameObject("Campaign").AddComponent<ObjectiveValidationSequence>();
        yield return new WaitForSecondsRealtime(.5f);
        Open(inventory, true);
        Check(
            objective.text == campaign.CurrentObjective && objective.text.Contains("supervisor"),
            "Campaign objective is available in Tab inventory");
        campaign.ChangeObjective("Encontre a sala de segurança e observe o trajeto dos guardas antes de atravessar o corredor.");
        yield return null;
        yield return null;
        Check(objective.text == campaign.CurrentObjective, "Open inventory reflects campaign objective changes");
        objective.ForceMeshUpdate();
        Check(!objective.isTextOverflowing, "Long campaign objective fits the inventory");
        CaptureCanvas(GameObject.Find("InventarioDoJogador").GetComponent<Canvas>(), "Inventario", 1920, 1080);
        Open(inventory, false);
        yield return new WaitForSecondsRealtime(.5f);
        Check(
            GameObject.Find("PopupObjetivoCampanha").GetComponent<CanvasGroup>().alpha > .95f,
            "Campaign update waits until gameplay resumes");
        Finish();
    }

    private static void CaptureCanvas(Canvas canvas, string name, int width, int height)
    {
        var camera = new GameObject("Inventory Review Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.045f, .06f, .075f);
        var target = new RenderTexture(width, height, 24);
        camera.targetTexture = target;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
        Canvas.ForceUpdateCanvases();
        camera.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        File.WriteAllBytes(ObjectiveNotificationValidation.Output + "/" + name + ".png", image.EncodeToPNG());
        RenderTexture.active = previous;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = null;
        camera.targetTexture = null;
        DestroyImmediate(image);
        DestroyImmediate(target);
        DestroyImmediate(camera.gameObject);
    }

    private void Finish()
    {
        finished = true;
        Time.timeScale = 1;
        File.AppendAllText(
            ObjectiveNotificationValidation.Output + "/report.txt",
            ObjectiveNotificationValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }
}
