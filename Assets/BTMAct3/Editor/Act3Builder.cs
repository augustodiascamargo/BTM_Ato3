using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Monta o Ato 3 reaproveitando a base do Ato 2:
/// jogador (Act2_PlayerRig), guarda de combate da SampleScene, modelos humanos da Kevin Iglesias,
/// cidade LowPolyDarkTown (vista do beco) e o mapa do museu do Ato 2 (cutscene).
/// </summary>
public static class Act3Builder
{
    const string Root = "Assets/BTMAct3";
    const string FactoryScene = Root + "/Scenes/Act3_Fabrica_Metalurgia.unity";
    const string MuseumScene = Root + "/Scenes/Act3_Museu_Cutscene.unity";
    const string GuardPrefabPath = Root + "/Prefabs/Act3_GuardaFabrica.prefab";
    /// <summary>Um prefab por modelo de guarda do time (o 1º é o GuardPrefabPath).</summary>
    public static readonly string[] GuardPrefabPaths =
        { GuardPrefabPath, Root + "/Prefabs/Act3_GuardaFabrica2.prefab", Root + "/Prefabs/Act3_GuardaFabrica3.prefab" };
    static readonly string[] GuardModels = { "GuardaFabrica1", "GuardaFabrica2", "GuardaFabrica3" };
    const string WorkerModel = "TrabalhadoraFabrica";
    const string WorkerFPrefabPath = Root + "/Prefabs/Act3_Trabalhadora.prefab";
    const string WorkerMPrefabPath = Root + "/Prefabs/Act3_Trabalhador.prefab";

    const string PlayerRig = "Assets/BTMAct2/Prefabs/Act2_PlayerRig.prefab";
    const string TemplateScene = "Assets/Scenes/SampleScene.unity";
    const string DummyPath = "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Melee Animations/Prefabs/Characters/";
    const string TownModel = "Assets/Resources/LowPolyDarkTown/LowPolyDarkTown.fbx";
    const float PlayerScale = 0.6f; // mesmo ajuste usado no museu do Ato 2

    // Paleta do passado (GDD): monocromática, cinza azulado.
    static readonly Color FloorColor = new Color(0.17f, 0.19f, 0.23f);
    static readonly Color WallColor = new Color(0.29f, 0.32f, 0.38f);
    static readonly Color MetalColor = new Color(0.22f, 0.25f, 0.3f);
    static readonly Color CrateColor = new Color(0.35f, 0.33f, 0.31f);
    static readonly Color WorkerColor = new Color(0.52f, 0.56f, 0.63f);
    // Farda azul-marinho dos guardas: escura, para o aviso de golpe (amarelo/laranja) aparecer bem.
    static readonly Color GuardColor = new Color(0.13f, 0.16f, 0.26f);
    static readonly Color TownColor = new Color(0.2f, 0.22f, 0.27f);

    // ==================================================================
    [MenuItem("Beyond The Mirror/Ato 3/1. Criar cena da metalurgia", priority = 1)]
    public static void BuildFactory()
    {
        EnsureCleanEditor();
        if (File.Exists(FactoryScene) && !EditorUtility.DisplayDialog("Ato 3",
                "A cena da metalurgia já existe. Recriar do zero? (as mudanças manuais nela serão perdidas)", "Recriar", "Cancelar"))
            return;
        CreateFolders();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Materials m = new Materials();

        // 1) Ambiente (antes da NavMesh e dos personagens).
        //    Com o Metalurgia.fbx do time no projeto, usa o modelo; senão, os blocos provisórios.
        Transform env = new GameObject("Metalurgia_Ambiente").transform;
        bool useModel = Act3MapLayout.Available && Act3MapLayout.HammerAvailable;
        Spots spots;
        GameObject gate;
        BreakableMachine[] machines;
        Light[] alarmLights;
        Act3MirrorPoint mirror;
        if (useModel)
        {
            Act3MapLayout.ConfigureImporters();
            Act3MapLayout.Mapper mp = Act3MapLayout.PlaceMap(env);
            gate = Act3MapLayout.BuildDoor(env, mp, m.Crate, m.Dark);
            machines = Act3MapLayout.BuildHammers(env, mp);
            alarmLights = Act3MapLayout.BuildLights(env, mp);
            Act3MapLayout.BuildThrowables(env, mp, m.Metal);
            spots = Spots.FromModel(mp);
            mirror = BuildMirror(env, m, spots.Mirror, spots.Player);
        }
        else
        {
            gate = BuildHall(env, m);
            machines = BuildMachines(env, m);
            BuildTownBackdrop(env, m);
            alarmLights = BuildLighting(env);
            spots = Spots.Greybox();
            mirror = BuildMirror(env, m, spots.Mirror, spots.Player);
        }

        // 2) NavMesh com o portão aberto (os trabalhadores precisam de caminho até o beco).
        gate.SetActive(false);
        BakeNavMesh(scene);
        gate.SetActive(true);

        // 3) Jogador.
        PlayerController player = PlacePlayer(spots.Player, spots.PlayerYaw);
        // Modelo real da Elisa no lugar do boneco (precisa de "5. Importar personagens" antes).
        if (File.Exists(Act3CharacterImporter.ModelPath("Elisa")))
            Act3PlayerModel.Apply(player);
        else
            Debug.LogWarning("ACT3: Elisa ainda não importada; o jogador fica com o boneco. Rode '5. Importar personagens' e depois '5b. Aplicar Elisa no jogador'.");
        float targetHeight = VisualHeight(player.gameObject, 1.8f);

        // 4) Prefabs de guarda e trabalhadores a partir do guarda de combate da SampleScene.
        BuildCharacterPrefabs(scene, targetHeight, m);
        GameObject guardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GuardPrefabPath);
        GameObject[] guardPrefabs = GuardPrefabPaths.Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();

        Transform people = new GameObject("Personagens").transform;
        Transform routes = new GameObject("Rotas_Guardas").transform;
        string[] guardNames = { "Guarda_Armazens", "Guarda_Martelos", "Guarda_Forjas" };
        var stealthGuards = new List<FactoryGuardAI>();
        for (int i = 0; i < spots.Routes.Length; i++)
            stealthGuards.Add(PlaceGuard(guardPrefabs[i % guardPrefabs.Length], people, routes, guardNames[i % guardNames.Length], spots.Routes[i].a, spots.Routes[i].b));

