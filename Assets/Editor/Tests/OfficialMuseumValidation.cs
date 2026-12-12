#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class OfficialMuseumValidation
{
    public const string Output = "Logs/OfficialMuseum";
    const string Key = "BTM.OfficialMuseumValidation";
    [MenuItem("Beyond The Mirror/Museu oficial/Capturar imagens do guia")]
    public static void CaptureGuide() => Begin(true);
    static OfficialMuseumValidation() => EditorApplication.playModeStateChanged += Mode;
    [MenuItem("Beyond The Mirror/Museu oficial/Validar mapa e percurso")]
    public static void Run() => Begin(false);
    static void Begin(bool photos)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        { Debug.LogWarning("Salve as cenas antes de validar o museu oficial."); return; }
        SessionState.SetBool(Key + "Photos", photos);
        foreach (string pref in new[] { "BM.StoryScene", "BM.ActOneComplete", "BM.HasSave" })
        {
            SessionState.SetBool(Key + pref + "exists", PlayerPrefs.HasKey(pref));
            if (pref == "BM.StoryScene") SessionState.SetString(Key + pref, PlayerPrefs.GetString(pref));
            else SessionState.SetInt(Key + pref, PlayerPrefs.GetInt(pref));
        }
        SessionState.SetBool(Key, true);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + (photos ? "/capture-validation.txt" : "/validation.txt"), "Museu oficial — " + DateTime.Now.ToString("s") + "\n");
        EditorApplication.EnterPlaymode();
    }
    static void Mode(PlayModeStateChange mode)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (mode == PlayModeStateChange.EnteredPlayMode) new GameObject("OfficialMuseumValidationRunner").AddComponent<OfficialMuseumValidationRunner>().PhotosOnly = SessionState.GetBool(Key + "Photos", false);
        if (mode != PlayModeStateChange.EnteredEditMode) return;
        foreach (string pref in new[] { "BM.StoryScene", "BM.ActOneComplete", "BM.HasSave" })
        {
            if (!SessionState.GetBool(Key + pref + "exists", false)) PlayerPrefs.DeleteKey(pref);
            else if (pref == "BM.StoryScene") PlayerPrefs.SetString(pref, SessionState.GetString(Key + pref, ""));
            else PlayerPrefs.SetInt(pref, SessionState.GetInt(Key + pref, 0));
        }
        PlayerPrefs.Save(); SessionState.SetBool(Key, false); SessionState.SetBool(Key + "Photos", false);
    }
}

