using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

public static class A1MuseumServiceRooms
{
    public const string RootName = "Acessos_Ato1";
    public const string BathroomName = "Banheiro_1";
    public const string BathroomResource = "OfficialMuseum/BanheiroMuseu";
    public const float HallCameraLift = .87f;
    public const float BathroomFacing = -90f;
    public static Vector3 BathroomPoint(Vector3 local) => BathroomEntrance + BathroomRotation * local;
    public static Vector3 BathroomMirror => BathroomPoint(MirrorPosition);
    public static readonly Vector3 MirrorPosition = new Vector3(0, 1.707f, -4.38f);
    public static readonly Vector3 CabinetInteraction = new Vector3(1f, .697f, -3.50f);

    static readonly Vector3 BathroomEntrance = new Vector3(-10.43f, .023f, .58f);
    static readonly Quaternion BathroomRotation = Quaternion.Euler(0, BathroomFacing, 0);
    const string BathroomWall = "sala_21:pasted__pCube3/polySurface2/polySurface8";
    const string HallCamera = "Camera/pasted__Holder/pasted__Camera1";
    const string SecurityWall = "polySurface15";
    const float BathroomDoorCenter = .635f;
    const float BathroomDoorWidth = .94f;
    const float BathroomDoorHeight = 2.33f;
    const float SecurityDoorHeight = 2.35f;
    const float SecurityDoorWidth = 1.32f;

    public static bool IsReplacedWall(Transform wall) => wall.name == SecurityWall;

    public static bool IsOriginalBathroomDoor(Transform item) => item.parent?.name == "Part1" &&
        (item.name == "eSSE" || item.name == "Door.003");

    public static bool IsRaisedHallCamera(Transform item) => item.name == "pasted__Camera1" && item.parent?.name == "pasted__Holder";

    public static void Build(OfficialMuseumLayout museum)
    {
        var source = museum.transform.Find("Museu_Oficial_FBX/Part1");
        var bathroom = Resources.Load<GameObject>(BathroomResource);
        if (source == null || museum.SecurityRoom == null || bathroom == null || museum.transform.Find(RootName) != null)
            return;

        var root = new GameObject(RootName).transform;
        root.SetParent(museum.transform, false);
        var props = root.gameObject.AddComponent<A1SceneProps>();
        props.Initialize();
        var bathroomLayout = new GameObject(BathroomName).transform;
        bathroomLayout.SetParent(root, false);
        bathroomLayout.SetLocalPositionAndRotation(BathroomEntrance, BathroomRotation);
        var bathroomProps = bathroomLayout.gameObject.AddComponent<A1SceneProps>();
        bathroomProps.Initialize();
        var bathroomRoom = Object.Instantiate(bathroom, bathroomLayout);
        bathroomRoom.name = "Arquitetura_Banheiro";
        AddBathroomFixtures(bathroomProps);
        var corridorWall = source.Find(BathroomWall).GetComponent<MeshRenderer>().sharedMaterial;
        AddBathroomExterior(bathroomProps, corridorWall);

        source.Find("eSSE").gameObject.SetActive(false);
        source.Find("Door.003").gameObject.SetActive(false);
        var camera = source.Find(HallCamera);
        if (camera != null) camera.position += Vector3.up * HallCameraLift;

        var bathroomDoor = new Opening(BathroomDoorCenter, BathroomDoorWidth, BathroomDoorHeight);
        var securityDoor = new Opening(2.72f, SecurityDoorWidth, SecurityDoorHeight);
        CutWall(source.Find(SecurityWall).GetComponent<MeshFilter>(), root, "Parede_Seguranca_Com_Vao", securityDoor);

        var wood = museum.SecurityDoor.GetComponentInChildren<MeshRenderer>(true)?.sharedMaterial ?? props.Wood;
        AddDoor(bathroomProps, "Porta_Banheiro", bathroomDoor, 0, 0, 1, wood);
        AddDoor(props, "Porta_Seguranca", securityDoor, OfficialMuseumLayout.SecurityRoomEntrance.z - .05f, .014f, -1, wood);

        FinishBathroomEntrance(bathroomProps, corridorWall);
        props.Sign("SEGURANÇA", new Vector3(securityDoor.Center, 2.72f, OfficialMuseumLayout.SecurityRoomEntrance.z - .18f), 0, new Vector2(1.55f, .32f));
    }

