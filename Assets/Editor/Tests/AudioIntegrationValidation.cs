using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class AudioIntegrationValidation
{
    private const string Key = "BTM.AudioValidation.";
    public const string Report = "Logs/AudioReview/report.txt";
    private static readonly string[] Prefs =
    {
        "BM.StoryScene",
        "BM.ActOneComplete",
        "BM.HasSave"
    };
    static AudioIntegrationValidation()
    {
        EditorApplication.playModeStateChanged += OnMode;
        EditorApplication.delayCall += RunRequestedReview;
    }

    // A one-shot local trigger lets a running Editor execute checks after script import.
    private static void RunRequestedReview()
    {
        const string request = "Logs/AudioReview/run.request";
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        File.Delete(request);
        Run();
    }

    [MenuItem("Beyond The Mirror/Validar integração de áudio (Play Mode)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        {
            Debug.LogWarning("Salve as cenas antes da validação de áudio.");
            return;
        }

        foreach (var pref in Prefs)
        {
            SessionState.SetBool(Key + pref + ".exists", PlayerPrefs.HasKey(pref));
            if (pref == "BM.StoryScene")
                SessionState.SetString(Key + pref, PlayerPrefs.GetString(pref));
            else
                SessionState.SetInt(Key + pref, PlayerPrefs.GetInt(pref));
        }

        Directory.CreateDirectory("Logs/AudioReview");
        File.WriteAllText(Report, "Audio integration — " + DateTime.Now.ToString("s") + "\n");
        SessionState.SetBool(Key + "running", true);
        SessionState.SetBool(Key + "failed", false);
        EditorApplication.EnterPlaymode();
    }

    public static void RunBatch()
    {
        SessionState.SetBool(Key + "batch", true);
        Run();
    }

    private static void OnMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key + "running", false))
            return;
        if (state == PlayModeStateChange.EnteredPlayMode)
            new GameObject("AudioValidationRunner").AddComponent<AudioValidationRunner>();
        if (state != PlayModeStateChange.EnteredEditMode)
            return;
        foreach (var pref in Prefs)
        {
            if (!SessionState.GetBool(Key + pref + ".exists", false))
                PlayerPrefs.DeleteKey(pref);
            else if (pref == "BM.StoryScene")
                PlayerPrefs.SetString(pref, SessionState.GetString(Key + pref, ""));
            else
                PlayerPrefs.SetInt(pref, SessionState.GetInt(Key + pref, 0));
        }

        PlayerPrefs.Save();
        SessionState.SetBool(Key + "running", false);
        bool failed = SessionState.GetBool(Key + "failed", false);
        File.AppendAllText(Report, failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        if (SessionState.GetBool(Key + "batch", false))
        {
            SessionState.SetBool(Key + "batch", false);
            EditorApplication.Exit(failed ? 1 : 0);
        }
    }

    public static void Check(bool pass, string message)
    {
        if (!pass)
            SessionState.SetBool(Key + "failed", true);
        File.AppendAllText(Report, (pass ? "PASS: " : "FAIL: ") + message + "\n");
    }
}

