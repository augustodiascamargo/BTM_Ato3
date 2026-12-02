using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

/// <summary>
/// Fase 4: monta a cutscene 3D do museu na cena Act3_Museu_Cutscene.
/// - Acha o espelho (espelho:*) e o colar (colar:*), o corredor mais longo, uma sala para o
///   interrogatório e um canto de biblioteca (por nomes de livros/estantes ou com props simples).
/// - Coloca Ethan, os 3 guardas e a faxineira (prefabs de "5. Importar personagens").
/// - Cria a Timeline Assets/BTMAct3/Cutscene/Act3_Museu.playable com trilhas de fade, legenda,
///   câmera e uma trilha por ator, e liga no Act3Ending.
/// Tudo fica em "Act3_Cutscene3D" na cena: marcadores de câmera e de atores podem ser movidos à mão.
/// Rodar de novo refaz tudo (e descarta ajustes feitos à mão nos marcadores e na Timeline).
/// </summary>
public static class Act3MuseumCutsceneBuilder
{
    const string ScenePath = "Assets/BTMAct3/Scenes/Act3_Museu_Cutscene.unity";
    const string Folder = "Assets/BTMAct3/Cutscene";
    const string TimelinePath = Folder + "/Act3_Museu.playable";
    const string RootName = "Act3_Cutscene3D";
    const string Kevin = "Assets/Kevin Iglesias/Human Animations/Animations/";

    // ------------------------------------------------------------------
    [MenuItem("Beyond The Mirror/Ato 3/6. Criar cutscene 3D do museu", priority = 8)]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        if (!File.Exists(ScenePath))
            Act3Builder.BuildMuseum();
        if (!File.Exists(ScenePath))
            throw new Exception("Cena do museu não encontrada: " + ScenePath);

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Act3Ending ending = Object.FindAnyObjectByType<Act3Ending>();
        if (ending == null)
            throw new Exception("A cena do museu não tem Act3Ending. Rode \"2. Criar cena do museu\" antes.");

        GameObject old = GameObject.Find(RootName);
        if (old != null)
            Object.DestroyImmediate(old);
        HideAct2Leftovers();

        bool backfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true;
        Physics.SyncTransforms();
        try
        {
            var builder = new Builder(ending);
            builder.Run();
        }
        finally
        {
            Physics.queriesHitBackfaces = backfaces;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    /// <summary>Guardas do Ato 2 e jogador ficam desligados (não fazem parte da cutscene).</summary>
    static void HideAct2Leftovers()
    {
        GameObject guards = GameObject.Find("Guardas_Iniciais_Ato2");
        if (guards != null)
            guards.SetActive(false);
        foreach (EnemyAI enemy in Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Exclude))
            enemy.gameObject.SetActive(false);
    }

    // ==================================================================
    sealed class Builder
    {
        readonly Act3Ending ending;
        Transform root, markers, cameras, props;
        PlayableDirector director;
        TimelineAsset timeline;
        Act3CutsceneUI ui;
        Camera cam;
        float floorY;
        readonly List<string> notes = new List<string>();

        // Lugares
        Vector3 mirror, necklace, F, D, E, side, guardStart, exitX, room, roomQ, roomSide, library, libForward;
        Bounds mirrorBounds;
        bool libraryFromMap;

        // Atores
        Act3Actor ethan, g1, g2, g3, fax;
        Transform ethanHead, ethanChest, diary;
        readonly Dictionary<Act3Actor, Act3ActorTrack> actorTracks = new Dictionary<Act3Actor, Act3ActorTrack>();
        Act3ShotTrack shotTrack;
        Act3SubtitleTrack subTrack;
        Act3FadeTrack fadeTrack;

        AnimationClip talkM, talkF, deathM;

        public Builder(Act3Ending ending) { this.ending = ending; }

        public void Run()
        {
            root = new GameObject(RootName).transform;
            markers = Child(root, "Marcadores_Atores");
            cameras = Child(root, "Cameras");
            props = Child(root, "Props");

            Layout();
            SetupCameraAndUi();
            SpawnActors();
            BuildProps();
            Lighting();
            CreateTimeline();
            Script();
            Bind();

            double total = timeline.duration;
            Debug.Log("ACT3_CUTSCENE_OK: cutscene 3D do museu criada (" + total.ToString("0.0") + " s). " +
                      (notes.Count > 0 ? "Observações: " + string.Join("; ", notes) : ""));
        }

        // ---------------------------------------------------------- lugares
        void Layout()
        {
            Transform center = GameObject.Find("Centro_Cutscene")?.transform;
            Vector3 reference = center != null ? center.position : Vector3.zero;
            floorY = Physics.Raycast(reference + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 5f) ? hit.point.y : reference.y;

            Bounds? mb = NamedBounds(n => n.StartsWith("espelho:", StringComparison.OrdinalIgnoreCase));
            Bounds? nb = NamedBounds(n => n.StartsWith("colar:", StringComparison.OrdinalIgnoreCase));
            if (mb == null)
            {
                notes.Add("espelho:* não encontrado; usei o centro antigo da cutscene");
                mb = new Bounds(reference + Vector3.up * 1.2f, Vector3.one * 0.4f);
            }
            mirrorBounds = mb.Value;
            mirror = mirrorBounds.center;
            necklace = nb?.center ?? mirror;

            // Frente da vitrine: direção com chão livre e mais espaço.
            float ring = Mathf.Max(mirrorBounds.extents.x, mirrorBounds.extents.z) + 0.7f;
            float best = -1f;
            for (float extra = 0f; extra <= 1.2f && best < 0f; extra += 0.4f)
                for (int i = 0; i < 16; i++)
                {
                    Vector3 d = Dir(i * 22.5f);
                    if (!Standable(Flat(mirror) + d * (ring + extra), out Vector3 p))
                        continue;
                    float free = Free(p, d, 10f);
                    if (free > best) { best = free; F = d; E = p; }
                }
            if (best < 0f)
            {
                notes.Add("sem chão livre em volta da vitrine; Ethan foi para o centro antigo");
                E = Ground(reference);
                F = Flat(E - mirror).normalized;
                if (F.sqrMagnitude < 0.01f) F = Vector3.forward;
            }
            side = Vector3.Cross(Vector3.up, F).normalized;

            // Corredor por onde os guardas chegam (não pode ser para dentro da vitrine).
            best = -1f;
            float freeD = 3f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 d = Dir(i * 22.5f);
                if (Vector3.Dot(d, -F) > 0.4f) continue;
                float free = Free(E, d, 12f);
                if (free > best) { best = free; D = d; freeD = free; }
            }
            if (best < 0f) { D = F; freeD = Free(E, F, 12f); }
            guardStart = StandableAlong(E, D, Mathf.Clamp(freeD - 0.8f, 2.5f, 9f));
            exitX = StandableAlong(E, D, Mathf.Clamp(freeD - 1.2f, 2.5f, 8f));