    static void FinishBathroomEntrance(A1SceneProps props, Material corridorWall)
    {
        // Cover the skewed edges of the opening with a small overlap in front of the original wall faces.
        const float left = -1.13f, right = -.15f, floor = -.09f, lintel = 2.35f;
        const float front = .134f, back = -.137f;
        var vertices = new[]
        {
            new Vector3(left, floor, front), new Vector3(right, floor, front),
            new Vector3(right, lintel, front), new Vector3(left, lintel, front),
            new Vector3(left, floor, back), new Vector3(right, floor, back),
            new Vector3(right, lintel, back), new Vector3(left, lintel, back)
        };
        // Continue the two wallpaper UV projections measured on the original wall.
        var uv = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var point = vertices[i];
            uv[i] = i < 4
                ? new Vector2(.39272f - .00405f * point.x, .86846f + .01466f * point.y)
                : new Vector2(.45218f + .00404f * point.x, .77069f + .01466f * point.y);
        }

        var mesh = new Mesh { name = "Parede_Vao_Banheiro", vertices = vertices, uv = uv };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6 };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        var infill = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
        infill.transform.SetParent(props.transform, false);
        infill.GetComponent<MeshFilter>().sharedMesh = mesh;
        var infillRenderer = infill.GetComponent<MeshRenderer>();
        infillRenderer.sharedMaterial = corridorWall;
        infillRenderer.shadowCastingMode = ShadowCastingMode.Off;
        infill.GetComponent<MeshCollider>().sharedMesh = mesh;

        var plate = new GameObject("Placa_Sanitario").transform;
        plate.SetParent(props.transform, false);
        plate.SetLocalPositionAndRotation(new Vector3(BathroomDoorCenter, 2.74f, .145f), Quaternion.Euler(0, 180, 0));
        props.Shape("Moldura", Vector3.zero, new Vector3(.58f, .58f, .029f), props.Iron, false, parent: plate);
        var artwork = props.Mat("Placa_Sanitario", new Color(.94f, .93f, .90f));
        artwork.SetTexture("_BaseMap", Resources.Load<Texture2D>("OfficialMuseum/PlacaSanitario"));
        artwork.SetTextureScale("_BaseMap", new Vector2(.886f, .886f));
        artwork.SetTextureOffset("_BaseMap", new Vector2(.057f, .057f));
        props.Shape("Arte", Vector3.back * .0155f, new Vector3(.556f, .556f, 1f), artwork, false, PrimitiveType.Quad, plate);
    }

    static void AddBathroomExterior(A1SceneProps props, Material corridorWall)
    {
        var wallpaper = props.Mat("Parede_Externa_Banheiro", corridorWall.color);
        wallpaper.SetTexture("_BaseMap", corridorWall.GetTexture("_BaseMap"));
        wallpaper.SetTextureScale("_BaseMap", new Vector2(.33f, .65f));
        wallpaper.SetTextureOffset("_BaseMap", new Vector2(.04f, .16f));
        const float height = 5.55f;
        // Meet the original wall at the front and the museum ceiling at the top.
        props.Shape("Fechamento_Lateral_Esquerdo", new Vector3(-2.87f, height / 2, -2.24f), new Vector3(.15f, height, 4.68f), wallpaper);
        props.Shape("Fechamento_Lateral_Direito", new Vector3(2.87f, height / 2, -2.24f), new Vector3(.15f, height, 4.68f), wallpaper);
        props.Shape("Fechamento_Fundo", new Vector3(0, height / 2, -4.60f), new Vector3(5.89f, height, .15f), wallpaper);
    }

    static void AddBathroomFixtures(A1SceneProps props)
    {
        var cabinet = props.Mat("Armario_Banheiro", new Color(.24f, .32f, .28f));
        var stone = props.Mat("Bancada_Banheiro", new Color(.74f, .75f, .69f));
        props.Shape("Armario_Banheiro", new Vector3(0, .351f, -4.13f), new Vector3(3.10f, .70f, .56f), cabinet);
        props.Shape("Bancada_Banheiro", new Vector3(0, .739f, -4.12f), new Vector3(3.18f, .075f, .64f), stone);
        for (int i = -2; i <= 2; i++)
        {
            float x = i * .61f;
            props.Shape("Painel_Armario", new Vector3(x, .367f, -3.84f), new Vector3(.55f, .55f, .025f), cabinet, false);
            props.Shape("Puxador_Armario", new Vector3(x, .567f, -3.81f), new Vector3(.13f, .035f, .04f), props.Brass, false);
        }

        props.Shape("Moldura_Banheiro", MirrorPosition + Vector3.back * .034f, new Vector3(1.16f, .92f, .07f), props.Brass, false);
        var mirror = props.Shape("Espelho_Banheiro", MirrorPosition, new Vector3(1.06f, .82f, .025f), props.Glass, false);
        mirror.transform.localRotation = Quaternion.Euler(0, 180, 0);

        var ceiling = props.Mat("Teto_Banheiro", new Color(.72f, .73f, .68f));
        props.Shape("Teto_Banheiro", new Vector3(0, 3.047f, -2.25f), new Vector3(5.58f, .085f, 4.52f), ceiling);
        var diffuser = props.Mat("Difusor_Banheiro", new Color(.88f, .88f, .81f));
        foreach (float z in new[] { -3.09f, -1.07f })
        {
            var fixture = props.Shape("Luminaria_Banheiro", new Vector3(0, 2.977f, z), new Vector3(.80f, .075f, .28f), diffuser, false);
            var light = fixture.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1, .96f, .89f);
            light.intensity = 2.1f;
            light.range = 4.7f;
        }
    }

    static void AddDoor(A1SceneProps props, string name, Opening opening, float z, float sill, int swing, Material wood)
    {
        var frame = new GameObject(name).transform;
        frame.SetParent(props.transform, false);
        frame.localPosition = new Vector3(opening.Center, sill, z);
        float half = opening.Width / 2;
        float height = opening.Height - sill;
        var trim = new Vector3(.07f, height + .02f, .34f);
        props.Shape("Batente_Esquerdo", new Vector3(-half - .0175f, trim.y / 2, 0), trim, wood, parent: frame);
        props.Shape("Batente_Direito", new Vector3(half + .0175f, trim.y / 2, 0), trim, wood, parent: frame);
        props.Shape("Travessa", new Vector3(0, height + .011f, 0), new Vector3(opening.Width + .105f, .07f, .34f), wood, parent: frame);

        var hinge = new GameObject("Dobradiça").transform;
        hinge.SetParent(frame, false);
        hinge.localPosition = new Vector3(-half + .026f, 0, 0);
        hinge.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        float width = opening.Width - .052f;
        float leafHeight = height - .05f;
        props.Shape("Folha", new Vector3(width / 2, leafHeight / 2 + .02f, 0), new Vector3(width, leafHeight, .065f), wood, parent: hinge);
        foreach (float face in new[] { -.048f, .048f })
        {
            props.Shape("Painel_Superior", new Vector3(width / 2, 1.55f, face), new Vector3(width - .20f, .86f, .035f), wood, false, parent: hinge);
            props.Shape("Painel_Inferior", new Vector3(width / 2, .52f, face), new Vector3(width - .20f, .70f, .035f), wood, false, parent: hinge);
            props.Shape("Maçaneta", new Vector3(width - .14f, 1.03f, face * 1.65f), new Vector3(.13f, .045f, .065f), props.Brass, false, parent: hinge);
        }

        var trigger = frame.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0, 1.04f, 0);
        trigger.size = new Vector3(opening.Width * .84f, .72f, .28f);
        frame.gameObject.AddComponent<A1Interactable>();
        frame.gameObject.AddComponent<MuseumDoor>().ConfigureMountedLeaf(hinge, swing * 98f, trigger);
    }

    static void CutWall(MeshFilter source, Transform root, string name, params Opening[] openings)
    {
        var wall = BuildClippedMesh(source, root, name, (triangle, output) =>
        {
            float edge = float.NegativeInfinity;
            foreach (var doorway in openings)
            {
                AppendPolygon(Clip(Clip(triangle, 0, edge, true), 0, doorway.Left, false), output);
                var openingStrip = Clip(Clip(triangle, 0, doorway.Left, true), 0, doorway.Right, false);
                AppendPolygon(Clip(openingStrip, 1, doorway.Height, true), output);
                edge = doorway.Right;
            }
            AppendPolygon(Clip(triangle, 0, edge, true), output);
        });
        var geometry = new GameObject(name);
        geometry.transform.SetParent(root, false);
        geometry.AddComponent<MeshFilter>().sharedMesh = wall;
        var renderer = source.GetComponent<MeshRenderer>();
        geometry.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
        geometry.AddComponent<MeshCollider>().sharedMesh = wall;
        renderer.enabled = false;
        if (source.TryGetComponent<MeshCollider>(out var collider)) collider.enabled = false;
    }

