using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using UnityEngine.AI;

public sealed class OfficialMuseumLayout : MonoBehaviour
{
    public const float Scale = 1.2f;
    public const float FloorOffset = .512f;
    public const string SecurityRoomResource = "OfficialMuseum/SalaSeguranca";
    public const float SecurityRoomSide = 3.5f;
    internal const float NecklaceShelfHeight = 1.3415f;
    private const string GalleryCasesPath = "Caixa_da_sala_1/pasted__group74/group5/group4";
    private const string GalleryCasePrefix = "pasted__pasted__DisplayCase";
    public static Vector3 SecurityRoomEntrance => new Vector3(1.90f, .014f, 15.47f);
    public static NavMeshQueryFilter NavigationFilter => new NavMeshQueryFilter { agentTypeID = 1603, areaMask = NavMesh.AllAreas };
    public static Vector3 P(float x, float height, float north) => new Vector3(x * Scale, height, north * Scale);
    public static Vector3 Arrival => P(1.9f, 1.58f, 12.1f);
    public static Vector3 InfiltrationArrival => P(-6.2f, 1.58f, -7.6f);
    public static Vector3 BathroomArrival => A1MuseumServiceRooms.BathroomPoint(new Vector3(0, 1.557f, -2.29f));
    public static Vector3 Mateus => P(1.3f, 0, 9.1f);
    public static Vector3[] WestPatrol => new[] { P(-15, 0, -8.8f), P(-12.3f, 0, -8.8f) };
    public static Vector3[] GalleryPatrol => new[] { P(-14.2f, 0, 7), P(-14.2f, 0, 10) };
    public const float MaxPatrolLeg = 4.5f;
    public Transform ReformulatedModel => transform.Find("Museu_Oficial_FBX/Part1Reformulado");
    public Transform OriginalNecklace => FindReformulatedPiece("colar1") ?? transform.Find("Museu_Oficial_FBX/Part1/colar1")
        ?? transform.Find("Museu_Oficial_FBX/Colar_na_Vitrine");
    internal Renderer NecklaceDisplayCase => (FindReformulatedPiece(GalleryCasePrefix + "13")
        ?? transform.Find("Museu_Oficial_FBX/Part1/" + GalleryCasesPath + "/" + GalleryCasePrefix + "13"))
        ?.GetComponent<Renderer>();
    public Transform SecurityRoom => transform.Find("Sala_Seguranca");
    public Transform SecurityDoor => transform.Find("Museu_Oficial_FBX/Part1/Door.002");

    readonly List<Material> materials = new List<Material>();

    public Transform FindReformulatedPiece(string name)
    {
        var model = ReformulatedModel;
        if (model == null) return null;

        foreach (var piece in model.GetComponentsInChildren<Transform>(true))
            if (piece.name == name || piece.name.EndsWith(":" + name, System.StringComparison.Ordinal))
                return piece;

        return null;
    }

    public void PrepareNavigation()
    {
        var surface = gameObject.AddComponent<NavMeshSurface>();
        surface.agentTypeID = 1603;
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideVoxelSize = true;
        surface.voxelSize = .04f;
        surface.BuildNavMesh();
        foreach (var patrol in GetComponentsInChildren<MuseumGuardPatrol>())
            PreparePatrol(patrol);
        foreach (var point in GetComponentsInChildren<A1NarrativePoint>())
        {
            if (point.Id == "colleague")
                point.gameObject.AddComponent<NpcPatrol>().TryConfigureLocalRoute(Vector3.back, 1.20f, NavigationFilter, .40f);
            if (point.Id == "cleaner")
                point.gameObject.AddComponent<NpcPatrol>().TryConfigureLocalRoute(Vector3.forward, 1.45f, NavigationFilter, 1.05f);
        }
    }