public sealed class AudioValidationRunner : MonoBehaviour
{
    private float deadline;
    private bool done;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        deadline = Time.realtimeSinceStartup + 110f;
        Application.logMessageReceived += OnLog;
    }

    private void OnDestroy() => Application.logMessageReceived -= OnLog;

    private void OnLog(string text, string trace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            AudioIntegrationValidation.Check(false, text + "\n" + trace);
    }

    private void Update()
    {
        if (!done && Time.realtimeSinceStartup > deadline)
        {
            AudioIntegrationValidation.Check(false, "Timeout");
            End();
        }
    }

    private static AudioSource Source(string name) => GameAudio.Instance.transform.Find(name).GetComponent<AudioSource>();

    private static void Check(bool value, string text) => AudioIntegrationValidation.Check(value, text);

    private IEnumerator Start()
    {
        yield return null;
        Check(GameAudio.Instance != null, "Persistent audio bus bootstrapped");
        foreach (var name in new[]
        {
            "FactoryAmbience",
            "CrowdMurmur",
            "MenuClick",
            "DialogueBlip",
            "MetalStep01",
            "MetalStep02",
            "MetalStep03",
            "MetalStep04",
            "ConcreteStep01",
            "ConcreteStep02",
            "ConcreteStep03",
            "ConcreteStep04"
        }

        )
        {
            var clip = Resources.Load<AudioClip>("Audio/" + name);
            Check(clip != null && clip.length > .02f && clip.channels == 1, "Imported mono audio: " + name);
        }

        SceneManager.LoadScene("MenuInicial");
        yield return new WaitForSecondsRealtime(1);
        var settings = GameObject.Find("AbrirConfiguracoes").GetComponent<Button>();
        settings.onClick.Invoke();
        Check(Source("Menu_Click").isPlaying, "Actual menu button plays supplied click");
        Check(!Source("Fabrica_Atmosfera").isPlaying && !Source("Conversas_A").isPlaying, "Menu has no environment loops");
        SceneManager.LoadScene("A1_Museu_Turno");
        yield return new WaitForSecondsRealtime(1.5f);
        Check(!Source("Fabrica_Atmosfera").isPlaying, "Museum has no factory ambience");
        Check(Source("Conversas_A").isPlaying && Source("Conversas_A").spatialBlend == 1f, "Museum has localized staff murmur");
        yield return CheckSteps("ConcreteStep");
        var dialogue = FindAnyObjectByType<MuseumDialogueUI>();
        if (dialogue == null)
            dialogue = new GameObject("AudioTestDialogue").AddComponent<MuseumDialogueUI>();
        dialogue.Open("ÁUDIO", new[] { "Uma frase longa para verificar a revelação progressiva do texto e o som dos caracteres." });
        bool heardBlip = false;
        for (int i = 0; i < 30; i++)
        {
            yield return new WaitForSecondsRealtime(.02f);
            heardBlip |= Source("Dialogo_Blip").isPlaying;
        }

        Check(heardBlip && Time.timeScale == 0, "Typewriter blips play while dialogue pauses gameplay");
        Check(Source("Conversas_A").volume < GameAudio.Instance.Mix.museumCrowd * .5f, "Murmur ducks under dialogue");
        dialogue.Advance();
        Check(!Source("Dialogo_Blip").isPlaying, "Reveal-all stops blip instead of playing a burst");
        yield return new WaitForSecondsRealtime(.2f);
        Check(!Source("Dialogo_Blip").isPlaying, "Completed text remains quiet");
        dialogue.Advance();
        yield return new WaitForSecondsRealtime(.4f);
        Check(!MuseumDialogueUI.IsOpen && Time.timeScale == 1f, "Closing dialogue restores play");
        SceneManager.LoadScene("A1_Museu_Infiltracao");
        yield return new WaitForSecondsRealtime(1);
        Check(!Source("Conversas_A").isPlaying && !Source("Conversas_B").isPlaying, "Infiltration has no phantom crowd");
        SceneManager.LoadScene("A1_Fabrica_Turno");
        yield return new WaitForSecondsRealtime(2);
        // Close the scripted intro before evaluating normal ambience and walking.
        for (int i = 0; i < 40 && MuseumDialogueUI.IsOpen; i++)
        {
            FindAnyObjectByType<MuseumDialogueUI>()?.Advance();
            yield return new WaitForSecondsRealtime(.22f);
        }

        yield return new WaitForSecondsRealtime(1);
        Check(Source("Fabrica_Atmosfera").isPlaying && Source("Fabrica_Atmosfera").loop, "Factory atmosphere loops");
        Check(Source("Fabrica_Atmosfera").volume > 0f && Source("Fabrica_Atmosfera").volume <= .15f, "Factory atmosphere stays quiet");
        Check(Source("Conversas_A").isPlaying && Source("Conversas_B").isPlaying, "Factory groups have local murmurs");
        yield return CheckSteps("MetalStep");
        SceneManager.LoadScene("A1_Fabrica_Turno");
        yield return new WaitForSecondsRealtime(1.5f);
        Check(FindObjectsByType<GameAudio>().Length == 1, "Restart does not duplicate bus or ambience");
        SceneManager.LoadScene("MenuInicial");
        yield return new WaitForSecondsRealtime(.5f);
        Check(
            !Source("Fabrica_Atmosfera").isPlaying && !Source("Conversas_A").isPlaying && !Source("Dialogo_Blip").isPlaying,
            "Returning to menu clears world audio and dialogue");
        Check(Mathf.Approximately(AudioListener.volume, PlayerPrefs.GetFloat("BM.Volume", .8f)), "Saved master volume respected");
        End();
    }

    private IEnumerator CheckSteps(string prefix)
    {
        var player = FindAnyObjectByType<A1PlayerController>();
        var steps = player.GetComponent<PlayerFootstepAudio>();
        Check(steps != null, "Player receives footstep component");
        player.enabled = false;
        var source = steps.GetComponent<AudioSource>();
        steps.TickMovement(3f, true, false, .3f);
        Check(source.isPlaying && source.clip.name.StartsWith(prefix), "Correct surface: " + prefix);
        float walkingVolume = source.volume;
        steps.TickMovement(0f, true, false, .1f);
        Check(!source.isPlaying, "Zero post-collision speed is silent (idle or wall)");
        steps.TickMovement(6f, false, false, .5f);
        Check(!source.isPlaying, "Airborne movement is silent");
        steps.TickMovement(1.5f, true, true, .4f);
        Check(source.isPlaying && source.volume < walkingVolume, "Crouching steps are quieter");
        steps.Halt();
        steps.TickMovement(6f, true, false, .2f);
        Check(source.isPlaying, "Running emits steps");
        steps.TickMovement(3f, true, false, 0f);
        Check(!source.isPlaying, "Paused movement is silent");
        player.enabled = true;
        yield return null;
    }

    private void End()
    {
        done = true;
        Time.timeScale = 1f;
        EditorApplication.ExitPlaymode();
    }
}
