using System;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Timeline;

/// <summary>
/// Cena curta (~16 s) que usa todas as peças da ferramenta de cutscene: cortes de câmera (Cinemachine),
/// legendas, ator andando de A até B, olhares, gesto (trilha Animation) e fade. Serve de exemplo para o
/// time e para testar a ferramenta. Fica fora do Build.
/// </summary>
public static class Act3CutsceneTestBuilder
{
    const string ScenePath = "Assets/BTMAct3/Scenes/Act3_Teste_Cutscene.unity";
    const string TimelinePath = "Assets/BTMAct3/Cutscenes/Teste_Cutscene.playable";
    const string TalkClip = "Assets/Kevin Iglesias/Human Animations/Animations/Female/Social/Conversation/HumanF@Talk01.fbx";

    [MenuItem("Beyond The Mirror/Ato 3/6. Criar cutscene de teste", priority = 9)]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        if (!AssetDatabase.IsValidFolder("Assets/BTMAct3/Cutscenes"))
            AssetDatabase.CreateFolder("Assets/BTMAct3", "Cutscenes");
        AssetDatabase.DeleteAsset(ScenePath);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Palco simples.
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Chao";
        ground.transform.localScale = new Vector3(2f, 1f, 2f);
        ground.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.3f, 0.29f, 0.27f));
        GameObject showcase = GameObject.CreatePrimitive(PrimitiveType.Cube);
        showcase.name = "Vitrine";
        showcase.transform.SetPositionAndRotation(new Vector3(0f, 0.6f, 3f), Quaternion.identity);
        showcase.transform.localScale = new Vector3(1.6f, 1.2f, 0.8f);
        showcase.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.35f, 0.24f, 0.16f));
        Light sun = UnityEngine.Object.FindAnyObjectByType<Light>();
        sun.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
        sun.intensity = 1.4f;

        // Atores.
        GameObject ethan = Actor("Ethan", new Vector3(-2.4f, 0f, -1.2f), 30f);
        GameObject guard = Actor("GuardaMuseu1", new Vector3(1.6f, 0f, 1.4f), -120f);
        GameObject fat = Actor("GuardaMuseu3", new Vector3(2.6f, 0f, 0.2f), -100f);
        Transform props = new GameObject("Pontos").transform;
        Transform a = CutsceneBuilderKit.Point(props, "Ethan_A", ethan.transform.position, 30f);
        Transform b = CutsceneBuilderKit.Point(props, "Ethan_B", new Vector3(0.1f, 0f, 0.5f), 60f);

        // Câmeras.
        Camera main = Camera.main;
        main.nearClipPlane = 0.05f;
        CutsceneBuilderKit.Brain(main);
        Transform cams = new GameObject("Cameras_Cutscene").transform;
        Transform ethanHead = CutsceneBuilderKit.HeadTarget(ethan);
        Transform guardHead = CutsceneBuilderKit.HeadTarget(guard);
        CinemachineCamera wide = CutsceneBuilderKit.Camera(cams, "Cam_Aberta", new Vector3(-0.5f, 1.9f, -5.2f), new Vector3(0.3f, 1f, 0.6f), 45f, ethanHead);
        // Plano e contraplano por cima do ombro, a partir de onde os dois estarão quando falarem.
        Vector3 ethanAt = b.position, guardAt = guard.transform.position;
        CinemachineCamera onGuard = CutsceneBuilderKit.Camera(cams, "Cam_Guarda", CutsceneBuilderKit.OverShoulder(ethanAt, guardAt),
            CutsceneBuilderKit.Eyes(guardAt), 32f, guardHead);
        CinemachineCamera onEthan = CutsceneBuilderKit.Camera(cams, "Cam_Ethan", CutsceneBuilderKit.OverShoulder(guardAt, ethanAt),
            CutsceneBuilderKit.Eyes(ethanAt), 32f, ethanHead);

        // Cutscene.
        CutsceneDirector c = CutsceneBuilderKit.NewCutscene("Cutscene_Teste", TimelinePath, true);
        CinemachineTrack camTrack = CutsceneBuilderKit.Track<CinemachineTrack>(c, "Câmeras", main.GetComponent<CinemachineBrain>());
        SubtitleTrack lines = CutsceneBuilderKit.Track<SubtitleTrack>(c, "Legendas", c.UI);
        FadeTrack fade = CutsceneBuilderKit.Track<FadeTrack>(c, "Fade", c.UI);
        ActorMoveTrack ethanMove = CutsceneBuilderKit.Track<ActorMoveTrack>(c, "Ethan - Mover", ethan.GetComponent<CutsceneActor>());
        ActorLookTrack ethanLook = CutsceneBuilderKit.Track<ActorLookTrack>(c, "Ethan - Olhar", ethan.GetComponent<CutsceneActor>());
        ActorLookTrack guardLook = CutsceneBuilderKit.Track<ActorLookTrack>(c, "Guarda 1 - Olhar", guard.GetComponent<CutsceneActor>());
        ActorLookTrack fatLook = CutsceneBuilderKit.Track<ActorLookTrack>(c, "Guarda 3 - Olhar", fat.GetComponent<CutsceneActor>());
        AnimationTrack guardAnim = CutsceneBuilderKit.Track<AnimationTrack>(c, "Guarda 1 - Animação", guard.GetComponent<Animator>());

        CutsceneBuilderKit.Shot(c, camTrack, 0, 5, wide);
        CutsceneBuilderKit.Shot(c, camTrack, 5, 4.5, onGuard);
        CutsceneBuilderKit.Shot(c, camTrack, 9.5, 3.2, onEthan);
        CutsceneBuilderKit.Shot(c, camTrack, 12.7, 3.8, wide);

        CutsceneBuilderKit.Move(c, ethanMove, 0.4, 4.2, a, b, guard.transform);
        CutsceneBuilderKit.Look(c, guardLook, 0.8, 14.5, ethan.transform);
        CutsceneBuilderKit.Look(c, fatLook, 2.0, 13.0, ethan.transform);
        CutsceneBuilderKit.Look(c, ethanLook, 4.6, 8.0, guard.transform);
        AnimationClip talk = AssetDatabase.LoadAllAssetsAtPath(TalkClip).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview"));
        if (talk != null)
            CutsceneBuilderKit.Anim(guardAnim, 5.0, talk, 4.2);

        CutsceneBuilderKit.Line(lines, 0.6, "Ethan atravessa o corredor do museu.");
        CutsceneBuilderKit.Line(lines, 5.0, "Guarda|O que você fez, Ethan?! Isso é peça do acervo!");
        CutsceneBuilderKit.Line(lines, 9.6, "Ethan|Eu... não sei como vim parar aqui.");
        CutsceneBuilderKit.Fade(fade, 12.4, 2.0);
        CutsceneBuilderKit.Line(lines, 14.0, "Elisa (diário)|A luta não foi em vão.");

        EditorUtility.SetDirty(CutsceneBuilderKit.Timeline(c));
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("ACT3_CUTSCENE_TEST_OK: " + ScenePath + " (" + CutsceneBuilderKit.Timeline(c).duration.ToString("0.0") + " s). Dê Play ou abra a Timeline do objeto Cutscene_Teste.");
    }

    static GameObject Actor(string name, Vector3 position, float yaw)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Act3CharacterImporter.PrefabPath(name));
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        if (go.GetComponent<CutsceneActor>() == null)
            go.AddComponent<CutsceneActor>();
        return go;
    }

    static Material Mat(Color color)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        return m;
    }
}