        string[] workerPrefabs = { WorkerFPrefabPath, WorkerMPrefabPath, WorkerMPrefabPath };
        bool realWorker = HasCharacter(WorkerModel);
        string[] workerNames = realWorker
            ? new[] { "Trabalhadora_1", "Trabalhadora_2", "Trabalhadora_3" }
            : new[] { "Trabalhadora_1", "Trabalhador_2", "Trabalhador_3" };
        var workers = new List<EscortWorker>();
        for (int i = 0; i < spots.Workers.Length; i++)
            workers.Add(PlaceWorker(workerPrefabs[i % 3], people, workerNames[i % 3], spots.Workers[i]));

        // 5) Pontos da missão.
        Transform points = new GameObject("Pontos_Missao").transform;
        Transform[] spawns = spots.Spawns.Select((p, i) => Point(points, "Reforco_" + (i + 1), p)).ToArray();
        Transform exitPoint = Point(points, "Saida_Fundos", spots.Exit);
        Transform exitBeyond = Point(points, "Saida_Fuga", spots.ExitBeyond);
        Transform[] brawlSpots = spots.Brawls.Select((p, i) =>
        {
            Transform t = Point(points, "Briga_" + (i + 1), p);
            t.rotation = Quaternion.Euler(0f, spots.BrawlYaw, 0f);
            return t;
        }).ToArray();

        // 6) Missão.
        Act3Mission mission = new GameObject("Act3_Missao").AddComponent<Act3Mission>();
        SerializedObject so = new SerializedObject(mission);
        SetArray(so, "machines", machines);
        SetArray(so, "stealthGuards", stealthGuards.ToArray());
        so.FindProperty("guardPrefab").objectReferenceValue = guardPrefab;
        SetArray(so, "guardVariants", guardPrefabs.Skip(1).ToArray());
        SetArray(so, "waveSpawns", spawns);
        SetArray(so, "workers", workers.ToArray());
        so.FindProperty("exitPoint").objectReferenceValue = exitPoint;
        so.FindProperty("exitBeyond").objectReferenceValue = exitBeyond;
        so.FindProperty("exitGate").objectReferenceValue = gate;
        so.FindProperty("mirror").objectReferenceValue = mirror;
        SetArray(so, "alarmLights", alarmLights);
        SetArray(so, "brawlSpots", brawlSpots);
        so.ApplyModifiedPropertiesWithoutUndo();

        // Animações de combate (combo, defesa, dano, morte) no jogador e nos guardas.
        Act3AnimationBuilder.Build();
        Act3AnimationBuilder.ApplyToOpenScene();

