using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class OfficialHudValidation
{
    private const string Key = "BTM.OfficialHudValidation";
    public static bool MirrorOnly => SessionState.GetBool(Key + ".MirrorOnly", false);
    public static string Output => MirrorOnly ? "Logs/MirrorIndicatorReview" : "Logs/OfficialHudReview";
    public static bool Failed;
    static OfficialHudValidation() => EditorApplication.playModeStateChanged += OnMode;

    [MenuItem("Beyond The Mirror/Testar indicadores do espelho")]
    public static void RunMirrorIndicators()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        SessionState.SetString(Key + ".ReturnScene", UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        SessionState.SetBool(Key + ".MirrorOnly", true);
        RunBatch();
    }

    public static void RunBatch()
    {
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Official HUD runtime validation\n");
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
            new GameObject("OfficialHudProbe").AddComponent<OfficialHudProbe>();
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            if (Application.isBatchMode)
                EditorApplication.Exit(File.ReadAllText(Output + "/report.txt").Contains("RESULT: PASS") ? 0 : 1);
            else if (MirrorOnly)
            {
                string scene = SessionState.GetString(Key + ".ReturnScene", "");
                SessionState.SetBool(Key + ".MirrorOnly", false);
                if (!string.IsNullOrEmpty(scene))
                    EditorSceneManager.OpenScene(scene);
            }
        }
    }

    public static void Check(bool pass, string message)
    {
        Failed |= !pass;
        File.AppendAllText(Output + "/report.txt", (pass ? "PASS: " : "FAIL: ") + message + "\n");
    }
}

