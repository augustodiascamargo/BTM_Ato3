#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EthanMuseumValidation
{
    public const string Output = "Logs/EthanReview";
    const string Key = "BTM.EthanReview";
    static readonly string[] SaveKeys = { "BM.StoryScene", "BM.ActOneComplete", A1BotaoJogar.SaveKey };

    static EthanMuseumValidation() => EditorApplication.playModeStateChanged += ObservePlayMode;

    [MenuItem("Beyond The Mirror/Ethan/Testar modelo e animações")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            return;
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Ethan no museu — " + System.DateTime.Now.ToString("s") + "\n");
        foreach (string pref in SaveKeys)
        {
            SessionState.SetBool(Key + pref + "Exists", PlayerPrefs.HasKey(pref));
            if (pref == SaveKeys[0]) SessionState.SetString(Key + pref, PlayerPrefs.GetString(pref));
            else SessionState.SetInt(Key + pref, PlayerPrefs.GetInt(pref));
        }
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void ObservePlayMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
            new GameObject("EthanMuseumProbe").AddComponent<EthanMuseumProbe>();
        if (state != PlayModeStateChange.EnteredEditMode) return;
        foreach (string pref in SaveKeys)
        {
            if (!SessionState.GetBool(Key + pref + "Exists", false)) PlayerPrefs.DeleteKey(pref);
            else if (pref == SaveKeys[0]) PlayerPrefs.SetString(pref, SessionState.GetString(Key + pref, ""));
            else PlayerPrefs.SetInt(pref, SessionState.GetInt(Key + pref, 0));
        }
        PlayerPrefs.Save();
        SessionState.SetBool(Key, false);
    }
}

