
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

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
        if (scene.name != SceneName) return;
        // Um erro aqui não pode derrubar os outros scripts que esperam o carregamento da cena.
        try { Ensure(); }
        catch (System.Exception e) { Debug.LogException(e); }
    }

    public static void Ensure()
    {
        if (GameObject.Find(MapName) == null || GameObject.Find(RuntimeName) != null) return;

        // O museu do Ato 1 entra no lugar do mapa antigo (mesmo nome: o resto da montagem o encontra igual).
        Act2MuseumOfficialMap.Install();
        bool official = Act2MuseumOfficialMap.Active;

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

        // A faxineira ficava na ala oeste do mapa antigo; no museu do Ato 1 ela fica na galeria do meio.
        Vector3 cleanerFeet = official ? Act2MuseumOfficialMap.Ato1(-11.3f, 0f, 0.8f) : new Vector3(-8.85f, -0.52f, 6.45f);
        Vector3 cleanerInteraction = cleanerFeet + Vector3.up * 0.87f;
        AddCleaner(root, cleanerFeet);

        AddMissionNode(root, "Faxineira_Final", cleanerInteraction,
            "ouvir_faxineira", "faxineira_final", "FALAR COM A FAXINEIRA", "FAXINEIRA",
            "A faxineira cobra a ajuda que deu a Ethan e ameaça falar com os superiores. Ela pede um objeto pessoal de um guarda.");

        // O pertence era um bloco marrom solto no chão: agora é o quepe do guarda sobre uma mesinha de apoio.
        float capHeight = AddGuardBelonging(root, new Vector3(23.67f, 0f, 1.09f));

        Act2MissionInteractable item = AddMissionNode(root, "Interacao_Objeto_Guarda_Final", new Vector3(23.67f, capHeight, 1.09f),
            "conseguir_objeto_guarda", "pertence_guarda_final", "PEGAR OBJETO PESSOAL", "OBJETO DO GUARDA",
            "Ethan recolhe o pertence na Sala das Revoltas sem chamar a atenção dos guardas.", Act2MissionFlow.GuardBelonging);

        // O quepe é filho da mesinha (Transform.Find só olha os filhos diretos: antes dava erro aqui e a
        // Primeira Parte parava de montar no meio, sem guardas, câmeras nem HUD).
        Transform cap = root.Find("Mesinha_Pertence_Guarda/Objeto_Pessoal_Guarda_Final");
        if (cap != null) item.collectedVisual = cap.gameObject;

        AddMissionNode(root, "Entrega_Faxineira_Final", cleanerInteraction,
            "entregar_objeto_faxineira", "entregar_pertence_final", "ENTREGAR O PERTENCE", "FAXINEIRA",
            "ETHAN — Trouxe o que você pediu.\n\nFAXINEIRA — Agora estamos quites.");

        AddMissionNode(root, "Espelho_Final_Dia", mirrorPosition,
            "conversar_elisa_fim_dia", "espelho_fim_dia_final", "CONVERSAR PELO ESPELHO DE MÃO", "ELISA",
            "Ethan admite que está com medo. Elisa explica que vai escrever cartas, sumir por sete dias e voltar antes do ataque à fábrica.");

        AddMissionNode(root, "Encerrar_Dia_Final", new Vector3(17.2f, 0.32f, 14.0f),
            "encerrar_dia", "encerrar_dia_final", "ENCERRAR O DIA", "FIM DO TURNO",
            "Ethan volta ao posto e age normalmente enquanto Elisa prepara a mobilização dos trabalhadores.");

        AddThrowable(root, "Distração_Entrada", official ? OnFloor(Act2MuseumOfficialMap.Ato1(1.6f, 0f, 6.0f)) : new Vector3(-5.5f, 0.45f, -6.5f));
        // Antes ficava a 1 m do espelho (15,8; -4,8): o "PEGAR" da caixa disputava com o do espelho.
        AddThrowable(root, "Distração_Rotunda", new Vector3(19.4f, 0.45f, -1.6f));
        AddThrowable(root, "Distração_Segunda_RI", official ? OnFloor(Act2MuseumOfficialMap.Ato1(-9.0f, 0f, 13.3f)) : new Vector3(-3.5f, 0.45f, 12.2f));

        // O posto do Ethan era só um ponto no ar ("ASSUMIR SEU POSTO" flutuando): agora há uma mesa com a lista.
        AddPostDesk(root, new Vector3(17.2f, 0f, 14.0f));
        // O espelho de mão do mapa ficava solto na parede: um aparador embaixo segura o espelho.
        AddMirrorStand(root);

        EnsureGuardNavigation();
        InstallGuards(root);
        InstallRevoltsPatrols(root);
        InstallCircularRoomEntrance(root);
        InstallCameras(root);
        InstallCaptions(root);
        BindExhibitMarkers(root);
        PlacePlayerAtCorridor3();
        // Mesma atmosfera do museu do Ato 1 (tonemapping, cor, névoa e luz ambiente): os dois atos
        // se passam no mesmo museu e antes pareciam jogos diferentes.
        SceneVisualPolish.ApplyInterior(root.gameObject, museum: true);
    }

    /// <summary>Altura das caixinhas de distração (a mesma do mapa antigo).</summary>
    private static Vector3 OnFloor(Vector3 point) => new Vector3(point.x, 0.45f, point.z);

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
        // O museu do Ato 2 é furtividade: sem socos (o clique esquerdo dava golpes no meio do salão).
        // A fábrica (Segunda Parte) já fazia o mesmo em Act2FactoryGameplay.
        player.combatEnabled = false;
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
                if (!Act2MuseumOfficialMap.IsPiece(exhibit.name, exhibits[i])) continue;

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
            if (Act2MuseumOfficialMap.IsPiece(part.name, "Vishhhh:pDisc2"))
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

    /// <summary>
    /// Mesinha de apoio com o quepe de um guarda em cima (o "objeto pessoal" da faxineira). O quepe se chama
    /// "Objeto_Pessoal_Guarda_Final" porque é ele que some ao ser pego (collectedVisual). Retorna a altura do quepe.
    /// </summary>
    private static float AddGuardBelonging(Transform root, Vector3 at)
    {
        // Chão de verdade embaixo do ponto (o piso dessa sala não fica em y = 0).
        float floor = 0.28f;
        if (Physics.Raycast(new Vector3(at.x, 1.4f, at.z), Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore) &&
            hit.point.y > -0.6f && hit.point.y < 0.9f)
            floor = hit.point.y;

        GameObject table = new GameObject("Mesinha_Pertence_Guarda");
        table.transform.SetParent(root, false);
        table.transform.position = new Vector3(at.x, floor, at.z);
        Material wood = NewMaterial(new Color(0.33f, 0.20f, 0.11f));
        const float top = 0.62f;
        Piece(PrimitiveType.Cube, "Tampo", table.transform, new Vector3(0f, top, 0f), new Vector3(0.55f, 0.04f, 0.42f), wood, true);
        foreach (Vector2 leg in new[] { new Vector2(-0.23f, -0.17f), new Vector2(0.23f, -0.17f), new Vector2(-0.23f, 0.17f), new Vector2(0.23f, 0.17f) })
            Piece(PrimitiveType.Cube, "Perna", table.transform, new Vector3(leg.x, top * 0.5f, leg.y), new Vector3(0.04f, top, 0.04f), wood, false);

        GameObject cap = new GameObject("Objeto_Pessoal_Guarda_Final");
        cap.transform.SetParent(table.transform, false);
        cap.transform.localPosition = new Vector3(0.04f, top + 0.02f, -0.02f);
        cap.transform.localRotation = Quaternion.Euler(0f, 28f, 0f);
        Material navy = NewMaterial(new Color(0.08f, 0.11f, 0.2f));
        Piece(PrimitiveType.Cylinder, "Copa", cap.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.2f, 0.05f, 0.2f), navy, false);
        Piece(PrimitiveType.Cylinder, "Faixa", cap.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.205f, 0.02f, 0.205f), NewMaterial(new Color(0.03f, 0.03f, 0.04f)), false);
        Piece(PrimitiveType.Cube, "Aba", cap.transform, new Vector3(0f, 0.012f, 0.11f), new Vector3(0.16f, 0.012f, 0.08f), NewMaterial(new Color(0.02f, 0.02f, 0.02f)), false);
        Piece(PrimitiveType.Cube, "Distintivo", cap.transform, new Vector3(0f, 0.045f, 0.101f), new Vector3(0.035f, 0.035f, 0.006f), NewMaterial(new Color(0.78f, 0.6f, 0.22f)), false);
        return floor + top + 0.08f;
    }

    private static GameObject Piece(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    private static void AddThrowable(Transform root, string name, Vector3 position)
    {
        // Caixinha de madeira menor (antes um cubo de 38 cm que, carregado, cobria o corpo do Ethan).
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.tag = "Throwable";
        go.transform.SetParent(root, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(0.26f, 0.18f, 0.2f);
        go.GetComponent<Renderer>().sharedMaterial = NewMaterial(new Color(0.42f, 0.27f, 0.14f));
        Material band = NewMaterial(new Color(0.22f, 0.13f, 0.07f));
        foreach (float x in new[] { -0.36f, 0.36f })
        {
            GameObject strap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strap.name = "Cinta";
            strap.transform.SetParent(go.transform, false);
            strap.transform.localPosition = new Vector3(x, 0f, 0f);
            strap.transform.localScale = new Vector3(0.12f, 1.04f, 1.04f);
            strap.GetComponent<Renderer>().sharedMaterial = band;
            Object.Destroy(strap.GetComponent<Collider>());
        }

        Rigidbody body = go.AddComponent<Rigidbody>();
        body.mass = 0.8f;
        body.isKinematic = true;
        go.AddComponent<NoiseEmitter>();
    }

    /// <summary>Chão embaixo de um ponto (primeiro colisor sólido), ou a altura padrão do piso do mapa.</summary>
    private static float FloorBelow(Vector3 point, float fallback = -0.48f)
    {
        foreach (RaycastHit hit in Physics.RaycastAll(point + Vector3.up * 1.5f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
            if (hit.collider.GetComponentInParent<CharacterController>() == null && hit.point.y < point.y + 1.2f)
                return hit.point.y;
        return fallback;
    }

    private static GameObject Part(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = false)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.Destroy(go.GetComponent<Collider>());
        return go;
    }

    /// <summary>
    /// Mesa do posto do Ethan ao lado de onde ele começa (sem invadir parede: testa atrás, à esquerda, à direita
    /// e à frente). Os pontos "assumir posto", "ler a lista" e "encerrar o dia" passam para cima dela.
    /// </summary>
    private static void AddPostDesk(Transform root, Vector3 spawn)
    {
        float floor = FloorBelow(new Vector3(spawn.x, 0.5f, spawn.z));
        const float height = 0.78f;
        Vector3 half = new Vector3(0.85f, height * 0.5f, 0.35f);
        Vector3[] offsets = { Vector3.forward, Vector3.right, Vector3.left, Vector3.back };
        Vector3 center = Vector3.zero;
        Quaternion rotation = Quaternion.identity;
        bool found = false;
        foreach (float distance in new[] { 1.0f, 1.25f, 1.6f, 2.0f })
        {
            foreach (Vector3 offset in offsets)
            {
                Vector3 c = new Vector3(spawn.x, floor, spawn.z) + offset * distance;
                Quaternion r = Quaternion.LookRotation(-offset, Vector3.up);
                bool blocked = false;
                foreach (Collider hit in Physics.OverlapBox(c + Vector3.up * (half.y + 0.05f), half + new Vector3(0.1f, -0.02f, 0.1f), r, ~0, QueryTriggerInteraction.Ignore))
                    if (hit.GetComponentInParent<CharacterController>() == null) { blocked = true; break; }
                if (blocked) continue;
                center = c;
                rotation = r;
                found = true;
                break;
            }
            if (found) break;
        }
        if (!found)
        {
            // O objetivo manda ler a lista "sobre a mesa": a mesa precisa existir mesmo sem um encaixe perfeito.
            Debug.LogWarning("Act2: sem espaço livre ao lado do posto; a mesa foi colocada à frente do ponto inicial.");
            center = new Vector3(spawn.x, floor, spawn.z) + Vector3.back * 1.1f;
            rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
        }

        Transform desk = new GameObject("Mesa_Posto_Ethan").transform;
        desk.SetParent(root, false);
        desk.SetPositionAndRotation(center, rotation);
        Material wood = NewMaterial(new Color(0.34f, 0.2f, 0.11f));
        Material dark = NewMaterial(new Color(0.18f, 0.1f, 0.06f));
        Material paper = NewMaterial(new Color(0.93f, 0.9f, 0.8f));
        // Tampo e painel sólidos (o jogador não atravessa); pernas só visuais. O painel fica do lado do Ethan.
        Part(desk, "Tampo", new Vector3(0f, height - 0.025f, 0f), new Vector3(1.7f, 0.05f, 0.7f), wood, true);
        Part(desk, "Painel_Frontal", new Vector3(0f, height * 0.55f, -0.31f), new Vector3(1.6f, height * 0.7f, 0.03f), dark, true);
        foreach (float x in new[] { -0.8f, 0.8f })
            foreach (float z in new[] { -0.3f, 0.3f })
                Part(desk, "Perna", new Vector3(x, (height - 0.05f) * 0.5f, z), new Vector3(0.06f, height - 0.05f, 0.06f), dark);
        GameObject book = Part(desk, "Livro_De_Ponto", new Vector3(-0.45f, height + 0.025f, 0.05f), new Vector3(0.34f, 0.04f, 0.25f), dark);
        GameObject list = Part(desk, "Lista_Ethan", new Vector3(0.5f, height + 0.004f, 0.05f), new Vector3(0.21f, 0.004f, 0.29f), paper);
        list.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);

        // Pontos de interação em cima do que eles representam.
        MoveNode(root, "Posto_Ethan_Final", book.transform.position);
        MoveNode(root, "Encerrar_Dia_Final", book.transform.position);
        MoveNode(root, "Lista_Ethan_Final", list.transform.position);
    }

    private static void MoveNode(Transform root, string name, Vector3 position)
    {
        Transform node = root.Find(name);
        if (node != null) node.position = position + Vector3.up * 0.05f;
    }

    /// <summary>Aparador encostado na parede embaixo do espelho de mão do mapa (sem colisor: não corta a visão do espelho).</summary>
    private static void AddMirrorStand(Transform root)
    {
        GameObject map = GameObject.Find(MapName);
        if (map == null) return;
        Renderer disc = null;
        foreach (Renderer part in map.GetComponentsInChildren<Renderer>())
            if (Act2MuseumOfficialMap.IsPiece(part.name, "Vishhhh:pDisc2")) { disc = part; break; }
        if (disc == null) return;

        // Peças pequenas em volta do disco (vidro, moldura e cabo) formam o espelho.
        Bounds mirror = disc.bounds;
        foreach (Renderer part in map.GetComponentsInChildren<Renderer>())
        {
            Bounds b = part.bounds;
            if (b.size.magnitude > 0.9f) continue;
            Vector3 d = b.center - disc.bounds.center;
            if (d.magnitude < 0.45f) mirror.Encapsulate(b);
        }

        // Parede mais próxima: dela sai o aparador.
        Vector3 center = mirror.center;
        Vector3 normal = Vector3.zero;
        float best = 1.2f;
        foreach (Vector3 dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            foreach (RaycastHit hit in Physics.RaycastAll(center, dir, best, ~0, QueryTriggerInteraction.Ignore))
                if (hit.distance < best && hit.collider.GetComponentInParent<CharacterController>() == null &&
                    !mirror.Contains(hit.point))
                {
                    best = hit.distance;
                    normal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                }
        if (normal == Vector3.zero) return;

        float floor = FloorBelow(new Vector3(center.x, mirror.min.y, center.z) + normal * 0.25f);
        float top = mirror.min.y - 0.005f;
        float height = top - floor;
        if (height < 0.25f || height > 1.6f) return;

        Vector3 wallPoint = center - normal * best;
        Transform stand = new GameObject("Aparador_Espelho").transform;
        stand.SetParent(root, false);
        stand.position = new Vector3(wallPoint.x, floor, wallPoint.z) + normal * 0.2f;
        stand.rotation = Quaternion.LookRotation(normal, Vector3.up);
        Material wood = NewMaterial(new Color(0.3f, 0.17f, 0.09f));
        Material dark = NewMaterial(new Color(0.16f, 0.09f, 0.05f));
        Material cloth = NewMaterial(new Color(0.45f, 0.08f, 0.09f));
        Part(stand, "Tampo", new Vector3(0f, height - 0.02f, 0f), new Vector3(0.7f, 0.04f, 0.36f), wood);
        Part(stand, "Toalha", new Vector3(0f, height + 0.002f, 0f), new Vector3(0.5f, 0.004f, 0.3f), cloth);
        Part(stand, "Gaveta", new Vector3(0f, height - 0.11f, 0.005f), new Vector3(0.64f, 0.14f, 0.34f), dark);
        foreach (float x in new[] { -0.31f, 0.31f })
            foreach (float z in new[] { -0.14f, 0.14f })
                Part(stand, "Perna", new Vector3(x, (height - 0.04f) * 0.5f, z), new Vector3(0.045f, height - 0.04f, 0.045f), dark);
    }

    // Pontos por onde os guardas andam (saídas e rotas de InstallGuards).
    private static readonly Vector3[] GuardNavigationProbes =
    {
        new Vector3(-8f, -0.52f, -5f), new Vector3(19f, -0.52f, -5f), new Vector3(-7f, -0.52f, 9f),
        new Vector3(22f, -0.52f, -2f), new Vector3(17f, -0.52f, 1f), new Vector3(16f, -0.52f, -4f),
        new Vector3(-10f, -0.52f, 8f), new Vector3(-3f, -0.52f, 13f),
        new Vector3(-10f, -0.52f, -7f), new Vector3(-3f, -0.52f, -3f)
    };

    /// <summary>
    /// Os guardas ficavam "parados girando": a malha de navegação salva na cena não
    /// cobria o mapa atual, o NavMeshAgent ficava fora dela e a ronda nunca começava.
    /// Se a malha salva não alcança as rotas, gera outra em jogo a partir das colisões do mapa.
    /// </summary>
    private static void EnsureGuardNavigation()
    {
        int reachable = CountReachableProbes();
        if (reachable >= NavigationProbes.Length - 2) return;

        GameObject map = GameObject.Find(MapName);
        if (map == null) return;

        foreach (NavMeshSurface old in Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None))
            old.enabled = false;

        NavMeshSurface surface = map.GetComponent<NavMeshSurface>();
        if (surface == null) surface = map.AddComponent<NavMeshSurface>();
        surface.enabled = true;
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        // Mesmo tipo de agente dos guardas da cena.
        MuseumGuard anyGuard = Object.FindFirstObjectByType<MuseumGuard>(FindObjectsInactive.Include);
        NavMeshAgent guardAgent = anyGuard != null ? anyGuard.GetComponent<NavMeshAgent>() : null;
        if (guardAgent != null) surface.agentTypeID = guardAgent.agentTypeID;
        surface.BuildNavMesh();

        Debug.Log("[Ato 2] Malha de navegação do museu gerada em jogo: " + reachable + "/" +
            NavigationProbes.Length + " pontos de ronda alcançáveis antes, " +
            CountReachableProbes() + " depois.");
    }

    // Mesmos pontos no museu do Ato 1 (rotunda, Corredor 3, galeria da R.I., entrada e galeria do meio).
    private static Vector3[] OfficialNavigationProbes => new[]
    {
        new Vector3(22f, -0.52f, -2f), new Vector3(17f, -0.52f, 1f), new Vector3(16f, -0.52f, -4f), new Vector3(19f, -0.52f, -5f),
        new Vector3(17.2f, -0.52f, 12f),
        Act2MuseumOfficialMap.Ato1(-17.2f, 0f, 10.0f), Act2MuseumOfficialMap.Ato1(-12.6f, 0f, 13.8f),
        Act2MuseumOfficialMap.Ato1(-5.0f, 0f, 11.2f), Act2MuseumOfficialMap.Ato1(2.3f, 0f, 13.3f),
        Act2MuseumOfficialMap.Ato1(-11.3f, 0f, 0.8f)
    };

    private static Vector3[] NavigationProbes => Act2MuseumOfficialMap.Active ? OfficialNavigationProbes : GuardNavigationProbes;

    private static int CountReachableProbes()
    {
        int count = 0;
        foreach (Vector3 probe in NavigationProbes)
            if (NavMesh.SamplePosition(probe, out NavMeshHit _, 1.2f, NavMesh.AllAreas)) count++;
        return count;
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

            Vector3[] starts = Act2MuseumOfficialMap.Active
                ? new[] {
                    Act2MuseumOfficialMap.Ato1(-5.0f, 0f, 11.2f),   // entrada do museu
                    new Vector3(19f, -0.51f, -5f),                  // Sala das Revoltas
                    Act2MuseumOfficialMap.Ato1(-17.2f, 0f, 10.0f)   // galeria da R.I.
                }
                : new[] {
                    new Vector3(-8f, -0.51f, -5f),
                    new Vector3(19f, -0.51f, -5f),
                    new Vector3(-7f, -0.51f, 9f)
                };

            Vector3 start = starts[role];
            Vector3 floorStart = new Vector3(start.x, -0.52f, start.z);

            if (NavMesh.SamplePosition(floorStart, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                guard.transform.position = hit.position;

            guard.SetWatchDirection(role == 1 ? 180f : role == 2 ? 90f : 0f);

            NavMeshAgent agent = guard.GetComponent<NavMeshAgent>();
            if (agent == null) agent = guard.gameObject.AddComponent<NavMeshAgent>();

            agent.updatePosition = true;
            agent.updateRotation = true;
            agent.baseOffset = 0.01f;

            MuseumPassiveGuard patrol = guard.GetComponent<MuseumPassiveGuard>();
            if (patrol == null) patrol = guard.gameObject.AddComponent<MuseumPassiveGuard>();

            Vector3[] route = Act2MuseumOfficialMap.Active && role != 1 ? OfficialRoute(role) : role == 1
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

            if (NavMesh.SamplePosition(new Vector3(guard.transform.position.x, -0.52f, guard.transform.position.z), out NavMeshHit guardFloor, 1.5f, NavMesh.AllAreas))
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

    /// <summary>
    /// Rondas no museu do Ato 1: a do guarda da entrada no saguão (entre a vitrine da parede e o banco) e a do
    /// guarda da R.I. em volta da vitrine central da galeria, pelos corredores entre as vitrines.
    /// </summary>
    private static Vector3[] OfficialRoute(int role)
    {
        Vector3[] ato1 = role == 2
            ? new[] { new Vector3(-17.2f, 0f, 10.0f), new Vector3(-12.6f, 0f, 10.0f), new Vector3(-12.6f, 0f, 13.8f), new Vector3(-17.2f, 0f, 13.8f) }
            : new[] { new Vector3(-5.0f, 0f, 11.2f), new Vector3(2.3f, 0f, 11.2f), new Vector3(2.3f, 0f, 13.3f), new Vector3(-5.0f, 0f, 13.3f) };
        var route = new Vector3[ato1.Length];
        for (int i = 0; i < ato1.Length; i++)
        {
            Vector3 p = Act2MuseumOfficialMap.Ato1(ato1[i].x, 0f, ato1[i].z);
            route[i] = new Vector3(p.x, -0.52f, p.z);
        }
        return route;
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

        // O eixo "forward" das carcaças do FBX nem sempre aponta para a sala:
        // várias ficavam viradas para a parede e o cone sumia (alcance zero).
        Vector3 direction = ChooseCameraDirection(housing, range);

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

    /// <summary>
    /// Escolhe para onde a câmera do museu olha: a direção horizontal mais livre
    /// (preferindo o forward da carcaça), inclinada para baixo até o feixe
    /// alcançar o chão perto do fim do alcance.
    /// </summary>
    private static Vector3 ChooseCameraDirection(Renderer housing, float range)
    {
        Transform housingTransform = housing.transform;
        Vector3 center = housing.bounds.center;
        Vector3 preferred = Vector3.ProjectOnPlane(housingTransform.forward, Vector3.up);
        if (preferred.sqrMagnitude < 0.001f) preferred = Vector3.forward;
        preferred.Normalize();

        Vector3 best = preferred;
        float bestScore = float.MinValue;
        const int samples = 16;

        for (int i = 0; i < samples; i++)
        {
            Vector3 candidate = Quaternion.AngleAxis(i * 360f / samples, Vector3.up) * preferred;
            float free = FreeDistance(center, candidate, range * 1.6f, housingTransform);
            float alignment = Vector3.Dot(candidate, preferred);
            float score = Mathf.Min(free, range) + alignment * 1.5f + free * 0.15f;
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        float height = 2.6f;
        if (Physics.Raycast(center + Vector3.down * (housing.bounds.extents.y + 0.05f), Vector3.down,
                out RaycastHit floor, 12f, ~0, QueryTriggerInteraction.Ignore))
            height = floor.distance + housing.bounds.extents.y;

        float pitch = Mathf.Clamp(Mathf.Atan2(height, range * 0.62f) * Mathf.Rad2Deg, 14f, 42f);
        Vector3 side = Vector3.Cross(Vector3.up, best);
        return (Quaternion.AngleAxis(pitch, side) * best).normalized;
    }

    private static float FreeDistance(Vector3 origin, Vector3 direction, float maxDistance, Transform ignore)
    {
        float nearest = maxDistance;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, direction, maxDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == ignore || hit.transform.IsChildOf(ignore)) continue;
            if (hit.distance < nearest) nearest = hit.distance;
        }
        return nearest;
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

        if (Act2MuseumOfficialMap.Active)
        {
            // Salas do museu do Ato 1 (limites medidos no FBX e convertidos para esta cena).
            AddCaptionRegion(caption, "CORREDOR 3", 14.9f, 19.9f, 6.9f, 23.9f);
            AddCaptionRegion(caption, "GALERIA DA PRIMEIRA ERA", 20.0f, 30.8f, 9.2f, 13.8f);
            AddCaptionRegion(caption, "SEGUNDA PARTE DA R.I.", 30.7f, 40.1f, 7.0f, 18.0f);
            AddCaptionRegion(caption, "ENTRADA DO MUSEU", 33.7f, 37.8f, -3.2f, 7.0f);
            AddCaptionRegion(caption, "ENTRADA DO MUSEU", 27.2f, 33.7f, -3.2f, 0.5f);
            caption.AddCircularRoom(
                "SALA DAS REVOLTAS DA REVOLUÇÃO INDUSTRIAL",
                new Vector3(18.84f, 1f, -2.16f),
                8.6f,
                6f);
            return;
        }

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
                    if (Act2MuseumOfficialMap.IsPiece(part.name, "Vishhhh:pDisc2"))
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
