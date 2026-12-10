
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Instala a gameplay da primeira parte no mapa final do museu.
/// O cenário vem do FBX; este componente só cria os pontos de missão,
/// guardas, patrulhas, câmeras e distrações necessários para jogar.
/// </summary>
public static class Act2FinalMuseumGameplay
{
    private const string SceneName = "Primeira Parte";
    private const string MapName = "Museu_Ato2Novo1";
    private const string RuntimeName = "ACT2_FINAL_GAMEPLAY_RUNTIME";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == SceneName) Ensure();
    }

    public static void Ensure()
    {
        if (GameObject.Find(MapName) == null || GameObject.Find(RuntimeName) != null) return;

        AttachInventory();
        GameObject runtime = new GameObject(RuntimeName);
        Transform root = runtime.transform;

        AddMissionNode(root, "Posto_Ethan_Final", new Vector3(17.2f, 0.32f, 14.0f),
            "assumir_posto", "posto_ethan_final", "ASSUMIR SEU POSTO", "ETHAN",
            "Ethan assume o turno no museu com o colar escondido e a lista preparada durante a noite.");

        AddMissionNode(root, "Lista_Ethan_Final", new Vector3(18.3f, 0.32f, 14.0f),
            "ler_lista_ethan", "lista_ethan_final", "LER A LISTA", "ELISA — LISTA DE ETHAN",
            "Elisa encontra a lista e decide começar a busca pela Sala das Revoltas, onde as pistas fazem mais sentido.");

        AddMissionNode(root, "Pista_Rotunda_A", new Vector3(14.3f, 0.35f, 1.3f),
            "investigar_sala_revoltas", "expositor_rotunda_a", "EXAMINAR EXPOSITOR", "PISTA DA SALA DAS REVOLTAS",
            "Elisa encontra uma referência aos registros dos trabalhadores e anota a pista na lista.", "", "Registro dos trabalhadores — pista anotada.");

        AddMissionNode(root, "Pista_Rotunda_B", new Vector3(19.3f, 0.35f, -8.4f),
            "investigar_sala_revoltas", "expositor_rotunda_b", "EXAMINAR EXPOSITOR", "PISTA DA SALA DAS REVOLTAS",
            "Um expositor menciona a circulação de documentos entre a fábrica e o museu.", "", "Documentos entre fábrica e museu — pista anotada.");

        AddMissionNode(root, "Pista_Rotunda_C", new Vector3(23.3f, 0.35f, -5.0f),
            "investigar_sala_revoltas", "expositor_rotunda_c", "EXAMINAR EXPOSITOR", "PISTA DA SALA DAS REVOLTAS",
            "A terceira pista aponta para a segunda sala da Revolução Industrial.", "", "Referência à segunda sala da R.I. — pista anotada.");

        Vector3 mirrorPosition = FindMapMirrorPosition();
        GameObject mirrorInteraction = new GameObject("Interacao_Espelho_Do_Mapa");
        mirrorInteraction.transform.SetParent(root, false);
        mirrorInteraction.transform.position = mirrorPosition;
        SphereCollider mirrorTrigger = mirrorInteraction.AddComponent<SphereCollider>();
        mirrorTrigger.isTrigger = true;
        mirrorTrigger.radius = 0.35f;
        mirrorInteraction.AddComponent<Interactable>();
        mirrorInteraction.AddComponent<Act2MapMirrorInteraction>();

        AddMissionNode(root, "Espelho_Conexao_Final", mirrorPosition,
            "ativar_conexao_espelho", "espelho_conexao_final", "OLHAR O ESPELHO", "ETHAN",
            "Com o colar consigo, Ethan se aproxima do espelho. O reflexo começa a mudar e Elisa assume o controle de seu corpo.");

        AddMissionNode(root, "Espelho_Retorno_Final", mirrorPosition,
            "retornar_ethan_espelho", "espelho_retorno_final", "VOLTAR AO ESPELHO", "ELISA",
            "As pistas estão anotadas. Elisa procura o reflexo de Ethan; a conexão muda e ele volta a controlar o próprio corpo.");

        AddMissionNode(root, "Espelho_Pistas_Final", mirrorPosition,
            "conversar_elisa_pistas", "espelho_pistas_final", "CONVERSAR PELO ESPELHO DE MÃO", "ELISA",
            "ETHAN — Elisa, você encontrou a minha lista?\n\nELISA — Encontrei. As pistas começam nesta sala e apontam para a segunda R.I.");

        Vector3 cleanerFeet = new Vector3(-8.85f, -0.52f, 6.45f);
        Vector3 cleanerInteraction = cleanerFeet + Vector3.up * 0.87f;
        AddCleaner(root, cleanerFeet);

        AddMissionNode(root, "Faxineira_Final", cleanerInteraction,
            "ouvir_faxineira", "faxineira_final", "FALAR COM A FAXINEIRA", "FAXINEIRA",
            "A faxineira cobra a ajuda que deu a Ethan e ameaça falar com os superiores. Ela pede um objeto pessoal de um guarda.");

        AddBox(root, "Objeto_Pessoal_Guarda_Final", new Vector3(23.67f, 0.37f, 1.09f),
            new Vector3(0.28f, 0.18f, 0.22f), new Color(0.55f, 0.28f, 0.10f));

        Act2MissionInteractable item = AddMissionNode(root, "Interacao_Objeto_Guarda_Final", new Vector3(23.67f, 0.45f, 1.09f),
            "conseguir_objeto_guarda", "pertence_guarda_final", "PEGAR OBJETO PESSOAL", "OBJETO DO GUARDA",
            "Ethan recolhe o pertence na Sala das Revoltas sem chamar a atenção dos guardas.", Act2MissionFlow.GuardBelonging);

        item.collectedVisual = root.Find("Objeto_Pessoal_Guarda_Final").gameObject;

        AddMissionNode(root, "Entrega_Faxineira_Final", cleanerInteraction,
            "entregar_objeto_faxineira", "entregar_pertence_final", "ENTREGAR O PERTENCE", "FAXINEIRA",
            "ETHAN — Trouxe o que você pediu.\n\nFAXINEIRA — Agora estamos quites.");

        AddMissionNode(root, "Espelho_Final_Dia", mirrorPosition,
            "conversar_elisa_fim_dia", "espelho_fim_dia_final", "CONVERSAR PELO ESPELHO DE MÃO", "ELISA",
            "Ethan admite que está com medo. Elisa explica que vai escrever cartas, sumir por sete dias e voltar antes do ataque à fábrica.");

        AddMissionNode(root, "Encerrar_Dia_Final", new Vector3(17.2f, 0.32f, 14.0f),
            "encerrar_dia", "encerrar_dia_final", "ENCERRAR O DIA", "FIM DO TURNO",
            "Ethan volta ao posto e age normalmente enquanto Elisa prepara a mobilização dos trabalhadores.");

        AddThrowable(root, "Distração_Entrada", new Vector3(-5.5f, 0.45f, -6.5f));
        AddThrowable(root, "Distração_Rotunda", new Vector3(15.8f, 0.45f, -4.8f));
        AddThrowable(root, "Distração_Segunda_RI", new Vector3(-3.5f, 0.45f, 12.2f));

        InstallGuards(root);
        InstallRevoltsPatrols(root);
        InstallCircularRoomEntrance(root);
        InstallCameras(root);
        InstallCaptions(root);
        BindExhibitMarkers(root);
        PlacePlayerAtCorridor3();
    }

    private static Act2MissionInteractable AddMissionNode(Transform parent, string name, Vector3 position,
        string step, string id, string prompt, string title, string response, string reward = "", string note = "")
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        SphereCollider trigger = go.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.15f;
        go.AddComponent<Interactable>();
        Act2MissionInteractable node = go.AddComponent<Act2MissionInteractable>();
        node.Configure(step, id, prompt, title, response, reward, note);
        return node;
    }

    private static void AttachInventory()
    {
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player == null) return;
        Act2Inventory inventory = player.GetComponent<Act2Inventory>();
        if (inventory == null) inventory = player.gameObject.AddComponent<Act2Inventory>();
        inventory.AddStartingItem("Colar de Elisa");
    }

    private static void BindExhibitMarkers(Transform root)
    {
        string[] nodes = { "Pista_Rotunda_A", "Pista_Rotunda_B", "Pista_Rotunda_C" };
        string[] exhibits = {
            "Vishhhh:Primeiro_atooooooo:SM_HSHFabricCover_B.mo3",
            "Vishhhh:Primeiro_atooooooo:SM_HSHFabricCover_B.mo6",
            "Vishhhh:Primeiro_atooooooo:SM_HSHFabricCover_B.mo4"
        };

        Renderer[] renderers = GameObject.Find(MapName).GetComponentsInChildren<Renderer>();

        for (int i = 0; i < nodes.Length; i++)
        {
            Transform node = root.Find(nodes[i]);

            foreach (Renderer exhibit in renderers)
            {
                if (exhibit.name != exhibits[i]) continue;

                node.GetComponent<Act2MissionInteractable>().AnchorMarkerTo(exhibit);

                Vector3 towardPath = new Vector3(18.92f, exhibit.bounds.center.y, -2.09f) - exhibit.bounds.center;
                towardPath.Normalize();

                Vector3 edge = exhibit.bounds.ClosestPoint(exhibit.bounds.center + towardPath * 4f);
                node.position = new Vector3(edge.x, 0.35f, edge.z) + towardPath * 0.25f;
                break;
            }
        }
    }

    private static Vector3 FindMapMirrorPosition()
    {
        Transform map = GameObject.Find(MapName).transform;

        foreach (Renderer part in map.GetComponentsInChildren<Renderer>())
        {
            if (part.name == "Vishhhh:pDisc2")
            {
                Vector3 position = part.bounds.center;
                position.y = Mathf.Min(position.y, 0.8f);
                return position;
            }
        }

        Debug.LogWarning("Superfície do espelho não encontrada. Usando a posição medida no FBX final.");
        return new Vector3(16.73f, 0.71f, -4.60f);
    }

    private static void AddCleaner(Transform root, Vector3 position)
    {
        GameObject go = new GameObject("Faxineira_Final");
        go.transform.SetParent(root, false);
        go.transform.position = position;

        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(go.transform, false);
        body.transform.localPosition = Vector3.up * 0.85f;
        body.transform.localScale = new Vector3(0.4f, 0.8f, 0.4f);
        body.GetComponent<Renderer>().sharedMaterial = NewMaterial(new Color(0.18f, 0.25f, 0.29f));
        Object.Destroy(body.GetComponent<Collider>());

        var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.transform.SetParent(go.transform, false);
        head.transform.localPosition = Vector3.up * 1.75f;
        head.transform.localScale = Vector3.one * 0.28f;
        head.GetComponent<Renderer>().sharedMaterial = NewMaterial(new Color(0.72f, 0.53f, 0.38f));
        Object.Destroy(head.GetComponent<Collider>());

        var apron = GameObject.CreatePrimitive(PrimitiveType.Cube);
        apron.name = "Avental_Faxineira";
        apron.transform.SetParent(go.transform, false);
        apron.transform.localPosition = new Vector3(0f, 1.0f, -0.2f);
        apron.transform.localScale = new Vector3(0.46f, 0.62f, 0.12f);
        apron.GetComponent<Renderer>().sharedMaterial = NewMaterial(new Color(0.38f, 0.47f, 0.52f));
        Object.Destroy(apron.GetComponent<Collider>());

        var mop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mop.name = "Esfregao_Faxineira";
        mop.transform.SetParent(go.transform, false);
        mop.transform.localPosition = new Vector3(0.45f, 0.75f, 0.08f);
        mop.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        mop.transform.localScale = new Vector3(0.035f, 0.65f, 0.035f);
        mop.GetComponent<Renderer>().sharedMaterial = NewMaterial(new Color(0.30f, 0.20f, 0.12f));
        Object.Destroy(mop.GetComponent<Collider>());
    }

    private static void AddBox(Transform root, string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = NewMaterial(color);
    }

    private static void AddThrowable(Transform root, string name, Vector3 position)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.tag = "Throwable";
        go.transform.SetParent(root, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(0.38f, 0.38f, 0.38f);
        go.GetComponent<Renderer>().sharedMaterial = NewMaterial(new Color(0.42f, 0.27f, 0.14f));

        Rigidbody body = go.AddComponent<Rigidbody>();
        body.mass = 0.8f;
        body.isKinematic = true;
        go.AddComponent<NoiseEmitter>();
    }

    private static void InstallGuards(Transform root)
    {
        MuseumGuard[] guards = Object.FindObjectsByType<MuseumGuard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int index = 0;

        foreach (MuseumGuard guard in guards)
        {
            if (guard == null || guard.transform.IsChildOf(root)) continue;

            guard.gameObject.SetActive(true);

            string guardLabel = guard.GuardName.ToLowerInvariant();
            int role = guardLabel.Contains("revoltas") ? 1 :
                (guardLabel.Contains("segur") ? 2 : 0);

            Vector3[] starts = {
                new Vector3(-8f, -0.51f, -5f),
                new Vector3(19f, -0.51f, -5f),
                new Vector3(-7f, -0.51f, 9f)
            };

            Vector3 start = starts[role];
            Vector3 floorStart = new Vector3(start.x, -0.52f, start.z);

            if (NavMesh.SamplePosition(floorStart, out NavMeshHit hit, 0.75f, NavMesh.AllAreas))
                guard.transform.position = hit.position;

            guard.SetWatchDirection(role == 1 ? 180f : role == 2 ? 90f : 0f);

            NavMeshAgent agent = guard.GetComponent<NavMeshAgent>();
            if (agent == null) agent = guard.gameObject.AddComponent<NavMeshAgent>();

            agent.updatePosition = true;
            agent.updateRotation = true;
            agent.baseOffset = 0.01f;

            MuseumPassiveGuard patrol = guard.GetComponent<MuseumPassiveGuard>();
            if (patrol == null) patrol = guard.gameObject.AddComponent<MuseumPassiveGuard>();

            Vector3[] route = role == 1
                ? new[] {
                    new Vector3(22f, -0.52f, -2f),
                    new Vector3(21f, -0.52f, 1f),
                    new Vector3(17f, -0.52f, 1f),
                    new Vector3(16f, -0.52f, -4f),
                    new Vector3(20f, -0.52f, -5f)
                }
                : role == 2
                    ? new[] {
                        new Vector3(-10f, -0.52f, 8f),
                        new Vector3(-3f, -0.52f, 8f),
                        new Vector3(-3f, -0.52f, 13f),
                        new Vector3(-10f, -0.52f, 13f)
                    }
                    : new[] {
                        new Vector3(-10f, -0.52f, -7f),
                        new Vector3(-3f, -0.52f, -7f),
                        new Vector3(-3f, -0.52f, -3f),
                        new Vector3(-10f, -0.52f, -3f)
                    };

            Transform routeRoot = new GameObject("Rota_Final_" + index).transform;
            routeRoot.SetParent(root, false);

            Transform[] points = new Transform[route.Length];

            for (int i = 0; i < route.Length; i++)
            {
                GameObject point = new GameObject("Parada_" + i);
                point.transform.SetParent(routeRoot, false);
                point.transform.position = route[i];
                points[i] = point.transform;
            }

            patrol.Configure(points, 2.5f + index);

            if (NavMesh.SamplePosition(new Vector3(guard.transform.position.x, -0.52f, guard.transform.position.z), out NavMeshHit guardFloor, 0.75f, NavMesh.AllAreas))
            {
                float originalOffset = -0.51f - guardFloor.position.y;
                agent.baseOffset = 0.01f;
                agent.Warp(guardFloor.position + Vector3.up * originalOffset);
            }

            if (guard.GetComponent<Act2GuardGrounding>() == null)
                guard.gameObject.AddComponent<Act2GuardGrounding>();

            index++;
            if (index >= 3) break;
        }
    }

    private static void InstallCameras(Transform root)
    {
        Transform map = GameObject.Find(MapName).transform;

        foreach (Renderer housing in map.GetComponentsInChildren<Renderer>())
        {
            if (!housing.enabled || housing.name.IndexOf("Camera", System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            if (housing.GetComponentInChildren<SecurityCamera>() != null) continue;

            AddCamera(housing, 9f);
        }
    }

    public static bool IsRevoltsSafeZone(Vector3 position)
    {
        if (SceneManager.GetActiveScene().name != SceneName || GameObject.Find(MapName) == null) return false;

        Vector3 delta = position - new Vector3(18.92f, 0f, -2.09f);

        return position.y > -1f && position.y < 4f &&
            delta.x * delta.x + delta.z * delta.z < 3.5f * 3.5f;
    }

    private static void InstallRevoltsPatrols(Transform root)
    {
        MuseumGuard original = null;

        foreach (MuseumGuard guard in Object.FindObjectsByType<MuseumGuard>(FindObjectsSortMode.None))
            if (guard.GuardName.ToLowerInvariant().Contains("revoltas")) { original = guard; break; }

        if (original == null) return;

        MuseumGuard second = Object.Instantiate(original, root);
        second.name = "Guarda_Revoltas_Ronda_2";

        MuseumGuard[] pair = { original, second };

        for (int g = 0; g < pair.Length; g++)
        {
            Transform[] points = new Transform[16];

            for (int i = 0; i < points.Length; i++)
            {
                float angle = (i * 22.5f + g * 180f) * Mathf.Deg2Rad;

                Vector3 point = new Vector3(
                    18.92f + Mathf.Cos(angle) * 6.2f,
                    -0.52f,
                    -2.09f + Mathf.Sin(angle) * 6.2f
                );

                if (NavMesh.SamplePosition(point, out NavMeshHit hit, 0.7f, NavMesh.AllAreas))
                    point = hit.position;

                points[i] = new GameObject("Ronda_Revoltas_" + g + "_" + i).transform;
                points[i].SetParent(root, false);
                points[i].position = point;
            }

            NavMeshAgent agent = pair[g].GetComponent<NavMeshAgent>();
            agent.enabled = false;
            pair[g].transform.position = points[0].position;
            agent.enabled = true;

            pair[g].GetComponent<MuseumPassiveGuard>().Configure(points, 2f + g * 3f);
        }
    }

    private static void AddCamera(Renderer housing, float range)
    {
        if (housing == null) return;

        GameObject mount = new GameObject("Vigilancia_" + housing.name);

        Vector3 direction = housing.transform.forward;

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector3.forward;

        direction.Normalize();

        Vector3 lensPosition = housing.bounds.ClosestPoint(
            housing.bounds.center + direction * (housing.bounds.extents.magnitude + 0.01f));

        mount.transform.SetPositionAndRotation(
            lensPosition,
            Quaternion.LookRotation(direction, Vector3.up));

        mount.transform.SetParent(housing.transform, true);

        SecurityCamera camera = mount.AddComponent<SecurityCamera>();
        camera.BindToHousing(housing.transform);

        bool revoltsCamera = housing.name.EndsWith("Camera6") ||
                             housing.name.EndsWith("Camera7");

        camera.ConfigureMuseum(
            revoltsCamera ? 7f : range,
            revoltsCamera ? 42f : 54f,
            4.2f);
    }

    private static void PlacePlayerAtCorridor3()
    {
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player == null) return;

        Vector3 spawn = player.transform.position;
        spawn.x = 17.2f;
        spawn.z = 14.0f;

        player.transform.SetPositionAndRotation(
            spawn,
            Quaternion.Euler(0f, 180f, 0f));

        Physics.SyncTransforms();
    }

    private static void InstallCircularRoomEntrance(Transform root)
    {
        Transform map = GameObject.Find(MapName).transform;

        foreach (MeshFilter filter in map.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.GetComponentInParent<SecurityCamera>() != null) continue;

            Renderer renderer = filter.GetComponent<Renderer>();
            if (renderer == null || filter.sharedMesh == null) continue;

            Bounds region = new Bounds(
                new Vector3(18.9f, 1f, -2.1f),
                new Vector3(18f, 6f, 18f));

            if (!region.Intersects(renderer.bounds)) continue;

            MeshCollider collider = filter.GetComponent<MeshCollider>();
            if (collider == null) collider = filter.gameObject.AddComponent<MeshCollider>();

            collider.convex = false;
            collider.sharedMesh = filter.sharedMesh;
            collider.isTrigger = false;
            collider.enabled = true;
        }

        AddCircularFloor(root);
        Act2InnerDoorClearance.Apply(map);
    }

    private static void AddCircularFloor(Transform root)
    {
        GameObject floorBackup = new GameObject("Piso_Sala_das_Revoltas_Plano");
        floorBackup.transform.SetParent(root, false);
        floorBackup.transform.position = new Vector3(18.9f, -0.56f, -2.1f);

        BoxCollider backupCollider = floorBackup.AddComponent<BoxCollider>();
        backupCollider.size = new Vector3(15.8f, 0.08f, 15.8f);
    }

    private static void InstallCaptions(Transform root)
    {
        Act2LocationCaption caption = root.gameObject.AddComponent<Act2LocationCaption>();

        AddCaptionRegion(caption, "CORREDOR 3", 14.95f, 19.42f, 6.4f, 23.46f);
        AddCaptionRegion(caption, "CORREDOR 4", 3.24f, 14.95f, 18.09f, 21.07f);
        AddCaptionRegion(caption, "CORREDOR 4", 3.24f, 7.58f, 13.69f, 18.09f);
        AddCaptionRegion(caption, "CORREDOR 5", -9.56f, -5.88f, -11.22f, 6.35f);
        AddCaptionRegion(caption, "CORREDOR 6", -5.64f, 10.2f, -4.24f, -0.72f);
        AddCaptionRegion(caption, "SEGUNDA PARTE DA R.I.", -12.27f, -2.5f, 6.57f, 15.27f);
        AddCaptionRegion(caption, "SEGUNDA PARTE DA R.I.", -2.5f, 7.58f, 9.79f, 13.53f);

        caption.AddCircularRoom(
            "SALA DAS REVOLTAS DA REVOLUÇÃO INDUSTRIAL",
            new Vector3(18.84f, 1f, -2.16f),
            8.6f,
            6f);
    }

    private static void AddCaptionRegion(Act2LocationCaption caption, string label,
        float minX, float maxX, float minZ, float maxZ)
    {
        caption.AddRoom(label, new Bounds(
            new Vector3((minX + maxX) * .5f, 1f, (minZ + maxZ) * .5f),
            new Vector3(maxX - minX, 6f, maxZ - minZ)));
    }

    private static Material NewMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material material = new Material(shader);
        material.color = color;

        return material;
    }
}

