#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class DialoguePresentationValidation
{
    const string Key = "BTM.DialoguePresentationReview";
    public const string Output = "Logs/DialoguePresentationReview";
    public static bool Failed;
    static readonly string[] Saves = { "BM.StoryScene", "BM.ActOneComplete", "BM.HasSave" };

    static DialoguePresentationValidation() => EditorApplication.playModeStateChanged += OnMode;

    public static void RunBatch()
    {
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Apresentação e falas do Ato 1\n");
        foreach (string save in Saves)
        {
            SessionState.SetBool(Key + save + "exists", PlayerPrefs.HasKey(save));
            if (save == "BM.StoryScene")
                SessionState.SetString(Key + save, PlayerPrefs.GetString(save));
            else
                SessionState.SetInt(Key + save, PlayerPrefs.GetInt(save));
        }
        PlayerPrefs.DeleteKey("BM.ActOneComplete");
        SessionState.SetBool(Key + "background", PlayerSettings.runInBackground);
        PlayerSettings.runInBackground = true;
        EditorSceneManager.OpenScene("Assets/Scenes/A1_Museu_Turno.unity");
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void OnMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            Failed = false;
            new GameObject("DialoguePresentationProbe").AddComponent<DialoguePresentationProbe>();
        }
        if (state != PlayModeStateChange.EnteredEditMode) return;
        foreach (string save in Saves)
        {
            if (!SessionState.GetBool(Key + save + "exists", false)) PlayerPrefs.DeleteKey(save);
            else if (save == "BM.StoryScene") PlayerPrefs.SetString(save, SessionState.GetString(Key + save, ""));
            else PlayerPrefs.SetInt(save, SessionState.GetInt(Key + save, 0));
        }
        PlayerPrefs.Save();
        PlayerSettings.runInBackground = SessionState.GetBool(Key + "background", false);
        SessionState.SetBool(Key, false);
        if (Application.isBatchMode)
            EditorApplication.Exit(File.ReadAllText(Output + "/report.txt").Contains("RESULT: PASS") ? 0 : 1);
    }

    public static void Check(bool pass, string detail)
    {
        Failed |= !pass;
        File.AppendAllText(Output + "/report.txt", (pass ? "PASS: " : "FAIL: ") + detail + "\n");
    }
}