            // Sala do interrogatório: ponto livre, bem cercado, longe do espelho.
            Bounds map = MapBounds();
            float bestScore = float.MinValue;
            room = Vector3.zero;
            bool foundRoom = false;
            for (float x = map.min.x + 1f; x < map.max.x - 1f; x += 1.25f)
                for (float z = map.min.z + 1f; z < map.max.z - 1f; z += 1.25f)
                {
                    if (!Standable(new Vector3(x, floorY, z), out Vector3 p)) continue;
                    float dist = Vector3.Distance(Flat(p), Flat(E));
                    if (dist < 7f) continue;
                    float min = float.MaxValue, sum = 0f;
                    for (int i = 0; i < 8; i++)
                    {
                        float f = Free(p, Dir(i * 45f), 6f);
                        min = Mathf.Min(min, f);
                        sum += f;
                    }
                    if (min < 1.5f) continue;
                    float score = -Mathf.Abs(sum / 8f - 3.2f) + Mathf.Min(dist, 20f) * 0.05f;
                    if (score > bestScore) { bestScore = score; room = p; foundRoom = true; }
                }
            if (!foundRoom)
            {
                notes.Add("nenhuma sala livre achada; o interrogatório usa o fim do corredor");
                room = StandableAlong(E, D, Mathf.Clamp(freeD - 1f, 2f, 10f));
            }
            roomQ = MostFreeDir(room, 8, null);
            roomSide = Vector3.Cross(Vector3.up, roomQ).normalized;

            // Biblioteca: nomes de livros/estantes; senão, outro canto livre com props.
            string[] keys = { "book", "livro", "estante", "shelf", "biblio", "library", "documento", "arquivo", "papel" };
            Bounds? books = NamedBounds(n => keys.Any(k => n.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0));
            bool foundLibrary = false;
            if (books != null)
            {
                Vector3 c = books.Value.center;
                float r = Mathf.Max(books.Value.extents.x, books.Value.extents.z);
                if (r < 6f)
                    for (int i = 0; i < 16 && !foundLibrary; i++)
                    {
                        Vector3 d = Dir(i * 22.5f);
                        if (Standable(Flat(c) + d * (r + 0.9f), out Vector3 p))
                        {
                            library = p;
                            libForward = -d;
                            foundLibrary = true;
                            libraryFromMap = true;
                        }
                    }
            }
            if (!foundLibrary)
            {
                bestScore = float.MinValue;
                for (float x = map.min.x + 1f; x < map.max.x - 1f; x += 1.25f)
                    for (float z = map.min.z + 1f; z < map.max.z - 1f; z += 1.25f)
                    {
                        if (!Standable(new Vector3(x, floorY, z), out Vector3 p)) continue;
                        float dr = Vector3.Distance(Flat(p), Flat(room)), de = Vector3.Distance(Flat(p), Flat(E));
                        if (dr < 5f || de < 5f) continue;
                        // Encostado numa parede (estante) com espaço na frente.
                        Vector3 wall = Vector3.zero;
                        float wallDist = 99f;
                        for (int i = 0; i < 8; i++)
                        {
                            float f = Free(p, Dir(i * 45f), 6f);
                            if (f < wallDist) { wallDist = f; wall = Dir(i * 45f); }
                        }
                        if (wallDist < 1.6f || wallDist > 3f || Free(p, -wall, 6f) < 2.5f) continue;
                        float score = Mathf.Min(dr, de) * 0.1f - Mathf.Abs(wallDist - 2.2f);
                        if (score > bestScore) { bestScore = score; library = p; libForward = wall; foundLibrary = true; }
                    }
                if (foundLibrary)
                    notes.Add("biblioteca não achada no mapa: montei um canto com estante, mesa e diário");
                else
                {
                    notes.Add("sem canto livre para a biblioteca; usei a sala do interrogatório");
                    library = room;
                    libForward = roomQ;
                }
            }
            libForward = Flat(libForward).normalized;
            if (libForward.sqrMagnitude < 0.01f) libForward = Vector3.forward;
        }

