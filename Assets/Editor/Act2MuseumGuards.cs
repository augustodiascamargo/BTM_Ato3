using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

public static class Act2MuseumGuards
{
    [MenuItem("Beyond The Mirror/Ato 3/Usar modelo humano vermelho nos guardas")]
    public static void ApplyRedHumanGuardModel()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.Exception("Saia do Play antes de atualizar os modelos dos guardas.");

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Act2_Area01_Museu")
            throw new System.Exception("Abra a cena Act2_Area01_Museu antes de aplicar os modelos.");

        const string modelPath = "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Melee Animations/Prefabs/Characters/HumanM_Dummy_Red.prefab";
        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (modelPrefab == null)
            throw new System.Exception("Não encontrei o prefab HumanM_Dummy_Red.");

        Transform group = GameObject.Find("Guardas_Iniciais_Ato2")?.transform;
        if (group == null)
            throw new System.Exception("Não encontrei Guardas_Iniciais_Ato2 na cena aberta.");

        Transform[] guards = group.GetComponentsInChildren<Transform>(true)
            .Where(t => t != group && t.name.StartsWith("Guarda_"))
            .ToArray();
        if (guards.Length == 0)
            throw new System.Exception("Não encontrei guardas para atualizar.");

        foreach (Transform guard in guards)
            ReplaceGuardVisual(guard.gameObject, modelPrefab);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.Exception("O modelo foi aplicado, mas não consegui salvar a cena do museu.");
        AssetDatabase.SaveAssets();
        Debug.Log("ACT2_SCENE_SAVE_PATH: " + scene.path + "; objetos na cena: " + scene.rootCount + ".");
        Debug.Log("ACT2_RED_GUARDS_OK: modelo humano vermelho aplicado a " + guards.Length + " guardas; filhos visuais: " + guards[0].childCount + ".");
    }

    static void ReplaceGuardVisual(GameObject guard, GameObject modelPrefab)
    {
        MeshRenderer placeholder = guard.GetComponent<MeshRenderer>();
        if (placeholder != null) placeholder.enabled = false;

        for (int i = guard.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(guard.transform.GetChild(i).gameObject);

        GameObject visual = Object.Instantiate(modelPrefab);
        visual.name = "Modelo_Humano_Vermelho";
        visual.transform.SetParent(guard.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
        EditorUtility.SetDirty(guard);
    }

    [MenuItem("Beyond The Mirror/Ato 2/Adicionar guardas iniciais")]
    public static void AddGuards()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new System.Exception("Salve a cena e saia do Play antes de adicionar os guardas.");
        Scene scene = EditorSceneManager.OpenScene("Assets/BTMAct2/Scenes/Act2_Area01_Museu.unity", OpenSceneMode.Single);
        Transform existingGroup = GameObject.Find("Guardas_Iniciais_Ato2")?.transform;
        if (existingGroup != null)
        {
            for (int i = existingGroup.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(existingGroup.GetChild(i).gameObject);
        }
        Transform group = existingGroup != null ? existingGroup : new GameObject("Guardas_Iniciais_Ato2").transform;
        Scene source = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Additive);
        GameObject template = source.GetRootGameObjects().First(go => go.GetComponent<EnemyAI>() != null);
        AddGuard(scene, group, template, "Guarda_Corredor_3", new Vector3(-1.9f, 0.5f, -2f), 180f,
            "Bom dia, Ethan. O museu reabriu, mas a equipe continua atenta depois do roubo.");
        AddGuard(scene, group, template, "Guarda_Sala_das_Revoltas", new Vector3(3f, 0.5f, 4f), 270f,
            "A sala está aberta ao público. Evite tocar nos objetos em exposição.");
        AddGuard(scene, group, template, "Guarda_Area_de_Seguranca", new Vector3(-6f, 0.5f, 8f), 0f,
            "A área de segurança é restrita. Funcionários devem aguardar autorização.");
        EditorSceneManager.CloseScene(source, true);
        NavMeshSurface surface = Object.FindObjectOfType<NavMeshSurface>();
        if (surface == null) surface = new GameObject("NavMesh_Museu").AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.BuildNavMesh();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ACT2_GUARDS_OK: três guardas com modelo original, visão e patrulha passiva, sem combate.");
    }

    static void AddGuard(Scene destination, Transform parent, GameObject template, string name, Vector3 position, float yaw, string line)
    {
        GameObject guard = Object.Instantiate(template);
        SceneManager.MoveGameObjectToScene(guard, destination);
        guard.name = name;
        guard.transform.SetParent(parent);
        guard.transform.localPosition = position;
        guard.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        foreach (Component component in guard.GetComponents<Component>())
            if (component is EnemyAI || component is EnemyHealth || component is EnemyHearing || component is EnemyKeyCarrier)
                Object.DestroyImmediate(component);
        UnityEngine.AI.NavMeshAgent agent = guard.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.speed = 1.35f;
        Interactable interactable = guard.AddComponent<Interactable>();
        interactable.promptOverride = "FALAR COM " + name.Replace('_', ' ').ToUpperInvariant();
        MuseumGuard conversation = guard.AddComponent<MuseumGuard>();
        SerializedObject serialized = new SerializedObject(conversation);
        serialized.FindProperty("guardName").stringValue = name.Replace('_', ' ');
        serialized.FindProperty("firstLine").stringValue = line;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Transform[] route = new Transform[2];
        for (int i = 0; i < route.Length; i++)
        {
            GameObject point = new GameObject(name + "_Rota_" + (i + 1));
            point.transform.SetParent(parent, true);
            point.transform.localPosition = position + new Vector3(i == 0 ? -1.2f : 1.2f, 0f, 0f);
            route[i] = point.transform;
        }
        MuseumPassiveGuard passive = guard.AddComponent<MuseumPassiveGuard>();
        SerializedObject patrol = new SerializedObject(passive);
        SerializedProperty points = patrol.FindProperty("route");
        points.arraySize = route.Length;
        for (int i = 0; i < route.Length; i++) points.GetArrayElementAtIndex(i).objectReferenceValue = route[i];
        patrol.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(guard, "Assets/BTMAct2/Prefabs/" + name + ".prefab");
    }
}