public sealed class EthanMuseumProbe : MonoBehaviour
{
    bool failed;
    bool finished;
    bool ranInBackground;
    float deadline;
    Keyboard keyboard;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        deadline = Time.realtimeSinceStartup + 150;
        ranInBackground = Application.runInBackground;
        Application.runInBackground = true;
        Application.logMessageReceived += RecordError;
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= RecordError;
        Application.runInBackground = ranInBackground;
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
    }

    void RecordError(string message, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            Check(false, message + "\n" + stack);
    }

    void Update()
    {
        if (finished || Time.realtimeSinceStartup < deadline) return;
        Check(false, "Tempo limite do teste.");
        Finish();
    }

    void Check(bool ok, string detail)
    {
        failed |= !ok;
        File.AppendAllText(EthanMuseumValidation.Output + "/report.txt", (ok ? "PASS: " : "FAIL: ") + detail + "\n");
    }

    void Finish()
    {
        finished = true;
        File.AppendAllText(EthanMuseumValidation.Output + "/report.txt", failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        Time.timeScale = 1;
        EditorApplication.ExitPlaymode();
    }

    IEnumerator Start()
    {
        StoryProgression.BeginNewGame();
        foreach (string scene in EthanCharacterSetup.MuseumScenes)
        {
            yield return SceneManager.LoadSceneAsync(scene);
            yield return new WaitForSecondsRealtime(.8f);
            var player = FindAnyObjectByType<A1PlayerController>();
            var visual = player?.GetComponent<EthanCharacterVisual>();
            var animator = player?.GetComponent<Animator>();
            Check(visual != null && animator != null && animator.avatar != null && animator.avatar.isValid && animator.isHuman,
                scene + ": avatar Humanoid carregado.");
            if (visual == null || animator == null || !animator.isHuman) { Finish(); yield break; }
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            Check(head != null && head.IsChildOf(visual.Model) && animator.GetBoneTransform(HumanBodyBones.LeftHand)?.IsChildOf(visual.Model) == true &&
                animator.GetBoneTransform(HumanBodyBones.RightFoot)?.IsChildOf(visual.Model) == true, scene + ": Animator usa os ossos oficiais do Ethan.");
            if (head == null) { Finish(); yield break; }
            var meshes = visual.Model.GetComponentsInChildren<SkinnedMeshRenderer>();
            Check(meshes.Length == 10 && meshes.All(m => m.enabled && m.bones.All(b => b != null && b.IsChildOf(visual.Model)) &&
                m.sharedMaterials.All(material => material != null && material.GetTexture("_BaseMap") != null)), scene + ": dez malhas texturizadas e vinculadas ao rig.");
            Check(!visual.MuseumNpcTemplate.gameObject.activeInHierarchy && player.CharacterRole == A1PlayerCharacterRole.Ethan && !player.CanFight,
                scene + ": visual provisório oculto e regras de Ethan preservadas.");
            var capsule = player.GetComponent<CharacterController>();
            float feet = player.transform.TransformPoint(capsule.center - Vector3.up * capsule.height / 2f).y;
            Bounds standing = MeasureSkin(meshes);
            Check(Mathf.Abs(standing.min.y - feet) < .10f && standing.size.y > 1.61f && standing.size.y < 1.88f &&
                standing.max.y <= capsule.bounds.max.y + .10f, scene + $": malha alinhada à cápsula de pé, altura {standing.size.y:F2} m, base {standing.min.y - feet:+0.00;-0.00} m.");

            if (scene.EndsWith("Turno"))
            {
                var mateus = GameObject.Find("Mateus_Seguranca_Museu")?.GetComponentInChildren<Animator>();
                var guard = GameObject.Find("Guarda_Ronda_Turno")?.GetComponentInChildren<Animator>();
                Check(mateus != null && guard != null && mateus.avatar != null && guard.avatar != null &&
                    mateus.avatar != guard.avatar && mateus.avatar != animator.avatar && guard.avatar != animator.avatar,
                    "Mateus, o guarda de ronda e Ethan usam avatares distintos.");
                yield return ValidateMovement(player, animator, head, meshes);
            }
            if (scene.EndsWith("Infiltracao"))
                Check(player.GetComponent<EthanStealthMeter>() != null && FindObjectsByType<A1SecurityCamera>(FindObjectsSortMode.None).Length == 3,
                    "A infiltração conserva furtividade e vigilância.");
            yield return ValidateMirror(player, scene);
            if (scene.EndsWith("Desfecho")) yield return ValidateCabinetInteraction(player);
        }
        Finish();
    }

    IEnumerator ValidateMovement(A1PlayerController player, Animator animator, Transform head, SkinnedMeshRenderer[] meshes)
    {
        var body = player.GetComponent<CharacterController>();
        var camera = Camera.main;
        camera.GetComponent<A1CameraController>().enabled = false;
        CaptureCharacter(player, "01-repouso");
        player.enabled = false;
        foreach (var gait in new[] { (name: "Walk", speed: .5f), (name: "Run", speed: 1f) })
        {
            animator.SetFloat("Speed", gait.speed);
            yield return new WaitForSecondsRealtime(.31f);
            var foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var first = player.transform.InverseTransformPoint(foot.position);
            yield return new WaitForSecondsRealtime(.13f);
            Check(animator.GetCurrentAnimatorClipInfo(0).Any(c => c.clip.name.Contains(gait.name) && c.weight > .75f) &&
                Vector3.Distance(first, player.transform.InverseTransformPoint(foot.position)) > .025f,
                gait.name + ": clipe do jogo move o pé do Ethan.");
            CaptureCharacter(player, gait.name == "Walk" ? "02-caminhada" : "03-corrida");
        }
        animator.SetFloat("Speed", 0f);
        player.enabled = true;
        yield return new WaitForSecondsRealtime(.4f);
        float standingHead = head.position.y - player.transform.position.y;
        Check(player.TrySetCrouching(true), "PlayerController aceita agachar.");
        yield return new WaitForSecondsRealtime(.72f);
        float crouchedHead = head.position.y - player.transform.position.y;
        Bounds crouched = MeasureSkin(meshes);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Crouch") && standingHead - crouchedHead > .23f,
            "Clipe de agachamento baixa a cabeça em " + (standingHead - crouchedHead).ToString("F2") + " m.");
        Check(Mathf.Abs(body.height - player.crouchingHeight) < .02f && crouched.max.y < body.bounds.max.y + .18f,
            $"Cápsula e agachamento coincidem: topo da malha {crouched.max.y - body.bounds.max.y:+0.00;-0.00} m.");
        CaptureCharacter(player, "04-agachado");
        player.enabled = false;
        animator.SetFloat("CrouchSpeed", 1);
        yield return new WaitForSecondsRealtime(.45f);
        Check(animator.GetCurrentAnimatorClipInfo(0).Any(c => c.clip.name.Contains("Crouch") && !c.clip.name.Contains("Idle") && c.weight > .85f),
            "Caminhada agachada usa o clipe de furtividade.");
        player.enabled = true;
        Check(player.TrySetCrouching(false), "Ethan consegue voltar a ficar de pé.");
        yield return new WaitForSecondsRealtime(.62f);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Movement") && Mathf.Abs(body.height - 1.80f) < .02f,
            "Volta ao estado de locomoção e restaura a cápsula de 1,80 m.");
    }

    IEnumerator ValidateMirror(A1PlayerController player, string scene)
    {
        var mirror = FindAnyObjectByType<A1MirrorView>();
        var reflection = GameObject.Find("Camera_Reflexo")?.GetComponent<Camera>();
        var face = mirror != null ? mirror.transform.Find("Superficie_Refletiva") : null;
        Check(reflection != null && face != null, scene + ": instala o reflexo no banheiro.");
        if (reflection == null || face == null) yield break;

        var camera = Camera.main;
        var orbit = camera.GetComponent<A1CameraController>();
        var playerPose = (position: player.transform.position, rotation: player.transform.rotation);
        var cameraPose = (position: camera.transform.position, rotation: camera.transform.rotation);
        bool wasOrbitEnabled = orbit.enabled;
        bool wasPlayerEnabled = player.enabled;
        orbit.enabled = false;
        player.enabled = false;
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.SetPositionAndRotation(A1MuseumServiceRooms.BathroomPoint(new Vector3(-.08f, 1.557f, -2.89f)),
            Quaternion.LookRotation(face.forward, face.up));
        body.enabled = true;

        var eye = A1MuseumServiceRooms.BathroomPoint(new Vector3(.64f, 1.83f, -1.91f));
        camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(face.position - Vector3.up * .37f - eye));
        yield return new WaitForSecondsRealtime(.35f);

        var image = reflection.targetTexture;
        Vector3 expectedEye = face.position + Vector3.Reflect(camera.transform.position - face.position, face.forward);
        Check(reflection.enabled && Vector3.Distance(expectedEye, reflection.transform.position) < .005f,
            scene + ": o reflexo acompanha o ponto de vista do jogador.");
        float surfaceAspect = face.TransformVector(Vector3.right).magnitude / face.TransformVector(Vector3.up).magnitude;
        Vector3 corner = reflection.WorldToViewportPoint(face.TransformPoint(new Vector3(-.5f, -.5f, 0)));
        Check(image != null && Mathf.Abs(surfaceAspect - (float)image.width / image.height) < .005f &&
            Mathf.Abs(corner.x - 1f) < .005f && Mathf.Abs(corner.y) < .005f,
            scene + ": projeção e textura acompanham as proporções do vidro.");
        if (scene.EndsWith("Turno") && image != null)
        {
            SaveTexture(image, "05-reflexo");
            CaptureCamera(camera, "06-espelho-banheiro");
        }

        body.enabled = false;
        player.transform.SetPositionAndRotation(playerPose.position, playerPose.rotation);
        body.enabled = true;
        camera.transform.SetPositionAndRotation(cameraPose.position, cameraPose.rotation);
        orbit.enabled = wasOrbitEnabled;
        player.enabled = wasPlayerEnabled;
        Physics.SyncTransforms();
    }

    IEnumerator ValidateCabinetInteraction(A1PlayerController player)
    {
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.position = A1MuseumServiceRooms.BathroomPoint(new Vector3(1f, 1.58f, -2.78f));
        body.enabled = true;
        Physics.SyncTransforms();
        yield return null;
        yield return null;
        var target = FindObjectsByType<A1NarrativePoint>(FindObjectsSortMode.None).Single(p => p.Id == "hide_necklace");
        Check(player.GetComponent<A1PlayerInteraction>().CurrentInteractable == target.GetComponent<A1Interactable>(),
            "Ethan encontra a interação do armário com a cápsula normal.");
        keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        Check(MuseumDialogueUI.IsOpen, "A tecla E abre o diálogo no modelo novo.");
        yield return new WaitForSecondsRealtime(.24f);
        var dialogue = FindAnyObjectByType<MuseumDialogueUI>();
        for (int step = 0; step < 30 && MuseumDialogueUI.IsOpen; step++) dialogue.Advance();
        yield return new WaitForSecondsRealtime(.28f);
        Check(StoryProgression.ActOneComplete && !player.GetComponent<PlayerInventory>().Contains("Colar de Elisa"),
            "Interação conclui o Ato 1 e retira o colar do inventário.");
    }

    static Bounds MeasureSkin(SkinnedMeshRenderer[] renderers)
    {
        var mesh = new Mesh();
        var min = Vector3.one * float.PositiveInfinity;
        var max = Vector3.one * float.NegativeInfinity;
        foreach (var renderer in renderers)
        {
            renderer.BakeMesh(mesh);
            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 point = renderer.transform.TransformPoint(vertex);
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }
        }
        Destroy(mesh);
        var bounds = new Bounds();
        bounds.SetMinMax(min, max);
        return bounds;
    }

    static void CaptureCharacter(A1PlayerController player, string file)
    {
        var camera = Camera.main;
        Vector3 previousPosition = camera.transform.position;
        Quaternion previousRotation = camera.transform.rotation;
        try
        {
            var forward = player.transform.forward;
            var pose = player.transform.position;
            Vector3 eye = pose + forward * 2.55f + player.transform.right * .80f + Vector3.up * .17f;
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(pose - Vector3.up * .63f - eye));
            CaptureCamera(camera, file);
        }
        finally
        {
            camera.transform.SetPositionAndRotation(previousPosition, previousRotation);
        }
    }

    static void CaptureCamera(Camera camera, string file)
    {
        var previousTexture = camera.targetTexture;
        var rt = new RenderTexture(960, 720, 24);
        try
        {
            camera.targetTexture = rt;
            camera.Render();
            SaveTexture(rt, file);
        }
        finally
        {
            camera.targetTexture = previousTexture;
            rt.Release();
            Destroy(rt);
        }
    }

    static void SaveTexture(RenderTexture target, string file)
    {
        var current = RenderTexture.active;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            File.WriteAllBytes(EthanMuseumValidation.Output + "/" + file + ".png", image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = current;
            Destroy(image);
        }
    }
}
#endif
