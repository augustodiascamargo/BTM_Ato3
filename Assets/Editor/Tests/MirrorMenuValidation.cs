#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Batch visual regression: real TMP meshes, panel switching and mirror bounds.</summary>
public static class MirrorMenuValidation
{
    [MenuItem("Beyond The Mirror/Validar menu do espelho _F6")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("Salve as cenas antes de validar o menu.");
                return;
            }

        var sceneSetup = EditorSceneManager.GetSceneManagerSetup();
        const string output = "Logs/MirrorMenuReview";
        Directory.CreateDirectory(output);
        var report = new StringBuilder();
        bool hadSave = PlayerPrefs.HasKey(A1BotaoJogar.SaveKey);
        int saved = PlayerPrefs.GetInt(A1BotaoJogar.SaveKey);
        float volume = AudioListener.volume;
        int failures = 0;
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MenuInicial.unity");
            foreach (Camera existing in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                existing.enabled = false;
            Camera camera = new GameObject("MenuReviewCamera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100;
            camera.enabled = false;
            Canvas canvas = GameObject.Find("Canvas").GetComponent<Canvas>();
            var sizes = new[]
            {
                new Vector2Int(1920, 1080),
                new Vector2Int(1280, 720),
                new Vector2Int(1024, 768),
                new Vector2Int(2560, 1080),
                new Vector2Int(720, 1280)
            };
            for (int save = 0; save <= 1; save++)
            {
                PlayerPrefs.SetInt(A1BotaoJogar.SaveKey, save);
                Transform old = canvas.transform.Find("MenuGameficado");
                if (old != null)
                    UnityEngine.Object.DestroyImmediate(old.gameObject);
                typeof(A1MenuThemeDirector).GetMethod("BuildMenu", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                canvas.GetComponent<CanvasScaler>().enabled = false;
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                canvas.transform.localScale = Vector3.one;
                canvas.worldCamera = camera;
                RectTransform canvasRect = (RectTransform)canvas.transform;
                Transform root = canvas.transform.Find("MenuGameficado/Composicao/InterfaceEspelho");
                A1BotaoJogar actions = root.GetComponentInChildren<A1BotaoJogar>();
                foreach (Vector2Int size in sizes)
                {
                    canvasRect.sizeDelta = size;
                    camera.orthographicSize = size.y * 0.5f;
                    camera.aspect = (float)size.x / size.y;
                    canvas.GetComponentInChildren<MirrorMenuLayout>().Refresh();
                    foreach (string panel in new[]
                    {
                        "MenuPrincipal",
                        "Configuracoes",
                        "Creditos"
                    }

                    )
                    {
                        if (panel == "Configuracoes")
                            actions.AbrirConfiguracoes();
                        else if (panel == "Creditos")
                            actions.AbrirCreditos();
                        else
                            actions.FecharConfiguracoes();
                        Canvas.ForceUpdateCanvases();
                        string context = size.x + "x" + size.y + " save=" + save + " " + panel;
                        foreach (string other in new[]
                        {
                            "MenuPrincipal",
                            "Configuracoes",
                            "Creditos"
                        }

                        )
                            Check(root.Find(other).gameObject.activeSelf == (other == panel), context + " exclusive " + other, report, ref failures);
                        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>())
                        {
                            text.ForceMeshUpdate();
                            Check(
                                !text.isTextOverflowing && !text.isTextTruncated && text.textInfo.lineCount == 1,
                                context + " complete single line: " + text.text,
                                report,
                                ref failures);
                            Vector3[] corners = new Vector3[4];
                            text.rectTransform.GetWorldCorners(corners);
                            foreach (Vector3 corner in corners)
                            {
                                Vector3 p = root.InverseTransformPoint(corner);
                                Check(p.x * p.x / (265f * 265f) + p.y * p.y / (405f * 405f) <= 1, context + " glass bounds: " + text.name, report, ref failures);
                                Vector3 pixel = camera.WorldToViewportPoint(corner);
                                Check(pixel.x >= 0 && pixel.x <= 1 && pixel.y >= 0 && pixel.y <= 1, context + " viewport bounds: " + text.name, report, ref failures);
                            }
                        }

                        // Capture every aspect ratio; saved-game state also exercises the extra row.
                        RenderTexture target = new RenderTexture(size.x, size.y, 24);
                        camera.targetTexture = target;
                        camera.Render();
                        RenderTexture previous = RenderTexture.active;
                        RenderTexture.active = target;
                        Texture2D image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                        image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                        image.Apply();
                        File.WriteAllBytes(output + "/" + panel + "-" + size.x + "x" + size.y + "-save" + save + ".png", image.EncodeToPNG());
                        RenderTexture.active = previous;
                        camera.targetTexture = null;
                        UnityEngine.Object.DestroyImmediate(image);
                        target.Release();
                        UnityEngine.Object.DestroyImmediate(target);
                    }
                }
            }
        }
        catch (Exception exception)
        {
            failures++;
            report.AppendLine(exception.ToString());
        }
        finally
        {
            if (hadSave)
                PlayerPrefs.SetInt(A1BotaoJogar.SaveKey, saved);
            else
                PlayerPrefs.DeleteKey(A1BotaoJogar.SaveKey);
            AudioListener.volume = volume;
            report.AppendLine("FAILURES: " + failures);
            File.WriteAllText(output + "/report.txt", report.ToString());
            if (!Application.isBatchMode)
                EditorSceneManager.RestoreSceneManagerSetup(sceneSetup);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        else
            Debug.Log("Menu do espelho: " + failures + " falhas. Capturas em " + output);
    }

    private static void Check(bool condition, string message, StringBuilder report, ref int failures)
    {
        if (!condition)
        {
            failures++;
            report.AppendLine("FAIL: " + message);
        }
        else if (message.Contains("complete single line"))
            report.AppendLine("PASS: " + message);
    }
}
#endif