        // ---------------------------------------------------------- câmera e tela
        void SetupCameraAndUi()
        {
            var so = new SerializedObject(ending);
            cam = so.FindProperty("cutsceneCamera").objectReferenceValue as Camera;
            if (cam == null) cam = Camera.main;
            if (cam == null)
            {
                GameObject go = new GameObject("Camera_Cutscene", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                cam = go.GetComponent<Camera>();
            }
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 40f;

            ui = Object.FindAnyObjectByType<Act3CutsceneUI>();
            if (ui == null)
            {
                ui = new GameObject("Act3_CutsceneUI").AddComponent<Act3CutsceneUI>();
                ui.transform.SetParent(root, false);
            }

            director = ending.GetComponent<PlayableDirector>();
            if (director == null)
                director = ending.gameObject.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.extrapolationMode = DirectorWrapMode.None;
            director.timeUpdateMode = DirectorUpdateMode.GameTime;
        }

        // ---------------------------------------------------------- atores
        void SpawnActors()
        {
            talkM = Clip(Kevin + "Male/Social/Conversation/HumanM@Talk01.fbx");
            talkF = Clip(Kevin + "Female/Social/Conversation/HumanF@Talk01.fbx");
            deathM = Clip(Kevin + "Male/Combat/HumanM@Death01.fbx");

            Transform cast = Child(root, "Atores");
            ethan = Actor(cast, "Ethan", false);
            g1 = Actor(cast, "GuardaMuseu1", true);
            g2 = Actor(cast, "GuardaMuseu2", false);
            g3 = Actor(cast, "GuardaMuseu3", false);
            fax = Actor(cast, "Faxineira", true);

            ethan.transform.position = E;
            ethanHead = Bone(ethan, HumanBodyBones.Head) ?? ethan.transform;
            ethanChest = Bone(ethan, HumanBodyBones.Chest) ?? ethan.transform;
        }

        Act3Actor Actor(Transform parent, string name, bool female)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Act3CharacterImporter.PrefabPath(name));
            if (prefab == null)
                throw new Exception("Falta o prefab " + Act3CharacterImporter.PrefabPath(name) + ". Rode \"5. Importar personagens\".");
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;

            // Segurança para modelos em outra escala (ex.: GuardaMuseu3): altura entre 1,55 e 1,95 m.
            float h = RendererHeight(go);
            if (h > 0.1f && (h < 1.4f || h > 2.2f))
            {
                go.transform.localScale *= 1.75f / h;
                notes.Add(name + " reescalado de " + h.ToString("0.00") + " m para 1,75 m");
            }