/// <summary>Mantém o root do guarda no mesmo plano do piso do NavMesh.</summary>
/// <summary>Aumenta a altura apenas onde a parede interna já permite passagem agachada.</summary>
public static class Act2InnerDoorClearance
{
    public static void Apply(Transform map)
    {
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        CharacterController controller = player != null ? player.GetComponent<CharacterController>() : null;

        if (controller == null) return;

        MeshCollider wall = null;

        foreach (MeshCollider candidate in map.GetComponentsInChildren<MeshCollider>())
            if (candidate.name == "Vishhhh:Primeiro_atooooooo:pTorus2") wall = candidate;

        if (wall == null || wall.sharedMesh == null || !wall.sharedMesh.isReadable) return;

        Physics.SyncTransforms();

        float scale = Mathf.Abs(player.transform.lossyScale.y);
        float radius = controller.radius * Mathf.Max(
            Mathf.Abs(player.transform.lossyScale.x),
            Mathf.Abs(player.transform.lossyScale.z));

        float standing = Mathf.Max(controller.height * scale, radius * 2f);
        float crouching = Mathf.Max(player.crouchingHeight * scale, radius * 2f);

        const float floor = -0.50f;

        Vector3 center = wall.bounds.center;
        float outer = Mathf.Max(wall.bounds.extents.x, wall.bounds.extents.z) + radius + 0.15f;
        float distance = 1.8f + radius * 2f;

        var openings = new List<Vector3>();

        for (int i = 0; i < 120; i++)
        {
            Vector3 direction = Quaternion.Euler(0, i * 3f, 0) * Vector3.forward;

            Vector3 start = center + direction * outer;
            start.y = floor;

            if (HitsWall(wall, start, radius, crouching, -direction, distance)) continue;
            if (!HitsWall(wall, start, radius, standing + 0.12f, -direction, distance)) continue;

            openings.Add(direction);
        }

        Mesh original = wall.sharedMesh;
        Mesh current = original;

        foreach (Vector3 direction in openings)
        {
            Vector3 opening = center + direction * (outer - distance * 0.5f);
            Vector3 tangent = Vector3.Cross(Vector3.up, direction);

            Mesh cut = BuildMeshWithOpening(
                current,
                wall.transform,
                opening,
                direction,
                tangent,
                floor + crouching - 0.05f,
                floor + standing + 0.15f,
                radius + 0.12f,
                distance * 0.5f,
                out int removed);

            if (cut == null) continue;

            if (current != original) Object.Destroy(current);
            current = cut;
        }

        if (current != original)
        {
            wall.sharedMesh = current;
            Physics.SyncTransforms();
        }

        Debug.Log("Passagem interna das Revoltas: " + openings.Count + " amostras de abertura com altura ajustada.");
    }

