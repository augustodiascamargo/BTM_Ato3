using System.Collections.Generic;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.AI.Navigation;

/// <summary>
/// Missão das cartas na fábrica têxtil, fuga da área dos guardas junto ao portão de carga e transição
/// narrativa de Elisa. O prédio é o mapa oficial da fábrica do Ato 1 (Resources/OfficialFactory/FabricaTextil):
/// é o mesmo modelo do mapa antigo do Ato 2, só deslocado, então as coordenadas abaixo continuam valendo.
/// </summary>
public sealed class Act2FactoryGameplay : MonoBehaviour
{
    private PlayerController player;
    private CameraController orbit;
    private Act2Inventory inventory;
    private TMP_Text objective;
    private TMP_Text stealth;
    private TMP_Text checklist;
    private GameObject pausePanel;
    private bool paused;
    private bool conversation;
    private static bool resumeAtGuardArea;
    public bool Suspended => paused || conversation;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRetry() { resumeAtGuardArea = false; }
    public bool AllLettersDelivered => delivered.Count == 3;
    private readonly HashSet<int> delivered = new HashSet<int>();
    private readonly List<Act2FactoryRecipient> recipients = new List<Act2FactoryRecipient>();
    private readonly List<Material> materials = new List<Material>();
    private bool ended;
    private bool endingSequence;
    private bool officialMap;
    // Mapa oficial do Ato 1 = mapa antigo do Ato 2 + (40,385; 0; 0,67) (medido peça a peça nos dois FBX).
    public static readonly Vector3 OfficialMapOffset = new Vector3(-40.385f, 0f, -0.67f);
    public bool UsesOfficialMap => officialMap;
    public bool Ended => ended;
    public bool FirstDeliveriesComplete => delivered.Contains(0) && delivered.Contains(1);
    // Corredor do fundo, entre as salas e o portão de carga: área dos guardas (antes era o mezanino).
    public bool PlayerInRestrictedArea => player != null && InRestrictedArea(player.transform.position);
    public static bool InRestrictedArea(Vector3 p) => p.z > 4.3f && p.x > -55.5f && p.x < -33.5f;

    // Coordenadas do mapa FabricaTextil (piso em y = 0).
    public static readonly Vector3 Spawn = new Vector3(-45.3f, 0f, -8.6f);
    public static readonly Vector3 GuardAreaEntrance = new Vector3(-53.8f, 0f, 1.5f);
    public static readonly Vector3 ExitPoint = new Vector3(-44.6f, 0f, -11.3f);
    // 0: sala das máquinas • 1: sala das linhas • 2: outras fábricas (portão de carga)
    public static readonly Vector3[] WorkerSpots = { new Vector3(-42.2f, 0, 1.0f), new Vector3(-47.0f, 0, 0.2f), new Vector3(-41.8f, 0, 7.7f) };
    public static readonly Vector3[] GuardRoute =
    {
        new Vector3(-53.5f, 0f, 6.6f), new Vector3(-47f, 0f, 5.4f), new Vector3(-36f, 0f, 6.6f), new Vector3(-44f, 0f, 7.7f)
    };