            Act3Actor actor = go.AddComponent<Act3Actor>();
            var so = new SerializedObject(actor);
            string g = female ? "Female" : "Male", p = female ? "HumanF" : "HumanM";
            so.FindProperty("idleClip").objectReferenceValue = Clip(Kevin + g + "/Idles/" + p + "@Idle01.fbx");
            so.FindProperty("walkClip").objectReferenceValue = Clip(Kevin + g + "/Movement/Walk/" + p + "@Walk01_Forward.fbx");
            so.ApplyModifiedPropertiesWithoutUndo();
            return actor;
        }

        // ---------------------------------------------------------- props
        void BuildProps()
        {
            // Rachadura no vidro do espelho (linhas finas na face voltada para a frente).
            Material crack = Mat("Act3_Rachadura", new Color(0.85f, 0.88f, 0.92f), true);
            Vector3 face = mirror + F * (Mathf.Abs(Vector3.Dot(mirrorBounds.extents, new Vector3(Mathf.Abs(F.x), Mathf.Abs(F.y), Mathf.Abs(F.z)))) + 0.006f);
            float s = Mathf.Max(0.08f, Mathf.Min(mirrorBounds.extents.y, Mathf.Max(mirrorBounds.extents.x, mirrorBounds.extents.z)) * 0.8f);
            Vector3 r = side, u = Vector3.up;
            Crack(crack, "Rachadura_1", new[] { face + (-r * 0.9f + u * 0.8f) * s, face + (-r * 0.3f + u * 0.25f) * s, face + (r * 0.1f + u * 0.1f) * s, face + (r * 0.4f - u * 0.4f) * s, face + (r * 0.85f - u * 0.9f) * s });
            Crack(crack, "Rachadura_2", new[] { face + (r * 0.1f + u * 0.1f) * s, face + (r * 0.55f + u * 0.45f) * s, face + (r * 0.9f + u * 0.5f) * s });
            Crack(crack, "Rachadura_3", new[] { face + (-r * 0.3f + u * 0.25f) * s, face + (-r * 0.75f - u * 0.2f) * s });

            // Biblioteca: estante, mesa e o diário de Elisa.
            Material wood = Mat("Act3_Madeira", new Color(0.32f, 0.22f, 0.15f), false);
            Material leather = Mat("Act3_Diario", new Color(0.36f, 0.12f, 0.1f), false);
            Material paper = Mat("Act3_Papel", new Color(0.85f, 0.82f, 0.74f), false);
            Vector3 libSide = Vector3.Cross(Vector3.up, libForward).normalized;
            Quaternion libRot = Quaternion.LookRotation(libForward);
            float wall = Free(library, libForward, 3f);
            Vector3 shelfPos = library + libForward * Mathf.Max(0.9f, wall - 0.25f);
            if (!libraryFromMap)
            {
            Box(props, "Estante", shelfPos + Vector3.up * 1f, libRot, new Vector3(1.8f, 2f, 0.4f), wood);
            Color[] spines = { new Color(0.4f, 0.1f, 0.08f), new Color(0.12f, 0.2f, 0.3f), new Color(0.2f, 0.28f, 0.15f), new Color(0.45f, 0.38f, 0.2f) };
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 9; i++)
                {
                    Material m = Mat("Act3_Livro_" + ((row + i) % spines.Length), spines[(row + i) % spines.Length], false);
                    float hgt = 0.24f + ((i * 7 + row * 3) % 5) * 0.015f;
                    Vector3 pos = shelfPos - libForward * 0.12f + libSide * (-0.75f + i * 0.18f) + Vector3.up * (0.25f + row * 0.47f + hgt * 0.5f);
                    Box(props, "Livro", pos, libRot, new Vector3(0.12f, hgt, 0.26f), m);
                }
            }
            Vector3 tablePos = library + libForward * 0.6f;
            Box(props, "Mesa", tablePos + Vector3.up * 0.75f, libRot, new Vector3(1.1f, 0.05f, 0.6f), wood);
            foreach (Vector3 leg in new[] { new Vector3(-0.5f, 0, -0.25f), new Vector3(0.5f, 0, -0.25f), new Vector3(-0.5f, 0, 0.25f), new Vector3(0.5f, 0, 0.25f) })
                Box(props, "Perna", tablePos + libRot * leg + Vector3.up * 0.37f, libRot, new Vector3(0.05f, 0.74f, 0.05f), wood);
            diary = Box(props, "Diario_Elisa", tablePos + Vector3.up * 0.79f - libSide * 0.1f, libRot * Quaternion.Euler(0f, 12f, 0f), new Vector3(0.17f, 0.035f, 0.23f), leather).transform;
            Box(props, "Paginas", diary.position + Vector3.up * 0.001f, diary.rotation, new Vector3(0.155f, 0.03f, 0.225f), paper);

            // Catálogo/prancheta da faxineira, na mão esquerda.
            Transform hand = Bone(fax, HumanBodyBones.LeftHand);
            if (hand != null)
            {
                GameObject clipboard = Box(hand, "Catalogo", hand.position, fax.transform.rotation * Quaternion.Euler(60f, 0f, 0f), new Vector3(0.22f, 0.3f, 0.012f), paper);
                clipboard.transform.position = hand.position + fax.transform.forward * 0.08f;
            }
        }

        void Crack(Material material, string name, Vector3[] points)
        {
            LineRenderer line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(props, false);
            line.useWorldSpace = true;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.widthMultiplier = 0.004f;
            line.sharedMaterial = material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
        }

        // ---------------------------------------------------------- luz
        void Lighting()
        {
            // Clima noturno: luz geral mais fria e baixa; recortes nos rostos (sem sombra).
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Directional && !l.transform.IsChildOf(root))
                {
                    l.intensity = Mathf.Min(l.intensity, 0.45f);
                    l.color = new Color(0.62f, 0.7f, 0.9f);
                }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.26f, 0.29f, 0.36f);

            Transform lights = Child(root, "Luzes");
            PointLight(lights, "Recorte_Espelho", E - F * 0.4f + side * 0.6f + Vector3.up * 2.1f, new Color(0.75f, 0.85f, 1f), 2.2f, 4.5f);
            PointLight(lights, "Rosto_Espelho", E + F * 1.3f - side * 0.5f + Vector3.up * 1.8f, new Color(1f, 0.85f, 0.65f), 1.4f, 4f);
            PointLight(lights, "Sala_Fundos", room + Vector3.up * 2.3f, new Color(1f, 0.88f, 0.7f), 2.4f, 6f);
            PointLight(lights, "Biblioteca", library + libForward * 0.3f + Vector3.up * 1.9f, new Color(1f, 0.82f, 0.6f), 2.2f, 5f);
        }

        static void PointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            Light l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = pos;
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        // ---------------------------------------------------------- timeline
        void CreateTimeline()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            if (File.Exists(TimelinePath))
                AssetDatabase.DeleteAsset(TimelinePath);
            timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, TimelinePath);

            fadeTrack = timeline.CreateTrack<Act3FadeTrack>(null, "Fade");
            subTrack = timeline.CreateTrack<Act3SubtitleTrack>(null, "Legendas");
            shotTrack = timeline.CreateTrack<Act3ShotTrack>(null, "Câmera");
            foreach (Act3Actor a in new[] { ethan, g1, g2, g3, fax })
                actorTracks[a] = timeline.CreateTrack<Act3ActorTrack>(null, a.name);
        }

        void Bind()
        {
            director.playableAsset = timeline;
            director.SetGenericBinding(fadeTrack, ui);
            director.SetGenericBinding(subTrack, ui);
            director.SetGenericBinding(shotTrack, cam);
            foreach (var pair in actorTracks)
                director.SetGenericBinding(pair.Value, pair.Key);

            var so = new SerializedObject(ending);
            so.FindProperty("director").objectReferenceValue = director;
            so.FindProperty("cutsceneUI").objectReferenceValue = ui;
            so.FindProperty("cutsceneCamera").objectReferenceValue = cam;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------- roteiro
        void Script()
        {
            var so = new SerializedObject(ending);
            string[] museum = Lines(so.FindProperty("museumLines"));
            string[] final = Lines(so.FindProperty("finalLines"));
            int guardLine = 0;
            Act3Actor Speaker(string who)
            {
                if (who.StartsWith("Guarda", StringComparison.OrdinalIgnoreCase)) return guardLine++ % 2 == 0 ? g1 : g2;
                if (who.StartsWith("Funcion", StringComparison.OrdinalIgnoreCase) || who.StartsWith("Faxin", StringComparison.OrdinalIgnoreCase)) return fax;
                if (who.StartsWith("Ethan", StringComparison.OrdinalIgnoreCase)) return ethan;
                return null;
            }
            string M(int i) => i < museum.Length ? museum[i] : null;

            double t = 0;
            Vector3 up = Vector3.up;

            // Marcadores de atores
            // Caído de lado em relação à vitrine (a queda não entra no vidro).
            Transform mE = Mark("Ethan_Espelho", E, Quaternion.LookRotation(side));
            Transform mEFace = Mark("Ethan_OlhandoEspelho", E, Quaternion.LookRotation(-F));
            Transform mMirror = Mark("Alvo_Espelho", mirror, Quaternion.identity);
            Mark("Alvo_Colar", necklace, Quaternion.identity);
            Transform mInsert = Mark("Alvo_Vitrine", (mirror + necklace) * 0.5f, Quaternion.identity);
            Vector3 dSide = Vector3.Cross(Vector3.up, D).normalized;
            Transform s1 = MarkStand("Guarda1_Chega", E + D * 1.4f + dSide * 0.6f);
            Transform s2 = MarkStand("Guarda2_Chega", E + D * 1.4f - dSide * 0.6f);
            Transform s3 = MarkStand("Guarda3_Chega", E + D * 2.3f);
            Transform st1 = MarkStand("Guarda1_Inicio", guardStart + dSide * 0.6f);
            Transform st2 = MarkStand("Guarda2_Inicio", guardStart - dSide * 0.6f);
            Transform st3 = MarkStand("Guarda3_Inicio", guardStart + D * 0.9f);
            Transform x0 = MarkStand("Ethan_Saida", exitX, Quaternion.LookRotation(D));
            Transform x1 = MarkStand("Guarda1_Saida", exitX + dSide * 0.75f - D * 0.2f, Quaternion.LookRotation(D));
            Transform x2 = MarkStand("Guarda2_Saida", exitX - dSide * 0.75f - D * 0.2f, Quaternion.LookRotation(D));
            Transform x3 = MarkStand("Guarda3_Saida", exitX + D * 1.1f, Quaternion.LookRotation(D));

            Transform rE = Mark("Sala_Ethan", room, Quaternion.LookRotation(roomQ));
            Transform rF = MarkStand("Sala_Faxineira", room + roomQ * 1.7f, Quaternion.LookRotation(-roomQ));
            Transform rG1 = MarkStand("Sala_Guarda1", room + roomSide * 1.2f + roomQ * 0.5f, Quaternion.LookRotation(-roomSide));
            Transform rG3 = MarkStand("Sala_Guarda3", room - roomSide * 1.3f + roomQ * 0.3f, Quaternion.LookRotation(roomSide));
            Transform rG2 = MarkStand("Sala_Guarda2_Porta", room - roomQ * 1.5f + roomSide * 0.9f, Quaternion.LookRotation(roomQ));
            Transform rExit = MarkStand("Sala_Ethan_Sai", StandableAlong(room, -roomQ, Mathf.Clamp(Free(room, -roomQ, 6f) - 0.5f, 1.5f, 4.5f)), Quaternion.LookRotation(-roomQ));

            Vector3 libSide = Vector3.Cross(Vector3.up, libForward).normalized;
            Transform lIn = MarkStand("Biblioteca_Entrada", StandableAlong(library, -libForward + libSide * 0.4f, 3f), Quaternion.LookRotation(libForward));
            Transform lAt = Mark("Biblioteca_Mesa", library, Quaternion.LookRotation(libForward));

            // ============ 1. Despertar
            Fade(0, 2.0, 1f, 0f);
            Act(ethan, 0, 0.1, mE, null, null, null, deathM, Act3ActionMode.HoldLastFrame, hold: true);
            string l0 = M(0);
            double d0 = Dur(l0);
            Shot(0, 1.0 + d0, "Despertar - close no chão", Cam("Cam01_Chao", E, F * 0.6f + side * 0.8f, 1.6f, 0.45f), Cam("Cam01_Chao_Fim", E, F * 0.6f + side * 0.6f, 1.2f, 0.4f), ethanHead, Vector3.zero, 35f);
            Say(1.0, l0);
            t = 1.0 + d0;
            Act(ethan, t, 2.6, mE, null, null, null, deathM, Act3ActionMode.Reverse);
            Shot(t, 2.6, "Ethan se levanta", Cam("Cam02_Levanta", E, side + F * 0.3f, 2.4f, 1.2f), null, ethanChest, Vector3.zero, 38f);
            t += 2.6;
            Act(ethan, t, 0.1, mE, mEFace, null, mMirror, null, Act3ActionMode.Loop);
            string l1 = M(1);
            double d1 = Dur(l1) + 0.6;
            Shot(t, d1, "Inserto - espelho partido", Cam("Cam03_Espelho", mirror, F + side * 0.25f, 0.95f, 0f, mirror.y + 0.05f, false), Cam("Cam03_Espelho_Fim", mirror, F + side * 0.15f, 0.7f, 0f, mirror.y + 0.05f, false), mMirror, Vector3.zero, 32f);
            Say(t + 0.3, l1);
            t += d1;

            // ============ 2. Os guardas chegam
            float walk = Mathf.Clamp(Vector3.Distance(guardStart, E) / 2.0f, 2.5f, 6f);
            Act(ethan, t, walk, null, null, g1.transform, g1.transform, null, Act3ActionMode.Loop);
            Act(g1, 0, 0.1, st1, null, null, null, null, Act3ActionMode.Loop);
            Act(g2, 0, 0.1, st2, null, null, null, null, Act3ActionMode.Loop);
            Act(g3, 0, 0.1, st3, null, null, null, null, Act3ActionMode.Loop);
            Act(fax, 0, 0.1, rF, null, null, null, null, Act3ActionMode.Loop);
            Act(g1, t, walk, st1, s1, ethan.transform, ethan.transform, null, Act3ActionMode.Loop);
            Act(g2, t + 0.2, walk, st2, s2, ethan.transform, ethan.transform, null, Act3ActionMode.Loop);
            Act(g3, t + 0.4, walk, st3, s3, ethan.transform, ethan.transform, null, Act3ActionMode.Loop);
            Shot(t, walk + 0.4, "Guardas chegam - plano aberto", Cam("Cam04_Corredor", E, -D + side * 0.4f, 2.2f, 1.7f), null, Mark("Alvo_Corredor", E + D * 3f + up * 1.2f, Quaternion.identity), Vector3.zero, 45f);
            t += walk + 0.4;

            for (int i = 2; i <= 3; i++)
            {
                string line = M(i);
                if (line == null) continue;
                Act3Actor who = Speaker(Split(line).speaker) ?? g1;
                Transform spot = who == g1 ? s1 : who == g2 ? s2 : s3;
                double d = Dur(line);
                Act(who, t, d, null, null, ethan.transform, ethan.transform, who == g1 || who == fax ? talkF : talkM, Act3ActionMode.Loop);
                Shot(t, d, "Fala - " + who.name, Cam("Cam05_" + i + "_SobreOmbro", spot.position, (E - spot.position) + dSide * (i == 2 ? 0.5f : -0.5f), 2.3f, 1.65f), null, Bone(who, HumanBodyBones.Head) ?? who.transform, Vector3.zero, 36f);
                Say(t, line);
                t += d;
            }

            // ============ 3. Levado para os fundos
            string l4 = M(4);
            double escort = Math.Max(Mathf.Clamp(Vector3.Distance(E, exitX) / 1.3f, 3f, 8f), Dur(l4) + 0.5);
            Act(ethan, t, escort, null, x0, null, null, null, Act3ActionMode.Loop);
            Act(g1, t, escort, null, x1, null, null, null, Act3ActionMode.Loop);
            Act(g2, t, escort, null, x2, null, null, null, Act3ActionMode.Loop);
            Act(g3, t, escort, null, x3, null, null, null, Act3ActionMode.Loop);
            Shot(t, escort, "Escolta - acompanhando", Cam("Cam06_Escolta", E, side * 1f - D * 0.4f, 3f, 1.6f), Cam("Cam06_Escolta_Fim", exitX, side * 1f - D * 0.6f, 3f, 1.6f), ethanChest, Vector3.zero, 42f);
            Say(t + 0.3, l4);
            Fade(t + escort - 1.0, 1.0, 0f, 1f);
            t += escort;

            // ============ 4. Interrogatório
            Fade(t, 1.0, 1f, 0f);
            Act(ethan, t, 0.1, rE, null, fax.transform, fax.transform, null, Act3ActionMode.Loop);
            Act(g1, t, 0.1, rG1, null, ethan.transform, ethan.transform, null, Act3ActionMode.Loop);
            Act(g2, t, 0.1, rG2, null, null, ethan.transform, null, Act3ActionMode.Loop);
            Act(g3, t, 0.1, rG3, null, ethan.transform, ethan.transform, null, Act3ActionMode.Loop);
            Act(fax, t, 0.1, rF, null, ethan.transform, ethan.transform, null, Act3ActionMode.Loop);
            Vector3 diag = MostFreeDir(room, 8, d => Vector3.Dot(d, roomQ) < 0.8f);
            Shot(t, 3.0, "Sala dos fundos - plano geral", Cam("Cam07_Sala", room, diag, 3.6f, 2.3f), null, Mark("Alvo_Sala", room + roomQ * 0.8f + up * 1.1f, Quaternion.identity), Vector3.zero, 48f);
            t += 3.0;

            for (int i = 5; i <= 7; i++)
            {
                string line = M(i);
                if (line == null) continue;
                Act3Actor who = Speaker(Split(line).speaker) ?? fax;
                double d = Dur(line);
                Act(who, t, d, null, null, ethan.transform, ethan.transform, who == g1 || who == fax ? talkF : talkM, Act3ActionMode.Loop);
                Say(t, line);
                if (i == 6)
                {
                    // Inserto: espelho e colar na vitrine enquanto ela fala dos registros.
                    double a = Math.Min(3.5, d * 0.55);
                    Shot(t, a, "Contraplano - Ethan", Cam("Cam09_Ethan", room, roomQ - roomSide * 0.4f, 1.6f, 1.6f), null, ethanHead, Vector3.zero, 34f);
                    Shot(t + a, d - a, "Inserto - espelho e colar", Cam("Cam10_Vitrine", (mirror + necklace) * 0.5f, F - side * 0.3f, 1.3f, 0f, (mirror.y + necklace.y) * 0.5f + 0.15f, false), Cam("Cam10_Vitrine_Fim", (mirror + necklace) * 0.5f, F - side * 0.1f, 1.0f, 0f, (mirror.y + necklace.y) * 0.5f + 0.1f, false), mInsert, Vector3.zero, 34f);
                }
                else
                {
                    Vector3 spot = (who == fax ? rF : who == g1 ? rG1 : who == g2 ? rG2 : rG3).position;
                    Vector3 overEthan = room - roomQ * 0.6f + roomSide * 0.45f;
                    float dist = Vector3.Distance(Flat(spot), Flat(overEthan)) + 0.3f;
                    Shot(t, d, "Fala - " + who.name, Cam("Cam08_" + i, spot, overEthan - spot, dist, 1.65f), null, Bone(who, HumanBodyBones.Head) ?? who.transform, Vector3.zero, 35f);
                }
                t += d;
            }

            // ============ 5. Liberado
            string l8 = M(8);
            double free = Math.Max(Dur(l8) + 0.8, 4.0);
            Act(ethan, t, free, rE, rExit, null, null, null, Act3ActionMode.Loop, walkPortion: 0.8f);
            Shot(t, free, "Ethan é liberado", Cam("Cam11_Saida", room, roomQ + roomSide * 0.3f, 3.2f, 1.8f), null, ethanChest, Vector3.zero, 44f);
            Say(t + 0.3, l8);
            Fade(t + free - 1.2, 1.2, 0f, 1f);
            t += free + 0.6;

            // ============ 6. Dias depois: biblioteca e reflexo
            string f0 = final.Length > 0 ? final[0] : null;
            Say(t + 0.2, f0); // sobre o preto
            t += Dur(f0) * 0.6;
            Fade(t, 1.5, 1f, 0f);
            double walkIn = Math.Max(4.0, Dur(f0) * 0.4 + 2.5);
            Act(ethan, t, walkIn, lIn, lAt, diary, diary, null, Act3ActionMode.Loop, walkPortion: 0.75f);
            Shot(t, walkIn, "Biblioteca - plano geral", Cam("Cam12_Biblioteca", library, -libForward + libSide * 1.1f, 3.4f, 1.9f), null, Mark("Alvo_Mesa", library + libForward * 0.5f + up * 0.9f, Quaternion.identity), Vector3.zero, 46f);
            t += walkIn;

            for (int i = 1; i < final.Length; i++)
            {
                string line = final[i];
                bool last = i == final.Length - 1;
                double d = Dur(line) + (last ? 1.5 : 0);
                if (!last)
                {
                    Act(ethan, t, d, lAt, null, diary, diary, null, Act3ActionMode.Loop);
                    if (i == 1)
                        Shot(t, d, "Ethan acha o diário", Cam("Cam13_Ethan_Mesa", library, libForward + libSide * 0.7f, 1.2f, 1.55f), null, ethanHead, Vector3.zero, 36f);
                    else
                        Shot(t, d, "Diário de Elisa", Cam("Cam14_Diario_" + i, diary.position, -libForward + libSide * (i % 2 == 0 ? 0.6f : -0.6f), 0.75f, 0f, diary.position.y + 0.55f), null, diary, Vector3.zero, 30f);
                }
                else
                {
                    // Último plano: o reflexo no vidro da vitrine, só o Ethan.
                    Act(ethan, t, d, mEFace, null, mMirror, mMirror, null, Act3ActionMode.Loop);
                    Shot(t, d, "Reflexo na vitrine", Cam("Cam15_Reflexo", E, F + side * 0.4f, 1.0f, 1.72f), Cam("Cam15_Reflexo_Fim", E, F + side * 0.3f, 0.65f, 1.7f), mMirror, Vector3.zero, 34f);
                }
                Say(t + 0.2, line);
                t += d;
            }
            Fade(t - 1.5, 1.5, 0f, 1f);
        }

        // ---------------------------------------------------------- utilitários do roteiro
        static double Dur(string line)
        {
            if (string.IsNullOrEmpty(line)) return 0;
            string text = Split(line).text;
            return Math.Max(2.5, 1.2 + text.Length * 0.055);
        }

        static (string speaker, string text) Split(string raw)
        {
            int split = raw.IndexOf('|');
            return split > 0 ? (raw.Substring(0, split).Trim(), raw.Substring(split + 1).Trim()) : ("", raw.Trim());
        }

        static string[] Lines(SerializedProperty array)
        {
            if (array == null || !array.isArray) return new string[0];
            var list = new List<string>();
            for (int i = 0; i < array.arraySize; i++)
                list.Add(array.GetArrayElementAtIndex(i).stringValue);
            return list.ToArray();
        }

        void Say(double start, string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            var (speaker, text) = Split(line);
            TimelineClip clip = subTrack.CreateClip<Act3SubtitleClip>();
            clip.start = start;
            clip.duration = Dur(line);
            clip.displayName = (speaker.Length > 0 ? speaker + ": " : "") + (text.Length > 28 ? text.Substring(0, 28) + "…" : text);
            var data = (Act3SubtitleClip)clip.asset;
            data.speaker = speaker;
            data.text = text;
            EditorUtility.SetDirty(data);
        }

        void Fade(double start, double duration, float from, float to)
        {
            TimelineClip clip = fadeTrack.CreateClip<Act3FadeClip>();
            clip.start = Math.Max(0, start);
            clip.duration = duration;
            clip.displayName = to > from ? "Escurece" : "Clareia";
            var data = (Act3FadeClip)clip.asset;
            data.from = from;
            data.to = to;
            EditorUtility.SetDirty(data);
        }

        void Shot(double start, double duration, string name, Transform from, Transform to, Transform lookAt, Vector3 offset, float fov)
        {
            if (duration <= 0.01) return;
            TimelineClip clip = shotTrack.CreateClip<Act3ShotClip>();
            clip.start = start;
            clip.duration = duration;
            clip.displayName = name;
            var data = (Act3ShotClip)clip.asset;
            data.from = Expose(from);
            data.to = Expose(to);
            data.lookAt = Expose(lookAt);
            data.lookOffset = offset;
            data.fieldOfView = fov;
            EditorUtility.SetDirty(data);
        }

        void Act(Act3Actor actor, double start, double duration, Transform from, Transform to, Transform face, Transform look,
            AnimationClip action, Act3ActionMode mode, bool hold = false, float walkPortion = 1f)
        {
            TimelineClip clip = actorTracks[actor].CreateClip<Act3ActorClip>();
            clip.start = start;
            clip.duration = Math.Max(0.1, duration);
            clip.displayName = to != null ? "Anda até " + to.name : action != null ? action.name : (from != null ? from.name : "Parado");
            var data = (Act3ActorClip)clip.asset;
            data.from = Expose(from);
            data.to = Expose(to);
            data.faceTarget = Expose(face);
            data.lookAt = Expose(look);
            data.action = action;
            data.actionMode = mode;
            data.holdPoseAfterClip = hold;
            data.walkPortion = walkPortion;
            EditorUtility.SetDirty(data);
        }

        ExposedReference<Transform> Expose(Transform target)
        {
            var reference = new ExposedReference<Transform>();
            if (target == null)
                return reference;
            reference.exposedName = GUID.Generate().ToString();
            director.SetReferenceValue(reference.exposedName, target);
            return reference;
        }

        // ---------------------------------------------------------- marcadores
        Transform Mark(string name, Vector3 position, Quaternion rotation)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(markers, false);
            t.SetPositionAndRotation(position, rotation);
            return t;
        }

        Transform MarkStand(string name, Vector3 wanted, Quaternion? rotation = null)
        {
            Vector3 p = Standable(wanted, out Vector3 ok) ? ok : NearestStandable(wanted);
            return Mark(name, p, rotation ?? Quaternion.identity);
        }

        /// <summary>
        /// Marcador de câmera: parte do alvo na direção dada, até "dist" (sem atravessar paredes),
        /// na altura "height" acima do chão (ou na altura absoluta "absY").
        /// </summary>
        Transform Cam(string name, Vector3 target, Vector3 direction, float dist, float height, float? absY = null, bool collide = true)
        {
            Vector3 dir = Flat(direction).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = F;
            float y = absY ?? floorY + height;
            Vector3 origin = new Vector3(target.x, y, target.z);
            float free = dist;
            if (collide && Physics.SphereCast(origin, 0.15f, dir, out RaycastHit hit, dist + 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                free = Mathf.Max(0.35f, hit.distance - 0.25f);
            Vector3 pos = origin + dir * Mathf.Min(dist, free);
            Vector3 look = new Vector3(target.x, absY.HasValue ? target.y : floorY + Mathf.Max(1.2f, height * 0.9f), target.z) - pos;
            Transform t = new GameObject(name).transform;
            t.SetParent(cameras, false);
            t.SetPositionAndRotation(pos, look.sqrMagnitude > 0.001f ? Quaternion.LookRotation(look) : Quaternion.identity);
            return t;
        }

        // ---------------------------------------------------------- física / mapa
        Vector3 Ground(Vector3 p) =>
            Physics.Raycast(new Vector3(p.x, floorY + 1.6f, p.z), Vector3.down, out RaycastHit hit, 3f) ? hit.point : new Vector3(p.x, floorY, p.z);

        bool Standable(Vector3 p, out Vector3 point)
        {
            point = p;
            if (!Physics.Raycast(new Vector3(p.x, floorY + 1.6f, p.z), Vector3.down, out RaycastHit hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            if (hit.normal.y < 0.7f || Mathf.Abs(hit.point.y - floorY) > 0.6f)
                return false;
            if (Physics.CheckCapsule(hit.point + Vector3.up * 0.4f, hit.point + Vector3.up * 1.6f, 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            point = hit.point;
            return true;
        }

        Vector3 NearestStandable(Vector3 p)
        {
            for (float r = 0.3f; r <= 2.4f; r += 0.3f)
                for (int i = 0; i < 12; i++)
                    if (Standable(p + Dir(i * 30f) * r, out Vector3 ok))
                        return ok;
            return Ground(p);
        }

        Vector3 StandableAlong(Vector3 from, Vector3 dir, float distance)
        {
            for (float d = distance; d > 0.5f; d -= 0.3f)
                if (Standable(from + dir.normalized * d, out Vector3 ok))
                    return ok;
            return from + dir.normalized * Mathf.Min(distance, 1f);
        }

        float Free(Vector3 p, Vector3 dir, float max)
        {
            Vector3 origin = new Vector3(p.x, floorY + 1.0f, p.z);
            return Physics.SphereCast(origin, 0.25f, Flat(dir).normalized, out RaycastHit hit, max, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.distance : max;
        }

        Vector3 MostFreeDir(Vector3 p, int steps, Func<Vector3, bool> allowed)
        {
            float best = -1f;
            Vector3 result = Vector3.forward;
            for (int i = 0; i < steps; i++)
            {
                Vector3 d = Dir(i * 360f / steps);
                if (allowed != null && !allowed(d)) continue;
                float f = Free(p, d, 8f);
                if (f > best) { best = f; result = d; }
            }
            return result;
        }

        Bounds MapBounds()
        {
            Bounds b = new Bounds(E, Vector3.one * 10f);
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                if (!r.transform.IsChildOf(root) && r is MeshRenderer)
                    b.Encapsulate(r.bounds);
            // Limita para não varrer o mundo inteiro se algo estiver muito longe.
            Vector3 size = Vector3.Min(b.size, new Vector3(80f, b.size.y, 80f));
            return new Bounds(b.center, size);
        }

        Bounds? NamedBounds(Func<string, bool> match)
        {
            Bounds? result = null;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (root != null && r.transform.IsChildOf(root)) continue;
                bool hit = false;
                for (Transform t = r.transform; t != null && !hit; t = t.parent)
                    hit = match(t.name);
                if (!hit) continue;
                if (result == null) result = r.bounds;
                else { Bounds b = result.Value; b.Encapsulate(r.bounds); result = b; }
            }
            return result;
        }

        static Vector3 Dir(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static Transform Child(Transform parent, string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Transform Bone(Act3Actor actor, HumanBodyBones bone)
        {
            Animator animator = actor != null ? actor.GetComponentInChildren<Animator>() : null;
            if (animator == null || !animator.isHuman) return null;
            return animator.GetBoneTransform(bone);
        }

        static float RendererHeight(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return 0f;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b.size.y;
        }

        static GameObject Box(Transform parent, string name, Vector3 position, Quaternion rotation, Vector3 size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>()); // não atrapalha as buscas de espaço livre
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position, rotation);
            Vector3 parentScale = parent.lossyScale;
            go.transform.localScale = new Vector3(size.x / Mathf.Max(0.0001f, parentScale.x), size.y / Mathf.Max(0.0001f, parentScale.y), size.z / Mathf.Max(0.0001f, parentScale.z));
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static Material Mat(string name, Color color, bool unlit)
        {
            string path = "Assets/BTMAct3/Materials/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        static AnimationClip Clip(string path)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview"));
            if (clip == null)
                throw new Exception("Animação não encontrada: " + path);
            return clip;
        }
    }
}