    private static bool HitsWall(MeshCollider wall, Vector3 feet, float radius, float height, Vector3 direction, float distance)
    {
        Vector3 bottom = feet + Vector3.up * radius;
        Vector3 top = feet + Vector3.up * (height - radius);

        foreach (RaycastHit hit in Physics.CapsuleCastAll(
            bottom, top, radius, direction, distance, ~0,
            QueryTriggerInteraction.Ignore))
        {
            if (hit.collider == wall) return true;
        }

        return false;
    }

    private static Mesh BuildMeshWithOpening(
        Mesh source,
        Transform meshTransform,
        Vector3 center,
        Vector3 direction,
        Vector3 tangent,
        float bottom,
        float top,
        float halfWidth,
        float halfDepth,
        out int removedTriangles)
    {
        List<Vector3> outputVertices = new List<Vector3>();
        List<int> outputTriangles = new List<int>();

        Vector3[] sourceVertices = source.vertices;
        int[] sourceTriangles = source.triangles;

        removedTriangles = 0;

        for (int i = 0; i < sourceTriangles.Length; i += 3)
        {
            List<Vector3> remaining = new List<Vector3>(3);

            for (int v = 0; v < 3; v++)
            {
                Vector3 world = meshTransform.TransformPoint(
                    sourceVertices[sourceTriangles[i + v]]) - center;

                remaining.Add(new Vector3(
                    Vector3.Dot(world, tangent),
                    world.y,
                    Vector3.Dot(world, direction)));
            }

            List<List<Vector3>> outsidePieces = new List<List<Vector3>>();

            List<Vector3> inside;
            List<Vector3> outside;

            SplitByOpeningPlane(remaining, 0, -halfWidth, false, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);

            SplitByOpeningPlane(remaining, 0, halfWidth, true, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);

            SplitByOpeningPlane(remaining, 1, bottom - center.y, false, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);

            SplitByOpeningPlane(remaining, 1, top - center.y, true, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);

            SplitByOpeningPlane(remaining, 2, -halfDepth, false, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);

            SplitByOpeningPlane(remaining, 2, halfDepth, true, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);

            float remainingArea = PolygonArea(remaining);
            if (remainingArea > 0.000001f) removedTriangles++;

            foreach (List<Vector3> polygon in outsidePieces)
            {
                if (polygon.Count < 3) continue;

                int first = outputVertices.Count;

                foreach (Vector3 point in polygon)
                {
                    Vector3 world = center +
                        tangent * point.x +
                        Vector3.up * point.y +
                        direction * point.z;

                    outputVertices.Add(meshTransform.InverseTransformPoint(world));
                }

                for (int p = 1; p < polygon.Count - 1; p++)
                {
                    outputTriangles.Add(first);
                    outputTriangles.Add(first + p);
                    outputTriangles.Add(first + p + 1);
                }
            }
        }

        if (removedTriangles == 0 || outputTriangles.Count == 0) return null;

        Mesh result = new Mesh { name = source.name + "_Abertura" };

        result.indexFormat = outputVertices.Count > 65535
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : source.indexFormat;

        result.SetVertices(outputVertices);
        result.SetTriangles(outputTriangles, 0);
        result.RecalculateBounds();

        return result;
    }

