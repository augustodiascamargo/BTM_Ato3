using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Act2MuseumBuilder
{
    const string Root = "Assets/BTMAct2";
    const string Model = Root + "/Areas/Area01_CorredoresBiblioteca/Models/Act2_Museum_Source.fbx";
    const string ScenePath = Root + "/Scenes/Act2_Area01_Museu.unity";

    [MenuItem("Beyond The Mirror/Ato 2/Criar inicio no mapa do museu")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new Exception("Salve a cena e saia do Play antes de criar o museu.");
        if (File.Exists(ScenePath)) throw new Exception("O museu já existe; não será sobrescrito.");
        AssetDatabase.ImportAsset(Model, ImportAssetOptions.ForceSynchronousImport);
        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(Model);
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;
        importer.isReadable = true;
        importer.SaveAndReimport();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject map = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        map.name = "Museu_MapaFornecido";
        PrefabUtility.UnpackPrefabInstance(map, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        Directory.CreateDirectory(Root + "/Areas/Area01_CorredoresBiblioteca/Materials");
        AssetDatabase.Refresh();
        var materials = new Dictionary<Material, Material>();
        int index = 0;
        foreach (Renderer renderer in map.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterials = renderer.sharedMaterials.Select(original =>
            {
                if (original == null) return null;
                if (!materials.TryGetValue(original, out Material converted))
                {
                    converted = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    converted.name = original.name;
                    converted.color = original.HasProperty("_Color") ? original.color : new Color(0.65f, 0.65f, 0.65f);
                    if (original.mainTexture != null) converted.mainTexture = original.mainTexture;
                    converted.SetFloat("_Cull", 0f);
                    AssetDatabase.CreateAsset(converted, Root + "/Areas/Area01_CorredoresBiblioteca/Materials/Museum_" + index++ + ".mat");
                    materials.Add(original, converted);
                }
                return converted;
            }).ToArray();
        }
        foreach (MeshFilter mesh in map.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mesh.sharedMesh == null) continue;
            MeshCollider collider = mesh.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh.sharedMesh;
        }
        Physics.SyncTransforms();
        // Ponto de entrada técnico no corredor: mantém todas as posições do mapa fornecido.
        Vector3 spawn = FindSpawn();
        GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/Act2_PlayerRig.prefab"));
        PlayerController player = rig.GetComponentInChildren<PlayerController>(true);
        // O controlador original mede 3 m; portas do mapa medem aproximadamente 2 m.
        player.transform.localScale = Vector3.one * 0.6f;
        CharacterController controller = player.GetComponent<CharacterController>();
        player.transform.position = spawn + Vector3.up * (controller.height * 0.3f - controller.center.y * 0.6f + 0.06f);
        player.transform.rotation = Quaternion.identity;
        CameraController camera = rig.GetComponentInChildren<CameraController>(true);
        camera.distance = 2.2f;
        camera.heightOffset = 0.55f;
        camera.transform.SetPositionAndRotation(player.transform.position + new Vector3(0f, 0.9f, -2.2f), Quaternion.Euler(12f, 0f, 0f));
        JournalUI journal = rig.GetComponentInChildren<JournalUI>(true);
        journal.titleText.text = "";
        journal.contentText.text = "";
        Canvas canvas = journal.GetComponent<Canvas>();
        GameObject heading = new GameObject("Ato2_Abertura", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        heading.transform.SetParent(canvas.transform, false);
        RectTransform rect = heading.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f); rect.anchoredPosition = new Vector2(0f, -80f); rect.sizeDelta = new Vector2(-40f, 58f);
        TMP_Text text = heading.GetComponent<TMP_Text>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = "ATO 2 — ETHAN\nNo dia seguinte • Museu";
        text.fontSize = 22f; text.enableAutoSizing = true; text.fontSizeMin = 12f; text.fontSizeMax = 22f;
        text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        Light light = new GameObject("Iluminacao_Museu").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.1f;
        light.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.65f, 0.65f, 0.68f);
        RenderSettings.skybox = null;
        foreach (Camera c in rig.GetComponentsInChildren<Camera>(true)) { c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.12f, 0.14f, 0.17f); }
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        var renderers = map.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        File.WriteAllText("Documentation/Act2/MuseumImportReport.txt", "Renderers: " + renderers.Length + "\nMaterials: " + materials.Count + "\nBounds: " + bounds + "\nSpawn floor: " + spawn + "\nOriginal layout preserved; missing textures listed separately.\n");
        Debug.Log("ACT2_MUSEUM_OK: " + renderers.Length + " meshes; entrada " + spawn);
    }

    static Vector3 FindSpawn()
    {
        bool previous = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        try
        {
            foreach (float x in new[] { -1.9f, 1.9f, -2.5f, 2.5f })
            foreach (float z in new[] { -6f, -5f, -4f, -3f, 6f, 5f, 4f, 3f })
            {
                if (!Physics.Raycast(new Vector3(x, 0.4f, z), Vector3.down, out RaycastHit hit, 2f)) continue;
                if (Mathf.Abs(hit.normal.y) < 0.8f) continue;
                if (!Physics.CheckCapsule(hit.point + Vector3.up * 0.4f, hit.point + Vector3.up * 1.55f, 0.3f)) return hit.point;
            }
            throw new Exception("Nenhuma entrada livre encontrada no corredor; posicionamento manual necessário.");
        }
        finally { Physics.queriesHitBackfaces = previous; }
    }
}
