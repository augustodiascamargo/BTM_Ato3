using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ferramenta de migração: nunca salva alterações na cena de origem.
public static class Act2Preparation
{
    private const string Root = "Assets/BTMAct2";
    private const string ScenePath = Root + "/Scenes/Act2_MechanicsLab.unity";

    [MenuItem("Beyond The Mirror/Ato 2/Preparar laboratorio")]
    public static void Prepare()
    {
        if (File.Exists(ScenePath))
            throw new InvalidOperationException("A preparação já foi executada. A cena existente não será sobrescrita.");
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Salve as cenas e saia do Play Mode antes de preparar o Ato 2.");

        foreach (string directory in new[] { "Scenes", "Scripts/Player", "Scripts/Camera", "Scripts/Interaction",
            "Scripts/AI", "Scripts/UI", "Scripts/Missions", "Prefabs", "Materials", "Textures", "Models",
            "Audio", "UI", "Data", "Areas/Area01_CorredoresBiblioteca", "Areas/Area02_SetorIndustrial",
            "Areas/Area03_Metalurgia" })
            Directory.CreateDirectory(Root + "/" + directory);
        Directory.CreateDirectory("Documentation/Act2");
        AssetDatabase.Refresh();

        Scene source = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameObject player = source.GetRootGameObjects().Single(go => go.GetComponent<PlayerController>() != null);
        GameObject canvas = source.GetRootGameObjects().Single(go => go.GetComponent<JournalUI>() != null);
        GameObject events = source.GetRootGameObjects().Single(go => go.GetComponent<UnityEngine.EventSystems.EventSystem>() != null);
        Scene lab = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(lab);

        GameObject rig = new GameObject("Act2_PlayerRig");
        foreach (GameObject go in new[] { player, canvas, events })
        {
            SceneManager.MoveGameObjectToScene(go, lab);
            go.transform.SetParent(rig.transform, true);
        }
        // O spawner estava no próprio jogador e introduziria a pista do Ato 1.
        foreach (CollectibleDemoSpawner spawner in rig.GetComponentsInChildren<CollectibleDemoSpawner>(true))
            UnityEngine.Object.DestroyImmediate(spawner);
        EditorSceneManager.CloseScene(source, true);

        CharacterController controller = player.GetComponent<CharacterController>();
        player.transform.position = new Vector3(0f, controller.height * 0.5f - controller.center.y + 0.12f, -6f);
        player.transform.rotation = Quaternion.identity;
        CameraController camera = rig.GetComponentInChildren<CameraController>(true);
        camera.target = player.transform;
        camera.transform.SetPositionAndRotation(player.transform.position + new Vector3(0f, 2f, -5f), Quaternion.Euler(15f, 0f, 0f));
        JournalUI journal = canvas.GetComponent<JournalUI>();
        journal.titleText.text = "DOCUMENTO DE TESTE";
        journal.contentText.text = "";
        player.GetComponent<PlayerInteraction>().interactionUI.GetComponent<TMP_Text>().text = "";
        PrefabUtility.SaveAsPrefabAssetAndConnect(rig, Root + "/Prefabs/Act2_PlayerRig.prefab", InteractionMode.AutomatedAction);

        Material floor = Material("Lab_Floor", new Color(0.22f, 0.25f, 0.29f));
        Material wall = Material("Lab_Wall", new Color(0.42f, 0.47f, 0.53f));
        Material objectMaterial = Material("Lab_Interactive", new Color(0.72f, 0.48f, 0.18f));
        GameObject environment = new GameObject("Laboratorio_Provisorio_SemMapaNarrativo");
        Box("Piso", new Vector3(0f, -0.25f, 0f), new Vector3(24f, 0.5f, 24f), floor, environment.transform);
        Box("Limite_Norte", new Vector3(0f, 2f, 12f), new Vector3(24.5f, 4f, 0.5f), wall, environment.transform);
        Box("Limite_Sul", new Vector3(0f, 2f, -12f), new Vector3(24.5f, 4f, 0.5f), wall, environment.transform);
        Box("Limite_Leste", new Vector3(12f, 2f, 0f), new Vector3(0.5f, 4f, 24f), wall, environment.transform);
        Box("Limite_Oeste", new Vector3(-12f, 2f, 0f), new Vector3(0.5f, 4f, 24f), wall, environment.transform);
        Box("Obstaculo_Colisao", new Vector3(4f, 1f, 3f), new Vector3(3f, 2f, 2f), wall, environment.transform);

        GameObject throwable = Box("Objeto_Transportavel_Teste", new Vector3(-3f, 0.5f, -2f), Vector3.one * 0.8f, objectMaterial, environment.transform);
        throwable.tag = "Throwable";
        throwable.AddComponent<Rigidbody>();
        throwable.AddComponent<NoiseEmitter>();
        PrefabUtility.SaveAsPrefabAssetAndConnect(throwable, Root + "/Prefabs/Act2_TestThrowable.prefab", InteractionMode.AutomatedAction);

        Box("Suporte_Documento", new Vector3(3f, 0.6f, -2f), new Vector3(1.4f, 1.2f, 1f), wall, environment.transform);
        GameObject document = Box("Documento_Tecnico_SemConteudoNarrativo", new Vector3(3f, 1.25f, -2f), new Vector3(0.7f, 0.1f, 0.5f), objectMaterial, environment.transform);
        Interactable readable = document.AddComponent<Interactable>();
        readable.journalTitle = "TESTE DE INTERAÇÃO — ATO 2";
        readable.journalContent = "Este documento valida a leitura com E. Não é uma pista da história.\n\nAfaste-se para ocultar o aviso de interação. Use E novamente para fechar a leitura.";
        readable.promptOverride = "LER DOCUMENTO DE TESTE";
        PrefabUtility.SaveAsPrefabAssetAndConnect(document, Root + "/Prefabs/Act2_TestDocument.prefab", InteractionMode.AutomatedAction);

        Light light = new GameObject("Luz_Laboratorio").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.53f, 0.58f);
        RenderSettings.skybox = null;

