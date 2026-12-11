#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class ReformulatedMuseumPreparation
{
    const string PrefabPath = "Assets/Resources/OfficialMuseum/MuseuJogavel.prefab";
    const string Output = "Logs/ReformulatedMuseum";
    public const string ModelPath = MuseumDeliveryAssembly.Folder + "/Part1Reformulado.fbx";

    [MenuItem("Beyond The Mirror/Museu oficial/Preparar mapa reformulado")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Salve as cenas e saia do Play antes de preparar o museu.");

        var delivery = JsonUtility.FromJson<MuseumDeliveryAssembly.Delivery>(
            File.ReadAllText(MuseumDeliveryAssembly.Folder + "/reformulado.json"));
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (!asset) throw new FileNotFoundException("FBX do museu reformulado ausente.", ModelPath);

        Directory.CreateDirectory(Output);
        string backup = Output + "/MuseuJogavel-anterior.prefab";
        if (!File.Exists(backup)) File.Copy(PrefabPath, backup);
        var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var layout = prefab.GetComponent<OfficialMuseumLayout>();
            var holder = prefab.transform.Find("Museu_Oficial_FBX");
            var services = prefab.transform.Find(A1MuseumServiceRooms.RootName);
            var bathroom = services.Find(A1MuseumServiceRooms.BathroomName);
            Remove(holder, "Part1");
            Remove(holder, "Part1Reformulado");
            Remove(services, "Parede_Seguranca_Com_Vao");
            Remove(bathroom, "Parede_Vao_Banheiro");
            Remove(services, "Parede_Ajustada_42");
            Remove(services, "Parede_Ajustada_51");

            var model = Object.Instantiate(asset, holder);
            model.name = "Part1Reformulado";
            // Align the unchanged surveillance camera mounts and display-case row to gameplay coordinates.
            model.transform.SetLocalPositionAndRotation(new Vector3(.607f, .614f, -30.029f), Quaternion.Euler(0, -90, 0));
            model.transform.localScale = Vector3.one * OfficialMuseumLayout.Scale;
            holder.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            holder.localScale = Vector3.one;
            MuseumDeliveryAssembly.ApplyMaterials(model, delivery.parts.Single());

            var bathroomSection = model.transform.Find("group2");
            var bathroomWall = bathroomSection.Find("wall_module_13").GetComponent<MeshRenderer>();
            var securityWall = model.transform.Find("wall_module_04").GetComponent<MeshRenderer>();
            ReplaceWall(bathroomWall, bathroom, bathroom.Find("Porta_Banheiro"), "Parede_Vao_Banheiro", 2.33f);
            ReplaceWall(securityWall, services, services.Find("Porta_Seguranca"), "Parede_Seguranca_Com_Vao", 2.35f);
            MountSign(bathroom.Find("Placa_Sanitario"), bathroomWall.bounds, Vector3.left, .017f);
            MountSign(services.Find("Placa_SEGURANÇA"), securityWall.bounds, Vector3.back, .043f);
            TrimIntersectingWall(layout, services, 42, 2, -2.25f, false);
            TrimIntersectingWall(layout, services, 51, 0, -5.79f, true);
            foreach (Transform piece in bathroomSection)
                if (piece != bathroomWall.transform) piece.gameObject.SetActive(false);
            model.transform.Find("group1/PRIMEIRA_PARTE_AAAAAA:02").gameObject.SetActive(false);

            layout.FindReformulatedPiece("pasted__Camera1").position += Vector3.up * A1MuseumServiceRooms.HallCameraLift;
            ConfigureCollisions(model.transform, layout.OriginalNecklace);
            ReformulatedMuseumDoors.Mount(layout, services);
            if (!PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath))
                throw new IOException("Não foi possível salvar o mapa reformulado.");
            AssetDatabase.SaveAssets();
            File.WriteAllText(Output + "/preparation.txt", "PASS: FBX reformulado no prefab usado pelas três cenas.\n");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }

    static void MountSign(Transform sign, Bounds wall, Vector3 outward, float clearance)
    {
        float front = Mathf.Abs(Vector3.Dot(wall.extents, outward));
        float offset = Vector3.Dot(sign.position - wall.center, outward);
        sign.position += outward * (front + clearance - offset);
    }

    static void TrimIntersectingWall(OfficialMuseumLayout layout, Transform parent, int module, int axis, float plane, bool above)
    {
        var original = layout.FindReformulatedPiece("wall_module_" + module).GetComponent<MeshFilter>();
        string name = "Parede_Ajustada_" + module;
        var mesh = A1MuseumServiceRooms.TrimWall(original, parent, name, axis, plane, above);
        string path = MuseumDeliveryAssembly.Folder + "/Geometry/" + name + ".asset";
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            saved = mesh;
        }
        else
        {
            EditorUtility.CopySerialized(mesh, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(mesh);
        }

        var wall = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        wall.transform.SetParent(parent, false);
        MeshRenderer previous = original.GetComponent<MeshRenderer>();
        wall.GetComponent<MeshFilter>().sharedMesh = saved;
        wall.GetComponent<MeshRenderer>().sharedMaterials = previous.sharedMaterials;
        wall.GetComponent<MeshCollider>().sharedMesh = saved;
        previous.enabled = false;
    }

    static void Remove(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null) Object.DestroyImmediate(child.gameObject);
    }

    static void ReplaceWall(MeshRenderer original, Transform parent, Transform door, string name, float height)
    {
        var wall = new GameObject(name).transform;
        wall.SetParent(parent, false);
        wall.SetPositionAndRotation(door.position, door.rotation);
        Bounds bounds = original.bounds;
        Vector3 a = wall.InverseTransformPoint(bounds.min);
        Vector3 b = wall.InverseTransformPoint(bounds.max);
        Vector3 min = Vector3.Min(a, b);
        Vector3 max = Vector3.Max(a, b);
        float halfDoor = door.GetComponent<BoxCollider>().size.x / (.84f * 2f);
        Material material = original.sharedMaterial;

        var props = parent.GetComponent<A1SceneProps>();
        AddPanel("Parede_Esquerda", min, new Vector3(-halfDoor, max.y, max.z));
        AddPanel("Parede_Direita", new Vector3(halfDoor, min.y, min.z), max);
        AddPanel("Verga", new Vector3(-halfDoor, height, min.z), new Vector3(halfDoor, max.y, max.z));
        original.enabled = false;

        void AddPanel(string label, Vector3 from, Vector3 to) =>
            props.Shape(label, (from + to) * .5f, to - from, material, parent: wall);
    }

    static void ConfigureCollisions(Transform model, Transform necklace)
    {
        var mainWing = model.Find("group1");
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            if (!renderer.enabled || !renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh ||
                renderer.transform.IsChildOf(necklace)) continue;
            string name = renderer.name.Split(':').Last();
            if (name.StartsWith("Door_L", StringComparison.Ordinal) || name.StartsWith("Door_R", StringComparison.Ordinal)) continue;
            if (name == "pCube13" && !renderer.transform.IsChildOf(mainWing))
                renderer.transform.position += Vector3.down * .012f;

            bool displayCase = name.StartsWith("pasted__pasted__DisplayCase", StringComparison.Ordinal);
            bool galleryBench = renderer.transform.IsChildOf(mainWing) && (name == "Bench4" || name == "Bench6");
            if (displayCase || galleryBench)
            {
                renderer.name = name;
                var box = renderer.gameObject.AddComponent<BoxCollider>();
                box.center = filter.sharedMesh.bounds.center;
                box.size = filter.sharedMesh.bounds.size;
                continue;
            }

            var bounds = renderer.bounds;
            bool architecture = name.StartsWith("wall_module", StringComparison.Ordinal) || name == "pCube13" || name == "pCube15.003";
            bool furniture = bounds.size.y > .4f && bounds.size.x > .35f && bounds.size.z > .35f && bounds.min.y < 1.8f;
            if (architecture || furniture)
                renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
        }
    }
}
#endif