#if UNITY_EDITOR
    public static Mesh TrimWall(MeshFilter source, Transform root, string name, int axis, float plane, bool above) =>
        BuildClippedMesh(source, root, name, (triangle, output) => AppendPolygon(Clip(triangle, axis, plane, above), output));
#endif

    static Mesh BuildClippedMesh(MeshFilter source, Transform root, string name, System.Action<List<Vertex>, List<Vertex>> clipTriangle)
    {
        Matrix4x4 toRoot = root.worldToLocalMatrix * source.transform.localToWorldMatrix;
        Matrix4x4 normalsToRoot = toRoot.inverse.transpose;
        Mesh original = source.sharedMesh;
        var positions = original.vertices;
        var normals = original.normals;
        var uv = original.uv;
        var vertices = new Vertex[positions.Length];
        for (int i = 0; i < positions.Length; i++)
            vertices[i] = new Vertex(toRoot.MultiplyPoint3x4(positions[i]), normalsToRoot.MultiplyVector(normals[i]).normalized, uv[i]);

        var clipped = new List<Vertex>();
        var wall = new Mesh { name = name, subMeshCount = original.subMeshCount };
        var submeshes = new List<int[]>();
        for (int submesh = 0; submesh < original.subMeshCount; submesh++)
        {
            var indices = original.GetTriangles(submesh);
            int start = clipped.Count;
            for (int i = 0; i < indices.Length; i += 3)
            {
                var triangle = new List<Vertex> { vertices[indices[i]], vertices[indices[i + 1]], vertices[indices[i + 2]] };
                clipTriangle(triangle, clipped);
            }
            var indexBuffer = new int[clipped.Count - start];
            for (int i = 0; i < indexBuffer.Length; i++) indexBuffer[i] = start + i;
            submeshes.Add(indexBuffer);
        }
        wall.SetVertices(clipped.ConvertAll(v => v.Position));
        wall.SetNormals(clipped.ConvertAll(v => v.Normal.normalized));
        wall.SetUVs(0, clipped.ConvertAll(v => v.Uv));
        for (int i = 0; i < submeshes.Count; i++) wall.SetTriangles(submeshes[i], i);
        wall.RecalculateTangents();
        return wall;
    }

    static void AppendPolygon(List<Vertex> polygon, List<Vertex> output)
    {
        for (int i = 1; i + 1 < polygon.Count; i++)
        {
            if (Vector3.Cross(polygon[i].Position - polygon[0].Position,
                polygon[i + 1].Position - polygon[0].Position).sqrMagnitude < 1e-10f) continue;
            output.Add(polygon[0]);
            output.Add(polygon[i]);
            output.Add(polygon[i + 1]);
        }
    }

    static List<Vertex> Clip(List<Vertex> input, int axis, float plane, bool above)
    {
        if (input.Count == 0 || float.IsInfinity(plane)) return input;
        var output = new List<Vertex>(input.Count + 1);
        Vertex previous = input[input.Count - 1];
        foreach (var vertex in input)
        {
            float a = previous.Position[axis];
            float b = vertex.Position[axis];
            bool aInside = above ? a >= plane : a <= plane;
            bool bInside = above ? b >= plane : b <= plane;
            if (aInside != bInside) output.Add(Vertex.Lerp(previous, vertex, (plane - a) / (b - a)));
            if (bInside) output.Add(vertex);
            previous = vertex;
        }
        return output;
    }

    readonly struct Vertex
    {
        public readonly Vector3 Position, Normal;
        public readonly Vector2 Uv;

        public Vertex(Vector3 position, Vector3 normal, Vector2 uv) => (Position, Normal, Uv) = (position, normal, uv);

        public static Vertex Lerp(Vertex a, Vertex b, float t) => new Vertex(Vector3.Lerp(a.Position, b.Position, t),
            Vector3.Lerp(a.Normal, b.Normal, t), Vector2.Lerp(a.Uv, b.Uv, t));
    }

    readonly struct Opening
    {
        public readonly float Center, Width, Height;
        public float Left => Center - Width / 2;
        public float Right => Center + Width / 2;

        public Opening(float center, float width, float height) => (Center, Width, Height) = (center, width, height);
    }
}