        GameObject label = new GameObject("Instrucoes", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        label.transform.SetParent(canvas.transform, false);
        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -80f);
        rect.sizeDelta = new Vector2(-32f, 70f);
        TMP_Text text = label.GetComponent<TMP_Text>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 20f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 12f;
        text.fontSizeMax = 20f;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.text = "BEYOND THE MIRROR — ATO 2\nLaboratório provisório • WASD: mover • Shift: alternar corrida\nCtrl: agachar • E: interagir • Botão direito: carregar arremesso";

        EditorSceneManager.SaveScene(lab, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "Beyond The Mirror — Ato 2";
        AssetDatabase.SaveAssets();
        Validate();
        Debug.Log("ACT2_PREPARATION_OK");
    }

    [MenuItem("Beyond The Mirror/Ato 2/Validar laboratorio")]
    public static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Salve as cenas e saia do Play Mode antes de validar.");
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        Component[] components = roots.SelectMany(go => go.GetComponentsInChildren<Component>(true)).ToArray();
        if (components.Any(c => c == null)) throw new Exception("Componente ausente na cena do Ato 2.");
        if (components.Any(c => c is TownEnvironmentLoader || c is CollectibleDemoSpawner || c is GameFlowManager || c is EnemyKeyCarrier))
            throw new Exception("Componente narrativo antigo encontrado na cena do Ato 2.");
        PlayerController player = components.OfType<PlayerController>().Single();
        CameraController camera = components.OfType<CameraController>().Single();
        if (camera.target != player.transform || player.GetComponent<Animator>().runtimeAnimatorController == null ||
            player.GetComponent<PlayerInteraction>().interactionUI == null)
            throw new Exception("Referência técnica necessária ausente.");
        JournalUI journal = components.OfType<JournalUI>().Single();
        if (journal.journalPanel == null || journal.titleText == null || journal.contentText == null)
            throw new Exception("Referências de leitura ausentes.");
        string[] dependencies = AssetDatabase.GetDependencies(ScenePath, true);
        if (dependencies.Any(path => path.EndsWith(".unity") && path != ScenePath))
            throw new Exception("A cena depende de uma cena antiga.");
        if (EditorBuildSettings.scenes.Length != 1 || EditorBuildSettings.scenes[0].path != ScenePath)
            throw new Exception("Build ainda inclui outra cena.");
        File.WriteAllLines("Documentation/Act2/SceneDependencies.txt", dependencies);
        Debug.Log("ACT2_VALIDATION_OK: referências, componentes, dependências e lista de cenas verificados.");
    }

    private static Material Material(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new Exception("Shader URP Lit não encontrado.");
        Material material = new Material(shader) { name = name, color = color };
        AssetDatabase.CreateAsset(material, Root + "/Materials/" + name + ".mat");
        return material;
    }

    private static GameObject Box(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }
}
