using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

/// <summary>
/// Cutscene 3D do museu (fim do Ato 3) no mapa atual do museu do time ("Segundo Ato Reformulado", o mesmo da
/// Primeira Parte do Ato 2, com as mesmas coordenadas do antigo "Segundo Ato final"):
/// 1. Despertar (Ethan levanta perto do espelho partido e o pega) → 2. os 3 guardas chegam →
/// 3. levado para os fundos → 4. interrogatório: a Guarda 1 confere o catálogo ( insertos do espelho e colar) →
/// 5. liberado → 6. dias depois, no canto da biblioteca, lê o diário de Elisa → reflexo na vitrine.
/// As falas vêm do Act3Ending (museumLines/finalLines); tudo fica editável na Timeline depois.
/// Posições no mapa (metros, piso em y = -0,5) medidas na planta de colisão do mapa.
/// </summary>
public static class Act3MuseumCutsceneBuilder
{
    const string ScenePath = "Assets/BTMAct3/Scenes/Act3_Museu_Cutscene.unity";
    const string TimelinePath = "Assets/BTMAct3/Cutscenes/Museu_Cutscene.playable";
    const string PropMaterials = "Assets/BTMAct3/Materials/Cutscene";
    /// <summary>Mapa do museu: o mesmo FBX (e materiais) que o Ato 2 usa, para o jogo não mostrar dois museus diferentes.</summary>
    public const string MapPath = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Models/SegundoAtoReformulado.fbx";
    const float Floor = -0.5f;

    // ------------------------------------------------------------------ pontos do mapa
    // Salão do espelho: mesa coberta no meio (x 12,75–14,25; z -3,7 a -2,2; tampo em y 0,42) e porta dupla
    // a oeste (x 10,25; z -2,8 a -1,9). A porta dá direto na galeria (z -4,4 a -0,5), que vai até x -9.
    // A sala dos fundos é o canto oeste do salão norte (entrada x -9,25 a -6,25 em z -0,5).
    // A biblioteca fica em x 3,2–7,8, z 9,8–21.
    static readonly Vector3 MirrorOnTable = new Vector3(13.7f, 0.43f, -3.45f);
    static readonly Vector3 HallDoor = new Vector3(10.25f, Floor, -2.35f);

