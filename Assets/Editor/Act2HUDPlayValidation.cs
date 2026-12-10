using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Testes executam nas cenas reais em Play; nenhuma cena é salva.
[InitializeOnLoad]
public static class Act2HUDPlayValidation
{
    static Act2HUDPlayValidation()
    {
        EditorApplication.playModeStateChanged += state => {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("HUDValidation", false))
                new GameObject("HUD_Play_Validation").AddComponent<Act2HUDPlayRunner>();
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("HUDValidation", false))
            {
                SessionState.SetBool("HUDValidation", false);
                var path = SessionState.GetString("HUDPreviousScene", "");
                if (!string.IsNullOrEmpty(path) && SceneManager.GetActiveScene().path != path) EditorSceneManager.OpenScene(path);
                var window = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
                window.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    ?.SetValue(window, SessionState.GetInt("HUDPreviousSize", 0));
            }
        };
        EditorApplication.delayCall += () => {
            if (File.Exists("Temp/HUDPlay.request") && !EditorApplication.isPlayingOrWillChangePlaymode)
            { File.Delete("Temp/HUDPlay.request"); Run(); }
        };
    }
    [MenuItem("Beyond The Mirror/Ato 2/Validar HUD em Play")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogWarning("Salve suas cenas antes de validar o HUD."); return; }
        SessionState.SetString("HUDPreviousScene", SceneManager.GetActiveScene().path);
        var window = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        SessionState.SetInt("HUDPreviousSize", (int)window.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(window));
        EditorSceneManager.OpenScene("Assets/BTMAct2/Scenes/Primeira Parte.unity");
        SessionState.SetBool("HUDValidation", true);
        EditorApplication.isPlaying = true;
    }
    public static void Resolution(int width, int height)
    {
        var assembly = typeof(Editor).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var instance = sizesType.BaseType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy).GetValue(null);
        var group = sizesType.GetProperty("currentGroup").GetValue(instance);
        var sizeType = assembly.GetType("UnityEditor.GameViewSize");
        var kind = Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
        var size = Activator.CreateInstance(sizeType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, new object[] { kind, width, height, "HUD " + width }, null);
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        int count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
        var window = EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        window.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(window, count - 1);
        window.Focus();
    }
}

public sealed class Act2HUDPlayRunner : MonoBehaviour
{
    private const string Folder = "Logs/HUD";
    private void Check(bool ok, string message)
    {
        File.AppendAllText(Folder + "/validation.txt", (ok ? "PASS " : "FAIL ") + message + "\n");
    }
    private void Awake() { DontDestroyOnLoad(gameObject); }
    private IEnumerator Start()
    {
        Directory.CreateDirectory(Folder); File.WriteAllText(Folder + "/validation.txt", "HUD: testes nas cenas reais em Play Mode\n");
        Application.logMessageReceived += Log;
        yield return new WaitForSecondsRealtime(2);
        var intro = FindFirstObjectByType<Act2OpeningCutscene>();
        if (intro != null) typeof(Act2OpeningCutscene).GetMethod("Skip", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(intro, null);
        yield return null;
        Act2HUDPlayValidation.Resolution(1920, 1080);
        yield return new WaitForSecondsRealtime(1);
        var health = FindFirstObjectByType<PlayerHealth>();
        Check(health != null && health.GetComponent<Act2OfficialHUD>() != null, "HUD ligado ao PlayerHealth real de Ethan");
        yield return Capture("Ethan_1920x1080");
        health.TakeDamage(25);
        yield return new WaitForSecondsRealtime(0.17f);
        Check(health.CurrentHealth == 75, "Dano reduz vida a 75");
        yield return Capture("Ethan_dano");
        yield return new WaitForSecondsRealtime(1);
        var meter = Act2StealthMeter.Instance; meter.SetActive(true); meter.ReportExposure(0.5f);
        Check(meter.Suspicion >= 0.5f, "Suspeita real alimenta o medidor");
        Act2HUDPlayValidation.Resolution(1366, 768);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capture("Ethan_1366x768");
        yield return new WaitForSecondsRealtime(5);
        var objective = FindFirstObjectByType<Act2ObjectiveDisplay>();
        Check(objective != null && objective.GetComponent<CanvasGroup>().alpha == 0, "Objetivo some após cinco segundos");
        var inventory = Act2Inventory.Instance;
        Check(inventory != null, "Inventário disponível");
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Tab));
        yield return null; yield return null;
        Check(Act2Inventory.IsOpen, "Tab abre inventário pelo InputSystem real");
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return null;
        yield return Capture("Ethan_inventario_1366x768");
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Tab));
        yield return null; yield return null;
        Check(!Act2Inventory.IsOpen, "Tab fecha inventário");
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return null;
        var flow = Act2MissionFlow.Instance;
        flow.RegisterDetection(null, "exposure"); flow.RegisterDetection(null, "exposure"); flow.RegisterDetection(null, "exposure");
        yield return null; yield return null;
        Check(flow.IsFailed && health.CurrentHealth == 0, "Três flagrantes reais capturam Ethan e zeram a vida");
        yield return Capture("Ethan_capturado");
        Time.timeScale = 1;
        Act2ElisaIntroduction.SkipOnNextLoad = true;
        SceneManager.LoadScene(Act2ElisaIntroduction.ScenePath);
        yield return new WaitForSecondsRealtime(3);
        Act2HUDPlayValidation.Resolution(1920, 1080);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capture("Elisa_1920x1080");
        health = FindFirstObjectByType<PlayerHealth>();
        Check(health != null && health.GetComponent<Act2OfficialHUD>() != null, "HUD ligado ao PlayerHealth real de Elisa");
        Act2HUDPlayValidation.Resolution(1366, 768);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Capture("Elisa_1366x768");
        FindFirstObjectByType<Act2FactoryGameplay>().Fail();
        yield return null;
        Check(health.CurrentHealth == 0, "Captura no mezanino zera vida sem alterar regra de flagrante único");
        File.AppendAllText(Folder + "/validation.txt", "DONE\n");
        EditorApplication.isPlaying = false;
    }
    private IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Folder + "/" + name + ".png");
        yield return new WaitForSecondsRealtime(0.3f);
    }
    private void Log(string message, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error) File.AppendAllText(Folder + "/validation.txt", "ERROR " + message + "\n" + stack + "\n");
    }
    private void OnDestroy() { Application.logMessageReceived -= Log; }
}
