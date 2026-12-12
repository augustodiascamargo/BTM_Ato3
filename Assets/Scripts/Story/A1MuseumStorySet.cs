using UnityEngine;
using Unity.AI.Navigation;
using static OfficialMuseumLayout;

public static class A1MuseumStorySet
{
    const string GuardModel = "Guarda";
    const float GuardHeight = 1.79f;
    const float GuardRadius = .42f;

    public static void Build(Transform architecture, bool infiltration, bool ending)
    {
        var story = new GameObject("Narrativa_Ato1"); story.transform.SetParent(architecture, false);
        var p = story.AddComponent<A1SceneProps>(); p.Initialize();
        var layout = architecture.GetComponent<OfficialMuseumLayout>();
        var handMirror = layout.FindReformulatedPiece("Espelho") ?? architecture.Find("Museu_Oficial_FBX/Part1/Espelho");
        var mirrorCase = layout.FindReformulatedPiece("pasted__DisplayCase") ?? architecture.Find("Museu_Oficial_FBX/Part1/pasted__DisplayCase");
        var necklaceCase = layout.NecklaceDisplayCase;
        var mirrorModel = A1OfficialItems.ReplaceExhibit(handMirror, A1OfficialItems.Mirror, Quaternion.Euler(90f, 24f, 0f));
        PlaceHandMirror(mirrorModel, mirrorCase, layout.ReformulatedModel != null);
        A1OfficialItems.ReplaceExhibit(layout.OriginalNecklace, A1OfficialItems.Necklace,
            Quaternion.Euler(90f, 0f, 0f),
            necklaceCase != null ? NecklaceShelfHeight + .005f : null);
        if (!infiltration && !ending)
        {
            var colleague = MuseumActor(p, "Mateus_Seguranca_Museu", "Guarda2", Mateus, GuardHeight, GuardRadius);
            colleague.transform.rotation = Quaternion.identity;
            A1NarrativePoint.Bind(colleague, "colleague", "CONVERSAR COM FELIPE");
            colleague.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var display = mirrorCase.GetComponent<Renderer>().bounds;
            p.Point("Contato_Espelho", "hand_mirror", "EXAMINAR ESPELHO DE MÃO",
                new Vector3(display.center.x, display.center.y + .15f, display.max.z + .08f),
                new Vector3(display.size.x, .75f, .14f));
            var cleaner = MuseumActor(p, "Faxineira", "Faxineira", P(-6.2f, 0, -6.4f), 1.70f);
            cleaner.transform.rotation = Quaternion.Euler(0, 90, 0);
            A1NarrativePoint.Bind(cleaner, "cleaner", "CONVERSAR COM A FAXINEIRA");
            cleaner.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            CreateGuard(p, "Guarda_Ronda_Turno", WestPatrol, false);
        }

        if (infiltration)
        {
            var console = layout.SecurityRoom.Find("Acionar_Console");
            p.Point("Console_Seguranca", "security", "DESLIGAR AS CÂMERAS", console.position, new Vector3(.42f, .38f, .16f));
        }
        if (infiltration)
        {
            // Put both interaction volumes on the aisle side of the glass so the case remains solid.
            Vector3 face = P(-15.9f, 1.575f, 9.3f);
            if (necklaceCase != null)
                face = new Vector3(necklaceCase.bounds.max.x + .12f, face.y, necklaceCase.bounds.center.z);
            var size = new Vector3(.16f, .6f, .7f);
            p.Point("Fecho_Vitrine", "case", "ABRIR A VITRINE", face, size);
            face.y = necklaceCase != null ? NecklaceShelfHeight + .08f : 1.86f;
            p.Point("Toque_Colar", "necklace", "PEGAR O COLAR", face, size);
        }

        var mirror = architecture.Find(A1MuseumServiceRooms.RootName + "/" + A1MuseumServiceRooms.BathroomName + "/Espelho_Banheiro");
        if (mirror != null) mirror.gameObject.AddComponent<A1MirrorView>();
        if (infiltration)
            AddBathroomPoint(p, "Reflexo_Banheiro", "bathroom", "OLHAR SEU REFLEXO",
                new Vector3(0f, 1.55f, -3.63f), new Vector3(1.28f, .76f, .48f));
        if (ending)
            AddBathroomPoint(p, "Guardar_Colar", "hide_necklace", "ESCONDER O COLAR",
                A1MuseumServiceRooms.CabinetInteraction, new Vector3(.58f, .42f, .18f));

        if (infiltration)
        {
            CreateGuard(p, "Guarda_Vigilancia_0", WestPatrol, true);
            CreateGuard(p, "Guarda_Vigilancia_1", GalleryPatrol, true);
            var route = new[] { new Vector3(2.7f, 0, 14.2f), P(1.8f, 0, 12.1f) };
            CreateGuard(p, "Guarda_Saindo_Para_Fumar", route, false).AddComponent<A1SmokingBreak>();
        }
        if (ending)
        {
            layout.OriginalNecklace?.gameObject.SetActive(false);
            // Ponto de troca de ato: a entrada do museu (onde Ethan chega de manhã). Usar com E encerra o Ato 1.
            Vector3 exit = Arrival;
            exit.y = 1.0f;
            p.Point("Saida_Museu_Fim_Do_Ato", A1MuseumEnding.LeaveId, "SAIR DO MUSEU", exit, new Vector3(1.6f, 2f, 1.6f));
        }
    }

