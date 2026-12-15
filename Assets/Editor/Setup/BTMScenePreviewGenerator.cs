#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BTMScenePreviewGenerator
{
    [MenuItem("Beyond The Mirror/Preparar mapas iniciais do Ato 1")]
    public static void GenerateInitialMaps()
    {
        BuildDream();
        BuildMuseum();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Mapas de abertura preparados e salvos nas cenas A1_Sonho_Ethan e A1_Museu_Turno.");
    }

    private static void BuildDream()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/A1_Sonho_Ethan.unity", OpenSceneMode.Single);
        A1DreamSceneBootstrap bootstrap = Find<A1DreamSceneBootstrap>(scene);
        if (bootstrap == null)
        {
            Debug.LogError("A cena do sonho não contém A1DreamSceneBootstrap.");
            return;
        }

        bootstrap.BuildPreviewInEditor();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void BuildMuseum()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/A1_Museu_Turno.unity", OpenSceneMode.Single);
        A1MuseumSceneBootstrap bootstrap = Find<A1MuseumSceneBootstrap>(scene);
        if (bootstrap == null)
        {
            Debug.LogError("A cena do museu não contém A1MuseumSceneBootstrap.");
            return;
        }

        bootstrap.BuildPreviewInEditor();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static T Find<T>(Scene scene)
        where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T component = root.GetComponent<T>();
            if (component != null)
                return component;
        }

        return null;
    }
}
#endif