    public void Begin(GameObject playerPrefab, RuntimeAnimatorController npcController)
    {
        Time.timeScale = 1f;
        BuildFactory();
        // O mapa do Ato 1 já tem luminárias próprias: só entra o som das máquinas.
        gameObject.AddComponent<Act2FactoryAtmosphere>().Build(transform, !officialMap);
        var rig = Instantiate(playerPrefab, transform);
        rig.name = "Elisa_Controles_Reutilizados";
        player = rig.GetComponentInChildren<PlayerController>();
        var body = player.GetComponent<CharacterController>();
        BTMSkirtClearance.Ensure(player.gameObject); // barris e caixotes não entram na saia da Elisa
        body.enabled = false;
        player.transform.position = Spawn + Vector3.up * (body.height * 0.5f - body.center.y + 0.08f);
        player.transform.rotation = Quaternion.identity;
        body.enabled = true;
        orbit = rig.GetComponentInChildren<CameraController>();
        orbit.transform.SetParent(rig.transform, true);
        orbit.target = player.transform;
        orbit.transform.position = player.transform.position + new Vector3(0, 2, -5);
        orbit.transform.rotation = Quaternion.Euler(15, 0, 0);
        ConfigureCamera();
        orbit.SyncOrbitToCurrentTransform();
        // Mesma atmosfera da fábrica do Ato 1 (luz ambiente, neblina e pós-processamento na câmera da Elisa).
        if (officialMap) SceneVisualPolish.ApplyInterior(gameObject, false);
        // Não há inimigos de combate nesta missão de cartas.
        player.attackDamage = 0;
        player.combatEnabled = false;
        Tint(player.gameObject, new Color(0.3f, 0.48f, 0.43f));
        inventory = rig.GetComponentInChildren<Act2Inventory>();
        if (inventory == null) inventory = rig.AddComponent<Act2Inventory>();
        inventory.AddStartingItem("Diário de Elisa");
        for (int i = 0; i < 3; i++) inventory.AddStartingItem(Letter(i));
        if (resumeAtGuardArea)
        {
            delivered.Add(0); delivered.Add(1);
            inventory.Remove(Letter(0)); inventory.Remove(Letter(1));
            body.enabled = false;
            player.transform.position = GuardAreaEntrance + Vector3.up * (body.height * 0.5f - body.center.y + 0.08f);
            body.enabled = true;
        }
        resumeAtGuardArea = false;
        BuildHud();
        // Mesmos modelos da fábrica do Ato 1 (Resources/FactoryStoryArt), com o tom da roupa variando.
        CreateWorker(0, "Trabalhadora — sala das máquinas", WorkerSpots[0], 200f, npcController, "OperariaFabrica", new Color(.69f, .79f, .93f));
        CreateWorker(1, "Trabalhadora — sala das linhas", WorkerSpots[1], 270f, npcController, "OperariaTextil", new Color(.98f, .83f, .73f));
        CreateWorker(2, "Trabalhadora — outras fábricas", WorkerSpots[2], 180f, npcController, "OperariaTextil", new Color(.82f, .95f, .79f));
        CreateGuard(npcController);
        Act2DistractionProps.Create(transform, new Vector3(-53.9f, 0.25f, -1.0f), null);
        Act2DistractionProps.Create(transform, new Vector3(-35.6f, 0.25f, -3.0f), null);
        Act2DistractionProps.Create(transform, new Vector3(-49.0f, 0.25f, 4.9f), null);
        // Trabalhadoras paradas longe de barris e caixotes (a saia atravessava os objetos).
        Physics.SyncTransforms();
        foreach (var recipient in recipients) BTMNpcClearance.PushOutOfProps(recipient.transform);
        CreateStation("Diario_Consulta", DiaryPosition(), false);
        CreateStation("Saida_Das_Entregas", new Vector3(-44.6f, 1f, -11.9f), true);
        RefreshObjective();
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    private string Letter(int id) => "Carta para " + (id == 0 ? "sala das máquinas" : id == 1 ? "sala das linhas" : "outras fábricas");

    public bool CanDeliver(int id) => id >= 0 && id < 3 && !ended && !Suspended && !delivered.Contains(id) && (id != 2 || FirstDeliveriesComplete);

    public bool IsDelivered(int id) => delivered.Contains(id);

    public bool CanReach(Collider target)
    {
        if (player == null || target == null || ended || paused) return false;
        var origin = player.GetComponent<CharacterController>().bounds.center;
        if (Vector3.Distance(origin, target.ClosestPoint(origin)) > 1.5f) return false;
        var delta = target.bounds.center - origin;
        foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == player.transform || hit.transform.IsChildOf(player.transform) ||
                hit.transform == target.transform || hit.transform.IsChildOf(target.transform)) continue;
            return false;
        }
        return true;
    }

    public void Deliver(Act2FactoryRecipient recipient)
    {
        if (recipient == null || !CanDeliver(recipient.Id) || PickupToastUI.IsOpen || Act2Inventory.IsOpen ||
            !CanReach(recipient.GetComponent<Collider>())) return;
        // Não permite iniciar a leitura modal para escapar de um flagrante no mesmo frame.
        foreach (var sensor in GetComponentsInChildren<Act2FactoryGuard>())
            if (sensor.DetectsPlayer()) { Fail(); return; }
        if (!inventory.Contains(Letter(recipient.Id))) return;
        StartCoroutine(DeliveryConversation(recipient));
    }

    private IEnumerator DeliveryConversation(Act2FactoryRecipient recipient)
    {
        conversation = true;
        var direction = player.transform.position - recipient.transform.position; direction.y = 0;
        if (direction.sqrMagnitude > 0.01f) recipient.transform.rotation = Quaternion.LookRotation(direction);
        string[] titles = { "ELISA", "TRABALHADORA", "ELISA" };
        // Falas dramatizam apenas intenções já presentes no roteiro, sem definir o plano do ataque.
        string[][] exchanges = {
            new[] { "Escrevi esta carta para quem quer mudar as coisas. Precisamos nos unir.",
                "Eu também quero mudança. Vou ficar com a carta.",
                "Espero que nossa luta traga resultados. Que não seja tudo em vão." },
            new[] { "Quero reunir os homens e as mulheres que desejam mudança. Trouxe uma carta para você.",
                "Pode contar comigo. Não sou a única que deseja um futuro diferente.",
                "Há trabalhadores que vão levar a mensagem para outras fábricas. Também preciso entregar a carta deles." },
            new[] { "Esta carta precisa chegar aos trabalhadores das outras fábricas.",
                "Eu vou levar a mensagem. Você precisa ter cuidado: esta é a área dos guardas.",
                "Obrigada. Vou sair sem chamar atenção." }
        };
        for (int i = 0; i < 3; i++)
        {
            // Conversa no balão de diálogo (nome na aba), como nos Atos 1 e 3.
            PickupToastUI.ShowSpeech(titles[i], exchanges[recipient.Id][i]);
            while (PickupToastUI.IsOpen) yield return null;
            if (ended) { conversation = false; yield break; }
        }
        inventory.Remove(Letter(recipient.Id));
        delivered.Add(recipient.Id);
        conversation = false;
        recipient.Delivered();
        RefreshObjective();
        if (FirstDeliveriesComplete && !AllLettersDelivered)
        {
            PickupToastUI.Show("Próximo destino: portão de carga", "As duas primeiras cartas foram entregues. O contato das outras fábricas espera junto ao portão de carga, no corredor do fundo.\n\nEsse corredor é a área dos guardas. Observe a ronda antes de atravessar. Agachar ajuda atrás dos caixotes, mas não torna Elisa invisível. Se for vista ali, a tentativa termina.\n\nPonto de retomada disponível: no game over, R volta à entrada do corredor.");
        }
    }

    public void UseStation(bool exit)
    {
        if (ended || Suspended || PickupToastUI.IsOpen || Act2Inventory.IsOpen) return;
        if (!exit)
        {
            PickupToastUI.Show("Diário de Elisa", "Elisa registra seus planos e desejos: reunir os trabalhadores e lutar por mudança. Espera que essa luta seja reconhecida e traga resultados; que nada disso seja em vão.\n\nEntregas realizadas: " + delivered.Count + "/3.");
            return;
        }
        if (!AllLettersDelivered)
        {
            PickupToastUI.Show("As cartas ainda precisam chegar", "Antes de sair, entregue as cartas aos trabalhadores das duas salas e ao contato de outras fábricas, junto ao portão de carga.");
            return;
        }
        ended = true;
        resumeAtGuardArea = false;
        endingSequence = true;
        LockControls();
        objective.text = "ENTREGAS CONCLUÍDAS\nElisa deixou a área dos guardas sem ser vista.";
        StartCoroutine(AfterLetters());
    }

    private void CreateStation(string name, Vector3 position, bool exit)
    {
        // Diário: um livro de capa de couro. Saída: área invisível ao pé da escada da entrada.
        var go = Block(name, position, exit ? new Vector3(3.4f, 2, 0.3f) : new Vector3(0.36f, 0.08f, 0.26f),
            Material(exit ? new Color(0.28f, 0.4f, 0.32f) : new Color(0.33f, 0.16f, 0.09f)));
        if (exit) go.GetComponent<Renderer>().enabled = false;
        go.AddComponent<Interactable>().promptOverride = exit ? "CONCLUIR AS ENTREGAS" : "CONSULTAR DIÁRIO";
        go.AddComponent<Act2FactoryStation>().Configure(this, exit);
    }

    private IEnumerator AfterLetters()
    {
        while (PickupToastUI.IsOpen) yield return null;
        new GameObject("Elisa_Sete_Dias_Depois", typeof(RectTransform)).AddComponent<Act2ElisaAfterLetters>();
    }

    public void Fail()
    {
        if (ended) return;
        player.GetComponent<PlayerHealth>()?.CaptureForAct2();
        ended = true;
        LockControls();
        PickupToastUI.DismissImmediately();
        // Tela de derrota comum aos três atos (antes: texto solto com [R] / [BACKSPACE]).
        BTMDefeatScreen.Show("Elisa foi vista",
            "Um guarda encontrou Elisa na área restrita.\nObserve as pausas da ronda e use as coberturas para atravessar.",
            () => Retry(FirstDeliveriesComplete), false,
            FirstDeliveriesComplete ? "Retomar antes dos guardas" : "Tentar novamente",
            FirstDeliveriesComplete ? "Recomeçar as entregas" : null, () => Retry(false));
    }

    private void Retry(bool resume)
    {
        resumeAtGuardArea = resume;
        Act2ElisaIntroduction.SkipOnNextLoad = true;
        Time.timeScale = 1;
        SceneManager.LoadScene(Act2ElisaIntroduction.ScenePath);
    }

    private void LockControls()
    {
        player.enabled = false;
        var interaction = player.GetComponent<PlayerInteraction>();
        interaction.HideInteractionPrompt(); interaction.enabled = false;
        player.GetComponent<PlayerPickup>().enabled = false;
        inventory.enabled = false;
        orbit.enabled = false;
        foreach (var patrol in GetComponentsInChildren<MuseumPassiveGuard>()) patrol.enabled = false;
        foreach (var animator in GetComponentsInChildren<Animator>()) animator.speed = 0;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        // Esc agora abre o menu de pausa comum aos três atos (BTMPauseMenu).
        if (paused) return;
        if (!ended && stealth != null)
        {
            // "DISCRETO / SENDO OBSERVADO" fica no orbe da HUD, igual aos outros atos (BTMHudStatus).
            // Este aviso só aparece dentro da área dos guardas.
            bool restricted = PlayerInRestrictedArea;
            var panel = stealth.transform.parent.gameObject;
            if (panel.activeSelf != restricted) panel.SetActive(restricted);
            stealth.text = "ÁREA DOS GUARDAS\nSer vista pelo guarda encerra a tentativa. Use as coberturas e observe a ronda.";
            stealth.color = new Color(1f, 0.78f, 0.52f);
        }
        if (ended && !endingSequence && !PickupToastUI.IsOpen && keyboard != null && keyboard.backspaceKey.wasPressedThisFrame)
            Retry(false); // R fica com a tela de derrota (BTMDefeatScreen)
    }

    private void TogglePause()
    {
        paused = !paused;
        if (pausePanel == null) pausePanel = Popup("PAUSA\n\nWASD — mover    |    Mouse — olhar\nCtrl — alternar agachamento    |    Shift — alternar corrida\nE — conversar / interagir    |    I — inventário\n\nEntregue as cartas e volte à escada da entrada sem ser vista na área dos guardas.\n\n[ESC] Continuar");
        pausePanel.SetActive(paused);
        Time.timeScale = paused ? 0 : 1;
        player.enabled = !paused;
        player.GetComponent<PlayerInteraction>().HideInteractionPrompt();
        player.GetComponent<PlayerInteraction>().enabled = !paused;
        player.GetComponent<PlayerPickup>().enabled = !paused;
        inventory.enabled = !paused;
        orbit.enabled = !paused;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }

    private void RefreshObjective()
    {
        objective.text = AllLettersDelivered
            ? "ELISA — CARTAS 3/3\nSaia da área dos guardas sem ser vista. Volte à escada da entrada e use E para sair."
            : FirstDeliveriesComplete
            ? "ELISA — CARTAS " + delivered.Count + "/3\nVá ao corredor do fundo. Entregue a última carta junto ao portão de carga sem ser vista.\nCtrl: agachar • E: entregar • I: cartas"
            : "ELISA — CARTAS " + delivered.Count + "/3\n" +
              (delivered.Contains(0) ? "Vá à sala das linhas, à esquerda da entrada." : delivered.Contains(1) ? "Vá à sala das máquinas, em frente à entrada." : "Encontre os trabalhadores: linhas à esquerda; máquinas em frente.") +
              "\nAproxime-se e pressione E para entregar.";
        foreach (var recipient in recipients) recipient.Refresh();
        if (checklist != null) checklist.text = "DESTINATÁRIOS\n" +
            (delivered.Contains(0) ? "✓" : "○") + " Sala das máquinas\n" +
            (delivered.Contains(1) ? "✓" : "○") + " Sala das linhas\n" +
            (delivered.Contains(2) ? "✓" : "○") + " Outras fábricas — portão de carga";
    }

    private Material Material(Color color)
    {
        var result = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        result.color = color; materials.Add(result); return result;
    }

    private GameObject Block(string name, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.SetParent(transform, false);
        go.transform.position = position; go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    private void BuildFactory()
    {
        // Mapa oficial da fábrica (o mesmo do Ato 1). O mapa antigo do Ato 2 fica só como reserva.
        var official = Resources.Load<GameObject>("OfficialFactory/FabricaTextil");
        officialMap = official != null;
        if (officialMap) BuildOfficialFactory(official);
        else
        {
            var prefab = Resources.Load<GameObject>("Act2/FabricaTextil");
            if (prefab != null) Instantiate(prefab, transform).name = "Fabrica_Textil";
            else Debug.LogError("Falta o mapa da fábrica (Resources/OfficialFactory/FabricaTextil ou Resources/Act2/FabricaTextil).");
        }
        var captions = gameObject.AddComponent<Act2LocationCaption>();
        captions.AddRoom("Entrada da fábrica", new Bounds(new Vector3(-45f, 1, -11.5f), new Vector3(5, 4, 5)));
        captions.AddRoom("Sala das linhas", new Bounds(new Vector3(-48.9f, 1, -0.3f), new Vector3(7.2f, 4, 8.8f)));
        captions.AddRoom("Sala das máquinas", new Bounds(new Vector3(-41.9f, 1, -1.2f), new Vector3(5.6f, 4, 7.2f)));
        captions.AddRoom("Área de bater ponto", new Bounds(new Vector3(-36.1f, 1, -0.5f), new Vector3(4.6f, 4, 9.5f)));
        captions.AddRoom("Portão de carga — área dos guardas", new Bounds(new Vector3(-44.5f, 1, 6.6f), new Vector3(21.5f, 4, 4.4f)));
        if (officialMap) BuildOfficialLighting();
        else
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.47f, 0.42f);
            var sun = new GameObject("Luz_Fabrica"); sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(50, -25, 0);
            var light = sun.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 0.7f;
            light.shadows = LightShadows.Soft;
        }
        Physics.SyncTransforms();
        var surface = gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        if (officialMap) { surface.overrideVoxelSize = true; surface.voxelSize = 0.1f; }
        surface.BuildNavMesh();
    }

    private readonly Dictionary<string, Vector3> mapPoints = new Dictionary<string, Vector3>();

    /// <summary>
    /// Monta o mapa oficial como a fábrica do Ato 1 monta (A1FactoryScene): paredes "Solid_" com colisão da malha,
    /// máquinas "Block_" com caixas e objetos do chão "Vis_" com caixas um pouco menores. As folhas das portas das
    /// salas ficam abertas e sem colisão (como no mapa antigo do Ato 2) e as portas da fachada são fechadas.
    /// </summary>
    private void BuildOfficialFactory(GameObject model)
    {
        var layout = Instantiate(model, transform);
        layout.name = "Fabrica_Textil_Oficial";
        layout.transform.SetPositionAndRotation(OfficialMapOffset, Quaternion.identity);
        layout.transform.localScale = Vector3.one;
        foreach (var node in layout.GetComponentsInChildren<Transform>(true))
            if (node.name.StartsWith("P_")) mapPoints[node.name.Substring(2)] = node.position;
        var doorLeaf = new System.Text.RegularExpressions.Regex("^(Solid_|Block_|Vis_)?[LR]_?[0-9]+$");
        foreach (var filter in layout.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || doorLeaf.IsMatch(filter.name)) continue;
            if (filter.name.StartsWith("Solid_"))
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            else if (filter.name.StartsWith("Block_") && filter.TryGetComponent<MeshRenderer>(out var renderer))
            {
                var bounds = renderer.bounds;
                var hull = new GameObject("Colisao_" + filter.name);
                hull.transform.SetParent(layout.transform, false);
                hull.transform.position = bounds.center;
                hull.AddComponent<BoxCollider>().size = Vector3.Max(bounds.size, Vector3.one * .07f);
            }
        }
        AddFloorPropColliders(layout);

        // A escada levava ao andar de cima, que não existe: vira só a saída da fábrica (como no mapa antigo).
        var stairs = new GameObject("Bloqueio_Escada", typeof(BoxCollider));
        stairs.transform.SetParent(layout.transform, false);
        stairs.transform.position = new Vector3(-44.6f, 2f, -13f);
        stairs.GetComponent<BoxCollider>().size = new Vector3(4.4f, 4f, 1.9f);
        stairs.layer = 2; // Ignore Raycast: segura a Elisa sem empurrar a câmera

        // Portas da fachada: lá fora não há nada. Fecha o vão e põe um fundo escuro atrás, como no Ato 1.
        var facade = new Bounds();
        bool hasFacade = false;
        foreach (string frame in new[] { "Solid_frame1", "Solid_frame" })
        {
            var node = FindDeep(layout.transform, frame);
            if (node == null || !node.TryGetComponent<Renderer>(out var frameRenderer)) continue;
            var b = frameRenderer.bounds;
            var seal = new GameObject("Bloqueio_" + frame, typeof(BoxCollider));
            seal.transform.SetParent(layout.transform, false);
            seal.transform.position = new Vector3(b.center.x, b.max.y * .5f, b.center.z);
            seal.GetComponent<BoxCollider>().size = new Vector3(b.size.x + .12f, b.max.y + .16f, .24f);
            if (hasFacade) facade.Encapsulate(b); else { facade = b; hasFacade = true; }
        }
        if (hasFacade && mapPoints.TryGetValue("Entrada", out var entrance) && mapPoints.TryGetValue("OlharEntrada", out var look))
        {
            var outside = (entrance - look).normalized;
            var backdrop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backdrop.name = "Fundo_Exterior_Fachada";
            backdrop.transform.SetParent(layout.transform, false);
            var backdropCollider = backdrop.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(backdropCollider); else DestroyImmediate(backdropCollider);
            var wall = facade.center + outside * 1.65f; wall.y = 2.5f;
            backdrop.transform.position = wall;
            backdrop.transform.rotation = Quaternion.LookRotation(outside);
            backdrop.transform.localScale = new Vector3(facade.size.x + 5f, 5.2f, .18f);
            var dark = Material(new Color(.012f, .014f, .017f));
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null) { dark.shader = unlit; dark.color = new Color(.012f, .014f, .017f); }
            backdrop.GetComponent<Renderer>().sharedMaterial = dark;
        }
    }

    private static Transform FindDeep(Transform root, string name)
    {
        foreach (var node in root.GetComponentsInChildren<Transform>(true))
            if (node.name == name) return node;
        return null;
    }

    /// <summary>Peças "Vis_" apoiadas no chão ganham uma caixa um pouco menor (igual ao Ato 1), longe dos pontos da missão.</summary>
    private void AddFloorPropColliders(GameObject layout)
    {
        var mission = new List<Vector3>(WorkerSpots) { Spawn, GuardAreaEntrance, ExitPoint, new Vector3(-50.6f, 0f, -8.0f) };
        mission.AddRange(GuardRoute);
        var parent = new GameObject("Colisao_Objetos_Do_Chao").transform;
        parent.SetParent(layout.transform, false);
        foreach (var renderer in layout.GetComponentsInChildren<MeshRenderer>())
        {
            string name = renderer.name;
            if (!name.StartsWith("Vis_") || name.StartsWith("Vis_Door") || name.StartsWith("Vis_WIN") ||
                name.StartsWith("Vis_okno") || name.StartsWith("Vis_lp") || name.StartsWith("Vis_Null") || name.StartsWith("Vis_f_"))
                continue;
            if (renderer.GetComponent<Collider>() != null) continue;
            var bounds = renderer.bounds;
            float footprint = Mathf.Max(bounds.size.x, bounds.size.z);
            if (bounds.min.y > .35f || bounds.size.y < .2f || bounds.size.y > 2.6f || footprint > 3f || bounds.size.magnitude < .25f)
                continue;
            bool nearMission = false;
            foreach (var point in mission)
            {
                var flat = new Vector3(point.x, bounds.center.y, point.z);
                if (bounds.SqrDistance(flat) < .9f * .9f) { nearMission = true; break; }
            }
            if (nearMission) continue;
            var hull = new GameObject("Colisao_" + name);
            hull.transform.SetParent(parent, false);
            hull.transform.position = bounds.center;
            hull.AddComponent<BoxCollider>().size = new Vector3(bounds.size.x * .85f, bounds.size.y, bounds.size.z * .85f);
        }
    }

    /// <summary>Luzes da fábrica do Ato 1 (mesmas posições e cores) e um reforço quente no corredor do portão de carga.</summary>
    private void BuildOfficialLighting()
    {
        var amber = new Color(1f, .77f, .53f);
        var workLight = new Color(1f, .88f, .73f);
        var steel = new Color(.62f, .78f, 1f);
        Lamp("LuzEntrada", 3.05f, 7.3f, 6.4f, amber, true);
        Lamp("LuzTecido", 2.95f, 7.6f, 7.3f, workLight, true);
        Lamp("LuzLinha", 2.95f, 8.8f, 7.8f, amber, true);
        Lamp("LuzCorredor", 3.15f, 7.8f, 6.6f, workLight, true);
        Lamp("LuzEscada", 3.20f, 5.8f, 5.7f, steel, false);
        // O mapa antigo tinha luminárias em todas as salas; aqui elas só completam onde o Ato 1 não ilumina.
        foreach (var p in Act2FactoryLamps.Points)
        {
            bool covered = false;
            foreach (var marker in new[] { "LuzEntrada", "LuzTecido", "LuzLinha", "LuzCorredor", "LuzEscada" })
                if (mapPoints.TryGetValue(marker, out var lamp) && (new Vector2(lamp.x - p.x, lamp.z - p.z)).sqrMagnitude < 16f) { covered = true; break; }
            if (covered) continue;
            var go = new GameObject("Luz_Complemento", typeof(Light));
            go.transform.SetParent(transform, false);
            go.transform.position = p;
            var light = go.GetComponent<Light>();
            light.type = LightType.Point; light.color = amber;
            light.intensity = 2.2f; light.range = 7.5f; light.shadows = LightShadows.None;
        }
    }

    private void Lamp(string marker, float height, float range, float intensity, Color color, bool shadow)
    {
        if (!mapPoints.TryGetValue(marker, out var point)) return;
        var lamp = new GameObject(marker, typeof(Light)).GetComponent<Light>();
        lamp.transform.SetParent(transform, false);
        lamp.transform.SetPositionAndRotation(point + Vector3.up * height, Quaternion.Euler(90, 0, 0));
        lamp.type = LightType.Spot;
        lamp.range = range; lamp.intensity = intensity; lamp.spotAngle = 108f; lamp.innerSpotAngle = 108f * .67f;
        lamp.color = color;
        lamp.shadows = shadow ? LightShadows.Soft : LightShadows.None;
        lamp.shadowStrength = .56f; lamp.shadowNormalBias = .22f;
    }

    /// <summary>
    /// Câmera como na fábrica do Ato 1: perto do ombro da Elisa e com colisão fina nos corredores. Antes ficava a
    /// 4,5 m e mirava 1,2 m acima do centro da cápsula de 3 m (quase 3 m do chão): parecia voar por cima dela.
    /// </summary>
    private void ConfigureCamera()
    {
        float feet = float.MaxValue, head = float.MinValue;
        foreach (var r in player.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!r.enabled) continue;
            feet = Mathf.Min(feet, r.bounds.min.y); head = Mathf.Max(head, r.bounds.max.y);
        }
        float height = head - feet;
        if (feet == float.MaxValue || height < 1.1f || height > 2.4f)
        {
            var body = player.GetComponent<CharacterController>();
            feet = body.bounds.min.y; height = 1.75f;
        }
        // Act2TeamCharacters troca o boneco pela Elisa com 92% da altura dele; a câmera mira na altura do ombro.
        float shoulder = feet + height * 0.92f * 0.79f;
        orbit.heightOffset = shoulder - player.transform.position.y;
        orbit.distance = 2.8f;
        orbit.collisionRadius = 0.18f;
        orbit.crouchHeightReduction = Mathf.Min(orbit.crouchHeightReduction, 0.35f);
        orbit.minPitch = Mathf.Max(orbit.minPitch, -25f);
        var view = orbit.GetComponent<Camera>();
        if (view != null) view.nearClipPlane = 0.08f;
        var target = player.transform.position + Vector3.up * orbit.heightOffset;
        orbit.transform.position = target - player.transform.forward * orbit.distance + Vector3.up * 0.4f;
        orbit.transform.rotation = Quaternion.LookRotation(target - orbit.transform.position);
    }

    /// <summary>O diário fica em cima dos caixotes perto da entrada (ou no chão, se o mapa mudar).</summary>
    private static Vector3 DiaryPosition()
    {
        var top = new Vector3(-50.6f, 3.5f, -8.0f);
        Physics.SyncTransforms();
        if (Physics.Raycast(top, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.06f;
        return new Vector3(-50.6f, 0.06f, -8.0f);
    }

    private GameObject Character(string name, Vector3 feet, Color color, RuntimeAnimatorController controller,
        string modelName = null, Color? clothing = null)
    {
        var go = new GameObject(name); go.transform.SetParent(transform, false);
        go.transform.position = feet + Vector3.up * 1.5f;
        var collider = go.AddComponent<CapsuleCollider>(); collider.height = 3; collider.radius = 0.45f;
        if (OfficialModel(go, modelName, controller, clothing)) return go;
        foreach (Transform child in player.transform)
        {
            if (child.GetComponentInChildren<SkinnedMeshRenderer>(true) == null) continue;
            Instantiate(child.gameObject, go.transform, false); break;
        }
        var sourceAnimator = player.GetComponent<Animator>();
        var animator = go.AddComponent<Animator>();
        animator.avatar = sourceAnimator.avatar; animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        Tint(go, color);
        return go;
    }

    /// <summary>
    /// Modelo da fábrica do Ato 1 (Resources/FactoryStoryArt) como filho, com Animator próprio e pés no chão
    /// (a raiz fica 1,5 m acima do chão, no centro da cápsula). Sem o modelo, cai no boneco antigo.
    /// </summary>
    private static bool OfficialModel(GameObject root, string modelName, RuntimeAnimatorController controller, Color? clothing)
    {
        if (string.IsNullOrEmpty(modelName)) return false;
        var model = Resources.Load<GameObject>("FactoryStoryArt/" + modelName);
        if (model == null || !model.TryGetComponent<Animator>(out var imported) || imported.avatar == null ||
            !imported.avatar.isValid || !imported.avatar.isHuman)
        {
            Debug.LogWarning("[Ato 2] Modelo da fábrica indisponível: " + modelName + " (usando o boneco antigo).");
            return false;
        }
        var visual = Instantiate(model, root.transform, false);
        visual.name = modelName;
        visual.transform.localPosition = Vector3.down * 1.5f;
        visual.transform.localRotation = Quaternion.identity;
        var animator = visual.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (clothing.HasValue)
        {
            var coloring = new MaterialPropertyBlock();
            coloring.SetColor("_BaseColor", clothing.Value);
            foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var shared = renderer.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                    if (shared[i] != null && (shared[i].name.Contains("_cloth") || shared[i].name.Contains("_apron")))
                        renderer.SetPropertyBlock(coloring, i);
            }
        }
        return true;
    }

    private static void Tint(GameObject go, Color color)
    {
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", color); properties.SetColor("_Color", color);
        foreach (var renderer in go.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.SetPropertyBlock(properties);
    }

    private void CreateWorker(int id, string name, Vector3 feet, float yaw, RuntimeAnimatorController controller,
        string modelName = null, Color? clothing = null)
    {
        var go = Character(name, feet, new Color(0.72f, 0.58f, 0.31f), controller, modelName, clothing);
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        go.AddComponent<Interactable>();
        var recipient = go.AddComponent<Act2FactoryRecipient>(); recipient.Configure(this, id);
        recipients.Add(recipient);
    }

    private void CreateGuard(RuntimeAnimatorController controller)
    {
        var go = Character("Guarda_Portao_De_Carga", GuardRoute[0], new Color(0.65f, 0.17f, 0.14f), controller, "GuardaFabrica1");
        var guard = go.AddComponent<MuseumGuard>(); guard.SetWatchDirection(90);
        var agent = go.AddComponent<NavMeshAgent>(); agent.baseOffset = 1.5f;
        if (NavMesh.SamplePosition(GuardRoute[0], out NavMeshHit hit, 1, NavMesh.AllAreas)) agent.Warp(hit.position);
        var points = new List<Transform>();
        foreach (var point in GuardRoute)
        {
            var waypoint = new GameObject("Parada_Ronda"); waypoint.transform.SetParent(transform, false);
            waypoint.transform.position = point; points.Add(waypoint.transform);
        }
        go.AddComponent<MuseumPassiveGuard>().Configure(points.ToArray(), 3f);
        go.AddComponent<Act2FactoryGuard>().Configure(this, guard, player.transform);
    }

    private void BuildHud()
    {
        var hud = new GameObject("Objetivo_Elisa", typeof(Canvas), typeof(CanvasScaler)); hud.transform.SetParent(transform, false);
        hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        hud.GetComponent<Canvas>().sortingOrder = 80;
        var scale = hud.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1920, 1080); scale.matchWidthOrHeight = 0.5f;
        var panel = new GameObject("Painel", typeof(RectTransform), typeof(Image)); panel.transform.SetParent(hud.transform, false);
        var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-24, -250); rect.sizeDelta = new Vector2(570, 180);
        panel.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.06f, 0.95f);
        objective = Text(panel.transform, 27);
        panel.AddComponent<Act2ObjectiveDisplay>().Configure(objective);
        var status = new GameObject("Furtividade", typeof(RectTransform), typeof(Image)); status.transform.SetParent(hud.transform, false);
        var statusRect = status.GetComponent<RectTransform>(); statusRect.anchorMin = statusRect.anchorMax = statusRect.pivot = new Vector2(0, 1);
        statusRect.anchoredPosition = new Vector2(24, -145); statusRect.sizeDelta = new Vector2(400, 150);
        status.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.06f, 0.92f);
        stealth = Text(status.transform, 24);
        var list = new GameObject("Lista_Entregas", typeof(RectTransform), typeof(Image)); list.transform.SetParent(hud.transform, false);
        var listRect = list.GetComponent<RectTransform>(); listRect.anchorMin = listRect.anchorMax = listRect.pivot = Vector2.one;
        listRect.anchoredPosition = new Vector2(-24, -442); listRect.sizeDelta = new Vector2(420, 150);
        list.GetComponent<Image>().color = new Color(0.04f, 0.05f, 0.06f, 0.85f);
        checklist = Text(list.transform, 23);
        // A lista faz parte do mesmo aviso temporário; o objetivo completo fica no Tab.
        list.transform.SetParent(panel.transform, true);
    }

    private TMP_Text Text(Transform parent, float size)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(20, 16); rect.offsetMax = new Vector2(-20, -16);
        // Fonte de texto do jogo (a mesma das HUDs dos Atos 1 e 3); a caixa de madeira entra pelo Act2UiStyle.
        var text = go.GetComponent<TMP_Text>(); text.font = Act3Fonts.Body;
        text.fontSize = size; text.color = Color.white; text.raycastTarget = false;
        return text;
    }

    private GameObject Popup(string message)
    {
        var go = new GameObject("Fim_Tentativa", typeof(Canvas), typeof(CanvasScaler)); go.transform.SetParent(transform, false);
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; go.GetComponent<Canvas>().sortingOrder = 2000;
        var scale = go.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scale.referenceResolution = new Vector2(1920, 1080);
        var panel = new GameObject("Fundo", typeof(RectTransform), typeof(Image)); panel.transform.SetParent(go.transform, false);
        var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.04f, 0.98f);
        var text = Text(panel.transform, 40); text.alignment = TextAlignmentOptions.Center; text.text = message;
        return go;
    }

    private void OnDestroy()
    {
        if (paused) Time.timeScale = 1f;
        foreach (var material in materials) if (material != null)
        {
            if (Application.isPlaying) Destroy(material); else DestroyImmediate(material);
        }
    }
}
