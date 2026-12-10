using System.Collections.Generic;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.AI.Navigation;

/// <summary>Missão das cartas, fuga do mezanino e transição narrativa de Elisa.</summary>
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
    private static bool resumeAtMezzanine;
    public bool Suspended => paused || conversation;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRetry() { resumeAtMezzanine = false; }
    public bool AllLettersDelivered => delivered.Count == 3;
    private readonly HashSet<int> delivered = new HashSet<int>();
    private readonly List<Act2FactoryRecipient> recipients = new List<Act2FactoryRecipient>();
    private readonly List<Material> materials = new List<Material>();
    private bool ended;
    private bool endingSequence;
    public bool Ended => ended;
    public bool LowerFloorComplete => delivered.Contains(0) && delivered.Contains(1);
    public bool PlayerInMezzanine => player != null &&
        player.GetComponent<CharacterController>().bounds.min.y > 3.5f && player.transform.position.z > 13f;

    public void Begin(GameObject playerPrefab, RuntimeAnimatorController npcController)
    {
        Time.timeScale = 1f;
        BuildFactory();
        gameObject.AddComponent<Act2FactoryAtmosphere>().Build(transform);
        var rig = Instantiate(playerPrefab, transform);
        rig.name = "Elisa_Controles_Reutilizados";
        player = rig.GetComponentInChildren<PlayerController>();
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.position = new Vector3(0, body.height * 0.5f - body.center.y + 0.08f, -18);
        player.transform.rotation = Quaternion.identity;
        body.enabled = true;
        orbit = rig.GetComponentInChildren<CameraController>();
        orbit.transform.SetParent(rig.transform, true);
        orbit.target = player.transform;
        orbit.transform.position = player.transform.position + new Vector3(0, 2, -5);
        orbit.transform.rotation = Quaternion.Euler(15, 0, 0);
        orbit.SyncOrbitToCurrentTransform();
        // Não há inimigos de combate nesta missão de cartas.
        player.attackDamage = 0;
        player.combatEnabled = false;
        Tint(player.gameObject, new Color(0.3f, 0.48f, 0.43f));
        inventory = rig.GetComponentInChildren<Act2Inventory>();
        if (inventory == null) inventory = rig.AddComponent<Act2Inventory>();
        inventory.AddStartingItem("Diário de Elisa");
        for (int i = 0; i < 3; i++) inventory.AddStartingItem(Letter(i));
        if (resumeAtMezzanine)
        {
            delivered.Add(0); delivered.Add(1);
            inventory.Remove(Letter(0)); inventory.Remove(Letter(1));
            body.enabled = false;
            player.transform.position = new Vector3(-12, body.height * 0.5f - body.center.y + 0.08f, 0);
            body.enabled = true;
        }
        resumeAtMezzanine = false;
        BuildHud();
        CreateWorker(0, "Trabalhador — sala das máquinas", new Vector3(-7, 0, -3), npcController);
        CreateWorker(1, "Trabalhadora — sala das linhas", new Vector3(10, 0, 7), npcController);
        CreateWorker(2, "Trabalhador — outras fábricas", new Vector3(12, 4, 25), npcController);
        CreateGuard(npcController);
        Act2DistractionProps.Create(transform, new Vector3(-12f, 0.28f, 0f), null);
        Act2DistractionProps.Create(transform, new Vector3(-12f, 4.28f, 16f), null);
        Act2DistractionProps.Create(transform, new Vector3(0f, 4.28f, 20f), null);
        CreateStation("Diario_Consulta", new Vector3(3, 0.8f, -20), false);
        CreateStation("Saida_Das_Entregas", new Vector3(0, 1, -22), true);
        RefreshObjective();
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    private string Letter(int id) => "Carta para " + (id == 0 ? "sala das máquinas" : id == 1 ? "sala das linhas" : "outras fábricas");

    public bool CanDeliver(int id) => id >= 0 && id < 3 && !ended && !Suspended && !delivered.Contains(id) && (id != 2 || LowerFloorComplete);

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
        string[] titles = { "ELISA", recipient.Id == 1 ? "TRABALHADORA" : "TRABALHADOR", "ELISA" };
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
            PickupToastUI.Show(titles[i] + " — " + (i + 1) + "/3", exchanges[recipient.Id][i]);
            while (PickupToastUI.IsOpen) yield return null;
            if (ended) { conversation = false; yield break; }
        }
        inventory.Remove(Letter(recipient.Id));
        delivered.Add(recipient.Id);
        conversation = false;
        recipient.Delivered();
        RefreshObjective();
        if (LowerFloorComplete && !AllLettersDelivered)
        {
            PickupToastUI.Show("Próximo destino: mezanino", "As duas cartas do térreo foram entregues. Suba pela rampa à esquerda para encontrar o contato das outras fábricas.\n\nObserve a ronda antes de atravessar. Agachar ajuda atrás das caixas baixas, mas não torna Elisa invisível. Se for vista nessa área, a tentativa termina.\n\nPonto de retomada disponível: no game over, R volta à entrada da rampa.");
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
            PickupToastUI.Show("As cartas ainda precisam chegar", "Antes de sair, entregue as cartas aos dois trabalhadores no térreo e ao contato de outras fábricas no mezanino.");
            return;
        }
        ended = true;
        resumeAtMezzanine = false;
        endingSequence = true;
        LockControls();
        objective.text = "ENTREGAS CONCLUÍDAS\nElisa deixou a área dos guardas sem ser vista.";
        StartCoroutine(AfterLetters());
    }

    private void CreateStation(string name, Vector3 position, bool exit)
    {
        var go = Block(name, position, exit ? new Vector3(2, 2, 0.3f) : new Vector3(1.2f, 0.3f, 0.8f),
            Material(exit ? new Color(0.28f, 0.4f, 0.32f) : new Color(0.64f, 0.48f, 0.25f)));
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
        Popup("ELISA FOI VISTA\n\nUm guarda encontrou Elisa na área restrita.\nObserve as pausas da ronda e use as coberturas para atravessar.\n\n" +
            (LowerFloorComplete ? "[R] Retomar antes do mezanino\n" : "[R] Tentar novamente\n") +
            "[BACKSPACE] Recomeçar todas as entregas");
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
        if (!ended && !conversation && !PickupToastUI.IsOpen && !Act2Inventory.IsOpen && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            TogglePause();
        if (paused) return;
        if (!ended && stealth != null)
        {
            stealth.text = PlayerInMezzanine
                ? "ÁREA RESTRITA\nSer vista pelo guarda encerra a tentativa. Use as coberturas e observe a ronda."
                : "ENTREGAS DISCRETAS\nNo mezanino, mantenha-se fora da visão do guarda.";
            stealth.color = PlayerInMezzanine ? new Color(1f, 0.78f, 0.52f) : Color.white;
        }
        if (ended && !endingSequence && !PickupToastUI.IsOpen && keyboard != null &&
            (keyboard.rKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame))
        {
            resumeAtMezzanine = keyboard.rKey.wasPressedThisFrame && LowerFloorComplete;
            Act2ElisaIntroduction.SkipOnNextLoad = true;
            Time.timeScale = 1;
            SceneManager.LoadScene(Act2ElisaIntroduction.ScenePath);
        }
    }

    private void TogglePause()
    {
        paused = !paused;
        if (pausePanel == null) pausePanel = Popup("PAUSA\n\nWASD — mover    |    Mouse — olhar\nCtrl — alternar agachamento    |    Shift — alternar corrida\nE — conversar / interagir    |    I — inventário\n\nEntregue as cartas e volte à saída sem ser vista no mezanino.\n\n[ESC] Continuar");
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
            ? "ELISA — CARTAS 3/3\nSaia do mezanino sem ser vista. Desça a rampa e use E na saída junto à área de bater ponto."
            : LowerFloorComplete
            ? "ELISA — CARTAS " + delivered.Count + "/3\nSuba a rampa à esquerda. Entregue a última carta no mezanino sem ser vista.\nCtrl: agachar • E: entregar • I: cartas"
            : "ELISA — CARTAS " + delivered.Count + "/3\n" +
              (delivered.Contains(0) ? "Vá à sala das linhas, à direita da entrada." : delivered.Contains(1) ? "Vá à sala das máquinas, à esquerda da entrada." : "Encontre os trabalhadores: máquinas à esquerda; linhas à direita.") +
              "\nAproxime-se e pressione E para entregar.";
        foreach (var recipient in recipients) recipient.Refresh();
        if (checklist != null) checklist.text = "DESTINATÁRIOS\n" +
            (delivered.Contains(0) ? "✓" : "○") + " Sala das máquinas\n" +
            (delivered.Contains(1) ? "✓" : "○") + " Sala das linhas\n" +
            (delivered.Contains(2) ? "✓" : "○") + " Outras fábricas — mezanino";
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
        var floor = Material(new Color(0.3f, 0.29f, 0.25f));
        var wall = Material(new Color(0.4f, 0.32f, 0.25f));
        var machine = Material(new Color(0.2f, 0.26f, 0.27f));
        var wood = Material(new Color(0.36f, 0.24f, 0.13f));
        Block("Piso_Fabrica", new Vector3(0, -0.25f, 3), new Vector3(32, 0.5f, 54), floor);
        Block("Parede_Oeste", new Vector3(-16, 4, 3), new Vector3(0.4f, 8, 54), wall);
        Block("Parede_Leste", new Vector3(16, 4, 3), new Vector3(0.4f, 8, 54), wall);
        Block("Parede_Entrada", new Vector3(0, 4, -24), new Vector3(32, 8, 0.4f), wall);
        Block("Parede_Fundo", new Vector3(0, 4, 30), new Vector3(32, 8, 0.4f), wall);
        Block("Posto_Bater_Ponto", new Vector3(-10, 1, -20), new Vector3(4, 2, 1), wood);
        for (int i = 0; i < 3; i++)
        {
            Block("Maquina_" + i, new Vector3(-10, 1.4f, -13 + i * 4), new Vector3(4, 2.8f, 2), machine);
            Block("Linha_Producao_" + i, new Vector3(9, 1.2f, -8 + i * 5), new Vector3(8, 2.4f, 1.6f), machine);
        }
        Block("Separacao_Maquinas", new Vector3(-3, 1.8f, -6), new Vector3(0.3f, 3.6f, 16), wall);
        Block("Separacao_Linhas", new Vector3(3, 1.8f, -6), new Vector3(0.3f, 3.6f, 16), wall);
        Block("Mezanino", new Vector3(0, 3.75f, 22), new Vector3(32, 0.5f, 16), floor);
        // Rampa de 18 graus: alcança o piso elevado sem salto ou teleporte.
        var ramp = Block("Rampa_Mezanino", new Vector3(-12, 1.85f, 8), new Vector3(4, 0.3f, Mathf.Sqrt(160)), floor);
        ramp.transform.rotation = Quaternion.Euler(-Mathf.Atan2(4, 12) * Mathf.Rad2Deg, 0, 0);
        Block("Lateral_Rampa_Oeste", new Vector3(-14.2f, 3, 8), new Vector3(0.25f, 6, 12), wall);
        Block("Lateral_Rampa_Leste", new Vector3(-9.8f, 3, 8), new Vector3(0.25f, 6, 12), wall);
        Block("GuardaCorpo_Mezanino", new Vector3(3, 4.6f, 14), new Vector3(26, 1.2f, 0.25f), machine);
        Block("GuardaCorpo_Lateral", new Vector3(-15, 4.6f, 14), new Vector3(2, 1.2f, 0.25f), machine);
        Block("Cobertura_Entrada", new Vector3(-9, 5.6f, 18), new Vector3(3, 3.2f, 2), wood);
        Block("Cobertura_Central", new Vector3(2, 5.6f, 22), new Vector3(5, 3.2f, 2), wood);
        Block("Cobertura_Destinatario", new Vector3(10, 5.6f, 22), new Vector3(3, 3.2f, 2), wood);
        Block("Cobertura_Baixa_Oeste", new Vector3(-4, 4.85f, 21), new Vector3(3, 1.7f, 1.5f), wood);
        Block("Cobertura_Baixa_Leste", new Vector3(6, 4.85f, 20), new Vector3(2, 1.7f, 1.5f), wood);
        // Elementos provisórios de chão de fábrica; mantêm livres os trajetos e a rampa.
        for (int i = 0; i < 3; i++)
        {
            Block("Bancada_Trabalho_" + i, new Vector3(13.8f, 0.8f, -12 + i * 5), new Vector3(2, 1.6f, 2), wood);
            Block("Viga_Industrial_" + i, new Vector3(0, 7.5f, -14 + i * 14), new Vector3(31, 0.4f, 0.5f), machine);
        }
        var captions = gameObject.AddComponent<Act2LocationCaption>();
        captions.AddRoom("Área de bater ponto", new Bounds(new Vector3(0, 1, -19), new Vector3(30, 4, 8)));
        captions.AddRoom("Sala das máquinas", new Bounds(new Vector3(-10, 1, -6), new Vector3(12, 4, 17)));
        captions.AddRoom("Sala das linhas", new Bounds(new Vector3(10, 1, -3), new Vector3(12, 4, 23)));
        captions.AddRoom("Mezanino — área dos guardas", new Bounds(new Vector3(0, 6, 22), new Vector3(31, 4, 16)));
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.51f, 0.43f);
        var sun = new GameObject("Luz_Fabrica"); sun.transform.SetParent(transform, false);
        sun.transform.rotation = Quaternion.Euler(50, -25, 0);
        var light = sun.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;
        var surface = gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
    }

    private GameObject Character(string name, Vector3 feet, Color color, RuntimeAnimatorController controller)
    {
        var go = new GameObject(name); go.transform.SetParent(transform, false);
        go.transform.position = feet + Vector3.up * 1.5f;
        var collider = go.AddComponent<CapsuleCollider>(); collider.height = 3; collider.radius = 0.45f;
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

    private static void Tint(GameObject go, Color color)
    {
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_BaseColor", color); properties.SetColor("_Color", color);
        foreach (var renderer in go.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.SetPropertyBlock(properties);
    }

    private void CreateWorker(int id, string name, Vector3 feet, RuntimeAnimatorController controller)
    {
        var go = Character(name, feet, new Color(0.72f, 0.58f, 0.31f), controller);
        go.AddComponent<Interactable>();
        var recipient = go.AddComponent<Act2FactoryRecipient>(); recipient.Configure(this, id);
        recipients.Add(recipient);
    }

    private void CreateGuard(RuntimeAnimatorController controller)
    {
        var go = Character("Guarda_Mezanino", new Vector3(-5, 4, 26), new Color(0.65f, 0.17f, 0.14f), controller);
        var guard = go.AddComponent<MuseumGuard>(); guard.SetWatchDirection(90);
        var agent = go.AddComponent<NavMeshAgent>(); agent.baseOffset = 1.5f;
        if (NavMesh.SamplePosition(new Vector3(-5, 4, 26), out NavMeshHit hit, 1, NavMesh.AllAreas)) agent.Warp(hit.position);
        var points = new List<Transform>();
        foreach (var point in new[] { new Vector3(-5, 4, 26), new Vector3(7, 4, 26), new Vector3(7, 4, 17), new Vector3(-5, 4, 17) })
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
        var text = go.GetComponent<TMP_Text>(); text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ?? TMP_Settings.defaultFontAsset;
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