    static void PlaceHandMirror(Transform mirror, Transform displayCase, bool reformulated)
    {
        if (mirror == null || displayCase == null) return;
        var mesh = displayCase.GetComponent<MeshFilter>().sharedMesh;
        var materials = displayCase.GetComponent<MeshRenderer>().sharedMaterials;
        for (int i = 0; i < materials.Length && i < mesh.subMeshCount; i++)
        {
            if (materials[i] == null || !materials[i].name.Contains("RedCloth")) continue;
            var triangles = mesh.GetTriangles(i);
            if (triangles.Length == 0) return;
            var vertices = mesh.vertices;
            var cushion = new Bounds(displayCase.TransformPoint(vertices[triangles[0]]), Vector3.zero);
            foreach (int vertex in triangles) cushion.Encapsulate(displayCase.TransformPoint(vertices[vertex]));

            // Follow the front slope of the cushion, with the handle lower than the glass.
            Vector3 support = new Vector3(cushion.center.x, cushion.max.y, cushion.center.z);
            if (reformulated)
            {
                mirror.rotation = Quaternion.Euler(42f, 190f, 0f);
                support = cushion.center + new Vector3(.008f, -.014f, .062f);
            }
            var fitted = A1OfficialItems.BoundsOf(mirror.GetComponentsInChildren<MeshRenderer>());
            mirror.position += support - new Vector3(fitted.center.x, fitted.min.y, fitted.center.z);
            return;
        }
    }

    static void AddBathroomPoint(A1SceneProps props, string name, string id, string prompt, Vector3 position, Vector3 size)
    {
        var point = props.Point(name, id, prompt, A1MuseumServiceRooms.BathroomPoint(position), size);
        point.transform.rotation = Quaternion.Euler(0, A1MuseumServiceRooms.BathroomFacing, 0);
    }

    static GameObject CreateGuard(A1SceneProps p, string name, Vector3[] route, bool watchesPlayer)
    {
        var guard = MuseumActor(p, name, GuardModel, route[0], GuardHeight, GuardRadius);
        guard.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        var patrol = guard.AddComponent<MuseumGuardPatrol>();
        patrol.SetWalkBlend(.5f); // Full walk in the shared locomotion blend tree.
        patrol.SetRoute(route);
        if (watchesPlayer) guard.AddComponent<A1MuseumWatcher>();
        return guard;
    }

    static GameObject MuseumActor(A1SceneProps props, string name, string modelName, Vector3 position, float height, float radius = .28f)
    {
        var model = Resources.Load<GameObject>("OfficialMuseum/Personagens/" + modelName);
        if (model == null || !model.TryGetComponent<Animator>(out var imported) || imported.avatar == null ||
            !imported.avatar.isHuman || !imported.avatar.isValid)
        {
            Debug.LogError("O avatar de " + modelName + " está ausente ou inválido.");
            return props.Actor(name, position, new Color(.35f, .42f, .54f));
        }

        var actor = new GameObject(name);
        actor.transform.SetParent(props.transform, false);
        actor.transform.localPosition = position;
        var visual = Object.Instantiate(model, actor.transform);
        visual.name = "Modelo";
        var animator = visual.GetComponent<Animator>();
        var player = GameObject.FindWithTag("Player");
        animator.runtimeAnimatorController = player != null ? player.GetComponent<Animator>()?.runtimeAnimatorController : null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var body = actor.AddComponent<CapsuleCollider>();
        body.center = Vector3.up * (height * .5f);
        body.height = height;
        body.radius = radius;
        return actor;
    }
}