public sealed class OfficialMuseumValidationRunner : MonoBehaviour
{
    public bool PhotosOnly;
    [Serializable] public class MapPoint { public string id; public Vector3 position; }
    [Serializable] public class MapRoute { public string id; public Vector3[] corners; }
    [Serializable] public class MapData { public string scene; public Vector3[] vertices; public int[] indices; public MapPoint[] points; public List<MapRoute> routes = new List<MapRoute>(); public List<MapRoute> patrols = new List<MapRoute>(); }
    bool failed;
    bool ranInBackground;
    float deadline;
    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        deadline = Time.realtimeSinceStartup + 240;
        ranInBackground = Application.runInBackground;
        Application.runInBackground = true;
        Application.logMessageReceived += Log;
    }
    void OnDestroy()
    {
        Application.logMessageReceived -= Log;
        Application.runInBackground = ranInBackground;
    }
    void Log(string message, string stack, LogType type) { if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) Check(false, message); }
    void Update() { if (Time.realtimeSinceStartup > deadline) { Check(false, "Timeout"); Finish(); } }
    void Check(bool value, string message)
    {
        failed |= !value;
        File.AppendAllText(OfficialMuseumValidation.Output + (PhotosOnly ? "/capture-validation.txt" : "/validation.txt"), (value ? "PASS: " : "FAIL: ") + message + "\n");
    }
    void Finish()
    {
        File.AppendAllText(OfficialMuseumValidation.Output + (PhotosOnly ? "/capture-validation.txt" : "/validation.txt"), failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        Time.timeScale = 1; EditorApplication.ExitPlaymode();
    }
    IEnumerator Start()
    {
        if (PhotosOnly)
        {
            yield return CaptureTour();
            File.WriteAllText(OfficialMuseumValidation.Output + "/photos.txt", "PASS: quatro vistas internas capturadas.\n");
            Finish();
            yield break;
        }
        StoryProgression.BeginNewGame();
        foreach (string scene in new[] { "A1_Museu_Turno", "A1_Museu_Infiltracao", "A1_Museu_Desfecho" })
        {
            SceneManager.LoadScene(scene);
            yield return new WaitForSecondsRealtime(3);
            var root = FindAnyObjectByType<OfficialMuseumLayout>();
            Check(root != null, "Official FBX loaded in " + scene);
            if (root == null) { Finish(); yield break; }
            Check(GameObject.Find("Piso_Geral") == null, "Old procedural museum absent");
            var player = FindAnyObjectByType<A1PlayerController>(); player.enabled = false;
            Camera.main.GetComponent<A1CameraController>().enabled = false;
            foreach (var watcher in FindObjectsByType<A1MuseumWatcher>(FindObjectsSortMode.None)) watcher.enabled = false;
            foreach (var camera in FindObjectsByType<A1SecurityCamera>(FindObjectsSortMode.None)) camera.enabled = false;
            var patrols = root.GetComponentsInChildren<MuseumGuardPatrol>()
                .Where(guard => guard.GetComponent<A1SmokingBreak>() == null).ToArray();
            var guardModel = Resources.Load<GameObject>("OfficialMuseum/Personagens/Guarda");
            var guardAvatar = guardModel != null ? guardModel.GetComponent<Animator>()?.avatar : null;
            Check(patrols.Length == (scene.EndsWith("Turno") ? 1 : scene.EndsWith("Infiltracao") ? 2 : 0),
                "Expected short patrol posts in " + scene);
            foreach (var guard in patrols)
            {
                ValidateMuseumActor(guard.gameObject, 17, guardAvatar);
                var route = guard.Route;
                float loopLength = Enumerable.Range(0, route.Length)
                    .Sum(i => Vector3.Distance(route[i], route[(i + 1) % route.Length]));
                Check(route.Length >= 2 && loopLength <= 2 * OfficialMuseumLayout.MaxPatrolLeg + .01f,
                    guard.name + " remains on a short navigation route (" + (loopLength * .5f).ToString("F2") + " m each way)");
            }
            if (scene.EndsWith("Turno"))
            {
                ValidateMuseumActor(root.GetComponentsInChildren<A1NarrativePoint>().Single(p => p.Id == "cleaner").gameObject, 12);
                var mateus = root.GetComponentsInChildren<A1NarrativePoint>().Single(p => p.Id == "colleague");
                var mateusAvatar = Resources.Load<GameObject>("OfficialMuseum/Personagens/Guarda2")?.GetComponent<Animator>()?.avatar;
                Check(mateusAvatar != null && mateusAvatar != guardAvatar, "Mateus has the Guarda2 avatar");
                ValidateMuseumActor(mateus.gameObject, 10, mateusAvatar);
                if (patrols.Length == 1 && patrols[0].Route.Length > 1)
                    yield return VerifyPatrolMotion(patrols[0]);
            }
            if (scene.EndsWith("Infiltracao"))
                Check(!root.GetComponentsInChildren<A1SmokingBreak>().Any(smoker => smoker.gameObject.activeInHierarchy),
                    "The smoking guard reaches the exit and leaves the patrol");
            foreach (var patrol in root.GetComponentsInChildren<MuseumGuardPatrol>()) patrol.enabled = false;
            // Isolate static route clearance from patrol timing. Their bodies would otherwise
            // stay frozen across the same narrow path; full patrol capsules are checked below.
            foreach (var patrol in root.GetComponentsInChildren<MuseumGuardPatrol>())
                foreach (var collider in patrol.GetComponentsInChildren<Collider>())
                    Physics.IgnoreCollision(player.GetComponent<CharacterController>(), collider, true);
            Physics.SyncTransforms();
            var doors = root.GetComponentsInChildren<MuseumDoor>();
            var serviceDoors = doors.Where(door => door.name == "Porta_Banheiro" || door.name == "Porta_Seguranca").ToArray();
            Check(serviceDoors.Length == 2, "One bathroom door and one security door are installed");
            if (root.ReformulatedModel != null)
                Check(doors.Length == 8, "The reformulated museum has six double doors and two service doors");
            var bathroom = root.transform.Find(A1MuseumServiceRooms.RootName + "/" + A1MuseumServiceRooms.BathroomName);
            var infill = bathroom?.Find("Parede_Vao_Banheiro");
            Vector3 hall = A1MuseumServiceRooms.BathroomPoint(new Vector3(-.64f, 1f, .60f));
            Vector3 inside = A1MuseumServiceRooms.BathroomPoint(new Vector3(-.64f, 1f, -.60f));
            Check(infill != null && Physics.Linecast(hall, inside, out var exteriorHit, ~0, QueryTriggerInteraction.Ignore) &&
                exteriorHit.transform.IsChildOf(infill) && Physics.Linecast(inside, hall, out var interiorHit, ~0, QueryTriggerInteraction.Ignore) &&
                interiorHit.transform.IsChildOf(infill), "Bathroom infill blocks passage and sight from both sides");
            var sign = bathroom?.Find("Placa_Sanitario");
            var signFace = sign?.Find("Arte")?.GetComponent<MeshRenderer>();
            Check(sign?.Find("Moldura")?.GetComponent<MeshRenderer>().sharedMaterial != null &&
                signFace?.sharedMaterial?.GetTexture("_BaseMap")?.name == "PlacaSanitario", "Bathroom sign has its frame and reference artwork");
            if (scene.EndsWith("Turno"))
            {
                CaptureBathroomEntrance();
                yield return ValidateDoorPassages(player.GetComponent<CharacterController>(), serviceDoors);
                if (root.ReformulatedModel != null)
                    yield return ValidateDoubleDoors(player.GetComponent<CharacterController>(), doors.Except(serviceDoors).ToArray());
                PlaceBody(player.GetComponent<CharacterController>(), OfficialMuseumLayout.Arrival);
                CaptureBathroomInterior();
            }
            else
            {
                foreach (var door in serviceDoors) door.GetComponent<A1Interactable>().Interact();
                yield return new WaitForSecondsRealtime(.8f);
                Physics.SyncTransforms();
            }
            if (scene.EndsWith("Infiltracao"))
            {
                Check(root.GetComponentsInChildren<A1SecurityCamera>().Length == 3, "Three authored camera locations have active surveillance");
                ValidateGalleryCollisions(root, player.GetComponent<CharacterController>());
                PlaceBody(player.GetComponent<CharacterController>(), OfficialMuseumLayout.InfiltrationArrival);
            }
            var nav = root.GetComponent<NavMeshSurface>();
            Check(nav != null && nav.navMeshData != null, "Runtime navigation is ready");
            var triangulation = NavMesh.CalculateTriangulation();
            var map = new MapData { scene = scene, vertices = triangulation.vertices, indices = triangulation.indices,
                points = root.GetComponentsInChildren<A1NarrativePoint>(true).Select(p => new MapPoint { id = p.Id, position = p.transform.position }).ToArray() };
            Check(NavMesh.SamplePosition(player.transform.position, out var source, 3, OfficialMuseumLayout.NavigationFilter), "Spawn on walkable floor " + player.transform.position);
            if (scene.EndsWith("Turno")) Capture("inicio_corredor3");
            ValidateActOneModel(root, scene.EndsWith("Desfecho"));
            var sequence = A1Sequence.Active;
            Check(sequence != null && !player.CanFight, "Ethan investigation and stealth rules");
            string[] ids = scene.EndsWith("Turno") ? new[] { "colleague", "hand_mirror", "cleaner" } : scene.EndsWith("Infiltracao") ? new[] { "security", "case", "necklace", "bathroom" } : new[] { "hide_necklace", A1MuseumEnding.LeaveId };
            Check(map.points.Select(p => p.id).OrderBy(id => id).SequenceEqual(ids.OrderBy(id => id)),
                "Only this phase's Act 1 interactions exist in " + scene);
            Check(root.GetComponentsInChildren<A1Interactable>(true).All(i => i.GetComponent<A1NarrativePoint>() != null || i.GetComponent<MuseumDoor>() != null),
                "Museum interactions are narrative points or doors");
            Vector3 last = source.position;
            foreach (string id in ids)
            {
                var point = FindObjectsByType<A1NarrativePoint>(FindObjectsSortMode.None).First(p => p.Id == id);
                Check(FindLanding(last, point, out Vector3 landing, out var path), "Connected route to " + id);
                map.routes.Add(new MapRoute { id = id, corners = path.corners });
                Check(WalkPath(player.GetComponent<CharacterController>(), path), "CharacterController walks complete route to " + id);
                File.AppendAllText(OfficialMuseumValidation.Output + "/validation.txt", "  target=" + point.transform.position + " landing=" + landing + " corners=" + string.Join("; ", path.corners.Select(c => c.ToString())) + "\n");
                last = landing;
                var body = player.GetComponent<CharacterController>(); body.enabled = false;
                player.transform.position = landing + Vector3.up * (body.height * .5f - body.center.y + .08f); body.enabled = true;
                Physics.SyncTransforms();
                Vector3 center = body.bounds.center;
                bool obstructed = Physics.OverlapCapsule(center + Vector3.up * (body.height * .5f - body.radius), center - Vector3.up * (body.height * .5f - body.radius), body.radius - .04f, ~0, QueryTriggerInteraction.Ignore).Any(c => c.transform != player.transform && !c.transform.IsChildOf(player.transform));
                Check(!obstructed, "Standing capsule fits at " + id);
                var target = point.GetComponent<Collider>().bounds.center;
                Camera.main.transform.SetPositionAndRotation(player.transform.position + new Vector3(-2, 2.5f, -4), Quaternion.LookRotation(target - (player.transform.position + new Vector3(-2, 2.5f, -4))));
                yield return new WaitForSecondsRealtime(.4f);
                if (sequence.CurrentId == id)
                    Check(player.GetComponent<A1PlayerInteraction>().CurrentInteractable == point.GetComponent<A1Interactable>(), "Real interaction unobstructed at " + id);
                if (id == "cleaner" || id == "case")
                    yield return ValidateProximityPrompt(body, id);
                FrameObjective(id, point);
                yield return new WaitForSecondsRealtime(.1f);
                if (id == "cleaner")
                    CaptureCleaner(player);
                else
                    Capture(id);
                // Evita a troca automática de cena; a saída do museu carrega o Ato 2 (aqui só a rota até ela é testada).
                if (id == "cleaner" || id == "bathroom" || id == A1MuseumEnding.LeaveId) continue;
                if (id == "case")
                    yield return ValidatePausedInteraction(player.GetComponent<A1PlayerInteraction>(), sequence);
                if (id == "case" || id == "necklace")
                {
                    yield return PressInteract();
                    Check(sequence.IsBusy && MuseumDialogueUI.IsOpen, "E opens the dialogue for " + id);
                }
                else
                    sequence.Activate(id);
                yield return new WaitForSecondsRealtime(.3f);
                var dialogue = FindAnyObjectByType<MuseumDialogueUI>();
                for (int i = 0; i < 50 && MuseumDialogueUI.IsOpen; i++) dialogue.Advance();
                yield return new WaitForSecondsRealtime(.4f);
                if (id == "security") Check(FindObjectsByType<A1SecurityCamera>(FindObjectsSortMode.None).All(c => !c.enabled), "Security console disables cameras");
                if (id == "necklace") Check(root.OriginalNecklace != null && !root.OriginalNecklace.gameObject.activeSelf && player.GetComponent<PlayerInventory>().Contains("Colar de Elisa"), "Original necklace picked up");
            }
            if (!scene.EndsWith("Desfecho"))
            {
                if (scene.EndsWith("Infiltracao")) CaptureSecurityOverview(root);
                foreach (var patrol in root.GetComponentsInChildren<MuseumGuardPatrol>())
                {
                    var route = patrol.Route;
                    map.patrols.Add(new MapRoute { id = patrol.name, corners = route });
                    var body = patrol.GetComponent<CapsuleCollider>();
                    for (int i = 0; i < route.Length; i++)
                    {
                        Vector3 a = route[i] + Vector3.up * .15f, b = route[(i + 1) % route.Length] + Vector3.up * .15f;
                        Vector3 delta = b - a;
                        var hits = Physics.CapsuleCastAll(a + Vector3.up * body.radius, a + Vector3.up * (body.height - body.radius),
                                body.radius, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore)
                            .Where(h => h.transform.GetComponentInParent<MuseumGuardPatrol>() == null && h.transform.GetComponentInParent<A1PlayerController>() == null).ToArray();
                        Check(hits.Length == 0, "Patrol clearance " + a + " -> " + b + (hits.Length > 0 ? " blocked by " + string.Join(",", hits.Select(h => h.transform.name)) : ""));
                    }
                }
            }
            File.WriteAllText(OfficialMuseumValidation.Output + "/" + scene + ".json", JsonUtility.ToJson(map));
        }
        Finish();
    }

    static IEnumerator PressInteract()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return new WaitForSecondsRealtime(.1f);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
    }

    IEnumerator ValidateProximityPrompt(CharacterController body, string id)
    {
        var objective = GameObject.Find("Marcador_Objetivo_Exclamacao")?.GetComponent<Canvas>();
        var hint = GameObject.Find("Marcador_Interacao_E");
        var label = hint != null ? hint.GetComponentInChildren<TMPro.TMP_Text>() : null;
        Check(objective != null && !objective.enabled && label != null && label.text == "[E]" &&
            Mathf.Approximately(label.fontSize, 42f) && hint.GetComponentInChildren<UnityEngine.UI.Image>() == null &&
            hint.GetComponent<Canvas>().renderMode == RenderMode.WorldSpace,
            "The larger [E] replaces the exclamation without a background at " + id);

        Vector3 near = body.transform.position;
        var interaction = body.GetComponent<A1PlayerInteraction>();
        var nearTarget = interaction.CurrentInteractable;
        PlaceBody(body, OfficialMuseumLayout.P(-10, 1.58f, -8.8f));
        yield return new WaitForSecondsRealtime(.15f);
        Check(objective != null && objective.enabled && interaction.CurrentInteractable != nearTarget,
            "Leaving the objective restores its exclamation at " + id);

        PlaceBody(body, near);
        yield return new WaitForSecondsRealtime(.15f);
        Check(objective != null && !objective.enabled && GameObject.Find("Marcador_Interacao_E") != null,
            "Returning to interaction range restores [E] at " + id);
    }

    IEnumerator ValidatePausedInteraction(A1PlayerInteraction interaction, A1Sequence sequence)
    {
        interaction.enabled = false;
        Check(!interaction.HasAvailableInteraction && GameObject.Find("Marcador_Interacao_E") == null,
            "Disabling interaction clears the visible prompt and selected target");
        interaction.enabled = true;
        yield return null;
        float previousTimeScale = Time.timeScale;
        try
        {
            Time.timeScale = 0;
            yield return PressInteract();
            Check(!interaction.HasAvailableInteraction && GameObject.Find("Marcador_Interacao_E") == null &&
                !sequence.IsBusy && !MuseumDialogueUI.IsOpen,
                "The paused game clears the prompt and ignores E even when a target was selected");
        }
        finally
        {
            Time.timeScale = previousTimeScale;
        }
        yield return null;
    }

    void ValidateGalleryCollisions(OfficialMuseumLayout root, CharacterController body)
    {
        var cases = root.GetComponentsInChildren<BoxCollider>().Where(c =>
            c.name.StartsWith("pasted__pasted__DisplayCase", StringComparison.Ordinal)).ToArray();
        Check(cases.Length == 9, "Nine display cases have solid colliders");
        var directions = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        foreach (var display in cases)
        {
            var bounds = display.GetComponent<MeshRenderer>().bounds;
            Check(display.enabled && !display.isTrigger && display.GetComponent<MeshCollider>() == null &&
                Vector3.Distance(display.bounds.size, bounds.size) < .03f &&
                Vector3.Distance(display.bounds.center, bounds.center) < .03f,
                display.name + " collider follows the whole case");

            bool baseAndGlass = true;
            foreach (var side in directions)
            {
                float radius = side.x == 0 ? bounds.extents.z : bounds.extents.x;
                foreach (float height in new[] { .65f, 1.75f })
                {
                    Vector3 center = new Vector3(bounds.center.x, height, bounds.center.z);
                    var ray = new Ray(center + side * (radius + .5f), -side);
                    baseAndGlass &= display.Raycast(ray, out _, .52f);
                }
            }
            Check(baseAndGlass, display.name + " blocks crossings at the base and the glass on all four sides");
        }

        var benches = root.GetComponentsInChildren<BoxCollider>().Where(c => c.name == "Bench4" || c.name == "Bench6").ToArray();
        Check(benches.Length == 2 && benches.All(c => c.enabled && !c.isTrigger), "Both gallery benches have solid colliders");

        var necklaceCase = cases.SingleOrDefault(c => c.name == "pasted__pasted__DisplayCase13");
        if (necklaceCase == null) return;
        var footprint = necklaceCase.bounds;
        var exhibit = root.OriginalNecklace.Find("ColarDeElisa_Oficial");
        var exhibitMeshes = exhibit != null ? exhibit.GetComponentsInChildren<MeshRenderer>() : Array.Empty<MeshRenderer>();
        float shelfClearance = exhibitMeshes.Length == 0 ? float.PositiveInfinity :
            exhibitMeshes.Min(mesh => mesh.bounds.min.y) - 1.3415f;
        Check(shelfClearance >= 0 && shelfClearance < .02f, "The displayed necklace sits on the shelf");
        Vector3 approach = new Vector3(footprint.max.x + 1f, OfficialMuseumLayout.InfiltrationArrival.y, footprint.center.z);
        PlaceBody(body, approach);
        CollisionFlags collisions = CollisionFlags.None;
        for (int i = 0; i < 25; i++)
            collisions |= body.Move(Vector3.left * .12f + Vector3.down * .02f);
        Check((collisions & CollisionFlags.Sides) != 0 && body.transform.position.x >= footprint.max.x + body.radius - body.skinWidth - .02f &&
            body.transform.position.x < approach.x - .2f, "Ethan's walking capsule stops at the necklace display case");
    }

    void ValidateMuseumActor(GameObject actor, int meshCount, Avatar expectedAvatar = null)
    {
        var animator = actor.transform.Find("Modelo")?.GetComponent<Animator>();
        Check(animator != null && animator.avatar != null && animator.avatar.isHuman && animator.avatar.isValid &&
            animator.runtimeAnimatorController != null && animator.GetComponentsInChildren<SkinnedMeshRenderer>().Length == meshCount,
            actor.name + " uses the supplied model with a valid Humanoid avatar and the game animations");
        if (expectedAvatar != null)
            Check(animator != null && animator.avatar == expectedAvatar &&
                animator.avatar != FindAnyObjectByType<A1PlayerController>().GetComponent<Animator>().avatar,
                actor.name + " uses its assigned security avatar, separate from Ethan");
        var meshes = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
        Check(meshes.SelectMany(mesh => mesh.sharedMaterials).Any(material => material != null && material.GetTexture("_BaseMap") != null) &&
            meshes.SelectMany(mesh => mesh.sharedMaterials).All(material => material != null &&
                material.shader.name == "Universal Render Pipeline/Lit"),
            actor.name + " uses the supplied textures in URP");
    }

    IEnumerator VerifyPatrolMotion(MuseumGuardPatrol guard)
    {
        var route = guard.Route;
        Vector3 axis = (route[1] - route[0]).normalized;
        float last = Vector3.Dot(guard.transform.position - route[0], axis);
        float forward = 0, backward = 0;
        bool bounded = true;
        var animator = guard.GetComponentInChildren<Animator>();
        bool walking = false;
        bool usesWalkBlend = true;
        float timeout = Time.realtimeSinceStartup + 13f;
        while (Time.realtimeSinceStartup < timeout && (forward < .4f || backward < .4f))
        {
            yield return null;
            float position = Vector3.Dot(guard.transform.position - route[0], axis);
            forward += Mathf.Max(0, position - last);
            backward += Mathf.Max(0, last - position);
            bounded &= Vector3.Distance(guard.transform.position, route[0]) < OfficialMuseumLayout.MaxPatrolLeg + .02f;
            last = position;
            usesWalkBlend &= animator == null || animator.GetFloat("Speed") <= .501f;
            if (walking || animator == null || animator.GetFloat("Speed") < .3f) continue;
            walking = true;
            var eye = guard.transform.position + guard.transform.forward * 2.6f + guard.transform.right * .28f + Vector3.up * 1.39f;
            var target = guard.transform.position + Vector3.up * .93f;
            Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            Capture("guarda-ronda");
        }
        Check(forward >= .4f && backward >= .4f && bounded && walking && usesWalkBlend,
            "The turn guard walks, reverses, and stays within the assigned patrol");
    }

    static void CaptureCleaner(A1PlayerController player)
    {
        var renderers = player.GetComponentsInChildren<Renderer>().Where(renderer => !renderer.forceRenderingOff).ToArray();
        foreach (var renderer in renderers) renderer.forceRenderingOff = true;
        try { Capture("cleaner"); }
        finally { foreach (var renderer in renderers) renderer.forceRenderingOff = false; }
    }

    void ValidateActOneModel(OfficialMuseumLayout root, bool necklaceCollected)
    {
        var reformulated = root.ReformulatedModel;
        var model = reformulated ?? root.transform.Find("Museu_Oficial_FBX/Part1");
        Check(model != null && model.parent.childCount == 1, "The active museum uses one Act 1 FBX");
        if (model == null) return;
        var exhibits = new[] {
            (root.FindReformulatedPiece("Espelho") ?? model.Find("Espelho"))?.Find("EspelhoDeMao_Oficial"),
            root.OriginalNecklace?.Find("ColarDeElisa_Oficial")
        };
        Check(exhibits.All(exhibit => exhibit != null), "Official mirror and necklace replacements are mounted");
        if (reformulated != null)
        {
            var imported = root.GetComponentsInChildren<MeshFilter>(true)
                .Where(filter => AssetDatabase.GetAssetPath(filter.sharedMesh) == ReformulatedMuseumPreparation.ModelPath).ToArray();
            Check(imported.Length >= 240 && imported.Any(filter => filter.GetComponent<MeshRenderer>().sharedMaterials.Any(
                material => material != null && material.GetTexture("_BaseMap")?.name.Contains("Pêssego") == true)),
                "Reformulated geometry and the supplied peach wall texture are active");
        }
        else
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Museum20261130/Part1.fbx");
            Check(MuseumDeliveryAssembly.AuthoredHierarchyMatches(source.transform, model,
                necklaceCollected ? root.OriginalNecklace : null, root.SecurityDoor, serviceOpenings: true,
                exhibitReplacements: exhibits.Where(exhibit => exhibit != null).ToArray()),
                "Museum retains the source geometry around the adapted service entrances");
        }
        var floor = root.SecurityRoom?.Find("Modelo_Recebido/Floor")?.GetComponent<Renderer>();
        // A sala pode ser ampliada (EnlargeSecurityRoom): continua quadrada e no mínimo com o tamanho original.
        Check(floor != null && Mathf.Abs(floor.bounds.size.x - floor.bounds.size.z) < .01f &&
            floor.bounds.size.x > OfficialMuseumLayout.SecurityRoomSide - .005f &&
            Mathf.Abs(floor.bounds.min.z - OfficialMuseumLayout.SecurityRoomEntrance.z) < .005f,
            "Security room is square and aligned to the corridor wall");
    }

    IEnumerator ValidateDoubleDoors(CharacterController body, MuseumDoor[] doors)
    {
        var openDoors = doors.Where(door => door.IsOpen).ToArray();
        foreach (var door in openDoors) door.Toggle();
        yield return new WaitForSecondsRealtime(.8f);
        Physics.SyncTransforms();
        foreach (var door in doors)
        {
            bool blocksBothLeaves = new[] { -.35f, .35f }.All(offset =>
            {
                Vector3 point = door.transform.TransformPoint(new Vector3(offset, 1.2f, 0f));
                Vector3 normal = door.transform.forward;
                return Physics.RaycastAll(point + normal * .55f, -normal, 1.1f, ~0, QueryTriggerInteraction.Ignore)
                    .Any(hit => door.OwnsObstruction(hit.transform));
            });
            Check(!door.IsOpen && blocksBothLeaves, door.name + " blocks both leaves when closed");
        }

        var locked = doors.FirstOrDefault(door => door.IsLocked);
        if (locked != null)
        {
            var camera = Camera.main.transform;
            Vector3 forward = locked.transform.forward;
            Vector3 center = locked.transform.position + Vector3.up * 1.5f;
            PlaceBody(body, center - forward * .92f);
            Vector3 eye = center - forward * 2.35f + locked.transform.right * .3f;
            camera.SetPositionAndRotation(eye, Quaternion.LookRotation(center - eye));
            yield return null;
            Check(body.GetComponent<A1PlayerInteraction>().CurrentInteractable == locked.GetComponent<A1Interactable>(),
                locked.name + " can be selected while locked");
            Check(GameObject.Find("Aviso_Porta_Trancada") == null, locked.name + " shows no notice before pressing E");
            yield return PressInteract();
            yield return null;
            var notice = GameObject.Find("Aviso_Porta_Trancada");
            Check(!locked.IsOpen && notice?.GetComponentInChildren<TMPro.TMP_Text>()?.text == "A porta está trancada." &&
                notice.GetComponentInChildren<UnityEngine.UI.Image>() == null && GameObject.Find("Marcador_Interacao_E") == null,
                locked.name + " stays closed and shows only the lock text");
            if (!Application.isBatchMode)
            {
                yield return new WaitForEndOfFrame();
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                if (image != null)
                {
                    File.WriteAllBytes(OfficialMuseumValidation.Output + "/porta-trancada.png", image.EncodeToPNG());
                    Destroy(image);
                }
            }
            yield return new WaitForSecondsRealtime(2.45f);
            Check(GameObject.Find("Aviso_Porta_Trancada") == null && GameObject.Find("Marcador_Interacao_E") != null,
                locked.name + " clears its notice and restores the prompt");
        }

        foreach (var door in openDoors) door.Toggle();
        yield return new WaitForSecondsRealtime(.8f);
        Check(openDoors.All(door => door.IsOpen), "Passage doors open again after the collision checks");
    }

    IEnumerator ValidateDoorPassages(CharacterController body, MuseumDoor[] doors)
    {
        Check(Mathf.Approximately(body.height, 1.80f) && Mathf.Approximately(body.radius, .30f), "Museum player has the new standing proportions");
        foreach (var door in doors)
        {
            Vector3 inward = door.name == "Porta_Seguranca" ? door.transform.forward : -door.transform.forward;
            Vector3 entrance = door.transform.position;
            Vector3 approach = new Vector3(entrance.x, OfficialMuseumLayout.Arrival.y, entrance.z) - inward * .85f;
            PlaceBody(body, approach);
            body.Move(inward * 1.65f);
            Check(Vector3.Dot(body.transform.position - entrance, inward) < 0, door.name + " stops a standing player while closed");

            PlaceBody(body, approach);
            yield return null;
            Check(body.GetComponent<A1PlayerInteraction>().CurrentInteractable == door.GetComponent<A1Interactable>(), door.name + " can be selected from the corridor");
            yield return ValidateDoorPrompt(door, -inward);
            door.GetComponent<A1Interactable>().Interact();
            yield return new WaitForSecondsRealtime(.8f);
            Physics.SyncTransforms();
            body.Move(inward * 1.65f);
            Check(door.IsOpen && Vector3.Dot(body.transform.position - entrance, inward) > .6f, door.name + " admits a standing player after interaction");
            yield return ValidateDoorPrompt(door, inward);
            body.Move(-inward * 1.65f);
            Check(Vector3.Dot(body.transform.position - entrance, inward) < -.6f, door.name + " admits exit from the room");
        }
    }

    IEnumerator ValidateDoorPrompt(MuseumDoor door, Vector3 viewerSide)
    {
        var camera = Camera.main.transform;
        var position = camera.position;
        var rotation = camera.rotation;
        Vector3 center = door.transform.position + Vector3.up * 1.5f;
        Vector3 eye = center + viewerSide * 2f + door.transform.right * .65f;
        camera.SetPositionAndRotation(eye, Quaternion.LookRotation(center - eye));
        yield return null;
        yield return null;

        var prompt = GameObject.Find("Marcador_Interacao_E");
        Check(prompt != null && Vector3.Dot(prompt.transform.position - center, viewerSide) > .25f &&
            (!Physics.Linecast(eye, prompt.transform.position, out var hit, ~0, QueryTriggerInteraction.Ignore) || !door.OwnsObstruction(hit.transform)),
            door.name + (door.IsOpen ? " shows its prompt clear of the open door from inside" : " shows its prompt in front of the closed door"));
        if (door.name == "Porta_Banheiro" && !door.IsOpen)
            Capture("bathroom-interaction");

        camera.SetPositionAndRotation(position, rotation);
    }

    static void PlaceBody(CharacterController body, Vector3 position)
    {
        body.enabled = false;
        body.transform.position = position;
        body.enabled = true;
        Physics.SyncTransforms();
    }

    static void CaptureBathroomEntrance()
    {
        var camera = Camera.main;
        var pose = camera.transform;
        var position = pose.position;
        var rotation = pose.rotation;
        var fieldOfView = camera.fieldOfView;
        var eye = A1MuseumServiceRooms.BathroomPoint(new Vector3(.2f, 1.6f, 2.65f));
        var target = A1MuseumServiceRooms.BathroomPoint(new Vector3(.2f, 1.5f, 0));
        pose.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        camera.fieldOfView = 66f;
        Capture("bathroom-entrance");
        camera.fieldOfView = fieldOfView;
        pose.SetPositionAndRotation(position, rotation);
    }

    static void CaptureBathroomInterior()
    {
        var eye = A1MuseumServiceRooms.BathroomPoint(new Vector3(1.15f, 1.57f, -.62f));
        var target = A1MuseumServiceRooms.BathroomMirror + Vector3.down * .47f;
        Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        Capture("bathroom-interior");
    }

    IEnumerator CaptureTour()
    {
        foreach (string scene in new[] { "A1_Museu_Turno", "A1_Museu_Infiltracao", "A1_Museu_Desfecho" })
        {
            SceneManager.LoadScene(scene); yield return new WaitForSecondsRealtime(3);
            var player = FindAnyObjectByType<A1PlayerController>(); player.enabled = false;
            Camera.main.GetComponent<A1CameraController>().enabled = false;
            foreach (var p in FindObjectsByType<MuseumGuardPatrol>()) p.enabled = false;
            foreach (var w in FindObjectsByType<A1MuseumWatcher>()) w.enabled = false;
            foreach (var c in FindObjectsByType<A1SecurityCamera>()) c.enabled = false;
            string[] ids = scene.EndsWith("Turno") ? new[] { "cleaner" } : scene.EndsWith("Infiltracao") ? new[] { "security", "bathroom" } : new[] { "hide_necklace" };
            foreach (string id in ids)
            {
                Vector3 position = id == "cleaner" ? OfficialMuseumLayout.P(-4.6f, 2.4f, -8) : id == "security" ? SecurityView :
                    A1MuseumServiceRooms.BathroomPoint(new Vector3(1.35f, 1.80f, -1.46f));
                var point = FindObjectsByType<A1NarrativePoint>().First(p => p.Id == id);
                var body = player.GetComponent<CharacterController>(); body.enabled = false;
                player.transform.position = id == "bathroom" ? OfficialMuseumLayout.BathroomArrival : OfficialMuseumLayout.Arrival;
                player.transform.rotation = Quaternion.Euler(0, 90, 0); body.enabled = true;
                Vector3 target = point.transform.position + (id == "cleaner" ? Vector3.up * 1.3f : Vector3.zero);
                if (id == "bathroom") target = GameObject.Find("Espelho_Banheiro").transform.position;
                ObjectiveMarker.ShowFor(point.gameObject);
                Camera.main.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
                yield return new WaitForSecondsRealtime(.4f);
                Capture(id);
            }
        }
    }

    static Vector3 SecurityView => OfficialMuseumLayout.SecurityRoomEntrance + new Vector3(.8f, 1.95f, .65f);

    static void CaptureSecurityOverview(OfficialMuseumLayout root)
    {
        var camera = Camera.main;
        var roomRoof = root.SecurityRoom.Find("Modelo_Recebido/Ceiling").GetComponent<Renderer>();
        var corridorRoof = (root.FindReformulatedPiece("pCube15.003") ?? root.transform.Find("Museu_Oficial_FBX/Part1/pCube15")).GetComponent<Renderer>();
        Vector3 position = camera.transform.position;
        Quaternion rotation = camera.transform.rotation;
        float size = camera.orthographicSize;
        bool roomRoofVisible = roomRoof.enabled, corridorRoofVisible = corridorRoof.enabled;
        try
        {
            roomRoof.enabled = corridorRoof.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 3.8f;
            camera.transform.SetPositionAndRotation(OfficialMuseumLayout.SecurityRoomEntrance + new Vector3(0, 12, .25f),
                Quaternion.LookRotation(Vector3.down, Vector3.back));
            Capture("security-overview");
        }
        finally
        {
            roomRoof.enabled = roomRoofVisible;
            corridorRoof.enabled = corridorRoofVisible;
            camera.orthographic = false;
            camera.orthographicSize = size;
            camera.transform.SetPositionAndRotation(position, rotation);
        }
    }

    static void FrameObjective(string id, A1NarrativePoint point)
    {
        Vector3 eye;
        switch (id)
        {
            case "hand_mirror": eye = OfficialMuseumLayout.P(3.4f, 1.75f, -7.1f); break;
            case "cleaner": eye = point.transform.position + new Vector3(2.5f, 1.43f, -.32f); break;
            case "case": case "necklace": eye = OfficialMuseumLayout.P(-14, 2.3f, 8.6f); break;
            case "security": eye = SecurityView; break;
            case "bathroom": case "hide_necklace": eye = A1MuseumServiceRooms.BathroomPoint(new Vector3(1.35f, 1.78f, -1.46f)); break;
            default: return;
        }
        var target = point.GetComponent<Collider>().bounds.center;
        Camera.main.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
    }

    static bool WalkPath(CharacterController body, NavMeshPath path)
    {
        if (path.status != NavMeshPathStatus.PathComplete || path.corners.Length == 0) return false;
        foreach (var corner in path.corners)
        {
            Vector3 destination = corner + Vector3.up * (body.height * .5f - body.center.y + .08f);
            for (int step = 0; step < 1500; step++)
            {
                Vector3 direction = destination - body.transform.position; direction.y = 0;
                if (direction.magnitude < .16f) break;
                Vector3 before = body.transform.position;
                body.Move(Vector3.ClampMagnitude(direction, .12f) + Vector3.down * .04f);
                if (Vector3.ProjectOnPlane(body.transform.position - before, Vector3.up).magnitude < .001f)
                {
                    var center = body.bounds.center;
                    float half = body.height * .5f - body.radius;
                    var nearby = Physics.OverlapCapsule(center + Vector3.up * half, center - Vector3.up * half,
                        body.radius + .15f, ~0, QueryTriggerInteraction.Ignore).Where(c => c != body && !c.transform.IsChildOf(body.transform));
                    File.AppendAllText(OfficialMuseumValidation.Output + "/validation.txt", "  Walk blocked at " + before + " toward " + corner +
                        " by " + string.Join(", ", nearby.Select(c => c.name + " bounds=" + c.bounds)) + "\n");
                    return false;
                }
            }
            Vector3 remaining = destination - body.transform.position; remaining.y = 0;
            if (remaining.magnitude > .3f) return false;
        }
        return true;
    }

    bool FindLanding(Vector3 from, A1NarrativePoint point, out Vector3 landing, out NavMeshPath path)
    {
        path = new NavMeshPath(); landing = point.transform.position;
        if (!NavMesh.SamplePosition(from, out var source, 3, OfficialMuseumLayout.NavigationFilter)) return false;
        Vector3 target = point.GetComponent<Collider>().bounds.center;
        for (float r = .8f; r <= 2.4f; r += .4f)
            for (int i = 0; i < 16; i++)
            {
                Vector3 p = new Vector3(target.x + Mathf.Cos(i * Mathf.PI / 8) * r, .1f, target.z + Mathf.Sin(i * Mathf.PI / 8) * r);
                if (!NavMesh.SamplePosition(p, out var dest, .3f, OfficialMuseumLayout.NavigationFilter)) continue;
                if (Physics.Linecast(dest.position + Vector3.up * 1.5f, target, out var block, ~0, QueryTriggerInteraction.Ignore) && block.transform != point.transform) continue;
                if (NavMesh.CalculatePath(source.position, dest.position, OfficialMuseumLayout.NavigationFilter, path) && path.status == NavMeshPathStatus.PathComplete) { landing = dest.position; return true; }
            }
        return false;
    }
    static void Capture(string label)
    {
        var camera = Camera.main;
        var rt = new RenderTexture(1280, 720, 24);
        camera.targetTexture = rt; camera.Render();
        var previous = RenderTexture.active; RenderTexture.active = rt;
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
        File.WriteAllBytes(OfficialMuseumValidation.Output + "/" + label + ".png", image.EncodeToPNG());
        camera.targetTexture = null; RenderTexture.active = previous; rt.Release(); Destroy(rt); Destroy(image);
    }
}
#endif