    static void PreparePatrol(MuseumGuardPatrol patrol)
    {
        var requested = patrol.Route;
        patrol.SetRoute(null);
        var path = new NavMeshPath();
        if (requested.Length != 2 ||
            !NavMesh.SamplePosition(requested[0], out var start, .6f, NavigationFilter) ||
            !NavMesh.SamplePosition(requested[1], out var end, .6f, NavigationFilter) ||
            !NavMesh.CalculatePath(start.position, end.position, NavigationFilter, path) ||
            path.status != NavMeshPathStatus.PathComplete)
        {
            Debug.LogError("Patrulha sem passagem no museu: " + patrol.name);
            return;
        }

        var corners = path.corners;
        float distance = 0;
        for (int i = 0; i < corners.Length; i++)
        {
            corners[i].y = requested[0].y;
            if (i > 0) distance += Vector3.Distance(corners[i - 1], corners[i]);
        }
        if (distance < .25f || distance > MaxPatrolLeg)
        {
            Debug.LogError("Patrulha fora do trecho marcado: " + patrol.name);
            return;
        }

        var route = new List<Vector3>(corners);
        for (int i = corners.Length - 2; i > 0; i--)
            route.Add(corners[i]);
        patrol.transform.SetPositionAndRotation(corners[0], Quaternion.LookRotation(corners[1] - corners[0]));
        patrol.SetRoute(route.ToArray());
        if (patrol.TryGetComponent<A1SmokingBreak>(out var smoke))
            smoke.Configure(corners[corners.Length - 1]);
    }

    public static OfficialMuseumLayout Build(bool usePreparedPrefab = true)
    {
        var prepared = usePreparedPrefab ? Resources.Load<GameObject>("OfficialMuseum/MuseuJogavel") : null;
        if (prepared != null)
        {
            GameObject instance;
#if UNITY_EDITOR
            instance = !Application.isPlaying ? (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prepared) : Instantiate(prepared);
#else
            instance = Instantiate(prepared);
#endif
            instance.name = "Arquitetura_Museu_Presente";
            var layout = instance.GetComponent<OfficialMuseumLayout>();
            layout.EnlargeSecurityRoom();
            A1MuseumServiceRooms.Build(layout);
            return layout;
        }
        var combined = Resources.Load<GameObject>("OfficialMuseum/MuseuCompletoFonte");
        var asset = combined != null ? combined : Resources.Load<GameObject>("OfficialMuseum/MuseuOficial");
        if (asset == null)
        {
            Debug.LogError("O FBX oficial do museu não foi encontrado em Resources/OfficialMuseum/MuseuOficial.");
            return null;
        }
        var root = new GameObject("Arquitetura_Museu_Presente").AddComponent<OfficialMuseumLayout>();
        var model = Instantiate(asset, root.transform);
        model.name = "Museu_Oficial_FBX";
        model.transform.SetLocalPositionAndRotation(Vector3.up * (FloorOffset * Scale), Quaternion.Euler(0, 180, 0));
        model.transform.localScale = Vector3.one * Scale;
        root.PrepareGeometry(model, combined != null);
        root.BuildServiceRooms(combined != null);
        if (root.SecurityDoor != null) root.AddSecurityRoom();
        root.EnlargeSecurityRoom();
        A1MuseumServiceRooms.Build(root);
        return root;
    }

    void AddSecurityRoom()
    {
        var prefab = Resources.Load<GameObject>(SecurityRoomResource);
        if (prefab == null) return;
#if UNITY_EDITOR
        var room = !Application.isPlaying
            ? (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, transform)
            : Instantiate(prefab, transform);
#else
        var room = Instantiate(prefab, transform);
#endif
        room.name = "Sala_Seguranca";
        room.transform.localPosition = SecurityRoomEntrance;
        var model = room.transform.Find("Modelo_Recebido");
        for (int i = 7; i <= 9; i++)
        {
            var box = model.Find("Cardboard_box" + i);
            if (box != null) box.position += Vector3.forward;
        }
        SecurityDoor.gameObject.SetActive(false);
    }