    /// <summary>Chamado pelo menu "Beyond The Mirror/Ato 3/2. Criar cena do museu (cutscene)" (Act3Builder).</summary>
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MapPath) == null)
            throw new Exception("Falta o mapa do museu do Ato 2: " + MapPath);
        if (!AssetDatabase.IsValidFolder(PropMaterials))
            AssetDatabase.CreateFolder("Assets/BTMAct3/Materials", "Cutscene");
        if (!AssetDatabase.IsValidFolder("Assets/BTMAct3/Cutscenes"))
            AssetDatabase.CreateFolder("Assets/BTMAct3", "Cutscenes");

        AssetDatabase.DeleteAsset(ScenePath);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------------------------------------------------------- cenário e luz
        GameObject map = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MapPath));
        map.name = "Museu (Segundo Ato Reformulado)";
        CopyAct2Materials(map);
        Transform mirror = FindDeep(map.transform, "Vishhhh:Espelho");
        BuildLights();
        Transform props = new GameObject("Objetos_Cutscene").transform;
        if (mirror != null)
        {
            LayOnTable(mirror, MirrorOnTable); // o espelho partido em cima da mesa coberta, ao lado do Ethan
            CrackMirror(mirror);
        }
        SmallTable(props, "Mesinha_Provas", new Vector3(-8.25f, Floor, 3.45f), new Vector3(0.6f, 0.8f, 0.6f));
        Transform catalog = Book(props, "Catalogo", new Vector3(-8.35f, Floor + 0.82f, 3.3f), 200f, new Color(0.45f, 0.08f, 0.07f), true);
        Transform necklace = Necklace(props, new Vector3(-8.08f, Floor + 0.81f, 3.62f));
        BuildLibraryCorner(props);
        Transform diary = Book(props, "Diario_Elisa", new Vector3(5.35f, Floor + 0.77f, 17.2f), -90f, new Color(0.26f, 0.14f, 0.08f), true);

        // ---------------------------------------------------------- atores
        Transform marks = new GameObject("Marcas").transform;
        CutsceneActor ethan = Actor("Ethan", new Vector3(14.7f, Floor, -5.1f), 0f);
        CutsceneActor g1 = Actor("GuardaMuseu1", new Vector3(7.6f, Floor, -1.9f), 90f);
        CutsceneActor g2 = Actor("GuardaMuseu2", new Vector3(6.8f, Floor, -2.6f), 90f);
        CutsceneActor g3 = Actor("GuardaMuseu3", new Vector3(6.0f, Floor, -1.9f), 90f);
        // Quem confere o catálogo na sala dos fundos é a Guarda 1 (antes era a Funcionária, sem sentido na história).
        CutsceneActor fax = g1;

        // ---------------------------------------------------------- câmeras
        Camera main = new GameObject("Camera_Cutscene", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        main.tag = "MainCamera";
        main.nearClipPlane = 0.05f;
        main.clearFlags = CameraClearFlags.SolidColor;
        main.backgroundColor = new Color(0.03f, 0.035f, 0.05f);
        CutsceneBuilderKit.Brain(main);
        Transform cams = new GameObject("Cameras_Cutscene").transform;

        // ---------------------------------------------------------- cutscene
        Act3Ending ending = new GameObject("Act3_Final").AddComponent<Act3Ending>();
        string[] museum = Lines(ending, "museumLines");
        string[] final = Lines(ending, "finalLines");
        CutsceneDirector c = CutsceneBuilderKit.NewCutscene("Cutscene_Museu", TimelinePath, false);
        var endingSo = new SerializedObject(ending);
        endingSo.FindProperty("cutscene").objectReferenceValue = c;
        endingSo.FindProperty("cutsceneCamera").objectReferenceValue = main;
        endingSo.ApplyModifiedPropertiesWithoutUndo();

        CinemachineTrack camTrack = CutsceneBuilderKit.Track<CinemachineTrack>(c, "Câmeras", main.GetComponent<CinemachineBrain>());
        SubtitleTrack lines = CutsceneBuilderKit.Track<SubtitleTrack>(c, "Legendas", c.UI);
        FadeTrack fade = CutsceneBuilderKit.Track<FadeTrack>(c, "Fade", c.UI);
        var move = new Dictionary<CutsceneActor, ActorMoveTrack>();
        var look = new Dictionary<CutsceneActor, ActorLookTrack>();
        var anim = new Dictionary<CutsceneActor, AnimationTrack>();
        foreach (CutsceneActor a in new[] { ethan, g1, g2, g3 })
        {
            string n = Short(a);
            move[a] = CutsceneBuilderKit.Track<ActorMoveTrack>(c, n + " - Mover", a);
            look[a] = CutsceneBuilderKit.Track<ActorLookTrack>(c, n + " - Olhar", a);
            anim[a] = CutsceneBuilderKit.Track<AnimationTrack>(c, n + " - Animação", a.GetComponent<Animator>());
        }
        ActorGrabTrack ethanGrab = CutsceneBuilderKit.Track<ActorGrabTrack>(c, "Ethan - Pegar objeto", ethan);
        ActorGrabTrack faxGrab = CutsceneBuilderKit.Track<ActorGrabTrack>(c, "Guarda 1 - Pegar objeto", fax);
        ActivationTrack mirrorShown = mirror != null ? CutsceneBuilderKit.Track<ActivationTrack>(c, "Espelho (vai para o bolso)", mirror.gameObject) : null;

        AnimationClip getUp = CutsceneClips.GetUp(4.0f);
        AnimationClip talkM = CutsceneClips.Kevin("Male/Social/Conversation/HumanM@Talk01");
        AnimationClip talkF = CutsceneClips.Kevin("Female/Social/Conversation/HumanF@Talk01");

        double t;
        // ================================================================== 1. DESPERTAR
        // Ethan acorda no chão do salão, levanta, vai até a mesa e pega o espelho partido.
        Transform ethanStart = Mark(marks, "Ethan_Chao", ethan.transform.position, 0f);
        Transform ethanMirror = Mark(marks, "Ethan_Mesa_Espelho", new Vector3(13.7f, Floor, -4.15f), 0f);
        CutsceneBuilderKit.Anim(anim[ethan], 0, getUp);
        double upEnd = getUp.length;
        CinemachineCamera camFloor = CutsceneBuilderKit.Camera(cams, "1a_Despertar",
            new Vector3(14.4f, 0.2f, -7.4f), new Vector3(14.7f, -0.35f, -5.1f), 40f, Head(ethan)); // do sul: a mesa coberta fica ao fundo, não na frente
        CinemachineCamera camUp = CutsceneBuilderKit.Camera(cams, "1b_Levantando",
            new Vector3(16.4f, 0.9f, -6.5f), new Vector3(14.4f, 0.3f, -4.7f), 45f, Head(ethan));
        CinemachineCamera camTable = CutsceneBuilderKit.Camera(cams, "1c_Mesa_Espelho",
            new Vector3(12.3f, 1.0f, -5.0f), new Vector3(13.6f, 0.3f, -3.7f), 40f, null);
        CinemachineCamera camInHand = CutsceneBuilderKit.Camera(cams, "1d_Espelho_Na_Mao",
            new Vector3(14.55f, 1.15f, -3.55f), new Vector3(13.8f, 0.8f, -4.25f), 34f, mirror); // ao lado do Ethan, longe do pano branco
        CutsceneBuilderKit.Shot(c, camTrack, 0, 4.0, camFloor);
        CutsceneBuilderKit.Shot(c, camTrack, 4.0, upEnd + 0.4 - 4.0, camUp);
        double walkToMirror = upEnd + 0.2;
        CutsceneBuilderKit.Move(c, move[ethan], walkToMirror, 1.6, ethanStart, ethanMirror, mirror);
        CutsceneBuilderKit.Shot(c, camTrack, upEnd + 0.4, 3.6, camTable);
        TimelineClip mirrorGrab = null;
        double grabAt = walkToMirror + 1.7;
        if (mirror != null)
        {
            CutsceneBuilderKit.Look(c, look[ethan], upEnd - 0.5, 3.5, mirror);
            mirrorGrab = Grab(c, ethanGrab, grabAt, 20.0, mirror, false);
        }
        CutsceneBuilderKit.Line(lines, 1.2, museum[0]);
        double inHand = upEnd + 4.0;
        double mirrorLine = CutsceneBuilderKit.Line(lines, inHand + 0.3, museum[1]);
        t = Math.Max(mirrorLine + 0.4, inHand + 4.0);
        CutsceneBuilderKit.Shot(c, camTrack, inHand, t - inHand, camInHand);

        // ================================================================== 2. OS GUARDAS CHEGAM
        double arrive = t - 1.5;
        // Ethan para de olhar o espelho quando os guardas chegam (o espelho continua na mão dele).
        if (mirrorGrab != null) mirrorGrab.duration = t + 2.5 - mirrorGrab.start;
        Transform g1End = Mark(marks, "Guarda1_Ethan", new Vector3(12.2f, Floor, -3.95f), 90f);
        Transform g2End = Mark(marks, "Guarda2_Ethan", new Vector3(12.7f, Floor, -5.15f), 60f);
        Transform g3End = Mark(marks, "Guarda3_Ethan", new Vector3(11.4f, Floor, -4.55f), 80f);
        WalkVia(c, move[g1], g1, arrive, HallDoor, g1End, ethan.transform);
        WalkVia(c, move[g2], g2, arrive + 0.5, HallDoor + new Vector3(0f, 0f, -0.2f), g2End, ethan.transform);
        WalkVia(c, move[g3], g3, arrive + 1.0, HallDoor, g3End, ethan.transform);
        // Ethan se vira para os guardas.
        Transform ethanTurn = Mark(marks, "Ethan_Vira_Guardas", ethanMirror.position, -82f);
        TimelineClip turn = CutsceneBuilderKit.Move(c, move[ethan], t + 2.6, 1.2, ethanMirror, ethanTurn, g1End);
        turn.displayName = "Virar para os guardas";
        ((ActorMoveClip)turn.asset).velocidadeAnimacao = 0f;
        CinemachineCamera camArrive = CutsceneBuilderKit.Camera(cams, "2a_Guardas_Chegam",
            new Vector3(15.6f, 1.5f, -6.0f), new Vector3(10.3f, 0.5f, -2.4f), 50f, null);
        CutsceneBuilderKit.Shot(c, camTrack, t, 5.0, camArrive);
        double talk1 = t + 5.0;
        CinemachineCamera camG1 = CutsceneBuilderKit.Camera(cams, "2b_Guarda1_Fala",
            CutsceneBuilderKit.OverShoulder(ethanMirror.position, g1End.position, -0.75f, 1.3f, 1.62f),
            CutsceneBuilderKit.Eyes(g1End.position, 1.5f), 32f, Head(g1));
        CinemachineCamera camG2 = CutsceneBuilderKit.Camera(cams, "2c_Guarda2_Fala",
            CutsceneBuilderKit.OverShoulder(ethanMirror.position, g2End.position, 0.75f, 1.3f, 1.62f),
            CutsceneBuilderKit.Eyes(g2End.position, 1.5f), 34f, Head(g2));
        foreach (CutsceneActor g in new[] { g1, g2, g3 })
            CutsceneBuilderKit.Look(c, look[g], arrive + 2.0, talk1 + 9.0 - arrive, ethan.transform);
        double l2 = Speak(lines, talk1 + 0.2, museum[2], g1, c);
        CutsceneBuilderKit.Look(c, look[ethan], talk1 - 0.5, l2 - talk1 + 0.6, g1.transform);
        CutsceneBuilderKit.Anim(anim[g1], talk1, talkF, l2 - talk1);
        CutsceneBuilderKit.Shot(c, camTrack, talk1, l2 + 0.3 - talk1, camG1);
        double l3 = Speak(lines, l2 + 0.3, museum[3], g2, c);
        CutsceneBuilderKit.Look(c, look[ethan], l2 + 0.2, l3 - l2 + 0.3, g2.transform);
        CutsceneBuilderKit.Anim(anim[g2], l2 + 0.3, talkM, l3 - l2);
        t = l3 + 0.4;
        CutsceneBuilderKit.Shot(c, camTrack, l2 + 0.3, t - (l2 + 0.3), camG2);

        // ================================================================== 3. LEVADO PELA GALERIA
        // No salão: todos vão para a porta. Corte para a galeria: a fila vem na direção da câmera.
        CutsceneBuilderKit.Move(c, move[g1], t - 0.2, 2.4, g1End, Mark(marks, "G1_Porta", HallDoor + new Vector3(0.3f, 0f, 0.05f), -90f));
        CutsceneBuilderKit.Move(c, move[ethan], t, 2.8, ethanTurn, Mark(marks, "Ethan_Porta", new Vector3(11.6f, Floor, -2.6f), -100f));
        CutsceneBuilderKit.Move(c, move[g2], t + 0.4, 2.8, g2End, Mark(marks, "G2_Porta", new Vector3(12.3f, Floor, -3.9f), -110f));
        CutsceneBuilderKit.Move(c, move[g3], t + 0.6, 2.6, g3End, Mark(marks, "G3_Porta", new Vector3(11.9f, Floor, -4.6f), -120f));
        CinemachineCamera camLeave = CutsceneBuilderKit.Camera(cams, "3a_Saindo_Salao",
            new Vector3(14.6f, 1.5f, -0.9f), new Vector3(11.0f, 0.4f, -2.9f), 48f, Head(ethan));
        CutsceneBuilderKit.Shot(c, camTrack, t, 3.6, camLeave);
        double gallery = t + 3.6;
        // Ordem na fila: Guarda 1 na frente, Ethan, Guarda 2, Guarda 3 (andando para oeste, -x).
        CutsceneActor[] row = { g1, ethan, g2, g3 };
        for (int i = 0; i < row.Length; i++)
        {
            float z = -1.8f + (i % 2 == 0 ? 0.1f : -0.1f);
            Transform a = Mark(marks, Short(row[i]) + "_Galeria_A", new Vector3(8.0f + i * 1.3f, Floor, z), -90f);
            Transform b = Mark(marks, Short(row[i]) + "_Galeria_B", new Vector3(-2.0f + i * 1.3f, Floor, z), -90f);
            CutsceneBuilderKit.Move(c, move[row[i]], gallery, 6.3, a, b); // termina antes do corte para a sala
        }
        CinemachineCamera camGallery = CutsceneBuilderKit.Camera(cams, "3b_Galeria",
            new Vector3(-2.8f, 1.6f, -3.4f), new Vector3(4.0f, 0.4f, -1.8f), 44f, Head(ethan));
        CutsceneBuilderKit.Shot(c, camTrack, gallery, 6.6, camGallery);
        Speak(lines, gallery + 0.4, museum[4], null, c);
        t = gallery + 6.6;

        // ================================================================== 4. INTERROGATÓRIO
        CutsceneBuilderKit.Fade(fade, t - 0.9, 1.8); // tela preta em t
        double room = t;
        Transform eRoom = Mark(marks, "Ethan_Sala", new Vector3(-7.7f, Floor, 2.15f), 0f);
        Transform g1Room = Mark(marks, "G1_Sala_Catalogo", new Vector3(-7.75f, Floor, 3.95f), 180f); // na mesa do catálogo
        Transform g2Room = Mark(marks, "G2_Sala", new Vector3(-8.5f, Floor, 0.7f), 30f);
        Transform g3Room = Mark(marks, "G3_Sala", new Vector3(-7.7f, Floor, -0.3f), 0f);
        Place(c, move[ethan], room - 0.15, eRoom);
        Place(c, move[g1], room - 0.15, g1Room);
        Place(c, move[g2], room - 0.15, g2Room);
        Place(c, move[g3], room - 0.15, g3Room);
        Grab(c, faxGrab, room + 0.3, 16.0, catalog, false);
        // Câmeras da sala dos fundos: entre as pessoas e de lado (por trás de alguém, o corpo tapa tudo).
        CinemachineCamera camRoom = CutsceneBuilderKit.Camera(cams, "4a_Sala_Fundos",
            new Vector3(-7.9f, 1.95f, 6.2f), new Vector3(-7.6f, 0.25f, 1.3f), 52f, null);
        CinemachineCamera camFax = CutsceneBuilderKit.Camera(cams, "4b_Guarda1_Catalogo",
            CutsceneBuilderKit.OverShoulder(eRoom.position, g1Room.position, -0.55f, 1.0f, 1.62f),
            CutsceneBuilderKit.Eyes(g1Room.position, 1.55f), 30f, Head(fax));
        CinemachineCamera camEthanRoom = CutsceneBuilderKit.Camera(cams, "4c_Ethan_Ouvindo",
            new Vector3(-7.25f, 1.05f, 3.35f), CutsceneBuilderKit.Eyes(eRoom.position, 1.55f), 35f, Head(ethan));
        CinemachineCamera camNecklace = CutsceneBuilderKit.Camera(cams, "4d_Inserto_Colar",
            necklace.position + new Vector3(0.35f, 0.3f, -0.3f), necklace.position, 30f, null);
        CinemachineCamera camMirrorHand = CutsceneBuilderKit.Camera(cams, "4e_Inserto_Espelho_Na_Mao",
            eRoom.position + new Vector3(0.85f, 1.05f, 0.75f), eRoom.position + new Vector3(0.25f, 0.75f, 0f), 32f, mirror);
        CutsceneBuilderKit.Shot(c, camTrack, room, 3.6, camRoom);
        foreach (CutsceneActor g in new[] { g2, g3 }) // a Guarda 1 olha o catálogo (o gesto de pegar já vira a cabeça)
            CutsceneBuilderKit.Look(c, look[g], room + 0.5, 30.0, ethan.transform);
        CutsceneBuilderKit.Look(c, look[ethan], room + 2.0, 22.0, fax.transform);
        double f1Start = room + 3.6;
        CutsceneBuilderKit.Shot(c, camTrack, f1Start, 5.5, camFax);
        double f1 = Speak(lines, f1Start + 0.2, museum[5], fax, c);
        CutsceneBuilderKit.Shot(c, camTrack, f1Start + 5.5, 2.2, camNecklace);
        CutsceneBuilderKit.Shot(c, camTrack, f1Start + 7.7, 2.2, camMirrorHand);
        // Para o inserto, Ethan ergue de novo o espelho que está na mão (começa fora de quadro, no inserto do colar).
        if (mirror != null)
            Grab(c, ethanGrab, f1Start + 6.2, 4.3, mirror, false);
        double f2Start = Math.Max(f1 + 0.2, f1Start + 5.6);
        double f2 = Speak(lines, f2Start, museum[6], fax, c);
        CutsceneBuilderKit.Look(c, look[fax], f2Start, f2 - f2Start, ethan.transform);
        CutsceneBuilderKit.Shot(c, camTrack, f1Start + 9.9, Math.Max(2.0, f2 - (f1Start + 9.9) - 2.5), camEthanRoom);
        double faxBack = Math.Max(f1Start + 11.9, f2 - 2.5);
        CutsceneBuilderKit.Shot(c, camTrack, faxBack, f2 + 0.3 - faxBack, camFax);
        CutsceneBuilderKit.Anim(anim[fax], f2Start + 1.0, talkF, 4.0);
        t = f2 + 0.3;

        // ================================================================== 5. LIBERADO
        CinemachineCamera camG3 = CutsceneBuilderKit.Camera(cams, "5a_Guarda3_Sem_Provas",
            CutsceneBuilderKit.OverShoulder(eRoom.position, g3Room.position, 0.7f, 1.3f, 1.62f),
            CutsceneBuilderKit.Eyes(g3Room.position, 1.55f), 34f, Head(g3));
        TimelineClip g3Shot = CutsceneBuilderKit.Shot(c, camTrack, t, 5.4, camG3);
        CutsceneBuilderKit.Look(c, look[ethan], t, 5.0, g3.transform);
        double g3Line = Speak(lines, t + 0.2, museum[7], g3, c);
        CutsceneBuilderKit.Anim(anim[g3], t + 0.2, talkM, g3Line - t);
        // O Guarda 3 sai da passagem; o Ethan sai pela galeria.
        double leave = g3Line + 0.2;
        CutsceneBuilderKit.Move(c, move[g3], leave - 0.6, 1.6, g3Room, Mark(marks, "G3_Abre_Passagem", new Vector3(-6.4f, Floor, -1.3f), -60f));
        Transform eExit1 = Mark(marks, "Ethan_Saida_1", new Vector3(-7.7f, Floor, -1.2f), 180f);
        Transform eExit2 = Mark(marks, "Ethan_Saida_2", new Vector3(-2.5f, Floor, -1.8f), 90f);
        CutsceneBuilderKit.Move(c, move[ethan], leave, 2.6, eRoom, eExit1);
        CutsceneBuilderKit.Move(c, move[ethan], leave + 2.6, 3.6, eExit1, eExit2);
        CinemachineCamera camExit = CutsceneBuilderKit.Camera(cams, "5b_Ethan_Liberado",
            new Vector3(-1.2f, 1.4f, -3.0f), new Vector3(-7.2f, 0.4f, -0.4f), 48f, Head(ethan));
        g3Shot.duration = g3Line - 0.2 - g3Shot.start;
        TimelineClip exitShot = CutsceneBuilderKit.Shot(c, camTrack, g3Line - 0.2, 6.8, camExit);
        double freed = Speak(lines, leave + 0.6, museum[8], null, c);
        if (mirrorShown != null)
        {
            TimelineClip shown = mirrorShown.CreateDefaultClip();
            shown.start = 0;
            shown.duration = leave + 2.0; // "vai para o bolso"
        }
        t = Math.Max(freed, leave + 6.0) + 0.2;

        // ================================================================== 6. DIAS DEPOIS: O DIÁRIO
        CutsceneBuilderKit.Fade(fade, t - 1.0, 2.6); // tela preta em t + 0,3
        double lib = t + 0.3;
        exitShot.duration = lib - exitShot.start;
        Transform eLibA = Mark(marks, "Ethan_Biblioteca_Entrada", new Vector3(6.2f, Floor, 12.2f), 0f);
        Transform eLibB = Mark(marks, "Ethan_Mesa_Diario", new Vector3(6.05f, Floor, 17.2f), -90f);
        Place(c, move[ethan], lib - 0.15, eLibA); // muda de lugar no preto
        CutsceneBuilderKit.Move(c, move[ethan], lib + 0.4, 3.6, eLibA, eLibB, diary);
        foreach (CutsceneActor g in new[] { g1, g2, g3 }) // os outros saem de cena
            Place(c, move[g], lib - 0.15, Mark(marks, Short(g) + "_Fora", new Vector3(-30f, Floor, -30f), 0f));
        CinemachineCamera camLib = CutsceneBuilderKit.Camera(cams, "6a_Biblioteca",
            new Vector3(4.0f, 1.7f, 19.6f), new Vector3(5.8f, 0.3f, 14.5f), 50f, Head(ethan));
        double n1 = Speak(lines, lib + 0.2, final[0], null, c);
        double n2 = Speak(lines, n1 + 0.2, final[1], null, c);
        double take = lib + 4.2;
        TimelineClip diaryGrab = Grab(c, ethanGrab, take, 120.0, diary, true);
        CinemachineCamera camRead = CutsceneBuilderKit.Camera(cams, "6b_Lendo_Diario",
            new Vector3(6.75f, 1.55f, 17.75f), new Vector3(5.65f, 0.72f, 17.1f), 40f, null); // por cima do ombro direito, olhando o diário nas mãos
        double readStart = Math.Max(n2, take + 2.4);
        CutsceneBuilderKit.Shot(c, camTrack, lib, readStart + 0.2 - lib, camLib);
        double d1 = Speak(lines, readStart + 0.3, final[2], null, c);
        double d2 = Speak(lines, d1 + 0.3, final[3], null, c);
        CutsceneBuilderKit.Shot(c, camTrack, readStart + 0.2, d2 - readStart, camRead);
        CinemachineCamera camFace = CutsceneBuilderKit.Camera(cams, "6c_Rosto_Ethan",
            new Vector3(4.6f, 0.75f, 16.85f), CutsceneBuilderKit.Eyes(eLibB.position, 1.55f), 30f, Head(ethan));
        double last = Speak(lines, d2 + 0.5, final[4], null, c);
        CutsceneBuilderKit.Shot(c, camTrack, d2 + 0.2, last - d2 + 1.8, camFace);
        double end = last + 2.2;
        diaryGrab.duration = end - take;
        // Escurece no fim (a Timeline acaba aqui; depois vem "BEYOND THE MIRROR — Fim.").
        CutsceneBuilderKit.Fade(fade, end - 1.2, 1.2, FadeClip.Tipo.Escurecer);

        // Corpo vivo: andar enquanto se desloca e respirar (Idle) quando está parado.
        foreach (CutsceneActor a in move.Keys)
            FillBodyAnimation(c, anim[a], move[a], a == g1, end);

        EditorUtility.SetDirty(CutsceneBuilderKit.Timeline(c));
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("ACT3_MUSEUM_CUTSCENE_OK: " + ScenePath + " (" + CutsceneBuilderKit.Timeline(c).duration.ToString("0") + " s).");
    }

    // ------------------------------------------------------------------ atores e trilhas
    /// <summary>
    /// Preenche a trilha de animação do ator: Walk durante os clips "Mover" (com a velocidade do passo
    /// ajustada à distância), Idle em todo o resto. Clips já colocados (levantar, falar) têm prioridade.
    /// Os clips gerados se sobrepõem 0,25 s aos vizinhos e a Timeline mistura um no outro.
    /// </summary>
    static void FillBodyAnimation(CutsceneDirector c, AnimationTrack track, ActorMoveTrack moves, bool female, double end)
    {
        string g = female ? "Female" : "Male", x = female ? "HumanF" : "HumanM";
        AnimationClip idle = CutsceneClips.Kevin(g + "/Idles/" + x + "@Idle01");
        AnimationClip walk = CutsceneClips.Kevin(g + "/Movement/Walk/" + x + "@Walk01_Forward");
        AnimationClip walkRm = CutsceneClips.Kevin(g + "/Movement/Walk/RootMotion/" + x + "@Walk01_Forward [RM]");
        float stride = walkRm != null && walkRm.averageSpeed.magnitude > 0.3f ? walkRm.averageSpeed.magnitude : 1.3f;
        if (idle == null || walk == null)
        {
            Debug.LogWarning("Faltam as animações Idle/Walk do Kevin Iglesias para " + track.name);
            return;
        }

        var fixedClips = track.GetClips().Select(k => (k.start, k.end)).ToList();
        var walks = new List<(double start, double end, double speed)>();
        foreach (TimelineClip k in moves.GetClips())
        {
            var m = (ActorMoveClip)k.asset;
            if (m.velocidadeAnimacao <= 0f || k.duration < 0.35) continue;
            Transform from = c.Director.GetReferenceValue(m.origem.exposedName, out bool okA) as Transform;
            Transform to = c.Director.GetReferenceValue(m.destino.exposedName, out bool okB) as Transform;
            if (!okA || !okB || from == null || to == null) continue;
            float dist = Vector3.Distance(from.position, to.position);
            if (dist < 0.3f) continue;
            walks.Add((k.start, k.end, dist / k.duration));
        }

        // Fatias da linha do tempo: cada uma é "fixo", "andar" ou "parado".
        var cuts = new SortedSet<double> { 0, end };
        foreach (var f in fixedClips) { cuts.Add(Math.Max(0, f.start)); cuts.Add(Math.Min(end, f.end)); }
        foreach (var w in walks) { cuts.Add(Math.Max(0, w.start)); cuts.Add(Math.Min(end, w.end)); }
        double[] times = cuts.Where(v => v >= 0 && v <= end).ToArray();
        var spans = new List<(double start, double end, int kind, double speed)>(); // 1 andar, 2 parado
        for (int i = 0; i + 1 < times.Length; i++)
        {
            double a = times[i], b = times[i + 1], mid = (a + b) * 0.5;
            if (b - a < 0.01 || fixedClips.Any(f => mid >= f.start && mid < f.end)) continue;
            int wi = walks.FindIndex(w => mid >= w.start && mid < w.end);
            int kind = wi >= 0 ? 1 : 2;
            double speed = wi >= 0 ? walks[wi].speed : 0;
            if (spans.Count > 0 && spans[^1].kind == kind && Math.Abs(spans[^1].end - a) < 0.01 && Math.Abs(spans[^1].speed - speed) < 0.05)
                spans[^1] = (spans[^1].start, b, kind, speed);
            else
                spans.Add((a, b, kind, speed));
        }

        const double overlap = 0.25;
        foreach (var span in spans)
        {
            double s0 = Math.Max(0, span.start - overlap), s1 = Math.Min(end, span.end + overlap);
            TimelineClip clip = track.CreateClip(span.kind == 1 ? walk : idle);
            clip.start = s0;
            clip.duration = s1 - s0;
            if (span.kind == 1)
            {
                clip.timeScale = Mathf.Clamp((float)span.speed / stride, 0.6f, 1.6f);
                clip.displayName = "Andar";
            }
            else
            {
                // Cada ator começa o Idle num ponto diferente, para não respirarem todos juntos.
                clip.clipIn = (track.name.GetHashCode() & 0xff) / 255.0 * idle.length;
                clip.displayName = "Parado";
            }
            ((AnimationPlayableAsset)clip.asset).loop = AnimationPlayableAsset.LoopMode.On;
        }
    }

    static CutsceneActor Actor(string name, Vector3 position, float yaw)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Act3CharacterImporter.PrefabPath(name));
        if (prefab == null) throw new Exception("Falta o personagem " + name + ": rode '5. Importar personagens'.");
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        return go.TryGetComponent(out CutsceneActor actor) ? actor : go.AddComponent<CutsceneActor>();
    }

    static string Short(CutsceneActor a) => a.name.Replace("GuardaMuseu", "Guarda ").Replace("Faxineira", "Funcionária");

    static Transform Head(CutsceneActor a) => CutsceneBuilderKit.HeadTarget(a.gameObject);

    static Transform Mark(Transform parent, string name, Vector3 position, float yaw) =>
        CutsceneBuilderKit.Point(parent, name, position, yaw);

    /// <summary>Fala de alguém. A boca não mexe mais (deformava os modelos); "speaker" fica só como registro.</summary>
    static double Speak(SubtitleTrack track, double start, string cardLine, CutsceneActor speaker, CutsceneDirector c)
    {
        return CutsceneBuilderKit.Line(track, start, cardLine);
    }

    static TimelineClip Grab(CutsceneDirector c, ActorGrabTrack track, double start, double duration, Transform obj, bool keep)
    {
        TimelineClip clip = track.CreateClip<ActorGrabClip>();
        clip.start = start;
        clip.duration = duration;
        clip.displayName = "Pegar " + obj.name;
        var asset = (ActorGrabClip)clip.asset;
        asset.continuarSegurando = keep;
        CutsceneBuilderKit.Bind(c, ref asset.objeto, obj);
        return clip;
    }

    /// <summary>Anda até a porta e depois até o destino (o vão da porta é estreito).</summary>
    static void WalkVia(CutsceneDirector c, ActorMoveTrack track, CutsceneActor actor, double start, Vector3 via, Transform end, Transform lookAtEnd)
    {
        Transform a = Mark(end.parent, actor.name + "_Inicio", actor.transform.position, actor.transform.eulerAngles.y);
        Transform door = Mark(end.parent, actor.name + "_Pela_Porta", via, 100f);
        float d1 = Vector3.Distance(a.position, door.position), d2 = Vector3.Distance(door.position, end.position);
        const float speed = 1.5f;
        CutsceneBuilderKit.Move(c, track, start, d1 / speed, a, door);
        CutsceneBuilderKit.Move(c, track, start + d1 / speed, d2 / speed + 0.3, door, end, lookAtEnd);
    }

    /// <summary>Coloca o ator num lugar (num corte ou no preto), sem andar.</summary>
    static void Place(CutsceneDirector c, ActorMoveTrack track, double start, Transform at)
    {
        TimelineClip clip = CutsceneBuilderKit.Move(c, track, start, 0.3, at, at);
        clip.displayName = "Posicionar em " + at.name;
        ((ActorMoveClip)clip.asset).velocidadeAnimacao = 0f;
    }

    static string[] Lines(Act3Ending ending, string field)
    {
        SerializedProperty p = new SerializedObject(ending).FindProperty(field);
        var list = new string[p.arraySize];
        for (int i = 0; i < list.Length; i++) list[i] = p.GetArrayElementAtIndex(i).stringValue;
        return list;
    }

    // ------------------------------------------------------------------ luz
    static void BuildLights()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.17f, 0.18f, 0.24f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.018f;
        RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.09f);
        Transform lights = new GameObject("Luzes_Noite").transform;
        Light moon = NewLight(lights, "Lua", LightType.Directional, new Color(0.55f, 0.62f, 0.85f), 0.35f, Vector3.zero, LightShadows.Soft);
        moon.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        // Até 4 luzes com sombra: lua + 3 holofotes nas áreas principais (teto em y 4,34).
        Spot(lights, "Holofote_Espelho", new Vector3(13.9f, 3.6f, -4.6f), new Vector3(13.6f, Floor, -3.9f), 4.5f, true);
        Spot(lights, "Holofote_Sala_Fundos", new Vector3(-7.4f, 3.6f, 2.9f), new Vector3(-7.7f, Floor, 2.2f), 4.0f, true);
        Spot(lights, "Holofote_Biblioteca", new Vector3(5.8f, 3.6f, 16.6f), new Vector3(5.4f, Floor, 17.2f), 4.2f, true);
        // Preenchimento sem sombra pelo caminho.
        foreach (Vector3 p in new[] { new Vector3(11.8f, 3.0f, -3.2f), new Vector3(5.5f, 3.0f, -2.0f), new Vector3(-1.5f, 3.0f, -2.0f),
                     new Vector3(-7.5f, 3.0f, -1.5f), new Vector3(6.0f, 3.0f, 12.8f) })
            NewLight(lights, "Preenchimento", LightType.Point, new Color(1f, 0.82f, 0.6f), 1.6f, p, LightShadows.None).range = 7f;
    }

    static Light NewLight(Transform parent, string name, LightType type, Color color, float intensity, Vector3 position, LightShadows shadows)
    {
        Light l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.position = position;
        l.type = type;
        l.color = color;
        l.intensity = intensity;
        l.shadows = shadows;
        return l;
    }

    static void Spot(Transform parent, string name, Vector3 position, Vector3 target, float intensity, bool shadows)
    {
        Light l = NewLight(parent, name, LightType.Spot, new Color(1f, 0.86f, 0.66f), intensity, position, shadows ? LightShadows.Soft : LightShadows.None);
        l.transform.rotation = Quaternion.LookRotation(target - position);
        l.spotAngle = 70f;
        l.innerSpotAngle = 35f;
        l.range = 7f;
    }

    // ------------------------------------------------------------------ objetos de cena
    static Material Mat(string name, Color color, float smooth = 0.3f, bool unlit = false)
    {
        string path = PropMaterials + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", color);
        if (!unlit) m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material m, float yaw = 0f)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    /// <summary>Rachaduras no espelho de mão (linhas escuras sobre o vidro, presas ao espelho).</summary>
    static void CrackMirror(Transform mirror)
    {
        Renderer glass = mirror.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("pDisc")).OrderByDescending(r => r.bounds.size.sqrMagnitude).FirstOrDefault();
        if (glass == null) return;
        Mesh mesh = glass.GetComponent<MeshFilter>().sharedMesh;
        Vector3 normal = glass.transform.TransformDirection(mesh.normals.Aggregate(Vector3.zero, (a, b) => a + b)).normalized;
        if (normal.sqrMagnitude < 0.5f) normal = Vector3.forward;
        Vector3 center = glass.bounds.center;
        Material dark = Mat("Rachadura", new Color(0.05f, 0.05f, 0.06f), 0.8f, true);
        Transform cracks = new GameObject("Rachaduras").transform;
        cracks.SetParent(mirror, true);
        float size = Mathf.Max(glass.bounds.size.x, glass.bounds.size.y, glass.bounds.size.z);
        float[] angles = { 18f, -42f, 75f, 130f };
        float[] lengths = { 1.0f, 0.65f, 0.55f, 0.45f };
        for (int i = 0; i < angles.Length; i++)
        {
            GameObject line = Box(cracks, "Rachadura_" + i, center + normal * 0.004f, new Vector3(0.0035f, size * lengths[i], 0.002f), dark);
            line.transform.rotation = Quaternion.LookRotation(normal) * Quaternion.Euler(0f, 0f, angles[i]);
            line.transform.position = center + normal * 0.004f + line.transform.up * (size * lengths[i] * (i == 0 ? 0f : 0.25f));
        }
    }

    const string NecklaceModel = "Assets/BTMAct3/Modelos/Museu/Colar/Colar.fbx";

    /// <summary>
    /// Colar do time (Modelos/Museu/Colar, convertido do colar.mb do Maya), deitado e com ~22 cm de comprimento.
    /// Correntes e pingente em ouro; as pedrinhas (material "openPBR_shader1" no Maya) em vermelho escuro.
    /// Sem o modelo, monta um colar simples de contas.
    /// </summary>
    static Transform Necklace(Transform parent, Vector3 center)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(NecklaceModel);
        if (model != null)
        {
            Transform holder = new GameObject("Colar").transform;
            holder.SetParent(parent, false);
            holder.position = center;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
            Material goldMat = Mat("Ouro_Colar", new Color(0.85f, 0.66f, 0.25f), 0.75f);
            goldMat.SetFloat("_Metallic", 0.9f);
            Material gemMat = Mat("Pedra_Colar", new Color(0.45f, 0.03f, 0.08f), 0.9f);
            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mats[i] != null && mats[i].name.Contains("openPBR_shader") ? gemMat : goldMat;
                r.sharedMaterials = mats;
            }
            // Escala: maior medida horizontal = 22 cm; depois apoia na superfície, centrado.
            Bounds bb = Encapsulated(inst);
            float size = Mathf.Max(bb.size.x, bb.size.z);
            if (size > 0.0001f) inst.transform.localScale *= 0.22f / size;
            bb = Encapsulated(inst);
            inst.transform.position += new Vector3(center.x - bb.center.x, center.y - bb.min.y, center.z - bb.center.z);
            return holder;
        }

        Transform root = new GameObject("Colar").transform;
        root.SetParent(parent, false);
        root.position = center;
        Material gold = Mat("Ouro_Colar", new Color(0.85f, 0.66f, 0.25f), 0.75f);
        Material gem = Mat("Pedra_Colar", new Color(0.35f, 0.05f, 0.12f), 0.85f);
        const int beads = 18;
        for (int i = 0; i < beads; i++)
        {
            float a = i / (float)beads * Mathf.PI * 2f;
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.name = "Conta";
            b.transform.SetParent(root, false);
            b.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.085f, 0f, Mathf.Sin(a) * 0.065f);
            b.transform.localScale = Vector3.one * 0.016f;
            b.GetComponent<Renderer>().sharedMaterial = gold;
        }
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(p.GetComponent<Collider>());
        p.name = "Pingente";
        p.transform.SetParent(root, false);
        p.transform.localPosition = new Vector3(0f, 0.004f, -0.085f);
        p.transform.localScale = new Vector3(0.035f, 0.014f, 0.045f);
        p.GetComponent<Renderer>().sharedMaterial = gem;
        return root;
    }

    /// <summary>Livro com dois estados (fechado/aberto) para o ator pegar e ler.</summary>
    static Transform Book(Transform parent, string name, Vector3 position, float yaw, Color cover, bool openable)
    {
        Transform root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Material coverMat = Mat(name + "_Capa", cover, 0.25f);
        Material paper = Mat("Papel_Livro", new Color(0.86f, 0.82f, 0.7f), 0.1f);
        GameObject closed = new GameObject("Fechado");
        closed.transform.SetParent(root, false);
        Box(closed.transform, "Capa", root.position, new Vector3(0.17f, 0.035f, 0.23f), coverMat, yaw).transform.SetParent(closed.transform, true);
        GameObject pages = Box(closed.transform, "Paginas", root.position + Vector3.right * 0.004f, new Vector3(0.162f, 0.028f, 0.222f), paper, yaw);
        GameObject open = new GameObject("Aberto");
        open.transform.SetParent(root, false);
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject half = Box(open.transform, side < 0 ? "Pagina_Esq" : "Pagina_Dir", root.position, new Vector3(0.165f, 0.012f, 0.225f), paper, yaw);
            half.transform.localPosition = new Vector3(side * 0.085f, 0.004f, 0f);
            half.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 8f);
            GameObject back = Box(open.transform, "Capa_" + side, root.position, new Vector3(0.17f, 0.008f, 0.23f), coverMat, yaw);
            back.transform.localPosition = new Vector3(side * 0.087f, -0.006f, 0f);
            back.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 8f);
        }
        if (openable)
            root.gameObject.AddComponent<CutsceneProp>().Setup(closed, open);
        else
            open.SetActive(false);
        return root;
    }

    static void SmallTable(Transform parent, string name, Vector3 floorPoint, Vector3 size)
    {
        Material wood = Mat("Madeira_Movel", new Color(0.32f, 0.2f, 0.12f), 0.35f);
        Box(parent, name, floorPoint + Vector3.up * (size.y * 0.5f), size, wood);
    }

    /// <summary>Canto de biblioteca/documentos (x 3,2–7,8, z 9,8–21): duas estantes na parede oeste e uma mesa.</summary>
    static void BuildLibraryCorner(Transform parent)
    {
        Transform root = new GameObject("Canto_Biblioteca").transform;
        root.SetParent(parent, false);
        Material wood = Mat("Madeira_Movel", new Color(0.32f, 0.2f, 0.12f), 0.35f);
        Material dark = Mat("Madeira_Escura", new Color(0.18f, 0.11f, 0.07f), 0.3f);
        // Mesa (Ethan lê do lado leste, olhando para as estantes).
        Box(root, "Mesa_Tampo", new Vector3(5.2f, Floor + 0.74f, 17.2f), new Vector3(0.7f, 0.05f, 1.2f), wood);
        foreach (var leg in new[] { new Vector2(-0.3f, -0.55f), new Vector2(0.3f, -0.55f), new Vector2(-0.3f, 0.55f), new Vector2(0.3f, 0.55f) })
            Box(root, "Mesa_Perna", new Vector3(5.2f + leg.x, Floor + 0.36f, 17.2f + leg.y), new Vector3(0.05f, 0.72f, 0.05f), dark);
        var rng = new System.Random(7);
        Color[] covers = { new Color(0.45f, 0.1f, 0.08f), new Color(0.12f, 0.22f, 0.35f), new Color(0.2f, 0.3f, 0.15f), new Color(0.38f, 0.28f, 0.12f), new Color(0.25f, 0.12f, 0.25f) };
        const float back = 3.42f, mid = 3.6f;
        for (int shelf = 0; shelf < 3; shelf++)
        {
            float z = 15.7f + shelf * 1.5f;
            Box(root, "Estante_Fundo", new Vector3(back, Floor + 1.05f, z), new Vector3(0.04f, 2.1f, 1.4f), dark);
            Box(root, "Estante_Lado", new Vector3(mid, Floor + 1.05f, z - 0.7f), new Vector3(0.36f, 2.1f, 0.04f), dark);
            Box(root, "Estante_Lado", new Vector3(mid, Floor + 1.05f, z + 0.7f), new Vector3(0.36f, 2.1f, 0.04f), dark);
            for (int level = 0; level < 5; level++)
            {
                float y = Floor + 0.08f + level * 0.48f;
                Box(root, "Prateleira", new Vector3(mid, y, z), new Vector3(0.36f, 0.03f, 1.38f), wood);
                if (level == 4) continue;
                float cursor = z - 0.64f;
                while (cursor < z + 0.6f)
                {
                    float w = 0.03f + (float)rng.NextDouble() * 0.04f;
                    float h = 0.26f + (float)rng.NextDouble() * 0.14f;
                    int ci = rng.Next(covers.Length);
                    Material m = Mat("Livro_" + ci, covers[ci], 0.2f);
                    Box(root, "Livro", new Vector3(mid - 0.02f, y + 0.015f + h * 0.5f, cursor + w * 0.5f), new Vector3(0.24f, h, w), m);
                    cursor += w + 0.004f;
                }
            }
        }
    }

    /// <summary>Deita o espelho de mão (vidro para cima) sobre uma superfície, com o centro em "point".</summary>
    static void LayOnTable(Transform mirror, Vector3 point)
    {
        Transform glass = FindDeep(mirror, "Vishhhh:pDisc2");
        if (glass != null)
            mirror.rotation = Quaternion.FromToRotation(glass.up, Vector3.up) * mirror.rotation;
        Renderer[] renderers = mirror.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { mirror.position = point; return; }
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        mirror.position += new Vector3(point.x - b.center.x, point.y - b.min.y, point.z - b.center.z);
    }

    static Bounds Encapsulated(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    const string Act2Scene = "Assets/BTMAct2/Scenes/Primeira Parte.unity";
    const string Act2MapName = "Museu_Ato2Novo1";

    /// <summary>
    /// Os materiais do museu do Ato 2 são trocados objeto por objeto na cena da Primeira Parte (não no FBX).
    /// Copia os mesmos materiais (pelo caminho de cada peça no mapa) para o museu da cutscene ficar idêntico.
    /// </summary>
    static void CopyAct2Materials(GameObject map)
    {
        var scene = EditorSceneManager.OpenScene(Act2Scene, OpenSceneMode.Additive);
        var byPath = new Dictionary<string, Material[]>();
        try
        {
            GameObject source = scene.GetRootGameObjects().FirstOrDefault(g => g.name == Act2MapName);
            if (source == null) { Debug.LogWarning("Mapa " + Act2MapName + " não encontrado em " + Act2Scene); return; }
            foreach (Renderer r in source.GetComponentsInChildren<Renderer>(true))
                byPath[RelativePath(source.transform, r.transform)] = r.sharedMaterials;
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
        int copied = 0;
        foreach (Renderer r in map.GetComponentsInChildren<Renderer>(true))
            if (byPath.TryGetValue(RelativePath(map.transform, r.transform), out Material[] mats) && mats.Length == r.sharedMaterials.Length)
            { r.sharedMaterials = mats; copied++; }
        Debug.Log("Cutscene do museu: materiais do Ato 2 copiados para " + copied + " peças.");
    }

    static string RelativePath(Transform root, Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null && p != root; p = p.parent) path = p.name + "/" + path;
        return path;
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}