    private static void SplitByOpeningPlane(
        List<Vector3> polygon,
        int axis,
        float plane,
        bool keepLess,
        out List<Vector3> inside,
        out List<Vector3> outside)
    {
        inside = new List<Vector3>();
        outside = new List<Vector3>();

        if (polygon == null || polygon.Count == 0) return;

        for (int i = 0; i < polygon.Count; i++)
        {
            Vector3 a = polygon[i];
            Vector3 b = polygon[(i + 1) % polygon.Count];

            float av = axis == 0 ? a.x : axis == 1 ? a.y : a.z;
            float bv = axis == 0 ? b.x : axis == 1 ? b.y : b.z;

            bool aInside = keepLess ? av <= plane : av >= plane;
            bool bInside = keepLess ? bv <= plane : bv >= plane;

            if (aInside && bInside)
                inside.Add(b);
            else if (aInside && !bInside)
            {
                Vector3 cross = Vector3.LerpUnclamped(a, b, (plane - av) / (bv - av));
                inside.Add(cross);
                outside.Add(cross);
                outside.Add(b);
            }
            else if (!aInside && bInside)
            {
                Vector3 cross = Vector3.LerpUnclamped(a, b, (plane - av) / (bv - av));
                outside.Add(cross);
                inside.Add(cross);
                inside.Add(b);
            }
            else
                outside.Add(b);
        }
    }