        EditorSceneManager.SaveScene(scene, FactoryScene);
        AddToBuild(FactoryScene);
        AssetDatabase.SaveAssets();
        Debug.Log("ACT3_FACTORY_OK: metalurgia " + (useModel ? "(modelo do time)" : "(blocos provisórios)") + " criada com " + machines.Length + " máquinas, " +
                  stealthGuards.Count + " guardas, " + workers.Count + " trabalhadores. Altura de referência: " + targetHeight.ToString("0.00") + " m.");
    }

    // ==================================================================
    [MenuItem("Beyond The Mirror/Ato 3/2. Criar cena do museu (cutscene)", priority = 2)]
    public static void BuildMuseum()
    {
        // Cutscene 3D no mapa novo do museu (Segundo Ato final). O modo antigo (cópia da cena do Ato 2
        // com câmera girando e cartelas) continua em BuildMuseumCards.
        EnsureCleanEditor();
        Act3MuseumCutsceneBuilder.Build();
        AddToBuild(MuseumScene);
        AssetDatabase.SaveAssets();
    }

    public static void BuildMuseumCards()
    {
        EnsureCleanEditor();
        string source = EditorBuildSettings.scenes.Select(s => s.path)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == "Act2_Area01_Museu" && File.Exists(p));
        if (source == null)
            source = new[] { "Assets/Scenes/Act2_Area01_Museu.unity", "Assets/BTMAct2/Scenes/Act2_Area01_Museu.unity" }.FirstOrDefault(File.Exists);
        if (source == null)
            throw new Exception("Não encontrei a cena Act2_Area01_Museu para usar como cenário da cutscene.");

        if (File.Exists(MuseumScene))
        {
            if (!EditorUtility.DisplayDialog("Ato 3", "A cena do museu do Ato 3 já existe. Recriar?", "Recriar", "Cancelar"))
                return;
            AssetDatabase.DeleteAsset(MuseumScene);
        }
        CreateFolders();
        if (!AssetDatabase.CopyAsset(source, MuseumScene))
            throw new Exception("Não consegui copiar " + source + ".");

        Scene scene = EditorSceneManager.OpenScene(MuseumScene, OpenSceneMode.Single);
        Vector3 center = Vector3.zero;
        PlayerController player = Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include).FirstOrDefault();
        if (player != null)
        {
            center = player.transform.position;
            player.transform.root.gameObject.SetActive(false); // sem jogador: só câmera de cutscene
        }
        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
            c.gameObject.SetActive(false);

        GameObject camObject = new GameObject("Camera_Cutscene", typeof(Camera), typeof(AudioListener));
        camObject.tag = "MainCamera";
        Camera cam = camObject.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.12f, 0.14f, 0.17f);
        cam.nearClipPlane = 0.05f;
        Transform orbit = new GameObject("Centro_Cutscene").transform;
        orbit.position = center;

        Act3Ending ending = new GameObject("Act3_Final").AddComponent<Act3Ending>();
        SerializedObject so = new SerializedObject(ending);
        so.FindProperty("cutsceneCamera").objectReferenceValue = cam;
        so.FindProperty("orbitCenter").objectReferenceValue = orbit;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene);
        AddToBuild(MuseumScene);
        AssetDatabase.SaveAssets();
        Debug.Log("ACT3_MUSEUM_OK: cutscene do museu criada a partir de " + source + ".");
    }

    // ==================================================================
    [MenuItem("Beyond The Mirror/Ato 3/3. Validar Ato 3", priority = 3)]
    public static void Validate()
    {
        EnsureCleanEditor();
        var problems = new List<string>();
        foreach (string path in GuardPrefabPaths.Concat(new[] { WorkerFPrefabPath, WorkerMPrefabPath, FactoryScene, MuseumScene }))
            if (!File.Exists(path)) problems.Add("Falta: " + path);

        // Personagens do Mixamo (menu "5. Importar personagens"): prefab com Animator e Avatar humanoide válido.
        foreach (Act3CharacterImporter.Spec spec in Act3CharacterImporter.Characters)
        {
            string prefabPath = Act3CharacterImporter.PrefabPath(spec.Name);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Animator animator = prefab != null ? prefab.GetComponentInChildren<Animator>() : null;
            if (prefab == null) problems.Add("Falta o personagem: " + prefabPath + " (rode \"5. Importar personagens\").");
            else if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                problems.Add("Personagem sem Avatar humanoide válido: " + prefabPath);
        }

        if (File.Exists(FactoryScene))
        {
            EditorSceneManager.OpenScene(FactoryScene, OpenSceneMode.Single);
            Act3Mission mission = Object.FindAnyObjectByType<Act3Mission>();
            if (mission == null) problems.Add("Metalurgia sem Act3Mission.");
            else
            {
                SerializedObject so = new SerializedObject(mission);
                CheckArray(so, "machines", 4, problems);
                CheckArray(so, "workers", 3, problems);
                CheckArray(so, "waveSpawns", 1, problems);
                foreach (string field in new[] { "guardPrefab", "exitPoint", "exitGate", "mirror" })
                    if (so.FindProperty(field).objectReferenceValue == null) problems.Add("Act3Mission." + field + " vazio.");
            }
            PlayerController pc = Object.FindAnyObjectByType<PlayerController>();
            if (pc == null) problems.Add("Metalurgia sem jogador.");
            else
                foreach (Type t in new[] { typeof(Act3Character), typeof(Act3Dodge), typeof(Act3Fury), typeof(PlayerHealth) })
                    if (pc.GetComponent(t) == null) problems.Add("Jogador sem " + t.Name + ".");
            NavMeshSurface surface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (surface == null || surface.navMeshData == null) problems.Add("Metalurgia sem NavMesh assada.");
            int missing = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include)
                .Sum(go => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go));
            if (missing > 0) problems.Add(missing + " script(s) faltando na metalurgia.");
        }
        if (File.Exists(MuseumScene))
        {
            EditorSceneManager.OpenScene(MuseumScene, OpenSceneMode.Single);
            Act3Ending ending = Object.FindAnyObjectByType<Act3Ending>();
            if (ending == null) problems.Add("Museu sem Act3Ending.");
            else
            {
                // Cutscene 3D: Timeline ligada, com todas as trilhas ligadas a algo da cena.
                var cutscene = new SerializedObject(ending).FindProperty("cutscene").objectReferenceValue as CutsceneDirector;
                if (cutscene == null || !cutscene.HasTimeline) problems.Add("Museu sem a cutscene 3D (rode \"2. Criar cena do museu\").");
                else
                    foreach (var track in ((UnityEngine.Timeline.TimelineAsset)cutscene.Director.playableAsset).GetOutputTracks())
                        if (!(track is UnityEngine.Timeline.GroupTrack) && cutscene.Director.GetGenericBinding(track) == null)
                            problems.Add("Trilha da cutscene sem ligação: " + track.name);
            }
            foreach (string actor in new[] { "Ethan", "GuardaMuseu1", "GuardaMuseu2", "GuardaMuseu3" }) // a Faxineira saiu: quem confere o catálogo é a Guarda 1
                if (GameObject.Find(actor) == null) problems.Add("Cutscene do museu sem o personagem " + actor + ".");
        }
        string[] build = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        foreach (string path in new[] { FactoryScene, MuseumScene })
            if (!build.Contains(path)) problems.Add("Fora do Build: " + path);

        if (problems.Count == 0)
            Debug.Log("ACT3_VALIDATION_OK: cenas, prefabs, personagens, referências, NavMesh e Build conferidos.");
        else
            Debug.LogError("ACT3_VALIDATION_FAIL:\n- " + string.Join("\n- ", problems));
        if (File.Exists(FactoryScene))
            EditorSceneManager.OpenScene(FactoryScene, OpenSceneMode.Single);
    }

    // ==================================================================
    // Posições do jogo (modelo do time ou blocos provisórios)
    // ==================================================================
    sealed class Spots
    {
        public Vector3 Player; public float PlayerYaw;
        public (Vector3 a, Vector3 b)[] Routes;
        public Vector3[] Workers, Spawns, Brawls;
        public float BrawlYaw;
        public Vector3 Exit, ExitBeyond, Mirror;

        public static Spots FromModel(Act3MapLayout.Mapper mp)
        {
            var s = new Spots
            {
                Player = mp.P(Act3MapLayout.PlayerSpawn.x, Act3MapLayout.PlayerSpawn.y),
                PlayerYaw = mp.Yaw(1f, 0f),
                Workers = Act3MapLayout.Workers.Select(p => mp.P(p.x, p.y)).ToArray(),
                Spawns = Act3MapLayout.WaveSpawns.Select(p => mp.P(p.x, p.y)).ToArray(),
                Brawls = Act3MapLayout.Brawls.Select(p => mp.P(p.x, p.y)).ToArray(),
                BrawlYaw = mp.Yaw(1f, 0f),
                Exit = mp.P(Act3MapLayout.Exit.x, Act3MapLayout.Exit.y),
                ExitBeyond = mp.P(Act3MapLayout.ExitBeyond.x, Act3MapLayout.ExitBeyond.y),
                Mirror = mp.P(Act3MapLayout.Mirror.x, Act3MapLayout.Mirror.y),
            };
            int n = Act3MapLayout.GuardRoutes.GetLength(0);
            s.Routes = new (Vector3, Vector3)[n];
            for (int i = 0; i < n; i++)
                s.Routes[i] = (mp.P(Act3MapLayout.GuardRoutes[i, 0].x, Act3MapLayout.GuardRoutes[i, 0].y),
                               mp.P(Act3MapLayout.GuardRoutes[i, 1].x, Act3MapLayout.GuardRoutes[i, 1].y));
            return s;
        }

        public static Spots Greybox() => new Spots
        {
            Player = new Vector3(-14.5f, 0f, -3.5f), PlayerYaw = 90f,
            Routes = new[]
            {
                (new Vector3(-9.8f, 0f, -7f), new Vector3(-9.8f, 0f, 6.5f)),
                (new Vector3(-1f, 0f, 0.8f), new Vector3(9f, 0f, 0.8f)),
                (new Vector3(-8f, 0f, 7.5f), new Vector3(6f, 0f, 7.5f)),
            },
            Workers = new[] { new Vector3(-15f, 0f, 10.6f), new Vector3(-13.5f, 0f, 11f), new Vector3(-15.3f, 0f, 9.2f) },
            Spawns = new[] { new Vector3(13f, 0f, -10.5f), new Vector3(14.5f, 0f, 4f), new Vector3(-9f, 0f, 10.8f), new Vector3(-2f, 0f, -11f) },
            Brawls = new[] { new Vector3(-1.5f, 0f, 8.4f), new Vector3(9f, 0f, -8.6f), new Vector3(-12.6f, 0f, -6.4f) },
            BrawlYaw = 90f,
            Exit = new Vector3(18.5f, 0f, 0f), ExitBeyond = new Vector3(24f, 0f, 0f), Mirror = new Vector3(28f, 0f, 0f),
        };
    }

    // ==================================================================
    // Ambiente
    // ==================================================================
    sealed class Materials
    {
        public readonly Material Floor = Mat("Act3_Piso", FloorColor);
        public readonly Material Wall = Mat("Act3_Parede", WallColor);
        public readonly Material Metal = Mat("Act3_Metal", MetalColor);
        public readonly Material Crate = Mat("Act3_Caixote", CrateColor);
        public readonly Material Worker = Mat("Act3_Trabalhador", WorkerColor);
        public readonly Material Guard = Mat("Act3_Guarda", GuardColor);
        public readonly Material Town = Mat("Act3_Cidade", TownColor);
        public readonly Material Lamp = Mat("Act3_Lampada", new Color(1f, 0.75f, 0.45f), new Color(1.6f, 1.05f, 0.5f));
        public readonly Material Dark = Mat("Act3_Escuro", new Color(0.02f, 0.02f, 0.025f));
        public readonly Material Brick = Mat("Act3_Tijolo", new Color(0.3f, 0.24f, 0.22f));
        public readonly Material Fire = Mat("Act3_Fogo", new Color(1f, 0.5f, 0.2f), new Color(3f, 1.2f, 0.3f));
        public readonly Material Mirror = Mat("Act3_Espelho", new Color(0.75f, 0.82f, 0.95f), new Color(0.35f, 0.45f, 0.7f));
    }

    static GameObject BuildHall(Transform env, Materials m)
    {
        Transform hall = new GameObject("Galpao").transform;
        hall.SetParent(env);
        Box("Piso", hall, new Vector3(0f, -0.25f, 0f), new Vector3(34f, 0.5f, 26f), m.Floor);
        Box("Parede_Norte", hall, new Vector3(0f, 3.5f, 12.25f), new Vector3(34f, 7f, 0.5f), m.Wall);
        Box("Parede_Sul", hall, new Vector3(0f, 3.5f, -12.25f), new Vector3(34f, 7f, 0.5f), m.Wall);
        Box("Parede_Oeste", hall, new Vector3(-16.75f, 3.5f, 0f), new Vector3(0.5f, 7f, 25f), m.Wall);
        // Parede leste com a porta dos fundos (vão de 3,2 m).
        Box("Parede_Leste_Sul", hall, new Vector3(16.75f, 3.5f, -7.05f), new Vector3(0.5f, 7f, 10.9f), m.Wall);
        Box("Parede_Leste_Norte", hall, new Vector3(16.75f, 3.5f, 7.05f), new Vector3(0.5f, 7f, 10.9f), m.Wall);
        Box("Parede_Leste_Verga", hall, new Vector3(16.75f, 5.3f, 0f), new Vector3(0.5f, 3.4f, 3.2f), m.Wall);
        Box("Telhado", hall, new Vector3(0f, 7.25f, 0f), new Vector3(34f, 0.5f, 26f), m.Wall);
        GameObject gate = Box("Portao_Fundos", hall, new Vector3(16.75f, 1.8f, 0f), new Vector3(0.3f, 3.6f, 3.2f), m.Metal);

        // Colunas de ferro fundido (planta: centro-esquerda, frente, e duas ao fundo).
        foreach (Vector3 c in new[] { new Vector3(-8f, 0f, -1f), new Vector3(3.5f, 0f, -7f), new Vector3(-6.5f, 0f, 9f), new Vector3(8f, 0f, 9f) })
            Prim(PrimitiveType.Cylinder, "Coluna", hall, c + Vector3.up * 3.5f, new Vector3(0.8f, 3.5f, 0.8f), m.Metal);

        BuildPlanProps(hall, m);

        // Caixotes soltos que servem de cobertura para a furtividade.
        Vector3[] crates =
        {
            new Vector3(-3f, 0f, -7.5f), new Vector3(6f, 0f, -9.8f), new Vector3(-6.8f, 0f, 3f),
            new Vector3(10.5f, 0f, 4.8f), new Vector3(12.5f, 0f, -3f), new Vector3(-1.5f, 0f, 2.2f)
        };
        foreach (Vector3 c in crates)
            Box("Caixote", hall, c + Vector3.up * 0.6f, Vector3.one * 1.2f, m.Crate);

        // Beco dos fundos.
        Transform alley = new GameObject("Beco").transform;
        alley.SetParent(env);
        Box("Piso_Beco", alley, new Vector3(23.5f, -0.25f, 0f), new Vector3(13f, 0.5f, 6.4f), m.Floor);
        Box("Muro_Beco_Sul", alley, new Vector3(23.5f, 2.5f, -3.45f), new Vector3(13f, 5f, 0.5f), m.Wall);
        Box("Muro_Beco_Norte", alley, new Vector3(23.5f, 2.5f, 3.45f), new Vector3(13f, 5f, 0.5f), m.Wall);
        Box("Grade_Fim_Beco", alley, new Vector3(30.25f, 1.6f, 0f), new Vector3(0.3f, 3.2f, 6.4f), m.Metal);

        // Peças soltas para arremessar (usam o PlayerPickup e o NoiseEmitter existentes).
        Vector3[] throwables =
        {
            new Vector3(-10.5f, 0.3f, 3.5f), new Vector3(-7f, 0.3f, -4f), new Vector3(-1f, 0.3f, -1f), new Vector3(3f, 0.3f, 0.5f),
            new Vector3(7f, 0.3f, -3.5f), new Vector3(6.5f, 0.3f, 7f), new Vector3(-1.5f, 0.3f, 8f), new Vector3(11f, 0.3f, -1.5f)
        };
        Transform loose = new GameObject("Pecas_Arremessaveis").transform;
        loose.SetParent(env);
        foreach (Vector3 p in throwables)
        {
            GameObject piece = Box("Peca_de_Ferro", loose, p, new Vector3(0.38f, 0.26f, 0.38f), m.Metal);
            piece.tag = "Throwable";
            Rigidbody body = piece.AddComponent<Rigidbody>();
            body.mass = 1f;
            piece.AddComponent<NoiseEmitter>();
        }
        return gate;
    }


    /// <summary>Elementos da planta "Ala de Metalurgia" (blocos provisórios até chegar o modelo 3D).</summary>
    static void BuildPlanProps(Transform hall, Materials m)
    {
        Transform props = new GameObject("Planta_Metalurgia").transform;
        props.SetParent(hall);

        // Fornos de fundição (parede do fundo).
        foreach (float x in new[] { -4.2f, -0.2f })
        {
            Box("Forno_Fundicao", props, new Vector3(x, 1.5f, 10.9f), new Vector3(3f, 3f, 2f), m.Brick);
            Box("Chamine_Forno", props, new Vector3(x, 5f, 11.3f), new Vector3(1.2f, 4f, 1.2f), m.Brick);
            GameObject mouth = Box("Boca_Forno", props, new Vector3(x, 0.9f, 9.88f), new Vector3(1.4f, 1f, 0.05f), m.Fire);
            Object.DestroyImmediate(mouth.GetComponent<Collider>());
            Light fire = new GameObject("Fogo").AddComponent<Light>();
            fire.transform.SetParent(props);
            fire.transform.position = new Vector3(x, 1.2f, 9.2f);
            fire.type = LightType.Point;
            fire.color = new Color(1f, 0.45f, 0.15f);
            fire.intensity = 5f;
            fire.range = 7f;
        }

        // Caldeira (canto do fundo à direita).
        Prim(PrimitiveType.Cylinder, "Caldeira", props, new Vector3(12.5f, 1.8f, 9.2f), new Vector3(3.2f, 1.8f, 3.2f), m.Metal);
        Prim(PrimitiveType.Cylinder, "Cano_Caldeira", props, new Vector3(14.8f, 4.5f, 9.2f), new Vector3(0.35f, 2.5f, 0.35f), m.Metal);

        // Matéria-prima (barras e lingotes) na parede da esquerda.
        foreach (Vector3 p in new[] { new Vector3(-14.6f, 0f, 6f), new Vector3(-14.6f, 0f, 2f), new Vector3(-11.6f, 0f, 8f) })
            Box("Materia_Prima_Lingotes", props, p + Vector3.up * 0.8f, new Vector3(2f, 1.6f, 3f), m.Crate);

        // Armazenamento de peças (frente à esquerda).
        Box("Armazenamento_Pecas", props, new Vector3(-11f, 0.8f, -9.5f), new Vector3(3.2f, 1.6f, 2.4f), m.Crate);
        Box("Caixote", props, new Vector3(-8.8f, 0.5f, -10.4f), Vector3.one, m.Crate);

        // Bancada com bigorna (frente à direita).
        Box("Bancada_Trabalho", props, new Vector3(9f, 0.5f, -6f), new Vector3(3f, 1f, 1.6f), m.Crate);
        Box("Bigorna", props, new Vector3(8.4f, 1.2f, -6f), new Vector3(0.8f, 0.4f, 0.4f), m.Metal);

        // Produtos prontos (parede da direita, perto da saída dos fundos).
        Box("Produtos_Prontos", props, new Vector3(15.6f, 1f, -8f), new Vector3(1f, 2f, 4f), m.Crate);

        // Carrinho de mão (frente, centro).
        Box("Carrinho", props, new Vector3(0.5f, 0.6f, -10.2f), new Vector3(2.2f, 0.6f, 1.2f), m.Crate);
    }

    static BreakableMachine[] BuildMachines(Transform env, Materials m)
    {
        Transform group = new GameObject("Maquinas").transform;
        group.SetParent(env);
        // As 4 prensas de moldagem da planta.
        Vector3[] positions = { new Vector3(-3f, 0f, 5.5f), new Vector3(4.5f, 0f, 4f), new Vector3(-5f, 0f, -2.5f), new Vector3(1.5f, 0f, -4f) };
        var machines = new List<BreakableMachine>();
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject root = new GameObject("Prensa_" + (i + 1));
            root.transform.SetParent(group);
            root.transform.position = positions[i];
            GameObject body = Box("Corpo", root.transform, positions[i] + new Vector3(0f, 1.2f, 0f), new Vector3(3.2f, 2.4f, 2f), m.Metal);
            GameObject chimney = Prim(PrimitiveType.Cylinder, "Chamine", root.transform, positions[i] + new Vector3(0.9f, 3.4f, 0f), new Vector3(0.6f, 1f, 0.6f), m.Metal);
            GameObject wheel = Prim(PrimitiveType.Cylinder, "Volante", root.transform, positions[i] + new Vector3(-1.85f, 1.4f, 0f), new Vector3(1.7f, 0.12f, 1.7f), m.Wall);
            wheel.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            foreach (GameObject part in new[] { body, chimney, wheel })
                Object.DestroyImmediate(part.GetComponent<Collider>());
            BoxCollider collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(-0.2f, 1.2f, 0f);
            collider.size = new Vector3(3.8f, 2.4f, 2f);

            Light light = new GameObject("Luz_Funcionando").AddComponent<Light>();
            light.transform.SetParent(root.transform);
            light.transform.position = positions[i] + new Vector3(0f, 2.8f, 1.3f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.3f);
            light.intensity = 2f;
            light.range = 4f;

            BreakableMachine machine = root.AddComponent<BreakableMachine>();
            SerializedObject so = new SerializedObject(machine);
            SetArray(so, "bodyRenderers", new Object[] { body.GetComponent<Renderer>(), chimney.GetComponent<Renderer>() });
            so.FindProperty("runningLight").objectReferenceValue = light;
            so.FindProperty("spinningPart").objectReferenceValue = wheel.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
            machines.Add(machine);
        }
        return machines.ToArray();
    }

    static void BuildTownBackdrop(Transform env, Materials m)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(TownModel);
        if (model == null)
        {
            Debug.LogWarning("ACT3: LowPolyDarkTown não encontrado; o beco fica sem a cidade ao fundo.");
            return;
        }
        GameObject town = (GameObject)PrefabUtility.InstantiatePrefab(model);
        town.name = "Cidade_Revolucao_Industrial (LowPolyDarkTown)";
        town.transform.SetParent(env);
        foreach (Renderer r in town.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials = Enumerable.Repeat(m.Town, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
        Bounds b = GetBounds(town);
        float width = Mathf.Max(b.size.x, b.size.z);
        if (width > 0.01f)
            town.transform.localScale *= 70f / width;
        b = GetBounds(town);
        town.transform.position += new Vector3(68f - b.center.x, -b.min.y - 0.3f, -b.center.z);
    }

    static Light[] BuildLighting(Transform env)
    {
        Transform group = new GameObject("Iluminacao").transform;
        group.SetParent(env);
        Light moon = new GameObject("Luar").AddComponent<Light>();
        moon.transform.SetParent(group);
        moon.type = LightType.Directional;
        moon.color = new Color(0.55f, 0.65f, 0.85f);
        moon.intensity = 0.35f;
        moon.transform.rotation = Quaternion.Euler(55f, -40f, 0f);

        foreach (Vector3 p in new[] { new Vector3(-4f, 5.8f, 0f), new Vector3(6f, 5.8f, -2f), new Vector3(-12f, 5.8f, -7f), new Vector3(10f, 5.8f, -7f), new Vector3(23f, 4f, 0f) })
        {
            Light lamp = new GameObject("Lampiao").AddComponent<Light>();
            lamp.transform.SetParent(group);
            lamp.transform.position = p;
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.72f, 0.42f);
            lamp.intensity = 7f;
            lamp.range = 13f;
            lamp.shadows = LightShadows.Soft;
        }

        var alarms = new List<Light>();
        foreach (Vector3 p in new[] { new Vector3(-10f, 6f, 0f), new Vector3(0f, 6f, 0f), new Vector3(10f, 6f, 0f) })
        {
            Light alarm = new GameObject("Luz_Alarme").AddComponent<Light>();
            alarm.transform.SetParent(group);
            alarm.transform.position = p;
            alarm.type = LightType.Point;
            alarm.color = new Color(1f, 0.12f, 0.08f);
            alarm.range = 16f;
            alarm.intensity = 3f;
            alarm.enabled = false;
            alarms.Add(alarm);
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.16f, 0.18f, 0.23f);
        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.08f, 0.09f, 0.12f);
        RenderSettings.fogDensity = 0.028f;
        return alarms.ToArray();
    }

    /// <summary>
    /// Espelho de pé apoiado no chão (antes era um espelho de mão solto a 1,2 m do chão, "voando").
    /// O lugar é ajustado para longe de caixotes e paredes do mapa, que atrapalhavam a interação,
    /// e ele fica virado para o salão. Sem colisores: não bloqueia a passagem.
    /// </summary>
    static Act3MirrorPoint BuildMirror(Transform env, Materials m, Vector3 at, Vector3 faceTowards)
    {
        at = FindClearSpot(at, new Vector3(0.45f, 0.6f, 0.45f), 3f);
        GameObject root = new GameObject("Ponto_Espelho");
        root.transform.SetParent(env);
        root.transform.position = at;
        Vector3 look = faceTowards - at;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
            root.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);

        // Medidas para a Elisa da fábrica (~1,2 m de altura em cena).
        const float height = 1.3f, width = 0.62f;
        Transform t = root.transform;
        Part(PrimitiveType.Cube, "Moldura", t, new Vector3(0f, height * 0.5f + 0.06f, 0f), new Vector3(width, height, 0.05f), m.Crate);
        Part(PrimitiveType.Cube, "Espelho", t, new Vector3(0f, height * 0.5f + 0.06f, 0.028f), new Vector3(width - 0.1f, height - 0.1f, 0.01f), m.Mirror);
        Part(PrimitiveType.Cube, "Pe_Esquerdo", t, new Vector3(-width * 0.42f, 0.03f, -0.05f), new Vector3(0.07f, 0.06f, 0.42f), m.Dark);
        Part(PrimitiveType.Cube, "Pe_Direito", t, new Vector3(width * 0.42f, 0.03f, -0.05f), new Vector3(0.07f, 0.06f, 0.42f), m.Dark);
        Part(PrimitiveType.Cube, "Apoio_Traseiro", t, new Vector3(0f, 0.45f, -0.16f), new Vector3(0.05f, 0.9f, 0.04f), m.Dark)
            .transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);

        Light glow = new GameObject("Brilho").AddComponent<Light>();
        glow.transform.SetParent(root.transform, false);
        glow.transform.localPosition = new Vector3(0f, height * 0.6f, 0.4f);
        glow.type = LightType.Point;
        glow.color = new Color(0.6f, 0.75f, 1f);
        glow.range = 4f;
        Act3MirrorPoint mirror = root.AddComponent<Act3MirrorPoint>();
        SerializedObject so = new SerializedObject(mirror);
        so.FindProperty("glow").objectReferenceValue = glow;
        so.ApplyModifiedPropertiesWithoutUndo();
        return mirror;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    /// <summary>
    /// Ponto livre mais próximo de <paramref name="at"/> (até <paramref name="maxDistance"/>): uma caixa do tamanho
    /// de quem está de pé ali, acima do piso, não pode tocar colisores do mapa (caixotes, vigas, paredes).
    /// </summary>
    static Vector3 FindClearSpot(Vector3 at, Vector3 halfExtents, float maxDistance)
    {
        Physics.SyncTransforms();
        for (float r = 0f; r <= maxDistance + 0.001f; r += 0.25f)
        {
            int steps = r <= 0f ? 1 : Mathf.Max(8, Mathf.RoundToInt(2f * Mathf.PI * r / 0.25f));
            for (int i = 0; i < steps; i++)
            {
                float angle = i * Mathf.PI * 2f / steps;
                Vector3 p = at + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * r;
                // Margem de ~1 m em volta para a Elisa chegar perto e apertar E.
                if (!Physics.CheckBox(p + Vector3.up * (halfExtents.y + 0.15f), halfExtents + new Vector3(0.55f, 0f, 0.55f),
                        Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (r > 0f)
                        Debug.Log($"Ato 3: espelho afastado {r:0.00} m de caixotes/paredes ({at} -> {p}).");
                    return p;
                }
            }
        }
        Debug.LogWarning("Ato 3: não achei lugar livre para o espelho; mantendo a posição do layout.");
        return at;
    }

    static void BakeNavMesh(Scene scene)
    {
        NavMeshSurface surface = new GameObject("NavMesh_Metalurgia").AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        string path = Root + "/Scenes/Act3_Fabrica_NavMesh.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(surface.navMeshData, path);
        EditorUtility.SetDirty(surface);
    }

    // ==================================================================
    // Personagens
    // ==================================================================
    static PlayerController PlacePlayer(Vector3 position, float yaw)
    {
        GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerRig));
        if (rig == null) throw new Exception("Não encontrei " + PlayerRig + ".");
        rig.name = "Act3_PlayerRig (Elisa)";
        PlayerController player = rig.GetComponentInChildren<PlayerController>(true);
        player.transform.localScale = Vector3.one * PlayerScale;
        CharacterController controller = player.GetComponent<CharacterController>();
        player.transform.position = position + Vector3.up * ((controller.height * 0.5f - controller.center.y) * PlayerScale + 0.06f);
        player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        player.attackDamage = 1f;

        SerializedObject health = new SerializedObject(player.GetComponent<PlayerHealth>());
        health.FindProperty("maxHealth").floatValue = 5f; // GDD: 5 de vida
        health.ApplyModifiedPropertiesWithoutUndo();

        if (player.GetComponent<Act3Character>() == null) player.gameObject.AddComponent<Act3Character>();
        if (player.GetComponent<Act3Dodge>() == null) player.gameObject.AddComponent<Act3Dodge>();
        if (player.GetComponent<Act3Fury>() == null) player.gameObject.AddComponent<Act3Fury>();

        CameraController camera = rig.GetComponentInChildren<CameraController>(true);
        if (camera != null)
        {
            camera.target = player.transform;
            camera.distance = 2.6f;
            camera.heightOffset = 0.6f;
            camera.transform.SetPositionAndRotation(player.transform.position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 1f, -2.6f),
                Quaternion.Euler(12f, yaw, 0f));
        }
        foreach (Camera c in rig.GetComponentsInChildren<Camera>(true))
        {
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.06f, 0.07f, 0.1f);
        }
        JournalUI journal = rig.GetComponentInChildren<JournalUI>(true);
        if (journal != null)
        {
            journal.titleText.text = "";
            journal.contentText.text = "";
        }
        return player;
    }

    static void BuildCharacterPrefabs(Scene destination, float targetHeight, Materials m)
    {
        Scene source = EditorSceneManager.OpenScene(TemplateScene, OpenSceneMode.Additive);
        try
        {
            GameObject template = source.GetRootGameObjects().FirstOrDefault(go => go.GetComponent<EnemyAI>() != null);
            if (template == null) throw new Exception("SampleScene não tem mais o guarda de combate (EnemyAI) usado como base.");
            SceneManager.SetActiveScene(destination);

            // Guardas da fábrica: corpo de combate, visão e vida do projeto + FactoryGuardAI. Um prefab por
            // modelo do time (menu "5. Importar personagens"); sem o modelo, fica o boneco com a farda azul.
            for (int g = 0; g < GuardPrefabPaths.Length; g++)
            {
                GameObject guard = Object.Instantiate(template);
                SceneManager.MoveGameObjectToScene(guard, destination);
                guard.name = Path.GetFileNameWithoutExtension(GuardPrefabPaths[g]);
                Strip(guard, keepVision: true);
                if (HasCharacter(GuardModels[g]))
                    ReplaceVisual(guard, Act3CharacterImporter.PrefabPath(GuardModels[g]), null);
                else
                    ReplaceVisual(guard, DummyPath + "HumanM_Dummy_Red.prefab", m.Guard);
                NormalizeHeight(guard, targetHeight);
                SerializedObject vision = new SerializedObject(guard.GetComponent<EnemyVision>());
                vision.FindProperty("player").objectReferenceValue = null; // apontava para o jogador da SampleScene
                vision.FindProperty("viewAngle").floatValue = 110f;
                vision.FindProperty("viewDistance").floatValue = 9f;
                vision.FindProperty("eyeHeight").floatValue = targetHeight * 0.85f;
                vision.FindProperty("playerTargetHeight").floatValue = targetHeight * 0.5f;
                vision.ApplyModifiedPropertiesWithoutUndo();
                guard.AddComponent<FactoryGuardAI>();
                PrefabUtility.SaveAsPrefabAsset(guard, GuardPrefabPaths[g]);
                Object.DestroyImmediate(guard);
            }

            // Trabalhadores: mesmo corpo com locomoção, sem combate. Modelo da trabalhadora do time
            // (ou o boneco cinza-azulado, se ela ainda não foi importada).
            bool realWorker = HasCharacter(WorkerModel);
            foreach (var (path, model) in new[] { (WorkerFPrefabPath, "HumanF_Dummy_Red.prefab"), (WorkerMPrefabPath, "HumanM_Dummy_Red.prefab") })
            {
                GameObject worker = Object.Instantiate(template);
                SceneManager.MoveGameObjectToScene(worker, destination);
                worker.name = Path.GetFileNameWithoutExtension(path);
                Strip(worker, keepVision: false);
                if (realWorker)
                    ReplaceVisual(worker, Act3CharacterImporter.PrefabPath(WorkerModel), null);
                else
                    ReplaceVisual(worker, DummyPath + model, m.Worker);
                NormalizeHeight(worker, targetHeight * (realWorker || model.StartsWith("HumanF") ? 0.95f : 1f));
                worker.AddComponent<EscortWorker>();
                PrefabUtility.SaveAsPrefabAsset(worker, path);
                Object.DestroyImmediate(worker);
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(source, true);
            SceneManager.SetActiveScene(destination);
        }
    }

    static bool HasCharacter(string name) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(Act3CharacterImporter.PrefabPath(name)) != null;

    static void Strip(GameObject go, bool keepVision)
    {
        // Ordem importa: EnemyAI exige EnemyHearing.
        foreach (Type t in new[] { typeof(EnemyAI), typeof(EnemyKeyCarrier), typeof(EnemyHearing), typeof(EnemyAlert), typeof(Interactable) })
            foreach (Component c in go.GetComponents(t))
                Object.DestroyImmediate(c);
        if (!keepVision)
            foreach (Type t in new[] { typeof(EnemyHealth), typeof(EnemyVision) })
                foreach (Component c in go.GetComponents(t))
                    Object.DestroyImmediate(c);
        if (go.tag == "Player") go.tag = "Untagged";
    }

    static void ReplaceVisual(GameObject root, string modelPath, Material material)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null) throw new Exception("Não encontrei o modelo " + modelPath + ".");
        MeshRenderer placeholder = root.GetComponent<MeshRenderer>();
        if (placeholder != null) placeholder.enabled = false;
        for (int i = root.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
        GameObject visual = Object.Instantiate(model);
        visual.name = "Modelo";
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        if (material != null)
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(material, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
    }

    static void NormalizeHeight(GameObject root, float targetHeight)
    {
        root.transform.position = Vector3.zero;
        float height = VisualHeight(root, 0f);
        if (height > 0.05f)
            root.transform.localScale *= targetHeight / height;
    }

    static FactoryGuardAI PlaceGuard(GameObject prefab, Transform parent, Transform routes, string name, Vector3 a, Vector3 b)
    {
        GameObject guard = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        guard.name = name;
        guard.transform.SetParent(parent);
        guard.transform.position = a;
        guard.transform.rotation = Quaternion.LookRotation(b - a);
        Transform[] route = { Point(routes, name + "_Rota_A", a), Point(routes, name + "_Rota_B", b) };
        FactoryGuardAI ai = guard.GetComponent<FactoryGuardAI>();
        SerializedObject so = new SerializedObject(ai);
        SetArray(so, "route", route);
        so.ApplyModifiedPropertiesWithoutUndo();
        return ai;
    }

    static EscortWorker PlaceWorker(string prefabPath, Transform parent, string name, Vector3 position)
    {
        GameObject worker = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));
        worker.name = name;
        worker.transform.SetParent(parent);
        worker.transform.position = position;
        worker.transform.rotation = Quaternion.Euler(0f, 135f, 0f);
        return worker.GetComponent<EscortWorker>();
    }

    // ==================================================================
    // Utilidades
    // ==================================================================
    static void EnsureCleanEditor()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes de usar as ferramentas do Ato 3.");
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                throw new Exception("Salve ou descarte as mudanças das cenas abertas antes de continuar.");
    }

    static void CreateFolders()
    {
        foreach (string dir in new[] { "Scenes", "Prefabs", "Materials" })
            Directory.CreateDirectory(Root + "/" + dir);
        AssetDatabase.Refresh();
    }

    static void AddToBuild(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static Material Mat(string name, Color color, Color? emission = null)
    {
        string path = Root + "/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new Exception("Shader URP Lit não encontrado.");
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.15f);
        if (emission.HasValue)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission.Value);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        => Prim(PrimitiveType.Cube, name, parent, position, scale, material);

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    static Transform Point(Transform parent, string name, Vector3 position)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent);
        t.position = position;
        return t;
    }

    static Bounds GetBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static float VisualHeight(GameObject go, float fallback)
    {
        // Só o visual ativo (o boneco antigo fica desativado debaixo do jogador).
        Renderer[] renderers = go.GetComponentsInChildren<SkinnedMeshRenderer>(false);
        if (renderers.Length == 0)
            renderers = go.GetComponentsInChildren<Renderer>(false).Where(r => r.gameObject != go).ToArray();
        if (renderers.Length == 0) return fallback;
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b.size.y > 0.05f ? b.size.y : fallback;
    }

    static void SetArray(SerializedObject so, string field, Object[] values)
    {
        SerializedProperty array = so.FindProperty(field);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CheckArray(SerializedObject so, string field, int minimum, List<string> problems)
    {
        SerializedProperty array = so.FindProperty(field);
        int filled = 0;
        for (int i = 0; i < array.arraySize; i++)
            if (array.GetArrayElementAtIndex(i).objectReferenceValue != null) filled++;
        if (filled < minimum) problems.Add("Act3Mission." + field + ": " + filled + " de " + minimum + ".");
    }
}