public sealed class DialoguePresentationProbe : MonoBehaviour
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    readonly Vector2Int[] sizes = { new Vector2Int(1920, 1080), new Vector2Int(1366, 768), new Vector2Int(1440, 1080) };
    bool finished;
    float deadline;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 180;
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy() => Application.logMessageReceived -= OnLog;
    void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            Check(false, "Tempo limite");
            Finish();
        }
    }
    void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (stack != null && stack.Contains("UnityEditor.Search.SearchDatabase")) return;
        Check(false, message + "\n" + stack);
    }
    static void Check(bool pass, string detail) => DialoguePresentationValidation.Check(pass, detail);

    IEnumerator Start()
    {
        string[] scenes = { "A1_Museu_Turno", "A1_Museu_Infiltracao", "A1_Fabrica_Turno", "A1_Museu_Desfecho" };
        foreach (string scene in scenes)
        {
            Time.timeScale = 1;
            if (SceneManager.GetActiveScene().name != scene) SceneManager.LoadScene(scene);
            yield return new WaitForSecondsRealtime(2);
            for (int frame = 0; frame < 12; frame++)
                yield return null;
            var camera = Camera.main;
            foreach (var controller in FindObjectsByType<A1PlayerController>()) controller.enabled = false;
            foreach (var orbit in FindObjectsByType<A1CameraController>()) orbit.enabled = false;
            foreach (var orbit in FindObjectsByType<A1ThirdPersonCamera>()) orbit.enabled = false;
            foreach (var security in FindObjectsByType<A1SecurityCamera>()) security.enabled = false;
            var flow = A1Sequence.Active;
            var beats = (A1Sequence.Beat[])typeof(A1Sequence).GetField("beats", Private).GetValue(flow);
            var dialogue = flow.GetComponent<MuseumDialogueUI>();
            // Controla a revelação para que quadros lentos de captura não avancem a fala do teste.
            typeof(MuseumDialogueUI).GetField("charactersPerSecond", Private).SetValue(dialogue, 0f);
            var marker = FindAnyObjectByType<ObjectiveMarker>();
            if (marker != null)
            {
                var markerCanvas = (Canvas)typeof(ObjectiveMarker).GetField("markerCanvas", Private).GetValue(marker);
                Check(markerCanvas.transform.localScale.x <= .005f, scene + ": marcador discreto");
            }
            Capture(camera, scene + "-jogo", sizes[0], null);
            bool callback = false;
            Time.timeScale = .7f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            dialogue.Open("Corredor", new[] { "Mateus — Ethan, venha aqui.", "Ethan — O que houve?", "Passos no corredor." }, () => callback = true);
            var line = GameObject.Find("Fala").GetComponent<TMP_Text>();
            var speaker = GameObject.Find("Nome").GetComponent<TMP_Text>();
            Check(line.maxVisibleCharacters == 0 && speaker.text == "Mateus" && IsFramed(line),
                scene + ": começa a revelar a fala na caixa oficial com o nome separado");
            yield return new WaitForSecondsRealtime(.25f);
            yield return null;
            Check(MuseumDialogueUI.IsOpen && Time.timeScale == 0, scene + ": conversa pausa o jogo");
            if (marker != null)
                Check(!((Canvas)typeof(ObjectiveMarker).GetField("markerCanvas", Private).GetValue(marker)).enabled, scene + ": marcador oculto durante diálogo");
            dialogue.Advance();
            Check(line.maxVisibleCharacters >= line.textInfo.characterCount && line.text == "Ethan, venha aqui.", scene + ": primeiro avanço revela sem repetir nome");
            dialogue.Advance();
            Check(speaker.text == "Ethan" && line.text == "O que houve?", scene + ": nome acompanha a troca de personagem");
            dialogue.Advance();
            dialogue.Advance();
            Check(!speaker.gameObject.activeSelf && !IsFramed(line) && line.text == "Passos no corredor.",
                scene + ": a narração na mesma conversa passa a legenda");
            dialogue.Advance();
            dialogue.Advance();
            yield return new WaitForSecondsRealtime(.3f);
            Check(!MuseumDialogueUI.IsOpen && callback && Mathf.Approximately(Time.timeScale, .7f) && Cursor.visible && Cursor.lockState == CursorLockMode.None,
                scene + ": fim restaura tempo e cursor e chama continuação");
            Time.timeScale = 1;

            foreach (var beat in beats.Where(b => b.Lines.Length > 0))
            {
                typeof(A1Sequence).GetField("step", Private).SetValue(flow, Array.IndexOf(beats, beat));
                typeof(A1Sequence).GetField("busy", Private).SetValue(flow, false);
                flow.Activate(beat.Id);
                Check(MuseumDialogueUI.IsOpen, scene + "/" + beat.Id + ": abre pelo fluxo de história");
                yield return new WaitForSecondsRealtime(.25f);
                bool isInPerson = beat.Id is "colleague" or "cleaner" or "clock" or "textile" or "foreman"
                    or "line_entry" or "worker" or "metalworkers" or "aftermath" or "george";
                bool capture = beat.Id is "cleaner" or "hand_mirror" or "worker" or "factory_mirror";
                int previewLine = beat.Id == "hand_mirror" ? 5 : beat.Id == "factory_mirror" ? 2 : 0;
                foreach (var size in sizes)
                {
                    bool fits = true;
                    bool layoutMatches = true;
                    Capture(camera, null, size, () =>
                    {
                        for (int i = 0; i < beat.Lines.Length; i++)
                        {
                            typeof(MuseumDialogueUI).GetField("lineIndex", Private).SetValue(dialogue, i);
                            typeof(MuseumDialogueUI).GetMethod("BeginLine", Private).Invoke(dialogue, null);
                            line.maxVisibleCharacters = int.MaxValue;
                            line.ForceMeshUpdate();
                            if (speaker.gameObject.activeInHierarchy)
                                speaker.ForceMeshUpdate();
                            fits &= !line.isTextOverflowing && (!speaker.gameObject.activeSelf || !speaker.isTextOverflowing);
                            layoutMatches &= IsFramed(line) == (isInPerson && beat.Lines[i].Contains(" — "));
                        }
                    });
                    Check(fits, scene + "/" + beat.Id + ": todas as falas cabem em " + size);
                    Check(layoutMatches, scene + "/" + beat.Id + ": caixa e legendas nas falas corretas em " + size);
                }
                if (capture)
                {
                    typeof(MuseumDialogueUI).GetField("lineIndex", Private).SetValue(dialogue, previewLine);
                    typeof(MuseumDialogueUI).GetMethod("BeginLine", Private).Invoke(dialogue, null);
                    yield return new WaitForSecondsRealtime(.58f);
                    dialogue.Advance();
                    Capture(camera, beat.Id, sizes[0], null);
                }
                dialogue.enabled = false;
                Check(!MuseumDialogueUI.IsOpen && Time.timeScale == 1, scene + "/" + beat.Id + ": desativar restaura o jogo");
                dialogue.enabled = true;
            }
        }
        Finish();
    }

    static bool IsFramed(TMP_Text line) => line.transform.parent.name == "Moldura_Oficial";

    static void Capture(Camera camera, string name, Vector2Int size, Action checkLayout)
    {
        var target = new RenderTexture(size.x, size.y, 24);
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var canvases = FindObjectsByType<Canvas>().Where(c => c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
        camera.targetTexture = target;
        foreach (var canvas in canvases)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + .01f;
        }
        Canvas.ForceUpdateCanvases();
        camera.Render();
        checkLayout?.Invoke();
        if (name != null)
        {
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            image.Apply();
            File.WriteAllBytes(DialoguePresentationValidation.Output + "/" + name + ".png", image.EncodeToPNG());
            DestroyImmediate(image);
        }
        foreach (var canvas in canvases)
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
        }
        camera.targetTexture = previousTarget;
        RenderTexture.active = previousActive;
        DestroyImmediate(target);
    }

    void Finish()
    {
        finished = true;
        StopAllCoroutines();
        Time.timeScale = 1;
        File.AppendAllText(DialoguePresentationValidation.Output + "/report.txt", DialoguePresentationValidation.Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        EditorApplication.ExitPlaymode();
    }
}
#endif