public sealed class OfficialHudProbe : MonoBehaviour
{
    private float deadline;
    private bool finished;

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
            File.AppendAllText(OfficialHudValidation.Output + "/report.txt", "NOTE: Unrelated editor search-index error: " + message + "\n");
            return;
        }

        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            OfficialHudValidation.Check(false, message + "\n" + stack);
    }

    private void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            OfficialHudValidation.Check(false, "Timeout");
            Finish();
        }
    }

    private IEnumerator Start()
    {
        Time.timeScale = 1;
        var actor = new GameObject("HUD Test Player");
        var player = actor.AddComponent<A1PlayerController>();
        player.enabled = false;
        var health = actor.AddComponent<A1PlayerHealth>();
        yield return null;
        var hud = health.Hud;
        var bar = hud.transform.Find("ConjuntoVidaMedidor/BarraDeVida").GetComponent<Image>();
        var meter = hud.transform.Find("ConjuntoVidaMedidor/MedidorCircular").GetComponent<Image>();
        var mirror = hud.transform.Find("EspelhoDoPersonagem").GetComponent<Image>();
        Check(bar.sprite.name == "Health100" && mirror.sprite.name == "MirrorElisa", "Full health and Elisa's silhouette loaded");
        Check(!bar.raycastTarget && !meter.raycastTarget && !mirror.raycastTarget, "HUD does not intercept gameplay input");
        Check(bar.material.shader.isSupported, "Damage shader supported");
        var fury = actor.GetComponent<FuryMeter>();
        fury.AddStealthBonus(.5f);
        yield return null;
        yield return null;
        Check(meter.sprite.name == "Fury50", "Elisa shows the official red fury meter");
        Capture(hud, "Elisa", 1920, 1080);
        if (OfficialHudValidation.MirrorOnly)
        {
            Capture(hud, "Elisa-1366x768", 1366, 768);
            Capture(hud, "Elisa-4x3", 1440, 1080);
            var elisaSprite = mirror.sprite;
            var mirrorPosition = mirror.rectTransform.anchoredPosition;
            var mirrorSize = mirror.rectTransform.sizeDelta;
            player.SetCharacterRole(A1PlayerCharacterRole.Ethan);
            yield return null;
            yield return null;
            Check(mirror.sprite.name == "MirrorEthan" && mirror.sprite != elisaSprite,
                "Switching to Ethan displays his distinct silhouette");
            Check(meter.sprite.name == "Stealth0", "Ethan retains his stealth meter");
            Capture(hud, "Ethan", 1920, 1080);
            Capture(hud, "Ethan-1366x768", 1366, 768);
            Capture(hud, "Ethan-4x3", 1440, 1080);
            player.SetCharacterRole(A1PlayerCharacterRole.Elisa);
            yield return null;
            yield return null;
            Check(mirror.sprite == elisaSprite, "Switching back to Elisa restores her silhouette");
            Check(mirror.rectTransform.anchoredPosition == mirrorPosition && mirror.rectTransform.sizeDelta == mirrorSize,
                "Switching characters preserves mirror position and size");
            Check(mirror.preserveAspect, "Mirror artwork preserves its aspect ratio");
            var ethanActor = new GameObject("Initial Ethan HUD Test");
            var ethanPlayer = ethanActor.AddComponent<A1PlayerController>();
            ethanPlayer.enabled = false;
            ethanPlayer.SetCharacterRole(A1PlayerCharacterRole.Ethan);
            var ethanHealth = ethanActor.AddComponent<A1PlayerHealth>();
            var initialMirror = ethanHealth.Hud.transform.Find("EspelhoDoPersonagem").GetComponent<Image>();
            Check(initialMirror.sprite.name == "MirrorEthan", "Starting as Ethan immediately loads his silhouette");
            Finish();
            yield break;
        }
        health.TakeDamage(1);
        Check(
            health.CurrentHealth == health.MaxHealth - 1 && bar.sprite.name == "Health75",
            "Damage updates real health and switches supplied sprite");
        Check(bar.material.GetFloat("_FlashAmount") == 1, "Sprite switches under the fully red flash");
        Color redPixel = Capture(hud, "Dano", 1920, 1080);
        Check(redPixel.r > .8f && redPixel.g < .4f && redPixel.b < .4f, "Rendered damage flash is red, preserving transparency");
        Time.timeScale = 0;
        yield return new WaitForSecondsRealtime(.3f);
        Check(bar.material.GetFloat("_FlashAmount") == 0, "Flash restores original art even when time is paused");
        Time.timeScale = 1;
        health.TakeDamage(.1f);
        health.TakeDamage(.1f);
        yield return new WaitForSecondsRealtime(.3f);
        Check(bar.material.GetFloat("_FlashAmount") == 0, "Repeated damage restarts and finishes the flash");
        player.SetCharacterRole(A1PlayerCharacterRole.Ethan);
        yield return null;
        yield return null;
        Check(
            hud.gameObject.activeInHierarchy && !fury.enabled && meter.sprite.name == "Stealth0",
            "Ethan retains life, uses blue-gray stealth, and cannot charge fury");
        Check(mirror.sprite.name == "MirrorEthan", "Switching to Ethan updates the mirror silhouette");
        Capture(hud, "Ethan", 1920, 1080);
        Capture(hud, "Ethan-1366x768", 1366, 768);
        Capture(hud, "Ethan-4x3", 1440, 1080);
        player.SetCharacterRole(A1PlayerCharacterRole.Elisa);
        yield return null;
        yield return null;
        Check(mirror.sprite.name == "MirrorElisa", "Switching back to Elisa restores her silhouette");
        player.SetCharacterRole(A1PlayerCharacterRole.Ethan);
        yield return null;
        yield return null;
        health.HandleSecurityDetection();
        Check(health.IsDead && health.CurrentHealth == 0 && bar.sprite.name == "Health0", "Guard capture immediately empties Ethan's health");
        yield return null;
        yield return null;
        Check(meter.sprite.name == "Stealth100", "Capture shows the full blue-gray detection meter");
        yield return new WaitForSecondsRealtime(.25f);
        Capture(hud, "Ethan-Capturado", 1920, 1080);
        yield return new WaitForSecondsRealtime(.3f);
        Check(GameObject.Find("TelaGameOver") != null, "Defeat follows the visible empty health bar");
        health.StopAllCoroutines();
        Finish();
    }

    private static void Check(bool pass, string message) => OfficialHudValidation.Check(pass, message);

    private static Color Capture(OfficialPlayerHud hud, string name, int width, int height)
    {
        var camera = new GameObject("HUD Capture Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.045f, .06f, .075f);
        camera.cullingMask = 1 << 5;
        var target = new RenderTexture(width, height, 24);
        camera.targetTexture = target;
        var canvas = hud.GetComponent<Canvas>();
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
        File.WriteAllBytes(OfficialHudValidation.Output + "/" + name + ".png", image.EncodeToPNG());
        Color pixel = image.GetPixel(width * 528 / 1920, height * (1080 - 78) / 1080);
        RenderTexture.active = previous;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = null;
        camera.targetTexture = null;
        DestroyImmediate(image);
        DestroyImmediate(target);
        DestroyImmediate(camera.gameObject);
        return pixel;
    }

    private void Finish()
    {
        finished = true;
        Time.timeScale = 1;
        File.AppendAllText(OfficialHudValidation.Output + "/report.txt", OfficialHudValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }
}
