#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class MirrorMenuFadeValidation
{
    private const string Key = "BTM.MenuFadeReview";
    public const string Output = "Logs/MirrorMenuFadeReview";
    private static double deadline;
    static MirrorMenuFadeValidation()
    {
        EditorApplication.playModeStateChanged += OnMode;
        EditorApplication.delayCall += RunRequestedReview;
        deadline = EditorApplication.timeSinceStartup + 20;
        EditorApplication.update += CheckTimeout;
    }

    private static void CheckTimeout()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.timeSinceStartup < deadline)
            return;
        File.AppendAllText(Output + "/report.txt", "INCOMPLETE: Game view did not render the required frames before the timeout.\n");
        SessionState.SetBool(Key, false);
        EditorApplication.ExitPlaymode();
    }

    private static void RunRequestedReview()
    {
        string request = Output + "/run.request";
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        File.Delete(request);
        Run();
    }

    [MenuItem("Beyond The Mirror/Validar entrada do menu (Play Mode) _F7")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("Salve as cenas antes de validar o fade.");
                return;
            }

        if (SceneManager.GetActiveScene().name != "MenuInicial")
        {
            Debug.LogWarning("Abra MenuInicial para validar a entrada.");
            return;
        }

        SessionState.SetBool(Key, true);
        deadline = EditorApplication.timeSinceStartup + 20;
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Menu fade: rendered-frame review\n");
        // End-of-frame capture needs an active Game view in the Editor.
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        EditorApplication.EnterPlaymode();
    }

    private static void OnMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false))
            return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            deadline = EditorApplication.timeSinceStartup + 20;
            new GameObject("MenuFadeReview").AddComponent<MirrorMenuFadeProbe>();
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            Debug.Log("Validação do fade concluída: " + Output + "/report.txt");
        }
    }
}

public sealed class MirrorMenuFadeProbe : MonoBehaviour
{
    private IEnumerator Start()
    {
        bool black = false, partial = false, complete = false;
        int frames = 0;
        float previous = 1f;
        bool monotonic = true;
        float started = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - started < 10f && !complete)
        {
            yield return new WaitForEndOfFrame();
            var fade = Object.FindAnyObjectByType<MirrorMenuFadeIn>();
            Image overlay = fade != null ? fade.GetComponent<Image>() : null;
            float alpha = overlay != null ? overlay.color.a : 0f;
            if (frames < 12 || frames % 15 == 0)
                File.AppendAllText(
                    MirrorMenuFadeValidation.Output + "/report.txt",
                    $"frame={frames} dt={Time.unscaledDeltaTime:F3} alpha={alpha:F3} rect={(overlay != null ? overlay.rectTransform.rect.ToString() : "removed")}\n");
            monotonic &= alpha <= previous + 0.001f;
            previous = alpha;
            if (!black && alpha >= 0.99f)
            {
                black = true;
                Capture("01-black");
            }

            if (!partial && alpha > 0.3f && alpha < 0.7f)
            {
                partial = true;
                Capture("02-revealing");
            }

            if (fade == null)
            {
                complete = true;
                Capture("03-visible");
                var controls = GameObject.Find("InterfaceEspelho").GetComponent<CanvasGroup>();
                complete &= controls != null && controls.interactable;
                break;
            }

            frames++;
        }

        bool transitionWorks = false;
        if (complete)
        {
            Transform menu = GameObject.Find("InterfaceEspelho").transform;
            Button newGame = menu.Find("MenuPrincipal/NovoJogo").GetComponent<Button>();
            bool savePreserved = ValidateContinueSave(menu.GetComponentInChildren<A1BotaoJogar>());
            bool blocksSubmit = !newGame.IsInteractable();

            // The new canvas needs a rendered frame before its graphics have raycast depth.
            yield return new WaitForEndOfFrame();
            EventSystem events = EventSystem.current;
            var pointer = new PointerEventData(events)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, newGame.transform.position)
            };
            var hits = new List<RaycastResult>();
            events.RaycastAll(pointer, hits);
            string firstHit = hits.Count > 0 ? hits[0].gameObject.name : "none";
            bool blocksPointer = firstHit == "Escurecimento";
            transitionWorks = blocksPointer && blocksSubmit && savePreserved;
            File.AppendAllText(MirrorMenuFadeValidation.Output + "/report.txt",
                $"transitionPointerHit={firstHit} transitionBlocksSubmit={blocksSubmit} continueSavePreserved={savePreserved}\n");
        }

        File.AppendAllText(
            MirrorMenuFadeValidation.Output + "/report.txt",
            $"black={black} intermediate={partial} finishedAndInteractive={complete} monotonic={monotonic}\n" +
            (black && partial && complete && monotonic && transitionWorks ? "PASS\n" : "FAIL\n"));
        EditorApplication.delayCall += () => EditorApplication.ExitPlaymode();
    }

    private static bool ValidateContinueSave(A1BotaoJogar actions)
    {
        const string sceneKey = "BM.StoryScene";
        const string completionKey = "BM.ActOneComplete";
        const string savedScene = "A1_Museu_Desfecho";
        string originalScene = PlayerPrefs.HasKey(sceneKey) ? PlayerPrefs.GetString(sceneKey) : null;
        int? originalCompletion = PlayerPrefs.HasKey(completionKey) ? PlayerPrefs.GetInt(completionKey) : null;
        int? originalSave = PlayerPrefs.HasKey(A1BotaoJogar.SaveKey) ? PlayerPrefs.GetInt(A1BotaoJogar.SaveKey) : null;
        try
        {
            PlayerPrefs.SetString(sceneKey, savedScene);
            PlayerPrefs.SetInt(completionKey, 1);
            PlayerPrefs.SetInt(A1BotaoJogar.SaveKey, 1);
            actions.Continuar();
            actions.Jogar();
            return StoryProgression.ActOneComplete && PlayerPrefs.GetString(sceneKey) == savedScene;
        }
        finally
        {
            if (originalScene != null) PlayerPrefs.SetString(sceneKey, originalScene);
            else PlayerPrefs.DeleteKey(sceneKey);
            if (originalCompletion.HasValue) PlayerPrefs.SetInt(completionKey, originalCompletion.Value);
            else PlayerPrefs.DeleteKey(completionKey);
            if (originalSave.HasValue) PlayerPrefs.SetInt(A1BotaoJogar.SaveKey, originalSave.Value);
            else PlayerPrefs.DeleteKey(A1BotaoJogar.SaveKey);
            PlayerPrefs.Save();
        }
    }

    private static void Capture(string name)
    {
        Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(MirrorMenuFadeValidation.Output + "/" + name + ".png", image.EncodeToPNG());
        Destroy(image);
    }
}
#endif