    static readonly float[] SecurityRoomScales = { 1.6f, 1.45f, 1.3f, 1.15f };
    const string EnlargedFurnitureName = "Moveis_Sala_Ampliada";

    public void EnlargeSecurityRoom()
    {
        var room = SecurityRoom;
        var model = room != null ? room.Find("Modelo_Recebido") : null;
        if (model == null || room.Find(EnlargedFurnitureName) != null) return;

        float doorX = room.InverseTransformPoint(transform.TransformPoint(new Vector3(2.72f, 0f, SecurityRoomEntrance.z))).x;

        Physics.SyncTransforms();
        float scale = 1f;
        foreach (float candidate in SecurityRoomScales)
            if (SecurityRoomSpaceIsFree(room, candidate, doorX)) { scale = candidate; break; }
        if (scale <= 1f) return;

        const float half = SecurityRoomSide * .5f;
        float leftShift = (scale - 1f) * (-half - doorX), rightShift = (scale - 1f) * (half - doorX);
        var shell = new HashSet<string> { "Floor", "Walls", "Ceiling", "Entrada_Referencia", "Fundo_Referencia" };
        var furniture = new GameObject(EnlargedFurnitureName).transform;
        furniture.SetParent(room, false);
        var pieces = new List<Transform>();
        var local = new List<Bounds>();
        foreach (Transform child in model)
        {
            if (shell.Contains(child.name) || child.GetComponentsInChildren<Renderer>().Length == 0) continue;
            pieces.Add(child);
            local.Add(LocalBounds(room, child));
        }
        var group = new int[pieces.Count];
        for (int i = 0; i < group.Length; i++) group[i] = i;
        for (int i = 0; i < pieces.Count; i++)
        {
            var grown = local[i];
            grown.Expand(.04f);
            for (int j = i + 1; j < pieces.Count; j++)
                if (grown.Intersects(local[j])) group[Root(group, j)] = Root(group, i);
        }
        var groupBounds = new Dictionary<int, Bounds>();
        for (int i = 0; i < pieces.Count; i++)
        {
            int root = Root(group, i);
            if (groupBounds.TryGetValue(root, out var b)) { b.Encapsulate(local[i]); groupBounds[root] = b; }
            else groupBounds[root] = local[i];
        }
        var targets = new List<Vector3>();
        Vector3 monitorShift = Vector3.zero;
        for (int i = 0; i < pieces.Count; i++)
        {
            var bounds = groupBounds[Root(group, i)];
            bool left = bounds.min.x < -half + .35f, right = bounds.max.x > half - .35f;
            float dx = left && !right ? leftShift : right && !left ? rightShift
                : doorX + (bounds.center.x - doorX) * scale - bounds.center.x;
            float dz = bounds.max.z > SecurityRoomSide - .35f ? (scale - 1f) * SecurityRoomSide
                : bounds.min.z < .5f ? 0f : bounds.center.z * (scale - 1f);
            Vector3 world = PieceCenter(pieces[i]);
            Vector3 target = room.TransformPoint(room.InverseTransformPoint(world) + new Vector3(dx, 0f, dz));
            targets.Add(target);
            if (pieces[i].name == "Monitor") monitorShift = target - world;
        }

        var console = room.Find("Acionar_Console");
        Vector3 consoleTarget = console != null ? console.position + monitorShift : Vector3.zero;

        for (int i = 0; i < pieces.Count; i++)
            pieces[i].SetParent(furniture, true);
        room.localPosition -= room.localRotation * new Vector3((scale - 1f) * doorX, 0f, 0f);
        room.localScale = new Vector3(scale, 1f, scale);
        furniture.localScale = new Vector3(1f / scale, 1f, 1f / scale);
        for (int i = 0; i < pieces.Count; i++)
            pieces[i].position += targets[i] - PieceCenter(pieces[i]);

        if (console != null) console.position = consoleTarget;
        RetileShell(model.Find("Floor"), new Vector2(scale, scale));
        RetileShell(model.Find("Ceiling"), new Vector2(scale, scale));
        RetileShell(model.Find("Walls"), new Vector2(scale, 1f));
        var roomLight = room.Find("Luz_Sala_Seguranca");
        if (roomLight != null && roomLight.TryGetComponent<Light>(out var light))
        {
            light.range *= scale;
            light.intensity *= Mathf.Lerp(1f, scale, .5f);
        }
        Physics.SyncTransforms();
    }