    private static void AddPolygon(List<List<Vector3>> polygons, List<Vector3> polygon)
    {
        if (polygon != null && polygon.Count >= 3 && PolygonArea(polygon) > 0.000001f)
            polygons.Add(polygon);
    }

    private static float PolygonArea(List<Vector3> polygon)
    {
        if (polygon == null || polygon.Count < 3) return 0f;

        Vector3 sum = Vector3.zero;

        for (int i = 0; i < polygon.Count; i++)
            sum += Vector3.Cross(polygon[i], polygon[(i + 1) % polygon.Count]);

        return sum.magnitude * 0.5f;
    }
}

public sealed class Act2MapMirrorInteraction : MonoBehaviour
{
    private Renderer mirrorSurface;

    public bool CanReach(Transform player)
    {
        if (player == null) return false;

        if (mirrorSurface == null)
        {
            GameObject map = GameObject.Find("Museu_Ato2Novo1");

            if (map != null)
                foreach (Renderer part in map.GetComponentsInChildren<Renderer>())
                    if (part.name == "Vishhhh:pDisc2")
                    {
                        mirrorSurface = part;
                        break;
                    }
        }

        if (mirrorSurface == null) return false;

        Vector3 target = mirrorSurface.bounds.center;
        Vector3 toward = Vector3.ProjectOnPlane(target - player.position, Vector3.up);
        Vector3 facing = Vector3.ProjectOnPlane(player.forward, Vector3.up);

        if (toward.sqrMagnitude > 0.001f && Vector3.Angle(facing, toward) > 65f)
            return false;

        CharacterController body = player.GetComponent<CharacterController>();
        Vector3 origin = body != null ? body.bounds.center : player.position + Vector3.up;
        Vector3 ray = target - origin;

        foreach (RaycastHit hit in Physics.RaycastAll(
            origin, ray.normalized, ray.magnitude, ~0,
            QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == player || hit.transform.IsChildOf(player)) continue;
            if (hit.transform == mirrorSurface.transform || hit.transform.IsChildOf(mirrorSurface.transform)) continue;

            return false;
        }

        return true;
    }

