using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// A malha e os pontos de missão vêm do modelo da fábrica no espaço do jogo.
public class A1FactoryScene : MonoBehaviour
{
    const string TextileMap = "OfficialFactory/FabricaTextil";
    const float ElisaScale = .92f;
    const float ClockHeight = 1.28f;
    static readonly NavMeshQueryFilter WorkerNavigation = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
    private readonly Dictionary<string, Vector3> points = new Dictionary<string, Vector3>();
    private readonly GameObject[] guards = new GameObject[2];
    private A1SceneProps props;
    private A1PropMotion loomRoller, spinnerWheel;
    private MeshFilter bobbinModel;
    private Transform playerTransform;
    private RuntimeAnimatorController actorController;
    private bool combatActivated;

    public bool AllGuardsDefeated => combatActivated && Defeated(guards[0]) && Defeated(guards[1]);

    private static bool Defeated(GameObject guard) => guard == null || guard.GetComponent<A1EnemyHealth>().DeathAnimationComplete;

    private IEnumerator Start()
    {
        var model = Resources.Load<GameObject>(TextileMap);
        if (!model)
        {
            Debug.LogError("Modelo oficial da Fábrica Têxtil ausente.");
            yield break;
        }

        A1SecurityCamera.ResetForNewRun();
        var player = FindAnyObjectByType<A1PlayerController>();
        playerTransform = player.transform;
        actorController = player.GetComponent<Animator>().runtimeAnimatorController;
        var oldSpawner = player.GetComponent<A1CollectibleDemoSpawner>();
        if (oldSpawner != null)
        {
            oldSpawner.enabled = false;
            Destroy(oldSpawner);
        }

        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root == gameObject || root.CompareTag("Player") || root.CompareTag("MainCamera") || root.GetComponent<Canvas>() != null || root.name == "EventSystem")
                continue;
            root.SetActive(false);
            Destroy(root);
        }

        foreach (var renderer in GetComponents<Renderer>()) renderer.enabled = false;
        foreach (var collider in GetComponents<Collider>()) collider.enabled = false;
        foreach (var surface in FindObjectsByType<NavMeshSurface>()) surface.RemoveData();
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        transform.localScale = Vector3.one;

        props = new GameObject("Fabrica_Ato1").AddComponent<A1SceneProps>();
        props.Initialize();
        var layout = Instantiate(model, props.transform);
        layout.name = "Fabrica_Textil_Oficial";
        ConfigureGeometry(layout);
        var doors = A1FactoryAccess.Build(props, layout.transform, (At("Entrada") - At("OlharEntrada")).normalized);
        PlacePlayer(player);
        A1OfficialItems.WearNecklace(player);
        BuildStations(layout.transform);
        BuildLighting();
        // Deixa a geometria anterior sair da física antes de calcular a navegação.
        yield return null;
        foreach (var door in doors) door.SetImmediateOpen(true);
        Physics.SyncTransforms();
        var navigation = props.gameObject.AddComponent<NavMeshSurface>();
        navigation.collectObjects = CollectObjects.Children;
        navigation.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        navigation.overrideVoxelSize = true;
        navigation.voxelSize = .08f;
        navigation.BuildNavMesh();
        foreach (var door in doors) door.SetImmediateOpen(false);
        Physics.SyncTransforms();
        BuildWorkers();
        CreateGuards();
        gameObject.AddComponent<A1FactoryTurnIntro>();
    }

    private void ConfigureGeometry(GameObject layout)
    {
        foreach (var node in layout.GetComponentsInChildren<Transform>())
            if (node.name.StartsWith("P_")) points.Add(node.name.Substring(2), node.position);

        Vector3 workstationShift = A1FactoryMachinery.Arrange(layout.transform);
        points["PostoTear"] += workstationShift;
        points["GuardaEncarregado"] += workstationShift;
        foreach (var filter in layout.GetComponentsInChildren<MeshFilter>())
        {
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
    }

    /// <summary>
    /// Peças "Vis_" do modelo (máquinas de fiar, cadeiras, pias, caixotes) não tinham colisão e a Elisa
    /// atravessava tudo o que estava no chão. Cada peça apoiada no piso ganha uma caixa um pouco menor que
    /// ela (para não fechar corredores), longe dos pontos da missão (P_) e sem portas, janelas e luminárias.
    /// </summary>
    private void AddFloorPropColliders(GameObject layout)
    {
        float floor = points.TryGetValue("Entrada", out var entrance) ? entrance.y : layout.transform.position.y;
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
            // Só o que está no chão, tem altura de obstáculo e não é piso/parede inteira nem um fio solto.
            if (bounds.min.y > floor + .35f || bounds.size.y < .2f || bounds.size.y > 2.6f || footprint > 3f || bounds.size.magnitude < .25f)
                continue;
            bool nearMission = false;
            foreach (var point in points.Values)
            {
                Vector3 flat = new Vector3(point.x, bounds.center.y, point.z);
                if (bounds.SqrDistance(flat) < .9f * .9f) { nearMission = true; break; }
            }
            if (nearMission) continue;
            var hull = new GameObject("Colisao_" + name);
            hull.transform.SetParent(parent, false);
            hull.transform.position = bounds.center;
            hull.AddComponent<BoxCollider>().size = new Vector3(bounds.size.x * .85f, bounds.size.y, bounds.size.z * .85f);
        }
    }

    private Vector3 At(string name) => points[name];

    private void PlacePlayer(A1PlayerController player)
    {
        Vector3 start = At("Entrada");
        Vector3 forward = (At("OlharEntrada") - start).normalized;
        var facing = Quaternion.LookRotation(forward);
        player.SetCharacterRole(A1PlayerCharacterRole.Elisa);
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.localScale *= ElisaScale;
        float feetOffset = (controller.height * .5f - controller.center.y) * player.transform.lossyScale.y + .06f;
        player.transform.SetPositionAndRotation(start + Vector3.up * feetOffset, facing);
        controller.enabled = true;

        var camera = Camera.main;
        camera.nearClipPlane = .08f;
        camera.transform.SetPositionAndRotation(start - forward * .55f + Vector3.up * 1.65f,
            Quaternion.Euler(11, facing.eulerAngles.y, 0));
        if (camera.TryGetComponent<A1CameraController>(out var orbit))
        {
            orbit.target = player.transform;
            orbit.distance = 2.65f;
            orbit.heightOffset = 1.37f * ElisaScale - feetOffset;
            orbit.ConfigureInterior(.18f);
            orbit.SyncOrbitToCurrentTransform();
        }
        player.GetComponent<A1PlayerPickup>()?.ConfigureSceneReferences(camera, player.transform);
    }

    private void BuildStations(Transform layout)
    {
        BuildPoint("Ponto", "Bater_Ponto", "clock", "MARCAR PONTO / CONVERSAR", ClockHeight);
        BuildPoint("PostoTear", "Posto_Elisa", "textile", "TRABALHAR NO TEAR");
        BuildPoint("Fiadeira", "Pecas_Fiadeira", "sabotage", "OBSERVAR A MANUTENÇÃO");
        BuildPoint("ConversaFinal", "Conversa_Pos_Combate", "aftermath", "FALAR COM OS METALÚRGICOS");
        var support = props.Shape("Apoio_Espelho", At("Espelho") + Vector3.up * .43f, new Vector3(.62f, .86f, .42f), props.Wood);
        var mirror = props.HandMirror("Espelho_de_Mao_Elisa", At("Espelho") + Vector3.up * 1.19f, portrait: true);
        mirror.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        // A caixa de apoio e o espelho cortavam a linha até o ponto de interação (Linecast do A1PlayerInteraction)
        // e o "E" sumia. Em "Ignore Raycast" eles continuam sólidos para a Elisa, mas não bloqueiam a interação.
        SetLayerRecursively(support, 2);
        SetLayerRecursively(mirror, 2);
        BuildPoint("Espelho", "Contato_Final_Fabrica", "factory_mirror", "CHAMAR ETHAN PELO ESPELHO", 1.22f);

        bobbinModel = layout.Find("Vis_Cotton_Wheel16").GetComponent<MeshFilter>();
        var loom = layout.Find("Block_pasted__Loom17").GetComponent<MeshRenderer>().bounds;
        var roller = MakeBobbin("Rolo_Posto_Elisa", new Vector3(loom.center.x, loom.max.y + .08f, loom.center.z), .24f);
        roller.transform.rotation = Quaternion.Euler(0, 0, 90);
        loomRoller = roller.AddComponent<A1PropMotion>();
        var wheel = layout.Find("Block_pTorus15");
        if (wheel != null)
        {
            spinnerWheel = wheel.gameObject.AddComponent<A1PropMotion>();
            spinnerWheel.axis = Vector3.right;
        }
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = layer;
    }

    private void BuildPoint(string marker, string name, string id, string prompt, float height = 1.05f)
    {
        props.Point(name, id, prompt, At(marker) + Vector3.up * height, new Vector3(.58f, .72f, .50f));
    }

    private void BuildWorkers()
    {
        AddWorkerPatrol(CreateActor("Crianca_do_Ponto", "CriancaFabrica", At("Crianca"), At("Entrada"), 1.20f, idlePhase: .17f),
            Vector3.back, .95f, .35f);
        var foreman = CreateActor("Guarda_Encarregado", "GuardaFabrica3", At("GuardaEncarregado") + Vector3.left * .55f, At("PostoTear"), 1.77f,
            clothingTint: new Color(.82f, .88f, .95f), idlePhase: .51f);
        A1NarrativePoint.Bind(foreman, "foreman", "OUVIR O GUARDA");
        AddWorkerPatrol(foreman, Vector3.forward, 1.60f, .75f);
        // O guarda patrulha ao lado da passagem, deixando livre a faixa em frente às duas portas.
        Vector3 lineGuardPost = At("EntradaLinha") + new Vector3(.42f, 0f, -1.05f);
        var lineGuard = CreateActor("Guarda_Sala_Linha", "GuardaFabrica2", lineGuardPost, At("Espelho"), 1.79f,
            clothingTint: new Color(.87f, .9f, .97f), idlePhase: .65f);
        A1NarrativePoint.Bind(lineGuard, "line_entry", "FALAR COM O GUARDA DA LINHA");
        AddWorkerPatrol(lineGuard, Vector3.left, .95f, 1.15f);
        var bobbinWorker = CreateActor("Trabalhadora_Bobinas", "OperariaTextil", At("Bobinas") + Vector3.left * .45f, At("EntradaLinha"), 1.61f, .96f,
            new Color(.82f, .95f, .79f), .28f);
        A1NarrativePoint.Bind(bobbinWorker, "worker", "CONVERSAR SOBRE O TURNO");
        AddWorkerPatrol(bobbinWorker, Vector3.forward, 1.15f, .45f);
        var firstMetalworker = CreateActor("Metalurgico_1", "GuardaFabrica2", At("Metalurgico1") + new Vector3(-.49f, 0f, -.51f), At("Metalurgico2"), 1.73f, .96f,
            new Color(.83f, .64f, .43f), .42f);
        A1NarrativePoint.Bind(firstMetalworker, "metalworkers", "CONVERSAR DISCRETAMENTE");
        AddWorkerPatrol(firstMetalworker, Vector3.back, .90f, .85f);
        AddWorkerPatrol(CreateActor("Metalurgico_2", "GuardaFabrica1", At("Metalurgico2") + new Vector3(-.36f, 0f, .63f), At("Metalurgico1"),
            1.84f, 1.04f, new Color(.60f, .79f, .64f), .76f), Vector3.forward, 1.05f, 1.45f);
        AddWorkerPatrol(CreateActor("Operaria_1", "OperariaTextil", At("Operario1") + new Vector3(-.25f, 0f, .47f), At("PostoTear"), 1.68f,
            clothingTint: new Color(.98f, .83f, .73f), idlePhase: .33f), Vector3.forward, 1.10f, .20f);
        AddWorkerPatrol(CreateActor("Operaria_2", "OperariaFabrica", At("Operario2") + new Vector3(.92f, 0f, -2f), At("PostoTear"), 1.61f, .95f,
            new Color(.69f, .79f, .93f), .82f), Vector3.forward, 1.25f, 1.10f);
        AddWorkerPatrol(CreateActor("Operaria_3", "OperariaFabrica", At("Operario3") + new Vector3(-3.02f, 0f, .12f), At("Fiadeira"), 1.71f, 1.02f,
            new Color(.82f, .90f, .72f), .57f), Vector3.right, 1.25f, .55f);
        Vector3 georgePosition = At("Espelho") + new Vector3(-1.15f, 0f, .35f);
        var george = CreateActor("George", "GuardaFabrica3", georgePosition, At("EntradaLinha"), 1.74f, .97f,
            new Color(.76f, .84f, .89f), .72f);
        A1NarrativePoint.Bind(george, "george", "FALAR COM GEORGE");
        AddWorkerPatrol(george, Vector3.left, 1.15f, .60f);
    }

    private static void AddWorkerPatrol(GameObject actor, Vector3 direction, float distance, float delay) =>
        actor.AddComponent<NpcPatrol>().TryConfigureLocalRoute(direction, distance, WorkerNavigation, delay);

    private GameObject CreateActor(string name, string modelName, Vector3 position, Vector3 lookAt, float height,
        float scale = 1f, Color? clothingTint = null, float idlePhase = 0f)
    {
        var model = Resources.Load<GameObject>("FactoryStoryArt/" + modelName);
        if (model == null || !model.TryGetComponent<Animator>(out var imported) || imported.avatar == null ||
            !imported.avatar.isValid || !imported.avatar.isHuman)
        {
            Debug.LogError("Modelo da fábrica indisponível: " + modelName);
            return props.Actor(name, position, new Color(.42f, .46f, .48f), scale);
        }

        var actor = new GameObject(name);
        actor.transform.SetParent(props.transform, false);
        var facing = Vector3.ProjectOnPlane(lookAt - position, Vector3.up);
        actor.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));

        var visual = Instantiate(model, actor.transform);
        visual.name = modelName;
        visual.transform.localScale *= scale;
        var animator = visual.GetComponent<Animator>();
        animator.runtimeAnimatorController = (modelName.StartsWith("Guarda") || modelName == "CriancaFabrica")
            && actorController is AnimatorOverrideController female
            ? female.runtimeAnimatorController : actorController;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Play("Base Layer.Movement", 0, idlePhase);

        if (clothingTint.HasValue)
        {
            var coloring = new MaterialPropertyBlock();
            coloring.SetColor("_BaseColor", clothingTint.Value);
            foreach (var renderer in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] != null && (materials[i].name.Contains("_cloth") || materials[i].name.Contains("_apron")))
                        renderer.SetPropertyBlock(coloring, i);
            }
        }

        var body = actor.AddComponent<CapsuleCollider>();
        body.center = Vector3.up * (height * .5f);
        body.height = height;
        body.radius = .30f * scale;
        return actor;
    }

    private GameObject MakeBobbin(string name, Vector3 position, float size)
    {
        var root = new GameObject(name);
        root.transform.SetParent(props.transform, false);
        root.transform.position = position;
        var mesh = bobbinModel.sharedMesh;
        var visual = new GameObject("Modelo", typeof(MeshFilter), typeof(MeshRenderer));
        visual.transform.SetParent(root.transform, false);
        Vector3 span = mesh.bounds.size;
        float scale = size / Mathf.Max(span.x, Mathf.Max(span.y, span.z));
        visual.transform.localScale = Vector3.one * scale;
        visual.transform.localPosition = -mesh.bounds.center * scale;
        visual.GetComponent<MeshFilter>().sharedMesh = mesh;
        visual.GetComponent<MeshRenderer>().sharedMaterials = bobbinModel.GetComponent<MeshRenderer>().sharedMaterials;
        return root;
    }

    private void BuildLighting()
    {
        SceneVisualPolish.ApplyInterior(gameObject, museum: false);
        var amber = new Color(1f, .77f, .53f);
        var workLight = new Color(1f, .88f, .73f);
        var steel = new Color(.62f, .78f, 1f);
        AddLamp("LuzEntrada", 3.05f, 7.3f, 6.4f, amber, shadow: true);
        AddLamp("LuzTecido", 2.95f, 7.6f, 7.3f, workLight, shadow: true);
        AddLamp("LuzLinha", 2.95f, 8.8f, 7.8f, amber, shadow: true);
        AddLamp("LuzCorredor", 3.15f, 7.8f, 6.6f, workLight, shadow: true);
        AddLamp("LuzEscada", 3.20f, 5.8f, 5.7f, steel);
        Vector3 clock = At("Ponto") + Vector3.up * ClockHeight;
        Vector3 lampPosition = Vector3.Lerp(At("Entrada"), At("Ponto"), .48f) + Vector3.up * 2.45f;
        AddSpot("Luz_Relogios", lampPosition, Quaternion.LookRotation(clock - lampPosition), 5.8f, 5f, 68f, workLight);
        Vector3 corridorDirection = (At("OlharEntrada") - At("Entrada")).normalized;
        Vector3 corridorFill = At("Entrada") + Vector3.up * 2.35f - corridorDirection * .45f;
        AddSpot("Luz_Entrada_Refletida", corridorFill, Quaternion.LookRotation(corridorDirection + Vector3.down * .28f),
            7.5f, 3.1f, 104f, steel);
        Vector3 mirror = At("Espelho") + Vector3.up * 1.16f;
        Vector3 mirrorLamp = mirror + new Vector3(-.25f, .88f, .82f);
        AddSpot("Luz_Espelho", mirrorLamp, Quaternion.LookRotation(mirror - mirrorLamp), 2.8f, 3.2f, 58f, workLight);
        Vector3 fiadeira = At("Fiadeira") + Vector3.up * 1.15f;
        Vector3 sideLight = Vector3.Lerp(At("Guarda1"), At("Guarda2"), .55f) + Vector3.up * 2.65f;
        AddSpot("Luz_Lateral_Fiadeira", sideLight, Quaternion.LookRotation(fiadeira - sideLight), 7f, 4.5f, 92f, steel);
    }

    private void AddLamp(string marker, float height, float range, float intensity, Color color, bool shadow = false)
    {
        AddSpot(marker, At(marker) + Vector3.up * height, Quaternion.Euler(90, 0, 0), range, intensity, 108f, color, shadow);
    }

    private void AddSpot(string name, Vector3 position, Quaternion rotation, float range, float intensity, float angle,
        Color color, bool shadow = false)
    {
        var lamp = new GameObject(name, typeof(Light)).GetComponent<Light>();
        lamp.transform.SetParent(props.transform, false);
        lamp.transform.SetPositionAndRotation(position, rotation);
        lamp.type = LightType.Spot;
        lamp.range = range;
        lamp.intensity = intensity;
        lamp.spotAngle = angle;
        lamp.innerSpotAngle = angle * .67f;
        lamp.color = color;
        lamp.shadows = shadow ? LightShadows.Soft : LightShadows.None;
        lamp.shadowStrength = .56f;
        lamp.shadowNormalBias = .22f;
    }

    private void CreateGuards()
    {
        for (int i = 0; i < guards.Length; i++)
        {
            var position = At("Guarda" + (i + 1));
            if (NavMesh.SamplePosition(position, out var landing, .9f, NavMesh.AllAreas)) position = landing.position;
            var guard = CreateActor("Guarda_Combate_" + i, i == 0 ? "GuardaFabrica1" : "GuardaFabrica2",
                position, At("Fiadeira"), i == 0 ? 1.78f : 1.82f, idlePhase: i * .47f);
            guards[i] = guard;
            guard.SetActive(false);
            var agent = guard.AddComponent<NavMeshAgent>();
            agent.height = 2;
            agent.radius = .35f;
            agent.speed = 2.7f;
            var ai = guard.AddComponent<A1EnemyAI>();
            ai.ConfigureFactoryDuel(playerTransform, i == 0 ? .26f : .68f);
            var health = guard.AddComponent<A1EnemyHealth>();
            health.SetMaxHealth(100);
            health.SetWorldBarWidth(.76f);
            health.SetStoryProtected(true);
            guard.AddComponent<A1EnemyModelAnimator>();
            ai.enabled = false;
            guard.GetComponent<A1EnemyVision>().enabled = false;
            guard.GetComponent<A1EnemyHearing>().enabled = false;
            agent.enabled = false;
            guard.SetActive(true);
        }
    }

    public void BreakTextileMachine()
    {
        loomRoller.enabled = false;
        loomRoller.transform.Rotate(Vector3.forward, 18, Space.World);
    }

    public void Sabotage()
    {
        if (spinnerWheel == null) return;
        spinnerWheel.enabled = false;
        spinnerWheel.transform.position += (At("Fiadeira") - spinnerWheel.transform.position).normalized * .44f;
        spinnerWheel.transform.Rotate(Vector3.forward, 48, Space.World);
    }

    /// <summary>Guardas do duelo da fiadeira (para a apresentação de combate).</summary>
    public System.Collections.Generic.IEnumerable<Transform> CombatGuards
    {
        get
        {
            foreach (var guard in guards)
                if (guard != null)
                    yield return guard.transform;
        }
    }

    public Transform PlayerTransform => playerTransform;

    public void BeginCombat()
    {
        if (combatActivated) return;
        combatActivated = true;
        foreach (var guard in guards)
        {
            guard.GetComponent<A1EnemyHealth>().SetStoryProtected(false);
            guard.GetComponent<NavMeshAgent>().enabled = true;
            guard.GetComponent<A1EnemyAI>().enabled = true;
        }
    }
}