    static void RetileShell(Transform part, Vector2 tiling)
    {
        if (part == null) return;
        foreach (var renderer in part.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null) continue;
                var material = materials[i] = new Material(materials[i]) { name = materials[i].name + "_SalaAmpliada" };
                if (material.HasProperty("_BaseMap"))
                    material.SetTextureScale("_BaseMap", Vector2.Scale(material.GetTextureScale("_BaseMap"), tiling));
                else if (material.HasProperty("_MainTex"))
                    material.SetTextureScale("_MainTex", Vector2.Scale(material.GetTextureScale("_MainTex"), tiling));
            }
            renderer.sharedMaterials = materials;
        }
    }

    static int Root(int[] group, int i)
    {
        while (group[i] != i) i = group[i] = group[group[i]];
        return i;
    }

    static Bounds LocalBounds(Transform room, Transform piece)
    {
        var renderers = piece.GetComponentsInChildren<Renderer>();
        var world = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) world.Encapsulate(renderers[i].bounds);
        var result = new Bounds(room.InverseTransformPoint(world.center), Vector3.zero);
        for (int c = 0; c < 8; c++)
        {
            var corner = world.center + Vector3.Scale(world.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
            result.Encapsulate(room.InverseTransformPoint(corner));
        }
        return result;
    }

    static Vector3 PieceCenter(Transform piece)
    {
        var renderers = piece.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return piece.position;
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds.center;
    }

    static bool SecurityRoomSpaceIsFree(Transform room, float scale, float doorX)
    {
        float zMin = .45f, zMax = SecurityRoomSide * scale + .08f;
        var halfExtents = new Vector3(SecurityRoomSide * .5f * scale + .06f, 1.05f, (zMax - zMin) * .5f);
        Vector3 center = room.TransformPoint(new Vector3(doorX * (1f - scale), 1.35f, (zMin + zMax) * .5f));
        foreach (var hit in Physics.OverlapBox(center, halfExtents, room.rotation, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(room)) continue;
            if (hit.GetComponentInParent<CharacterController>() != null || hit.attachedRigidbody != null) continue;
            return false;
        }
        return true;
    }

    void PrepareGeometry(GameObject model, bool combined)
    {
        var palette = new Dictionary<string, Material>();
        var firstWing = combined ? model.transform.Find("Part1") : model.transform;
        var gallery = firstWing.Find(GalleryCasesPath);
        var necklace = firstWing.Find("colar1");
        if (!combined && necklace != null)
            necklace.name = "Colar_na_Vitrine";
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
        {
            string n = renderer.name;
            bool duplicate = !combined && (n == "polySurface31" || n == "polySurface32" || n == "polySurface33" || n == "polySurface34");
            bool interiorDoor = !combined && n.StartsWith("Door") && renderer.bounds.center.z > -20;
            if (!combined && (duplicate || interiorDoor || n == "pCube14"))
            {
                renderer.gameObject.SetActive(false);
                continue;
            }
            bool isNecklace = necklace != null && renderer.transform.IsChildOf(necklace);
            var slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                if (combined && slots[i] != null) continue;
                string key = isNecklace ? "Colar_Ouro" : slots[i] != null ? slots[i].name : "Pedra";
                if (!palette.TryGetValue(key, out var material))
                {
                    material = MakeMaterial(key);
                    palette.Add(key, material);
                }
                slots[i] = material;
            }
            renderer.sharedMaterials = slots;
            renderer.gameObject.isStatic = true;
            if (!renderer.enabled || !renderer.TryGetComponent<MeshFilter>(out var mesh) || mesh.sharedMesh == null)
                continue;

            bool galleryCase = gallery != null && renderer.transform.parent == gallery && n.StartsWith(GalleryCasePrefix, System.StringComparison.Ordinal);
            bool galleryBench = gallery != null && renderer.transform.parent == firstWing && (n == "Bench4" || n == "Bench6");
            if (galleryCase || galleryBench)
            {
                var box = renderer.gameObject.AddComponent<BoxCollider>();
                box.center = mesh.sharedMesh.bounds.center;
                box.size = mesh.sharedMesh.bounds.size;
                continue;
            }

            var bounds = renderer.bounds;
            bool architecture = renderer.transform.IsChildOf(firstWing) && (n.StartsWith("polySurface") || n == "pCube13" || n == "pCube15" || n == "pTorus1" || n == "pTorus2" || n == "Event_Door_Double_DoubleDoorframe" || n.StartsWith("Door"));
            bool furniture = !isNecklace && bounds.size.y > .4f && bounds.size.x > .35f && bounds.size.z > .35f && bounds.min.y < 1.8f;
            if (architecture || furniture)
                renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
        }
    }

    Material MakeMaterial(string original)
    {
        string n = original.ToLowerInvariant();
        Color color = new Color(.39f, .42f, .4f);
        float metal = .12f, smooth = .25f;
        bool glass = n.Contains("glass") || n == "totem";
        if (n.Contains("parede")) color = new Color(.71f, .65f, .53f);
        else if (n.Contains("chao")) color = new Color(.29f, .32f, .33f);
        else if (n.Contains("wood") || n.Contains("brown")) color = new Color(.31f, .17f, .09f);
        else if (n.Contains("pano") || n.Contains("cloth") || n.Contains("seat")) color = new Color(.39f, .12f, .16f);
        else if (n.Contains("colar") || n.Contains("yellow") || n.Contains("gear") || n.Contains("engrenagem")) { color = new Color(.7f, .48f, .16f); metal = .7f; }
        else if (n.Contains("black") || n.Contains("coal") || n.Contains("camera")) color = new Color(.08f, .1f, .12f);
        else if (n.Contains("blue")) color = new Color(.12f, .29f, .38f);
        else if (n.Contains("quadro")) color = new Color(.46f, .32f, .2f);
        else if (n.Contains("vitrini")) color = new Color(.36f, .24f, .12f);
        else if (n.Contains("door") || n == "material3") color = new Color(.21f, .25f, .24f);
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Museu_" + original };
        material.color = color;
        material.SetFloat("_Metallic", metal);
        material.SetFloat("_Smoothness", glass ? .65f : smooth);
        ApplySuppliedTexture(material, original);
        if (glass)
        {
            material.color = new Color(.58f, .75f, .76f, .18f);
            material.SetFloat("_Surface", 1);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        materials.Add(material);
        return material;
    }

    public static bool ApplySuppliedTexture(Material material, string original)
    {
        string texture;
        float metallic = 0f, smoothness = .2f;
        switch (original)
        {
            case "papel_de_parede2": texture = "papel de parede 10"; smoothness = .12f; break;
            case "chao4": texture = "chao 6"; smoothness = .3f; break;
            case "quadro2": texture = "Quadro 2"; break;
            case "Material.026": texture = "Bin_Texture"; smoothness = .25f; break;
            case "engrenagem4": texture = "Solid_Gear_04_12_Teeth_BaseColor"; metallic = .65f; break;
            case "Solid_Gear_22_Teeth": texture = "Solid_Gear_22_Teeth_BaseColor"; metallic = .65f; break;
            case "pano9":
            case "pano11": texture = "T_FabricCover_B_DIF"; smoothness = .06f; break;
            default: return false;
        }
        var image = Resources.Load<Texture2D>("OfficialMuseum/Textures/" + texture);
        if (image == null) return false;
        material.SetTexture("_BaseMap", image);
        material.SetColor("_BaseColor", Color.white);
        material.SetTextureScale("_BaseMap", Vector2.one);
        material.SetTextureOffset("_BaseMap", Vector2.zero);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        return true;
    }

    void BuildServiceRooms(bool combined)
    {
        var root = new GameObject("Apoio_Jogavel_Ato1");
        root.transform.SetParent(transform, false);
        var p = root.AddComponent<A1SceneProps>(); p.Initialize();
        if (!combined)
        {
            AddLegacyServiceRooms(p);
        }
        foreach (var pos in new[] { P(-15, 3.68f, -7.5f), P(-10.8f, 3.68f, -.5f),
            P(-12, 3.68f, 10.5f), P(1.9f, 3.68f, 7.5f), P(-3, 3.7f, 10.2f),
            P(2, 4.1f, -6), P(-4, 4.1f, -7), P(7, 4.1f, -7) })
            p.Light(pos, showFixture: false);
    }

    void AddLegacyServiceRooms(A1SceneProps p)
    {
        const float security = -19;
        p.Shape("Seguranca_Parede_A", P(security, 2.77f, -6.24f), new Vector3(.2f, 5.54f, 1.68f * Scale), p.Wall);
        p.Shape("Seguranca_Parede_B", P(security, 2.77f, -9.06f), new Vector3(.2f, 5.54f, 1.78f * Scale), p.Wall);
        p.Shape("Seguranca_Verga", P(security, 4.04f, -7.625f), new Vector3(.2f, 3.0f, 2.7f), p.Wall);
        Physics.SyncTransforms();
        var mounts = GetComponentsInChildren<Collider>();
        p.Sign("SEGURANÇA", P(security, 2.95f, -7.625f) + Vector3.right * .138f, 270, new Vector2(1.5f, .3f));
        MountedSign("CORREDOR 3", P(.24f, 2.75f, 7.0f), 270, new Vector2(1.5f, .3f));
        MountedSign("CORREDOR 2", P(-3.7f, 2.75f, 8.6f), 180, new Vector2(1.5f, .3f));
        MountedSign("BANHEIRO 1", P(-1.65f, 2.68f, 8.57f), 180, new Vector2(1.45f, .3f));
        MountedSign("CORREDOR 1", P(-14, 2.75f, -5.54f), 0, new Vector2(1.5f, .3f));
        MountedSign("SALA DAS REVOLTAS", P(1.85f, 2.88f, 2.21f), 180, new Vector2(2.1f, .33f));
        MountedSign("PRIMEIRA SALA DA R.I.", P(-12, 3.225f, 14.68f), 0, new Vector2(3.1f, .4f));
        void MountedSign(string text, Vector3 hint, float yaw, Vector2 size)
        {
            Vector3 outward = Quaternion.Euler(0, yaw, 0) * Vector3.back;
            foreach (float rise in new[] { 0f, .35f, .7f, -.35f })
            {
                var ray = new Ray(hint + Vector3.up * rise + outward * .28f, -outward);
                float best = .8f;
                Vector3 position = default;
                foreach (var wall in mounts)
                {
                    if (!wall.Raycast(ray, out var hit, best) || Vector3.Dot(hit.normal, outward) < .85f) continue;
                    best = hit.distance;
                    position = hit.point + outward * .038f;
                }
                if (best >= .8f) continue;
                p.Sign(text, position, yaw, size);
                return;
            }
        }
    }

    void OnDestroy()
    {
        foreach (var material in materials)
            if (material != null) { if (Application.isPlaying) Destroy(material); else DestroyImmediate(material); }
    }
}