    public static bool AllowsInteraction(Interactable item, Transform player)
    {
        Act2MapMirrorInteraction mirror = item.GetComponent<Act2MapMirrorInteraction>();
        if (mirror != null) return mirror.CanReach(player);

        Act2MissionInteractable node = item.GetComponent<Act2MissionInteractable>();

        if (node == null ||
            (node.StepId != "ativar_conexao_espelho" &&
             node.StepId != "retornar_ethan_espelho" &&
             node.StepId != "conversar_elisa_pistas" &&
             node.StepId != "conversar_elisa_fim_dia"))
            return true;

        mirror = Object.FindFirstObjectByType<Act2MapMirrorInteraction>();

        return mirror == null || mirror.CanReach(player);
    }

    private Act2MissionInteractable AvailableAction()
    {
        foreach (Act2MissionInteractable node in Act2MissionInteractable.Nodes)
        {
            if (node == null || !node.CanInteractNow) continue;

            if (node.StepId == "ativar_conexao_espelho" ||
                node.StepId == "retornar_ethan_espelho" ||
                node.StepId == "conversar_elisa_pistas" ||
                node.StepId == "conversar_elisa_fim_dia")
                return node;
        }

        return null;
    }

    public string Prompt
    {
        get
        {
            Act2MissionInteractable action = AvailableAction();
            return action != null ? action.GetPrompt() : "EXAMINAR ESPELHO";
        }
    }

