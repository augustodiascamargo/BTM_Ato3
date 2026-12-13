using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using Unity.AI.Navigation;

/// <summary>
/// Builds a clearly temporary, collision-ready museum blockout for the Ato 2
/// scene while the author's final map is being prepared.
/// </summary>
public static class Act2TemporaryMuseumBlockout
{
    private const string SceneName = "Primeira Parte";
    private const string RootName = "MAPA_TEMPORARIO_A2_NAO_FINAL";
    private const float WallHeight = 3.6f;
    private const float WallThickness = 0.28f;
    private const float FloorTopY = -0.45f;

    private static Material wallMaterial;
    private static Material floorMaterial;
    private static Material corridorFloorMaterial;
    private static Material accentMaterial;
    private static Material furnitureMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName || GameObject.Find(RootName) != null)
            return;

        // A cena com o FBX novo já contém a geometria e a navegação do museu.
        // Não gerar por cima dela os corredores e paredes do blockout antigo.
        if (GameObject.Find("Museu_Ato2Novo1") != null)
        {
            try
            {
                AttachInventoryToPlayer();
                Act2FinalMuseumGameplay.Ensure();
            }
            catch (System.Exception e) { Debug.LogException(e); }
            return;
        }
        Build();
    }

    private static void AddSurveillanceCamera(Transform parent, string name, Vector3 position, Vector3 aim, float range)
    {
        var mount = new GameObject(name);
        mount.transform.SetParent(parent, false);
        mount.transform.position = position;
        mount.transform.rotation = Quaternion.LookRotation(aim - position);
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Carcaca";
        body.transform.SetParent(mount.transform, false);
        body.transform.localScale = new Vector3(0.42f, 0.28f, 0.65f);
        body.GetComponent<Renderer>().sharedMaterial = furnitureMaterial;
        Object.Destroy(body.GetComponent<Collider>());
        var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lens.name = "Lente";
        lens.transform.SetParent(mount.transform, false);
        lens.transform.localPosition = new Vector3(0f, 0f, 0.34f);
        lens.transform.localScale = Vector3.one * 0.18f;
        Object.Destroy(lens.GetComponent<Collider>());
        var camera = mount.AddComponent<SecurityCamera>();
        camera.ConfigureMuseum(range, 54f, 3.2f);
        camera.SetIndicator(lens.GetComponent<Renderer>());
    }

    private static void Build()
    {
        CreateMaterials();
        AttachInventoryToPlayer();
        GameObject rootObject = new GameObject(RootName);
        Transform root = rootObject.transform;

        // Rota principal provisória indicada para a primeira parte de Ethan.
        BuildRoom(root, "TMP_Corredor_3", 0f, -3f, 10f, 10f,
            southDoor: false, northDoor: true, westDoor: false, eastDoor: false, corridor: true);
        BuildCircularRevolts(root);
        BuildRoom(root, "TMP_Corredor_1", 0f, 21f, 7f, 10f,
            southDoor: true, northDoor: true, westDoor: false, eastDoor: false, corridor: true);
        BuildRoom(root, "TMP_Primeira_Sala_RI", 0f, 33f, 16f, 14f,
            southDoor: true, northDoor: true, westDoor: false, eastDoor: false, corridor: false);
        BuildRoom(root, "TMP_Corredor_2", 0f, 45f, 7f, 10f,
            southDoor: true, northDoor: true, westDoor: true, eastDoor: true, corridor: true);
        BuildRoom(root, "TMP_Acesso_Seguranca", 0f, 51f, 7f, 2f,
            southDoor: true, northDoor: true, westDoor: false, eastDoor: false, corridor: true);
        BuildRoom(root, "TMP_Area_de_Seguranca", 0f, 59f, 14f, 14f,
            southDoor: true, northDoor: false, westDoor: false, eastDoor: false, corridor: false);

        // Salas laterais citadas no planejamento. As ligações e dimensões são
        // apenas blockout para orientar a exploração, não o mapa definitivo.
        BuildRoom(root, "TMP_Acesso_Banheiro", 4.75f, 45f, 2.5f, 4f,
            southDoor: false, northDoor: false, westDoor: true, eastDoor: true, corridor: true);
        BuildRoom(root, "TMP_Banheiro", 10f, 45f, 8f, 8f,
            southDoor: false, northDoor: false, westDoor: true, eastDoor: false, corridor: false);
        BuildRoom(root, "TMP_Acesso_Segunda_Sala_RI", -4.75f, 45f, 2.5f, 4f,
            southDoor: false, northDoor: false, westDoor: true, eastDoor: true, corridor: true);
        BuildRoom(root, "TMP_Segunda_Sala_RI", -10f, 45f, 8f, 8f,
            southDoor: false, northDoor: false, westDoor: false, eastDoor: true, corridor: false);

        // Rota secundária provisória prevista para a investigação documental.
        BuildRoom(root, "TMP_Corredor_6", 13f, 9f, 10f, 4f,
            southDoor: false, northDoor: false, westDoor: true, eastDoor: true, corridor: true);
        BuildRoom(root, "TMP_Corredor_5", 22f, 9f, 8f, 4f,
            southDoor: false, northDoor: false, westDoor: true, eastDoor: true, corridor: true);
        BuildRoom(root, "TMP_Biblioteca_de_Documentos", 33f, 9f, 14f, 12f,
            southDoor: false, northDoor: false, westDoor: true, eastDoor: false, corridor: false);

        // Ramal em L do Corredor 4 mostrado na planta; termina em área de exposição.
        BuildRoom(root, "TMP_Corredor_4", -13f, 9f, 10f, 4f,
            southDoor: false, northDoor: false, westDoor: true, eastDoor: true, corridor: true);
        BuildRoom(root, "TMP_Acesso_Corredor_4", -20f, 9f, 4f, 4f,
            southDoor: true, northDoor: false, westDoor: false, eastDoor: true, corridor: true);
        BuildRoom(root, "TMP_Corredor_4_Retorno", -20f, 3f, 4f, 8f,
            southDoor: true, northDoor: true, westDoor: false, eastDoor: false, corridor: true);
        BuildRoom(root, "TMP_Exposicao_Corredor_4", -20f, -5f, 8f, 8f,
            southDoor: false, northDoor: true, westDoor: false, eastDoor: false, corridor: false);
        AddBox(root, "TMP_Vitrine_Corredor_4", new Vector3(-21.5f, FloorTopY + 0.55f, -5f),
            new Vector3(2f, 1.1f, 1.2f), furnitureMaterial);


        AddRevoltsExhibits(root);
        AddIndustrialExhibits(root, 0f, 33f, "TMP_RI1");
        AddIndustrialExhibits(root, -10f, 45f, "TMP_RI2");
        AddSecurityFurniture(root);
        AddBathroomFixtures(root);
        AddTemporaryBathroomHidingSpot(root);
        AddLibraryShelves(root);
        AddEthanList(root);
        AddFirstDayMissionInteractions(root);
        // Coleta somente a geometria provisória, antes de inserir os personagens.
        var navigation = rootObject.AddComponent<NavMeshSurface>();
        navigation.collectObjects = CollectObjects.Children;
        navigation.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        navigation.BuildNavMesh();
        Act2DistractionProps.Create(root, new Vector3(-3.5f, FloorTopY + 0.28f, -1f), furnitureMaterial);
        Act2DistractionProps.Create(root, new Vector3(-5.8f, FloorTopY + 0.28f, 6f), furnitureMaterial);
        Act2DistractionProps.Create(root, new Vector3(2.5f, FloorTopY + 0.28f, 42f), furnitureMaterial);
        PlaceExistingGuards(root);
        AddRoomLighting(root);
        AddSurveillanceCamera(root, "Camera_Corredor_3", new Vector3(4.5f, 2.65f, -6f), new Vector3(0f, 0.5f, -1f), 9f);
        AddSurveillanceCamera(root, "Camera_Revoltas", new Vector3(5.5f, 2.65f, 12.5f), new Vector3(0f, 0.5f, 9f), 11f);
        AddSurveillanceCamera(root, "Camera_RI1", new Vector3(7f, 2.65f, 38f), new Vector3(0f, 0.5f, 33f), 12f);
        AddSurveillanceCamera(root, "Camera_RI2", new Vector3(-13f, 2.65f, 48f), new Vector3(-9f, 0.5f, 44f), 8f);

        Debug.Log("ACT2_TEMP_BLOCKOUT_READY: mapa provisório do museu gerado em runtime; não representa o layout final.");
    }

    private static void BuildCircularRevolts(Transform root)
    {
        var captions = root.GetComponent<Act2LocationCaption>();
        if (captions == null) captions = root.gameObject.AddComponent<Act2LocationCaption>();
        captions.AddRoom("Sala das Revoltas", new Bounds(new Vector3(0, 2, 9), new Vector3(15.5f, 6, 13.5f)));
        const int segments = 64;
        // Piso em leque: malha plana não convexa, com collider apenas no piso.
        var vertices = new Vector3[segments + 1];
        var triangles = new int[segments * 3];
        vertices[0] = new Vector3(0, FloorTopY, 9);
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2 / segments;
            vertices[i + 1] = new Vector3(Mathf.Cos(a) * 8, FloorTopY, 9 + Mathf.Sin(a) * 7);
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = (i + 1) % segments + 1;
            triangles[i * 3 + 2] = i + 1;
        }
        var mesh = new Mesh { name = "Piso_Sala_Revoltas_Circular" };
        mesh.vertices = vertices; mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        var floor = new GameObject("TMP_Sala_das_Revoltas_Piso");
        floor.transform.SetParent(root, false);
        floor.AddComponent<MeshFilter>().sharedMesh = mesh;
        floor.AddComponent<MeshRenderer>().sharedMaterial = floorMaterial;
        floor.AddComponent<MeshCollider>().sharedMesh = mesh;
        foreach (float z in new[] { 2f, 16f })
            AddBox(root, "TMP_Revoltas_Soleira_NS_" + z, new Vector3(0, FloorTopY - 0.25f, z),
                new Vector3(3.2f, 0.5f, 0.7f), floorMaterial);
        foreach (float x in new[] { -8f, 8f })
            AddBox(root, "TMP_Revoltas_Soleira_LO_" + x, new Vector3(x, FloorTopY - 0.25f, 9),
                new Vector3(0.7f, 0.5f, 3.2f), floorMaterial);
        for (int i = 0; i < segments; i++)
        {
            Vector3 start = vertices[i + 1];
            Vector3 end = vertices[(i + 1) % segments + 1];
            Vector3 middle = (start + end) * 0.5f;
            // Aberturas reais nos quatro eixos; nenhuma caixa fecha o interior da sala.
            if (Mathf.Abs(middle.x) < 1.6f || Mathf.Abs(middle.z - 9) < 1.6f) continue;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "TMP_Revoltas_Parede_Curva_" + i;
            wall.transform.SetParent(root, false);
            wall.transform.position = middle + Vector3.up * WallHeight * 0.5f;
            wall.transform.rotation = Quaternion.LookRotation(end - start);
            wall.transform.localScale = new Vector3(WallThickness, WallHeight, Vector3.Distance(start, end) + 0.04f);
            wall.GetComponent<Renderer>().sharedMaterial = wallMaterial;
        }
        // Peça central e vitrines distribuídas ao redor, como na planta.
        var center = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        center.name = "TMP_Revoltas_Pedestal_Central";
        center.transform.SetParent(root, false);
        center.transform.position = new Vector3(0, FloorTopY + 0.6f, 9);
        center.transform.localScale = new Vector3(2, 0.6f, 2);
        center.GetComponent<Renderer>().sharedMaterial = accentMaterial;
        for (int i = 0; i < 8; i++)
        {
            float angle = (22.5f + i * 45f) * Mathf.Deg2Rad;
            AddBox(root, "TMP_Revoltas_Vitrine_Perimetro_" + i,
                new Vector3(Mathf.Cos(angle) * 6.4f, FloorTopY + 0.55f, 9 + Mathf.Sin(angle) * 5.4f),
                new Vector3(1.2f, 1.1f, 0.7f), furnitureMaterial);
        }
    }

    private static void CreateMaterials()
    {
        wallMaterial = MakeMaterial(new Color(0.67f, 0.69f, 0.73f));
        floorMaterial = MakeMaterial(new Color(0.76f, 0.76f, 0.73f));
        corridorFloorMaterial = MakeMaterial(new Color(0.62f, 0.64f, 0.67f));
        accentMaterial = MakeMaterial(new Color(0.38f, 0.30f, 0.22f));
        furnitureMaterial = MakeMaterial(new Color(0.43f, 0.45f, 0.49f));
    }

    private static Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return null;

        Material material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        return material;
    }

    private static void BuildRoom(Transform root, string name, float centerX, float centerZ,
        float width, float depth, bool southDoor, bool northDoor, bool westDoor, bool eastDoor, bool corridor)
    {
        if (!name.Contains("Acesso"))
        {
            Act2LocationCaption captions = root.GetComponent<Act2LocationCaption>();
            if (captions == null) captions = root.gameObject.AddComponent<Act2LocationCaption>();
            string label = name.Replace("TMP_", "").Replace("_", " ")
                .Replace("Primeira Sala RI", "Primeira sala da Revolução Industrial")
                .Replace("Segunda Sala RI", "Segunda sala da Revolução Industrial")
                .Replace("Area de Seguranca", "Área de segurança");
            captions.AddRoom(label, new Bounds(new Vector3(centerX, FloorTopY + 2f, centerZ),
                new Vector3(width - 0.5f, 6f, depth - 0.5f)));
        }
        AddBox(root, name + "_Piso", new Vector3(centerX, FloorTopY - 0.25f, centerZ),
            new Vector3(width, 0.5f, depth), corridor ? corridorFloorMaterial : floorMaterial);

        float halfWidth = width * 0.5f;
        float halfDepth = depth * 0.5f;
        AddZWall(root, name + "_Parede_Sul", centerX, centerZ - halfDepth, width, southDoor);
        AddZWall(root, name + "_Parede_Norte", centerX, centerZ + halfDepth, width, northDoor);
        AddXWall(root, name + "_Parede_Oeste", centerX - halfWidth, centerZ, depth, westDoor);
        AddXWall(root, name + "_Parede_Leste", centerX + halfWidth, centerZ, depth, eastDoor);
    }

    private static void AddZWall(Transform root, string name, float centerX, float z, float width, bool doorway)
    {
        float doorWidth = doorway ? Mathf.Min(2.6f, width * 0.55f) : 0f;
        float segmentWidth = (width - doorWidth) * 0.5f;
        if (segmentWidth > 0.02f)
        {
            AddBox(root, name + "_A", new Vector3(centerX - (doorWidth + segmentWidth) * 0.5f, FloorTopY + WallHeight * 0.5f, z),
                new Vector3(segmentWidth, WallHeight, WallThickness), wallMaterial);
            AddBox(root, name + "_B", new Vector3(centerX + (doorWidth + segmentWidth) * 0.5f, FloorTopY + WallHeight * 0.5f, z),
                new Vector3(segmentWidth, WallHeight, WallThickness), wallMaterial);
        }
        if (doorway)
            AddBox(root, name + "_Verga", new Vector3(centerX, FloorTopY + WallHeight - 0.18f, z),
                new Vector3(doorWidth, 0.36f, WallThickness), wallMaterial);
    }

    private static void AddXWall(Transform root, string name, float x, float centerZ, float depth, bool doorway)
    {
        float doorWidth = doorway ? Mathf.Min(2.6f, depth * 0.55f) : 0f;
        float segmentDepth = (depth - doorWidth) * 0.5f;
        if (segmentDepth > 0.02f)
        {
            AddBox(root, name + "_A", new Vector3(x, FloorTopY + WallHeight * 0.5f, centerZ - (doorWidth + segmentDepth) * 0.5f),
                new Vector3(WallThickness, WallHeight, segmentDepth), wallMaterial);
            AddBox(root, name + "_B", new Vector3(x, FloorTopY + WallHeight * 0.5f, centerZ + (doorWidth + segmentDepth) * 0.5f),
                new Vector3(WallThickness, WallHeight, segmentDepth), wallMaterial);
        }
        if (doorway)
            AddBox(root, name + "_Verga", new Vector3(x, FloorTopY + WallHeight - 0.18f, centerZ),
                new Vector3(WallThickness, 0.36f, doorWidth), wallMaterial);
    }

    private static void AddBox(Transform root, string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(root, false);
        box.transform.position = position;
        box.transform.localScale = size;
        Renderer renderer = box.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
    }

    private static void AddRevoltsExhibits(Transform root)
    {
        AddBox(root, "TMP_Expositor_Revoltas_01", new Vector3(-4.3f, FloorTopY + 0.55f, 8f),
            new Vector3(1.4f, 1.1f, 1.1f), furnitureMaterial);
        AddBox(root, "TMP_Expositor_Revoltas_02", new Vector3(0f, FloorTopY + 0.55f, 12f),
            new Vector3(1.4f, 1.1f, 1.1f), furnitureMaterial);
        AddBox(root, "TMP_Expositor_Revoltas_03", new Vector3(4.3f, FloorTopY + 0.55f, 8f),
            new Vector3(1.4f, 1.1f, 1.1f), furnitureMaterial);
    }

    private static void AddIndustrialExhibits(Transform root, float x, float z, string prefix)
    {
        float offset = prefix == "TMP_RI2" ? 2.3f : 4.5f;
        AddBox(root, prefix + "_Vitrine_01", new Vector3(x - offset, FloorTopY + 0.55f, z + 2f),
            new Vector3(1.8f, 1.1f, 1.2f), furnitureMaterial);
        AddBox(root, prefix + "_Vitrine_02", new Vector3(x + offset, FloorTopY + 0.55f, z - 2f),
            new Vector3(1.8f, 1.1f, 1.2f), furnitureMaterial);
    }

    private static void AddSecurityFurniture(Transform root)
    {
        AddBox(root, "TMP_Balcao_Seguranca", new Vector3(0f, FloorTopY + 0.55f, 60f),
            new Vector3(5f, 1.1f, 1.1f), accentMaterial);
        AddBox(root, "TMP_Console_Seguranca_01", new Vector3(-3.5f, FloorTopY + 1.1f, 63f),
            new Vector3(1.4f, 2.2f, 0.45f), furnitureMaterial);
        AddBox(root, "TMP_Console_Seguranca_02", new Vector3(0f, FloorTopY + 1.1f, 63f),
            new Vector3(1.4f, 2.2f, 0.45f), furnitureMaterial);
        AddBox(root, "TMP_Console_Seguranca_03", new Vector3(3.5f, FloorTopY + 1.1f, 63f),
            new Vector3(1.4f, 2.2f, 0.45f), furnitureMaterial);
    }

    private static void AddBathroomFixtures(Transform root)
    {
        for (int i = 0; i < 3; i++)
        {
            float x = 8f + i * 2f;
            AddBox(root, "TMP_Banheiro_Lavatorio_" + (i + 1), new Vector3(x, FloorTopY + 0.55f, 47.5f),
                new Vector3(1.1f, 1.1f, 0.7f), furnitureMaterial);
        }
        AddBox(root, "TMP_Banheiro_Divisoria_01", new Vector3(11f, FloorTopY + 1.15f, 42f),
            new Vector3(0.15f, 2.3f, 3.4f), wallMaterial);
        AddBox(root, "TMP_Banheiro_Divisoria_02", new Vector3(13f, FloorTopY + 1.15f, 42f),
            new Vector3(0.15f, 2.3f, 3.4f), wallMaterial);
    }

    private static void AddTemporaryBathroomHidingSpot(Transform root)
    {
        Vector3 cabinet = new Vector3(8.6f, FloorTopY + 0.95f, 43.4f);
        AddBox(root, "TMP_Armario_Esconderijo_Corpo", cabinet,
            new Vector3(1.1f, 1.9f, 0.9f), furnitureMaterial);
        AddBox(root, "TMP_Armario_Esconderijo_Porta", cabinet + new Vector3(0f, 0f, 0.48f),
            new Vector3(0.92f, 1.72f, 0.08f), accentMaterial);
        AddBox(root, "TMP_Armario_Esconderijo_Puxador", cabinet + new Vector3(0.32f, 0f, 0.55f),
            new Vector3(0.06f, 0.18f, 0.06f), furnitureMaterial);

        GameObject interaction = new GameObject("TMP_Esconderijo_Banheiro");
        interaction.transform.SetParent(root, false);
        interaction.transform.position = new Vector3(8.6f, FloorTopY + 0.9f, 44.3f);
        SphereCollider trigger = interaction.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.1f;
        interaction.AddComponent<Interactable>();
        Act2HidingSpot spot = interaction.AddComponent<Act2HidingSpot>();
        spot.Configure(new Vector3(8.6f, FloorTopY, 43.4f), new Vector3(8.6f, FloorTopY, 45f),
            "ESCONDER-SE NO ARMÁRIO");
    }

    private static void AddLibraryShelves(Transform root)
    {
        for (int row = 0; row < 3; row++)
        {
            float z = 5f + row * 3f;
            AddBox(root, "TMP_Estante_Biblioteca_" + (row + 1), new Vector3(32f, FloorTopY + 1.4f, z),
                new Vector3(0.65f, 2.8f, 2.2f), accentMaterial);
        }
    }

    private static void AddEthanList(Transform root)
    {
        AddBox(root, "TMP_Posto_Ethan", new Vector3(-2.3f, FloorTopY + 0.45f, 5f),
            new Vector3(0.85f, 0.9f, 0.65f), furnitureMaterial);
        AddMissionNode(root, "TMP_Assumir_Posto", new Vector3(-2.3f, FloorTopY + 0.9f, 5f),
            "assumir_posto", "posto_ethan", "ASSUMIR SEU POSTO", "ETHAN",
            "Ethan assume seu posto com o colar já recuperado do esconderijo. Ele trouxe a lista que preparou durante a noite e se prepara para procurar informações na Sala das Revoltas.");
        AddMissionNode(root, "TMP_Ler_Lista", new Vector3(-2.3f, FloorTopY + 0.9f, 5f),
            "ler_lista_ethan", "lista_ethan", "LER A LISTA QUE ETHAN CARREGA", "ELISA — LISTA DE ETHAN",
            "Elisa encontra a lista que Ethan traz consigo e decide procurar por ele. A lista aponta a Sala das Revoltas como o lugar mais lógico para começar a busca.");
    }
    private static void AddFirstDayMissionInteractions(Transform root)
    {
        // Pontos de interação provisórios para tornar jogável a sequência conhecida
        // de Ethan. Pistas específicas e o tipo do pertence continuam indefinidos.
        AddMissionNode(root, "TMP_Interacao_Expositor_Revoltas",
            new Vector3(0f, FloorTopY + 0.9f, 12f), "investigar_sala_revoltas", "expositor_central",
            "EXAMINAR EXPOSITOR", "Expositor central",
            "Elisa compara o expositor central com a lista de Ethan. A consulta fica registrada nas anotações do inventário.",
            investigationNote: "Expositor central — consulta registrada.");
        AddMissionNode(root, "TMP_Interacao_Expositor_Oeste",
            new Vector3(-4.3f, FloorTopY + 1.15f, 8f), "investigar_sala_revoltas", "expositor_oeste",
            "EXAMINAR EXPOSITOR", "Expositor à esquerda",
            "Elisa confere o expositor à esquerda e registra a consulta na lista de Ethan.",
            investigationNote: "Expositor à esquerda — consulta registrada.");
        AddMissionNode(root, "TMP_Interacao_Expositor_Leste",
            new Vector3(4.3f, FloorTopY + 1.15f, 8f), "investigar_sala_revoltas", "expositor_leste",
            "EXAMINAR EXPOSITOR", "Expositor à direita",
            "Elisa confere o expositor à direita e guarda a anotação para a conversa com Ethan.",
            investigationNote: "Expositor à direita — consulta registrada.");
        AddMissionNode(root, "TMP_Saida_Museu", new Vector3(0, FloorTopY + 1, -6f),
            "encerrar_dia", "saida", "ENCERRAR O DIA", "Fim do turno",
            "Ethan encerra o dia. Elisa vai escrever as cartas para mobilizar os trabalhadores. Ele deve agir normalmente enquanto ela prepara o plano.");

        AddHandMirrorOnStand(root, "TMP_EspelhoDeMao_Elisa", new Vector3(-5.9f, FloorTopY, 9f));
        AddMissionNode(root, "TMP_Interacao_Elisa_Pistas",
            new Vector3(-5.9f, FloorTopY + 1f, 9f), "conversar_elisa_pistas", "elisa_pistas",
            "CONVERSAR PELO ESPELHO DE MÃO", "ELISA",
            "ETHAN — Elisa? Você encontrou a minha lista?\n\nELISA — Encontrei. Comecei pela Sala das Revoltas e deixei as anotações com você.");

        AddCleanerProxy(root, new Vector3(2.1f, FloorTopY, 21f));
        AddMissionNode(root, "TMP_Interacao_Faxineira",
            new Vector3(2.1f, FloorTopY + 0.9f, 21f), "ouvir_faxineira", "pedido_faxineira",
            "FALAR COM A FAXINEIRA", "FAXINEIRA",
            "A faxineira cobra a ajuda que deu a Ethan. Ela ameaça contar aos superiores que ouviu um guarda falando de assuntos estranhos e que Ethan estava agindo de forma suspeita. Com medo das consequências, ele aceita ajudá-la a conseguir um objeto pessoal de um guarda.");

        AddBox(root, "TMP_Apoio_Objeto_Guarda", new Vector3(-10f, FloorTopY + 0.38f, 45f),
            new Vector3(1.1f, 0.75f, 0.8f), accentMaterial);
        AddBox(root, "TMP_Objeto_Pessoal_Guarda", new Vector3(-10f, FloorTopY + 0.85f, 45f),
            new Vector3(0.3f, 0.18f, 0.22f), furnitureMaterial);
        var personalItem = AddMissionNode(root, "TMP_Interacao_Objeto_Pessoal_Guarda",
            new Vector3(-10f, FloorTopY + 0.85f, 45f), "conseguir_objeto_guarda", "pertence_guarda_provisorio",
            "PEGAR OBJETO PESSOAL", "OBJETO DO GUARDA",
            "Ethan encontra o objeto pessoal pedido pela faxineira na segunda sala da Revolução Industrial e o guarda consigo.",
            Act2MissionFlow.GuardBelonging);
        personalItem.collectedVisual = root.Find("TMP_Objeto_Pessoal_Guarda").gameObject;

        AddMissionNode(root, "TMP_Entrega_Faxineira", new Vector3(2.1f, FloorTopY + 0.9f, 21f),
            "entregar_objeto_faxineira", "devolver_pertence", "ENTREGAR O PERTENCE", "FAXINEIRA",
            "ETHAN — Trouxe o que você pediu.\n\nFAXINEIRA — Pode deixar comigo.");

        AddMissionNode(root, "TMP_Interacao_Elisa_FimDoDia",
            new Vector3(-5.9f, FloorTopY + 1f, 9f), "conversar_elisa_fim_dia", "elisa_fim_do_dia",
            "CONVERSAR PELO ESPELHO DE MÃO", "ELISA",
            "Ethan diz que está com medo e que a situação no museu está ficando perigosa. Elisa conta que vai escrever cartas para reunir trabalhadores e trabalhadoras para um ataque à fábrica. Ela ficará sem contato por sete dias e voltará antes do ataque para explicar o plano e tentar criar uma conexão. Pede que Ethan aja normalmente durante esses sete dias para evitar suspeitas. Ela quer que ele conheça o plano caso uma troca de corpos aconteça de forma repentina.");
    }

    private static Act2MissionInteractable AddMissionNode(Transform parent, string name, Vector3 position,
        string stepId, string interactionId, string prompt, string title, string response,
        string inventoryReward = "", string investigationNote = "")
    {
        GameObject nodeObject = new GameObject(name);
        nodeObject.transform.SetParent(parent, false);
        nodeObject.transform.position = position;
        SphereCollider trigger = nodeObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.25f;
        nodeObject.AddComponent<Interactable>();
        Act2MissionInteractable missionNode = nodeObject.AddComponent<Act2MissionInteractable>();
        missionNode.Configure(stepId, interactionId, prompt, title, response, inventoryReward, investigationNote);
        return missionNode;
    }

    private static void AttachInventoryToPlayer()
    {
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player == null) return;
        Act2Inventory inventory = player.GetComponent<Act2Inventory>();
        if (inventory == null) inventory = player.gameObject.AddComponent<Act2Inventory>();
        inventory.AddStartingItem("Colar de Elisa");
    }

    private static void AddHandMirrorOnStand(Transform parent, string name, Vector3 position)
    {
        AddBox(parent, name + "_Suporte", position + Vector3.up * 0.33f,
            new Vector3(0.72f, 0.66f, 0.58f), accentMaterial);

        GameObject mirror = new GameObject(name);
        mirror.transform.SetParent(parent, false);
        mirror.transform.position = position + Vector3.up * 0.82f;
        mirror.transform.rotation = Quaternion.Euler(0f, 0f, -12f);

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "Cabo_EspelhoDeMao";
        handle.transform.SetParent(mirror.transform, false);
        handle.transform.localPosition = new Vector3(0f, -0.34f, 0f);
        handle.transform.localScale = new Vector3(0.055f, 0.2f, 0.055f);
        handle.GetComponent<Renderer>().sharedMaterial = accentMaterial;
        Object.Destroy(handle.GetComponent<Collider>());

        GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rim.name = "Aro_EspelhoDeMao";
        rim.transform.SetParent(mirror.transform, false);
        rim.transform.localPosition = new Vector3(0f, 0.07f, 0f);
        rim.transform.localScale = new Vector3(0.48f, 0.58f, 0.09f);
        rim.GetComponent<Renderer>().sharedMaterial = accentMaterial;
        Object.Destroy(rim.GetComponent<Collider>());

        GameObject glass = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        glass.name = "Vidro_EspelhoDeMao";
        glass.transform.SetParent(mirror.transform, false);
        glass.transform.localPosition = new Vector3(0f, 0.07f, -0.025f);
        glass.transform.localScale = new Vector3(0.39f, 0.48f, 0.045f);
        glass.GetComponent<Renderer>().sharedMaterial = furnitureMaterial;
        Object.Destroy(glass.GetComponent<Collider>());
    }

    private static void AddCleanerProxy(Transform parent, Vector3 position)
    {
        GameObject cleaner = new GameObject("TMP_Faxineira_Provisoria");
        cleaner.transform.SetParent(parent, false);
        cleaner.transform.position = position;
        CreateProxyPart(cleaner.transform, "Corpo", new Vector3(0f, 0.95f, 0f),
            new Vector3(0.55f, 1.15f, 0.36f), furnitureMaterial);
        CreateProxyPart(cleaner.transform, "Cabeca", new Vector3(0f, 1.72f, 0f),
            new Vector3(0.34f, 0.34f, 0.34f), accentMaterial);
    }

    private static void CreateProxyPart(Transform parent, string name, Vector3 localPosition,
        Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Object.Destroy(part.GetComponent<Collider>());
    }

    private static void PlaceExistingGuards(Transform blockoutRoot)
    {
        GameObject[] sceneRoots = SceneManager.GetActiveScene().GetRootGameObjects();
        foreach (GameObject sceneRoot in sceneRoots)
        {
            MuseumGuard[] guards = sceneRoot.GetComponentsInChildren<MuseumGuard>(true);
            foreach (MuseumGuard guard in guards)
            {
                if (guard == null || guard.gameObject == blockoutRoot.gameObject)
                    continue;

                Vector3 destination = guard.transform.position;
                string label = guard.GuardName;
                if (label.Contains("Corredor 3")) destination = new Vector3(3f, destination.y, -3f);
                else if (label.Contains("Revoltas")) destination = new Vector3(5.5f, destination.y, 9f);
                else if (label.Contains("Seguranca") || label.Contains("Segurança")) destination = new Vector3(-12.8f, destination.y, 44.8f);

                guard.transform.SetParent(blockoutRoot, true);
                guard.transform.position = destination;
                guard.SetWatchDirection(label.Contains("Revoltas") ? 270f : label.Contains("Corredor 3") ? 180f : 90f);
                ConfigurePatrol(guard, blockoutRoot);
            }
        }
    }

    private static void ConfigurePatrol(MuseumGuard guard, Transform root)
    {
        Vector2[] positions;
        float initialPause;
        if (guard.GuardName.Contains("Corredor 3"))
        {
            positions = new[] { new Vector2(3, 0), new Vector2(-3, 0), new Vector2(-3, -4), new Vector2(3, -4) };
            initialPause = 2f;
        }
        else if (guard.GuardName.Contains("Revoltas"))
        {
            positions = new[] { new Vector2(5.4f, 11), new Vector2(3, 13.5f), new Vector2(-3, 13.5f),
                new Vector2(-5.4f, 11), new Vector2(-5.4f, 7), new Vector2(-3, 4.5f),
                new Vector2(3, 4.5f), new Vector2(5.4f, 7) };
            initialPause = 4.5f;
        }
        else
        {
            // Sai da sala do objeto e volta: a ausência cria uma janela de busca.
            positions = new[] { new Vector2(-11, 42), new Vector2(-7.2f, 45), new Vector2(-2, 45),
                new Vector2(-2, 49), new Vector2(-2, 45), new Vector2(-7.2f, 45), new Vector2(-12.8f, 44.8f) };
            initialPause = 3f;
        }
        var routeRoot = new GameObject("Rota_" + guard.name);
        routeRoot.transform.SetParent(root, false);
        var points = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var point = new GameObject("Parada_" + (i + 1));
            point.transform.SetParent(routeRoot.transform, false);
            point.transform.position = new Vector3(positions[i].x, FloorTopY, positions[i].y);
            points[i] = point.transform;
        }
        var agent = guard.GetComponent<NavMeshAgent>();
        if (agent == null) agent = guard.gameObject.AddComponent<NavMeshAgent>();
        if (NavMesh.SamplePosition(guard.transform.position, out var hit, 2f, NavMesh.AllAreas))
        {
            agent.baseOffset = guard.transform.position.y - hit.position.y;
            agent.Warp(hit.position);
        }
        var patrol = guard.GetComponent<MuseumPassiveGuard>();
        if (patrol == null) patrol = guard.gameObject.AddComponent<MuseumPassiveGuard>();
        patrol.Configure(points, initialPause);
    }

    private static void AddRoomLighting(Transform root)
    {
        AddPointLight(root, "TMP_Luz_Corredor3", 0f, 2.7f, -3f, 11f);
        AddPointLight(root, "TMP_Luz_Revoltas", 0f, 2.7f, 9f, 16f);
        AddPointLight(root, "TMP_Luz_Corredor1", 0f, 2.7f, 21f, 11f);
        AddPointLight(root, "TMP_Luz_RI1", 0f, 2.7f, 33f, 16f);
        AddPointLight(root, "TMP_Luz_Corredor2", 0f, 2.7f, 45f, 11f);
        AddPointLight(root, "TMP_Luz_Seguranca", 0f, 2.7f, 59f, 16f);
        AddPointLight(root, "TMP_Luz_Banheiro", 10f, 2.7f, 45f, 11f);
        AddPointLight(root, "TMP_Luz_RI2", -10f, 2.7f, 45f, 11f);
        AddPointLight(root, "TMP_Luz_Biblioteca", 33f, 2.7f, 9f, 14f);
    }

    private static void AddPointLight(Transform root, string name, float x, float y, float z, float range)
    {
        GameObject lightObject = new GameObject(name);
        lightObject.transform.SetParent(root, false);
        lightObject.transform.position = new Vector3(x, y, z);
        Light roomLight = lightObject.AddComponent<Light>();
        roomLight.type = LightType.Point;
        roomLight.range = range;
        roomLight.intensity = 1.4f;
        roomLight.color = new Color(1f, 0.93f, 0.8f);
    }
}

public static class Act2DistractionProps
{
    public static void Create(Transform parent, Vector3 position, Material material)
    {
        for (int i = 0; i < 2; i++)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = "Caixa_Arremessavel_Distracao";
            item.tag = "Throwable";
            item.transform.SetParent(parent, true);
            item.transform.position = position + Vector3.right * (i * 0.65f);
            item.transform.localScale = Vector3.one * 0.48f;
            if (material != null) item.GetComponent<Renderer>().sharedMaterial = material;
            var body = item.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            item.AddComponent<NoiseEmitter>();
        }
    }
}
