#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>F8: repeatable Play Mode visual smoke test, restoring the scene and campaign checkpoint.</summary>
[InitializeOnLoad]
public static class VisualPolishValidation
{
    private const string Key = "BTM.VisualReview.";
    private const string Output = "Logs/VisualReview";
    private static readonly string[] Scenes =
    {
        "A1_Museu_Turno",
        "A1_Museu_Infiltracao",
        "A1_Sonho_Ethan",
        "A1_Fabrica_Turno"
    };
    private static int index, phase;
    private static double next;
    private static MuseumDialogueUI dialogue;
    private static bool callback;
    private static bool failed;
    private static readonly System.Collections.Generic.HashSet<string> loggedErrors = new System.Collections.Generic.HashSet<string>();
    static VisualPolishValidation()
    {
        EditorApplication.playModeStateChanged += OnMode;
        EditorApplication.update += Tick;
    }

    [MenuItem("Beyond The Mirror/Validar polimento visual (Play Mode) _F8")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Key + "Running", false))
            return;
        // Never discard unsaved edits in the user's scene.
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        {
            Debug.LogWarning("Salve as cenas antes de executar a validação visual.");
            return;
        }

        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Visual review — " + DateTime.Now.ToString("s") + "\n");
        SessionState.SetString(Key + "Scene", SceneManager.GetActiveScene().path);
        SessionState.SetBool(Key + "HadSave", PlayerPrefs.HasKey("BM.StoryScene"));
        SessionState.SetString(Key + "Save", PlayerPrefs.GetString("BM.StoryScene"));
        SessionState.SetBool(Key + "Running", true);
        EditorApplication.EnterPlaymode();
    }

    private static void OnMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key + "Running", false))
            return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            index = 0;
            phase = 0;
            failed = false;
            loggedErrors.Clear();
            Application.logMessageReceived += OnLog;
            next = EditorApplication.timeSinceStartup + 1;
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            if (SessionState.GetBool(Key + "HadSave", false))
                PlayerPrefs.SetString("BM.StoryScene", SessionState.GetString(Key + "Save", ""));
            else
                PlayerPrefs.DeleteKey("BM.StoryScene");
            PlayerPrefs.Save();
            SessionState.SetBool(Key + "Running", false);
            Debug.Log("Validação visual encerrada. Capturas e relatório em " + Output);
        }
    }

    private static void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert)
            return;
        failed = true;
        if (!loggedErrors.Add(message))
            return;
        File.AppendAllText(Output + "/report.txt", "ERROR: " + message + "\n" + stack + "\n");
    }

    private static void Check(bool condition, string message)
    {
        File.AppendAllText(Output + "/report.txt", (condition ? "PASS: " : "FAIL: ") + message + "\n");
        if (!condition)
            failed = true;
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Key + "Running", false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < next)
            return;
        try
        {
            switch (phase)
            {
                case 0:
                    Time.timeScale = 1;
                    SceneManager.LoadScene(Scenes[index]);
                    phase = 1;
                    next = EditorApplication.timeSinceStartup + 3;
                    break;
                case 1:
                    foreach (var cutscene in UnityEngine.Object.FindObjectsByType<OpeningDreamCutscene>())
                    {
                        cutscene.StopAllCoroutines();
                        cutscene.enabled = false;
                    }

                    foreach (var security in UnityEngine.Object.FindObjectsByType<A1SecurityCamera>())
                        security.enabled = false;
                    foreach (var player in UnityEngine.Object.FindObjectsByType<A1PlayerController>())
                        player.enabled = false;
                    var camera = Camera.main;
                    Check(camera != null, Scenes[index] + " has camera");
                    if (camera == null)
                    {
                        End();
                        return;
                    }

                    File.AppendAllText(Output + "/report.txt", "Initial camera: " + camera.transform.position + " rotation " + camera.transform.eulerAngles + "\n");
                    var playerObject = GameObject.FindWithTag("Player");
                    if (playerObject != null)
                        File.AppendAllText(Output + "/report.txt", "Initial player: " + playerObject.transform.position + "\n");
                    var orbit = camera.GetComponent<A1CameraController>();
                    if (index == 0 && orbit != null)
                        CheckCameraCollision(orbit);
                    if (orbit != null)
                        orbit.enabled = false;
                    var otherOrbit = camera.GetComponent<A1ThirdPersonCamera>();
                    if (otherOrbit != null)
                        otherOrbit.enabled = false;
                    if (index == 2 && GameObject.Find("Canvas_Cutscene") != null)
                        GameObject.Find("Canvas_Cutscene").SetActive(false);
                    if (index == 3)
                    {
                        var intro = UnityEngine.Object.FindAnyObjectByType<MuseumDialogueUI>();
                        if (intro != null)
                            for (int line = 0; line < 8; line++)
                                intro.Advance();
                    }

                    Vector3 position = index < 2 ? new Vector3(0, 3.1f, -18.4f) : index == 2 ? new Vector3(0, 3.2f, -8.5f) : new Vector3(21, 5, -22);
                    Vector3 focus = index < 2 ? new Vector3(0, 1.9f, 5) : index == 2 ? new Vector3(0, 2, 9) : new Vector3(-12, 1, 13);
                    camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    Check(UnityEngine.Object.FindObjectsByType<EnvironmentDetailPass>().Length == 1, Scenes[index] + " owns one detail pass");
                    Check(UnityEngine.Object.FindObjectsByType<SceneVisualPolish>().Length == 1, Scenes[index] + " owns one grading profile");
                    Check(
                        UnityEngine.Object.FindObjectsByType<Light>().Any(l => l.type == LightType.Spot && l.shadows == LightShadows.Soft),
                        Scenes[index] + " has shadowed interior lights");
                    DumpScene();
                    foreach (var sign in UnityEngine.Object.FindObjectsByType<TextMeshPro>())
                    {
                        if (sign.GetComponentInParent<A1EnemyAlert>() != null || sign.text == "!")
                            continue;
                        sign.ForceMeshUpdate();
                        Check(
                            sign.enableAutoSizing && !sign.isTextOverflowing && !sign.isTextTruncated,
                            Scenes[index] + " sign fits: " + sign.text.Replace('\n', ' '));
                    }

                    if (A1JournalUI.Instance != null)
                        Check(
                            A1JournalUI.Instance.journalPanel != null && !A1JournalUI.Instance.journalPanel.activeSelf,
                            Scenes[index] + " journal exists and starts closed");
                    phase = 2;
                    next = EditorApplication.timeSinceStartup + 3;
                    break;
                case 2:
                    ScreenCapture.CaptureScreenshot(Output + "/" + Scenes[index] + ".png");
                    if (index == 0)
                    {
                        phase = 9;
                        next = EditorApplication.timeSinceStartup + .5;
                    }
                    else
                    {
                        phase = 8;
                        next = EditorApplication.timeSinceStartup + 1;
                    }

                    break;
                case 9:
                    dialogue = UnityEngine.Object.FindAnyObjectByType<MuseumDialogueUI>();
                    callback = false;
                    dialogue.Open(
                        "MATEUS • SEGURANÇA",
                        new[] { "Você chegou na hora, Ethan. Arrombaram uma vitrine durante a madrugada. A direção pediu que a equipe confira a galeria antes de abrir o museu.", "O registro está na recepção. Depois, veja o espelho da Sala das Revoltas." },
                        () => callback = true);
                    Check(MuseumDialogueUI.IsOpen && Time.timeScale == 0, "Dialogue pauses gameplay");
                    phase = 3;
                    next = EditorApplication.timeSinceStartup + .5;
                    break;
                case 3:
                    dialogue.Advance();
                    var text = GameObject.Find("Fala").GetComponent<TMP_Text>();
                    Check(text.maxVisibleCharacters >= text.textInfo.characterCount, "First advance reveals entire line");
                    phase = 4;
                    next = EditorApplication.timeSinceStartup + 1;
                    break;
                case 4:
                    ScreenCapture.CaptureScreenshot(Output + "/Dialogue.png");
                    Check(!GameObject.Find("Fala").GetComponent<TMP_Text>().isTextOverflowing, "Dialogue fits panel");
                    phase = 10;
                    next = EditorApplication.timeSinceStartup + .5;
                    break;
                case 10:
                    dialogue.Advance();
                    phase = 5;
                    next = EditorApplication.timeSinceStartup + .3;
                    break;
                case 5:
                    dialogue.Advance();
                    dialogue.Advance();
                    phase = 6;
                    next = EditorApplication.timeSinceStartup + .5;
                    break;
                case 6:
                    Check(!MuseumDialogueUI.IsOpen && Mathf.Approximately(Time.timeScale, 1) && callback, "Close restores time and invokes callback");
                    dialogue.Open("TESTE", new[] { "Fechamento durante desativação." });
                    dialogue.enabled = false;
                    Check(!MuseumDialogueUI.IsOpen && Mathf.Approximately(Time.timeScale, 1), "Disable restores paused state");
                    A1JournalUI.Instance.OpenJournal("REGISTRO", "Uma anotação preservada no diário.");
                    phase = 13;
                    next = EditorApplication.timeSinceStartup + .5;
                    break;
                case 13:
                    Check(
                        A1JournalUI.Instance.IsReading && A1JournalUI.Instance.journalPanel.activeSelf && Time.timeScale == 0,
                        "Journal opens on interaction and pauses gameplay");
                    A1JournalUI.Instance.CloseJournal();
                    phase = 14;
                    next = EditorApplication.timeSinceStartup + .5;
                    break;
                case 14:
                    Check(
                        !A1JournalUI.Instance.IsReading && !A1JournalUI.Instance.journalPanel.activeSelf && Mathf.Approximately(Time.timeScale, 1),
                        "Journal closes and restores gameplay");
                    phase = 8;
                    next = EditorApplication.timeSinceStartup + .5;
                    break;
                case 8:
                    var signs = UnityEngine.Object.FindObjectsByType<TextMeshPro>().Where(t => t.enableAutoSizing).OrderBy(t => t.text).ToArray();
                    reviewSigns = signs;
                    reviewSignIndex = 0;
                    phase = 11;
                    next = EditorApplication.timeSinceStartup + .2;
                    break;
                case 11:
                    if (reviewSignIndex < reviewSigns.Length)
                    {
                        var sign = reviewSigns[reviewSignIndex];
                        var signCamera = Camera.main;
                        float distance = Mathf.Max(.6f, sign.rectTransform.rect.width * sign.transform.lossyScale.x * .9f);
                        signCamera.transform.SetPositionAndRotation(sign.transform.position - sign.transform.forward * distance, sign.transform.rotation);
                        phase = 12;
                        next = EditorApplication.timeSinceStartup + .4;
                        break;
                    }

                    index++;
                    if (index >= Scenes.Length)
                        End();
                    else
                    {
                        phase = 0;
                        next = EditorApplication.timeSinceStartup + .2;
                    }

                    break;
                case 12:
                    ScreenCapture.CaptureScreenshot(Output + "/" + Scenes[index] + "_Sign_" + reviewSignIndex + ".png");
                    reviewSignIndex++;
                    phase = 11;
                    next = EditorApplication.timeSinceStartup + .4;
                    break;
            }
        }
        catch (Exception exception)
        {
            failed = true;
            File.AppendAllText(Output + "/report.txt", exception + "\n");
            End();
        }
    }

    private static TextMeshPro[] reviewSigns;
    private static int reviewSignIndex;

    private static void CheckCameraCollision(A1CameraController orbit)
    {
        if (orbit.target == null)
        {
            Check(false, "Orbit target configured");
            return;
        }

        orbit.transform.rotation = Quaternion.Euler(12, 0, 0);
        orbit.SyncOrbitToCurrentTransform();
        Vector3 pivot = orbit.target.position + Vector3.up * orbit.heightOffset;
        var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obstacle.name = "Temporary_Camera_Test";
        obstacle.transform.position = pivot - orbit.transform.forward * 2f;
        obstacle.transform.localScale = new Vector3(4, 4, .3f);
        Physics.SyncTransforms();
        orbit.SendMessage("LateUpdate");
        Check(Vector3.Distance(pivot, orbit.transform.position) < 2f, "Camera retracts before wall");
        UnityEngine.Object.DestroyImmediate(obstacle);
    }

    private static void DumpScene()
    {
        var report = new StringBuilder("\n" + Scenes[index] + "\n");
        report.AppendLine("Camera " + Camera.main.transform.position + " / " + Camera.main.transform.eulerAngles);
        report.AppendLine("Fog " + RenderSettings.fogColor + " density " + RenderSettings.fogDensity);
        foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>().Where(r => r.name == "Piso_Geral" || r.name == "Parede_Norte" || r.name == "Teto_Galeria"))
            report.AppendLine(renderer.name + " " + renderer.bounds + " material=" + renderer.sharedMaterial.name + " color=" + renderer.sharedMaterial.color + " shader=" + renderer.sharedMaterial.shader.name);
        File.AppendAllText(Output + "/report.txt", report.ToString());
    }

    private static void End()
    {
        File.AppendAllText(Output + "/report.txt", failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        Application.logMessageReceived -= OnLog;
        Time.timeScale = 1;
        phase = -1;
        EditorApplication.ExitPlaymode();
    }
}
#endif