    public void Interact()
    {
        Act2MissionFlow flow = Act2MissionFlow.Instance;

        if (flow == null || flow.IsFailed || Act2BodySwapTransition.IsPlaying) return;

        Act2MissionInteractable action = AvailableAction();

        if (action != null)
        {
            action.Interact();
            return;
        }

        PickupToastUI.Show(
            "ESPELHO DE MÃO",
            "Este é o espelho que conecta Ethan e Elisa.\n\nObjetivo atual:\n" +
            flow.CurrentObjective);
    }
}

public sealed class Act2GuardGrounding : MonoBehaviour
{
    private NavMeshAgent agent;
    private Renderer[] renderers;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    private void LateUpdate()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        Vector3 current = agent.nextPosition;
        float floorY = -0.515f;

        RaycastHit[] hits = Physics.RaycastAll(
            new Vector3(current.x, current.y + 4f, current.z),
            Vector3.down,
            8f,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);

        float nearest = float.PositiveInfinity;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider hitCollider = hits[i].collider;

            if (hitCollider == null ||
                hitCollider.transform == transform ||
                hitCollider.transform.IsChildOf(transform))
                continue;

            if (hits[i].distance < nearest)
            {
                nearest = hits[i].distance;
                floorY = hits[i].point.y;
            }
        }

        if (renderers != null && renderers.Length > 0)
        {
            float minY = float.PositiveInfinity;

            foreach (Renderer renderer in renderers)
                if (renderer != null && renderer.enabled)
                    minY = Mathf.Min(minY, renderer.bounds.min.y);

            if (!float.IsPositiveInfinity(minY))
            {
                float delta = floorY - minY;

                if (Mathf.Abs(delta) > 0.015f)
                    transform.position += Vector3.up * delta;
            }
        }

        agent.baseOffset = 0.01f;
        agent.nextPosition = transform.position;
    }
}
