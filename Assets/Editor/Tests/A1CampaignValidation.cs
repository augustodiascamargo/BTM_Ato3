#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class A1CampaignValidation
{
    private const string Key = "BTM.A1Validation";
    public const string Output = "Logs/ActOneReview";
    public static bool Failed;
    static A1CampaignValidation()
    {
        EditorApplication.playModeStateChanged += OnMode;
    }

    [MenuItem("Beyond The Mirror/Validar campanha do Ato 1 #F9")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        {
            Debug.LogWarning("Salve as cenas antes da validação do Ato 1.");
            return;
        }

        foreach (string pref in new[]
        {
            "BM.StoryScene",
            "BM.ActOneComplete",
            "BM.HasSave"
        }

        )
        {
            SessionState.SetBool(Key + pref + "exists", PlayerPrefs.HasKey(pref));
            if (pref == "BM.StoryScene")
                SessionState.SetString(Key + pref, PlayerPrefs.GetString(pref));
            else
                SessionState.SetInt(Key + pref, PlayerPrefs.GetInt(pref));
        }

        SessionState.SetBool(Key, true);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/report.txt", "Ato 1 — " + DateTime.Now.ToString("s") + "\n");
        if (!Application.isBatchMode)
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
        EditorApplication.EnterPlaymode();
    }

    private static void OnMode(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false))
            return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            Failed = false;
            new GameObject("A1ValidationRunner").AddComponent<A1CampaignValidationRunner>();
        }

        if (state == PlayModeStateChange.EnteredEditMode)
        {
            foreach (string pref in new[]
            {
                "BM.StoryScene",
                "BM.ActOneComplete",
                "BM.HasSave"
            }

            )
            {
                if (!SessionState.GetBool(Key + pref + "exists", false))
                    PlayerPrefs.DeleteKey(pref);
                else if (pref == "BM.StoryScene")
                    PlayerPrefs.SetString(pref, SessionState.GetString(Key + pref, ""));
                else
                    PlayerPrefs.SetInt(pref, SessionState.GetInt(Key + pref, 0));
            }

            PlayerPrefs.Save();
            SessionState.SetBool(Key, false);
        }
    }

    public static void Check(bool condition, string text)
    {
        if (!condition)
            Failed = true;
        File.AppendAllText(Output + "/report.txt", (condition ? "PASS: " : "FAIL: ") + text + "\n");
    }

    public static void End()
    {
        File.AppendAllText(Output + "/report.txt", Failed ? "RESULT: FAIL\n" : "RESULT: PASS\n");
        Time.timeScale = 1;
        EditorApplication.ExitPlaymode();
    }
}

public class A1CampaignValidationRunner : MonoBehaviour
{
    private float deadline;
    private bool ending;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        // Folga para PCs/Editor mais lentos: o sonho e a apresentação de combate avançam pelo tempo de jogo.
        deadline = Time.realtimeSinceStartup + 480;
        Application.logMessageReceived += OnLog;
    }

    private void OnDestroy() => Application.logMessageReceived -= OnLog;

    private static IEnumerator ValidateLocalPatrols(int expected)
    {
        var patrols = FindObjectsByType<NpcPatrol>().Where(patrol => patrol is not MuseumGuardPatrol).ToArray();
        A1CampaignValidation.Check(patrols.Length == expected, "All assigned local NPC patrols are present");
        var origins = patrols.Select(patrol => patrol.transform.position).ToArray();
        var maximumTravel = new float[patrols.Length];
        float until = Time.time + 4.2f;
        while (Time.time < until)
        {
            for (int i = 0; i < patrols.Length; i++)
                maximumTravel[i] = Mathf.Max(maximumTravel[i], Vector3.Distance(origins[i], patrols[i].transform.position));
            yield return null;
        }

        for (int i = 0; i < patrols.Length; i++)
        {
            var route = patrols[i].Route;
            A1CampaignValidation.Check(route.Length == 2 && Vector3.Distance(route[0], route[1]) <= 1.85f &&
                maximumTravel[i] >= .30f && maximumTravel[i] <= 1.85f, patrols[i].name + " walks within its local post");
        }
    }

    private IEnumerator Capture(string fileName)
    {
        if (Application.isBatchMode)
            yield break;

        yield return new WaitForEndOfFrame();
        Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
        if (image == null)
        {
            A1CampaignValidation.Check(false, "Could not capture " + fileName);
            yield break;
        }

        try
        {
            File.WriteAllBytes(Path.Combine(A1CampaignValidation.Output, fileName), image.EncodeToPNG());
        }
        finally
        {
            Destroy(image);
        }
    }

    private static IEnumerator ValidateFactoryDoors(CharacterController body)
    {
        A1CampaignValidation.Check(GameObject.FindGameObjectsWithTag("Throwable").Length == 0,
            "The factory has no throwable objects");
        var textile = GameObject.Find("Porta_Sala_Tecido")?.GetComponent<MuseumDoor>();
        var spinning = GameObject.Find("Porta_Sala_Linha")?.GetComponent<MuseumDoor>();
        A1CampaignValidation.Check(textile != null && spinning != null, "Both factory doors are present");
        if (textile == null || spinning == null) yield break;

        var doors = new[] { textile, spinning };
        Vector3 original = body.transform.position;
        Vector3 HallApproach(MuseumDoor door) =>
            new Vector3(door.transform.position.x, original.y, door.transform.position.z - 1.25f);

        var layout = GameObject.Find("Fabrica_Textil_Oficial");
        var machines = layout.GetComponentsInChildren<Renderer>().Where(renderer =>
            renderer.name.StartsWith("Block_pasted__Loom") || renderer.name.StartsWith("Block_pTorus")).ToArray();
        A1CampaignValidation.Check(machines.Count(machine => machine.name.StartsWith("Block_pasted__Loom")) == 6 &&
            machines.Count(machine => machine.name.StartsWith("Block_pTorus")) == 6,
            "The factory has six looms and six spinning machines");

        foreach (var door in doors)
        {
            foreach (Transform hinge in door.transform)
            {
                if (hinge.name != "Dobradica") continue;
                Bounds leaf = hinge.GetComponentInChildren<Renderer>().bounds;
                Vector3 pivot = hinge.position;
                float reachX = Mathf.Max(Mathf.Abs(leaf.min.x - pivot.x), Mathf.Abs(leaf.max.x - pivot.x));
                float reachZ = Mathf.Max(Mathf.Abs(leaf.min.z - pivot.z), Mathf.Abs(leaf.max.z - pivot.z));
                float reach = Mathf.Sqrt(reachX * reachX + reachZ * reachZ);
                var sweep = new Bounds();
                sweep.SetMinMax(new Vector3(pivot.x - reach, leaf.min.y, pivot.z - reachZ),
                    new Vector3(pivot.x + reach, leaf.max.y, pivot.z + reach));
                A1CampaignValidation.Check(machines.All(machine => !sweep.Intersects(machine.bounds)),
                    door.name + " has clearance from the machines throughout its inward swing");
            }
            PlaceFactoryProbe(body, HallApproach(door));
            body.Move(Vector3.forward * 2.5f);
            A1CampaignValidation.Check(!door.IsOpen && body.transform.position.z < door.transform.position.z,
                door.name + " blocks passage while closed");
        }

        float leftEdge = spinning.GetComponent<BoxCollider>().bounds.max.x;
        float rightEdge = textile.GetComponent<BoxCollider>().bounds.min.x;
        var between = new Vector3((leftEdge + rightEdge) * .5f, original.y,
            Mathf.Min(textile.transform.position.z, spinning.transform.position.z) - 1.02f);
        var lineGuard = GameObject.Find("Guarda_Sala_Linha");
        var linePatrol = lineGuard != null ? lineGuard.GetComponent<NpcPatrol>() : null;
        var lineBody = lineGuard != null ? lineGuard.GetComponent<CapsuleCollider>() : null;
        A1CampaignValidation.Check(linePatrol != null && linePatrol.enabled &&
            lineBody != null && lineBody.enabled && !lineBody.isTrigger,
            "Line guard is patrolling with collision enabled during the doorway test");
        if (linePatrol != null && lineBody != null)
        {
            float aisleEdge = between.z - body.bounds.extents.z - lineBody.radius;
            A1CampaignValidation.Check(linePatrol.Route.Length == 2 && linePatrol.Route.All(point => point.z < aisleEdge),
                "The full line guard patrol stays clear of the aisle between doors");
        }
        PlaceFactoryProbe(body, between);
        foreach (var door in doors) door.GetComponent<A1Interactable>().Interact();
        yield return new WaitForSecondsRealtime(.42f);
        body.Move(Vector3.right * 1.4f);
        A1CampaignValidation.Check(body.transform.position.x > between.x + 1.2f,
            "Elisa can move right from between the two factory doors while both open");

        yield return new WaitForSecondsRealtime(.5f);
        PlaceFactoryProbe(body, between);
        body.Move(Vector3.left * 1.4f);
        A1CampaignValidation.Check(body.transform.position.x < between.x - 1.2f,
            "Elisa can move left from between the two open factory doors");
        foreach (var door in doors)
        {
            PlaceFactoryProbe(body, HallApproach(door));
            body.Move(Vector3.forward * 2.5f);
            A1CampaignValidation.Check(door.IsOpen && body.transform.position.z > door.transform.position.z + .75f,
                door.name + " admits Elisa while both doors are open");
        }

        PlaceFactoryProbe(body, original);
        var setOpen = typeof(MuseumDoor).GetMethod("SetImmediateOpen",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        foreach (var door in doors) setOpen.Invoke(door, new object[] { false });
        Physics.SyncTransforms();
        yield return new WaitForSecondsRealtime(.2f);
    }

    private static void PlaceFactoryProbe(CharacterController body, Vector3 position)
    {
        body.enabled = false;
        body.transform.position = position;
        body.enabled = true;
        Physics.SyncTransforms();
    }

    private void OnLog(string message, string stack, LogType type)
    {
        if (Application.isBatchMode && type == LogType.Exception &&
            stack.Contains("UnityEditor.Search.SearchDatabase") && stack.Contains("UnityEditor.Search.SearchInit.IndexationOnStartup"))
            return;
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            A1CampaignValidation.Check(false, message + "\n" + stack);
    }

    private void Update()
    {
        if (!ending && Time.realtimeSinceStartup > deadline)
        {
            ending = true;
            A1CampaignValidation.Check(false, "Timeout");
            A1CampaignValidation.End();
        }
    }

    private IEnumerator Start()
    {
        StoryProgression.BeginNewGame();
        A1CampaignValidation.Check(
            !StoryProgression.ActOneComplete && StoryProgression.GetContinueScene() == "A1_Sonho_Ethan",
            "New game resets completion and starts at dream");
        SceneManager.LoadScene("A1_Sonho_Ethan");
        // As páginas do sonho contam no máximo 0,075 s por quadro: com o Editor lento o espelho demora mais.
        // Depois de 12 s o validador passa as páginas (como o Espaço do jogador) até chegar ao espelho.
        float dreamStart = Time.realtimeSinceStartup;
        float mirrorDeadline = dreamStart + 60f, nextAdvance = dreamStart + 12f;
        while (GameObject.Find("Espelho_na_Mao") == null && Time.realtimeSinceStartup < mirrorDeadline)
        {
            if (Time.realtimeSinceStartup >= nextAdvance)
            {
                FindAnyObjectByType<OpeningDreamCutscene>()?.Advance();
                nextAdvance = Time.realtimeSinceStartup + .6f;
            }
            yield return null;
        }
        var dreamMirror = GameObject.Find("Espelho_na_Mao");
        var reflection = dreamMirror != null ? dreamMirror.transform.Find("Reflexo_Elisa") : null;
        var reflectionImage = reflection != null ? reflection.GetComponent<UnityEngine.UI.Image>() : null;
        string reflectionSprite = reflectionImage != null && reflectionImage.sprite != null ? reflectionImage.sprite.name : "nenhum";
        A1CampaignValidation.Check(reflectionSprite == "MirrorElisa",
            "Dream uses the official mirror and Elisa reflection" + (reflectionSprite == "MirrorElisa" ? "" :
                " [cena " + SceneManager.GetActiveScene().name +
                ", cutscene " + (FindAnyObjectByType<OpeningDreamCutscene>() != null) +
                ", transição " + (FindAnyObjectByType<A1SceneTransitionController>() != null) +
                ", espelho " + (dreamMirror != null) + ", reflexo " + (reflection != null) + ", sprite " + reflectionSprite +
                ", " + (Time.realtimeSinceStartup - dreamStart).ToString("0.0") + " s]"));
        yield return Capture("01_Sonho.png");
        yield return new WaitForSecondsRealtime(.3f);
        FindAnyObjectByType<OpeningDreamCutscene>().Skip();
        yield return new WaitForSecondsRealtime(5);
        string[] scenes =
        {
            "A1_Museu_Turno",
            "A1_Museu_Infiltracao",
            "A1_Fabrica_Turno",
            "A1_Museu_Desfecho"
        };
        string[][] ids =
        {
            new[]
            {
                "colleague",
                "hand_mirror",
                "cleaner"
            },
            new[]
            {
                "security",
                "case",
                "necklace",
                "bathroom"
            },
            new[]
            {
                "clock",
                "textile",
                "foreman",
                "line_entry",
                "worker",
                "metalworkers",
                "sabotage",
                "combat",
                "aftermath",
                "george",
                "factory_mirror"
            },
            new[]
            {
                "hide_necklace"
            }
        };
        for (int sceneIndex = 0; sceneIndex < scenes.Length; sceneIndex++)
        {
            A1CampaignValidation.Check(SceneManager.GetActiveScene().name == scenes[sceneIndex], "Transition to " + scenes[sceneIndex]);
            if (A1Sequence.Active == null)
            {
                A1CampaignValidation.Check(false, "Sequence missing");
                A1CampaignValidation.End();
                yield break;
            }

            var player = FindAnyObjectByType<A1PlayerController>();
            player.enabled = false;
            var camera = Camera.main;
            var orbit = camera.GetComponent<A1CameraController>();
            if (orbit != null)
                orbit.enabled = false;
            foreach (var watcher in FindObjectsByType<A1MuseumWatcher>())
                watcher.enabled = false;
            foreach (var security in FindObjectsByType<A1SecurityCamera>())
                security.enabled = false;
            if (sceneIndex == 0 || sceneIndex == 2)
                yield return ValidateLocalPatrols(sceneIndex == 0 ? 2 : 10);
            if (sceneIndex == 2)
                yield return ValidateFactoryDoors(player.GetComponent<CharacterController>());
            foreach (var patrol in FindObjectsByType<NpcPatrol>())
                patrol.enabled = false;
            A1CampaignValidation.Check(FindAnyObjectByType<A1GameFlowManager>() == null, "Prototype quest absent in " + scenes[sceneIndex]);
            A1CampaignValidation.Check(player.CanFight == (sceneIndex == 2), "Body mechanics for " + scenes[sceneIndex]);
            A1CampaignValidation.Check(
                (player.GetComponent<EthanStealthMeter>() != null) == (sceneIndex != 2),
                "Stealth HUD belongs only to Ethan in " + scenes[sceneIndex]);
            A1CampaignValidation.Check(
                player.GetComponent<A1PlayerHealth>().Hud.gameObject.activeInHierarchy,
                "Health HUD is visible for both characters in " + scenes[sceneIndex]);
            NavMeshSurface nav = FindObjectsByType<NavMeshSurface>().FirstOrDefault(n => n.navMeshData != null);
            if (sceneIndex != 2)
            {
                nav = GameObject.Find("Arquitetura_Museu_Presente").GetComponent<NavMeshSurface>();
            }

            Vector3 last = player.transform.position;
            foreach (string id in ids[sceneIndex])
            {
                var sequence = A1Sequence.Active;
                A1CampaignValidation.Check(sequence.CurrentId == id, "Ordered beat " + id);
                sequence.Activate("not_the_current_objective");
                A1CampaignValidation.Check(!sequence.IsBusy, "Out-of-order interaction rejected at " + id);
                if (id == "combat")
                {
                    var guards = FindObjectsByType<A1EnemyHealth>().Where(g => g.name.StartsWith("Guarda_Combate_")).ToArray();
                    A1CampaignValidation.Check(guards.Length == 2, "Exactly two combat guards");
                    if (guards.Length != 2)
                    {
                        A1CampaignValidation.End();
                        yield break;
                    }
                    // Jogo completo: antes do aviso de preparação roda a apresentação de combate do Ato 3
                    // (câmera passa pelos guardas e pelo herói, tempo parado). Espera ela terminar.
                    float introDeadline = Time.realtimeSinceStartup + 3f;
                    while (FindAnyObjectByType<Act3CombatIntro>() == null && GameObject.Find("Aviso_Combate_Fabrica") == null &&
                           Time.realtimeSinceStartup < introDeadline)
                        yield return null;
                    A1CampaignValidation.Check(FindAnyObjectByType<Act3CombatIntro>() != null, "Combat presentation introduces the factory guards");
                    if (FindAnyObjectByType<Act3CombatIntro>() != null)
                        yield return Capture("Apresentacao_Combate_Fabrica.png");
                    introDeadline = Time.realtimeSinceStartup + 15f;
                    while (FindAnyObjectByType<Act3CombatIntro>() != null && Time.realtimeSinceStartup < introDeadline)
                        yield return null;
                    A1CampaignValidation.Check(FindAnyObjectByType<Act3CombatIntro>() == null && Time.timeScale > 0f,
                        "Combat presentation ends and gives time back to the fight");
                    introDeadline = Time.realtimeSinceStartup + 1f;
                    while (GameObject.Find("Aviso_Combate_Fabrica") == null && Time.realtimeSinceStartup < introDeadline)
                        yield return null;
                    var warning = GameObject.Find("Aviso_Combate_Fabrica");
                    A1CampaignValidation.Check(warning != null && guards.All(g => !g.GetComponent<A1EnemyAI>().enabled),
                        "Combat warning appears before either guard activates");
                    var hp = guards[0].CurrentHealth;
                    guards[0].TakeDamage(1000);
                    A1CampaignValidation.Check(guards[0].CurrentHealth == hp, "Guard immunity lasts through combat preparation");
                    yield return Capture("Aviso_Combate_Fabrica.png");
                    float preparationDeadline = Time.realtimeSinceStartup + 10f;
                    while (guards.Any(g => !g.GetComponent<A1EnemyAI>().enabled) && Time.realtimeSinceStartup < preparationDeadline)
                        yield return null;
                    A1CampaignValidation.Check(GameObject.Find("Aviso_Combate_Fabrica") == null && guards.All(g => g.GetComponent<A1EnemyAI>().enabled),
                        "Both guards activate after the warning clears");
                    A1CampaignValidation.Check(guards.All(g => g.GetComponent<NavMeshAgent>().isOnNavMesh), "Guards placed on factory navigation");
                    yield return new WaitForSecondsRealtime(.4f);
                    A1CampaignValidation.Check(sequence.CurrentId == "combat", "Combat cannot advance while guards live");
                    guards[0].TakeDamage(1000);
                    yield return new WaitForSecondsRealtime(.3f);
                    A1CampaignValidation.Check(sequence.CurrentId == "combat", "One defeated guard does not finish combat");
                    guards[1].TakeDamage(1000);
                    yield return new WaitForSecondsRealtime(1);
                    continue;
                }

                if (sceneIndex == 2 && (id == "textile" || id == "worker"))
                {
                    string doorName = id == "textile" ? "Porta_Sala_Tecido" : "Porta_Sala_Linha";
                    var door = GameObject.Find(doorName)?.GetComponent<MuseumDoor>();
                    A1CampaignValidation.Check(door != null && !door.IsOpen, "Factory door awaits interaction at " + id);
                    if (door != null)
                    {
                        door.GetComponent<A1Interactable>().Interact();
                        yield return new WaitForSecondsRealtime(.9f);
                        A1CampaignValidation.Check(door.IsOpen, "Factory door opens before " + id);
                    }
                }

                var point = FindObjectsByType<A1NarrativePoint>().FirstOrDefault(p => p.Id == id);
                A1CampaignValidation.Check(point != null && point.IsAvailable, "Available interaction " + id);
                if (point == null)
                {
                    A1CampaignValidation.End();
                    yield break;
                }

                Vector3 landing = ReachablePoint(last, point.transform.position, out bool reachable);
                A1CampaignValidation.Check(reachable, "Walkable route to " + id);
                last = landing;
                var body = player.GetComponent<CharacterController>();
                body.enabled = false;
                player.transform.position = landing + Vector3.up * (body.height * .5f - body.center.y + .08f);
                body.enabled = true;
                Vector3 target = point.GetComponent<Collider>().bounds.center;
                camera.transform.SetPositionAndRotation(target + new Vector3(-3, 2.4f, -5), Quaternion.LookRotation(new Vector3(3, -2.4f, 5)));
                if (id == "clock")
                {
                    var guard = FindObjectsByType<A1EnemyHealth>().First();
                    float hp = guard.CurrentHealth;
                    guard.TakeDamage(1000);
                    A1CampaignValidation.Check(guard.CurrentHealth == hp, "Combat guards protected before scripted encounter");
                }

                if (id == "security")
                {
                    yield return ValidateStealthSensor(player, true);
                    player = FindAnyObjectByType<A1PlayerController>();
                    player.enabled = false;
                    foreach (var watcher in FindObjectsByType<A1MuseumWatcher>())
                        watcher.enabled = false;
                    foreach (var patrol in FindObjectsByType<MuseumGuardPatrol>())
                        patrol.enabled = false;
                    foreach (var security in FindObjectsByType<A1SecurityCamera>())
                        security.enabled = false;
                    yield return ValidateStealthSensor(player, false);
                    A1CampaignValidation.Check(A1Sequence.Active.CurrentId == "security", "Detection restarts museum infiltration");
                    player = FindAnyObjectByType<A1PlayerController>();
                    player.enabled = false;
                    camera = Camera.main;
                    orbit = camera.GetComponent<A1CameraController>();
                    if (orbit != null)
                        orbit.enabled = false;
                    foreach (var watcher in FindObjectsByType<A1MuseumWatcher>())
                        watcher.enabled = false;
                    foreach (var patrol in FindObjectsByType<MuseumGuardPatrol>())
                        patrol.enabled = false;
                    foreach (var security in FindObjectsByType<A1SecurityCamera>())
                        security.enabled = false;
                    var newNav = GameObject.Find("Arquitetura_Museu_Presente").GetComponent<NavMeshSurface>();
                    point = FindObjectsByType<A1NarrativePoint>().First(p => p.Id == id);
                    sequence = A1Sequence.Active;
                    landing = ReachablePoint(player.transform.position, point.transform.position, out bool reachableAfterRestart);
                    A1CampaignValidation.Check(reachableAfterRestart, "Security remains reachable after restarting infiltration");
                    last = landing;
                    body = player.GetComponent<CharacterController>();
                    body.enabled = false;
                    player.transform.position = landing + Vector3.up * (body.height * .5f - body.center.y + .08f);
                    body.enabled = true;
                    Physics.SyncTransforms();
                }

                yield return new WaitForSecondsRealtime(.4f);
                // Se a fase reiniciou sozinha (Ethan descoberto) ou a cena trocou, registra a falha no relatório
                // em vez de estourar uma exceção e deixar o relatório sem resultado.
                if (player == null)
                {
                    A1CampaignValidation.Check(false,
                        "Player stays in " + scenes[sceneIndex] + " until " + id + " (active scene: " + SceneManager.GetActiveScene().name + ")");
                    A1CampaignValidation.End();
                    yield break;
                }
                var interaction = player.GetComponent<A1PlayerInteraction>();
                if (id == "bathroom")
                {
                    float bodyOffset = (body.height * .5f - body.center.y) * body.transform.lossyScale.y + .08f;
                    foreach (float side in new[] { -.52f, .52f })
                    {
                        Vector3 approach = A1MuseumServiceRooms.BathroomPoint(new Vector3(side, 0f, -3.05f));
                        body.enabled = false;
                        player.transform.position = approach + Vector3.up * bodyOffset;
                        body.enabled = true;
                        Physics.SyncTransforms();
                        yield return null;
                        yield return null;
                        // Jogo completo: o selo do Ato 3 (Act3InteractMarker) no lugar do "[E]" em 3D.
                        A1CampaignValidation.Check(interaction.CurrentInteractable == point.GetComponent<A1Interactable>() &&
                            Act3InteractMarker.ShownKey == "E",
                            "The mirror offers the E prompt from the " + (side < 0f ? "left" : "right") + " side of the counter");
                    }
                }
                // O selo pode levar alguns quadros para aparecer (ex.: logo depois de reiniciar a fase).
                float sealDeadline = Time.realtimeSinceStartup + 1.5f;
                while (Act3InteractMarker.ShownKey != "E" && Time.realtimeSinceStartup < sealDeadline)
                    yield return null;
                A1CampaignValidation.Check(
                    interaction.CurrentInteractable == point.GetComponent<A1Interactable>() && Act3InteractMarker.ShownKey == "E",
                    "E prompt selects accessible target " + id);
                if (id == "hide_necklace")
                {
                    camera.transform.position = target + new Vector3(-3, 2, 4);
                    camera.transform.LookAt(target);
                }

                yield return Capture(sceneIndex + "_" + id + ".png");
                if (id == "security")
                    foreach (var security in FindObjectsByType<A1SecurityCamera>())
                        security.enabled = true;
                if (id == "bathroom")
                    interaction.CurrentInteractable?.Interact();
                else
                    point.GetComponent<A1Interactable>().Interact();
                A1CampaignValidation.Check(MuseumDialogueUI.IsOpen, "Dialogue opens for " + id);
                yield return new WaitForSecondsRealtime(.4f);
                var dialogue = FindAnyObjectByType<MuseumDialogueUI>();
                if (id == "bathroom")
                    yield return Capture("Reflexo_Confirmacao.png");
                for (int advance = 0; advance < 64 && MuseumDialogueUI.IsOpen; advance++)
                    dialogue.Advance();
                yield return new WaitForSecondsRealtime(.7f);
                if (id == "security")
                    A1CampaignValidation.Check(FindObjectsByType<A1SecurityCamera>().All(c => !c.enabled), "Console disables cameras");
                if (id == "necklace")
                    A1CampaignValidation.Check(player.GetComponent<PlayerInventory>().Contains("Colar de Elisa"), "Elisa takes necklace in Ethan's body");
            }

            yield return new WaitForSecondsRealtime(5);
        }

        A1CampaignValidation.Check(StoryProgression.ReadyForActTwo && StoryProgression.MedallionHidden, "Act Two handoff saved after hiding necklace");
        A1CampaignValidation.Check(!FindAnyObjectByType<PlayerInventory>().Contains("Colar de Elisa"), "Hidden necklace removed from carried items");
        A1CampaignValidation.Check(StoryProgression.GetContinueScene() == StoryProgression.ActTwoEntryScene, "Continue resolves to Act Two after the ending");
        yield return Capture("Final.png");
        yield return new WaitForSecondsRealtime(.3f);
        ending = true;
        A1CampaignValidation.End();
    }

    private IEnumerator ValidateStealthSensor(A1PlayerController player, bool useCamera)
    {
        string source = useCamera ? "Camera" : "Guard";
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.position = new Vector3(1000, 30, 1000);
        body.enabled = true;
        var sensor = new GameObject("StealthValidationProbe");
        sensor.transform.position = player.transform.position + Vector3.back * 4;
        if (useCamera)
        {
            sensor.transform.position += Vector3.up;
            var camera = sensor.AddComponent<A1SecurityCamera>();
            camera.Configure(22, 54, 2.7f);
            typeof(A1SecurityCamera).GetField("sweepAngle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(camera, 0f);
        }
        else
            sensor.AddComponent<A1MuseumWatcher>();
        Physics.SyncTransforms();
        var meter = player.GetComponent<EthanStealthMeter>();
        var health = player.GetComponent<A1PlayerHealth>();
        // Conta pelo tempo de jogo (o mesmo que enche a barra): logo depois de reiniciar a fase os primeiros
        // quadros podem demorar segundos reais e a barra ainda nem começou a encher.
        float firstExposureDeadline = Time.time + 2f;
        float firstExposureRealLimit = Time.realtimeSinceStartup + 15f;
        while (meter.Exposure <= .05f && !health.IsDead && Time.time < firstExposureDeadline &&
               Time.realtimeSinceStartup < firstExposureRealLimit)
            yield return null;
        A1CampaignValidation.Check(meter.Exposure > .05f && meter.Exposure < 1f, source + " progressively fills Ethan's bar");
        if (useCamera)
        {
            float exposed = meter.Exposure;
            body.enabled = false;
            player.transform.position += Vector3.right * 30;
            body.enabled = true;
            Physics.SyncTransforms();
            yield return new WaitForSecondsRealtime(.4f);
            A1CampaignValidation.Check(meter.Exposure < exposed, "Exposure recovers outside camera view");
            body.enabled = false;
            player.transform.position -= Vector3.right * 30;
            body.enabled = true;
            Physics.SyncTransforms();
        }

        float deadline = Time.realtimeSinceStartup + 5f;
        while (meter.Exposure < 1f && Time.realtimeSinceStartup < deadline)
            yield return null;
        A1CampaignValidation.Check(meter.Exposure == 1f && Time.timeScale == 0 && health.IsDead && health.CurrentHealth == 0,
            source + " capture immediately empties Ethan health and pauses gameplay");
        // A barra zerada aparece antes da tela de derrota, conforme a apresentação do HUD.
        while (GameObject.Find("TelaGameOver") == null && Time.realtimeSinceStartup < deadline)
            yield return null;
        A1CampaignValidation.Check(GameObject.Find("TelaGameOver") != null && Time.timeScale == 0,
            source + " shows defeat after the capture feedback");
        if (Time.timeScale == 0)
            yield return Capture("Stealth_" + source + "_GameOver.png");
        // Inspect the reset on the first new frame, before fresh surveillance can fill it again.
        deadline = Time.realtimeSinceStartup + 5f;
        while (player != null && Time.realtimeSinceStartup < deadline)
            yield return null;
        var restarted = FindAnyObjectByType<A1PlayerController>();
        A1CampaignValidation.Check(
            restarted != player && Time.timeScale == 1 && A1Sequence.Active.CurrentId == "security",
            source + " restarts phase automatically from beginning");
        A1CampaignValidation.Check(
            restarted.GetComponent<EthanStealthMeter>().Exposure == 0 && A1SecurityCamera.AlarmedPlayer == null,
            source + " resets exposure and alarm");
    }

    private Vector3 ReachablePoint(Vector3 from, Vector3 target, out bool found)
    {
        found = false;
        var filter = FindAnyObjectByType<OfficialMuseumLayout>() != null ? OfficialMuseumLayout.NavigationFilter : new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        if (!NavMesh.SamplePosition(from, out var source, 4, filter))
            return target;
        for (float radius = .6f; radius <= 2.5f; radius += .6f)
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6;
                Vector3 candidate = new Vector3(target.x + Mathf.Cos(angle) * radius, .15f, target.z + Mathf.Sin(angle) * radius);
                if (!NavMesh.SamplePosition(candidate, out var destination, .7f, filter))
                    continue;
                var path = new NavMeshPath();
                if (NavMesh.CalculatePath(source.position, destination.position, filter, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    found = true;
                    return destination.position;
                }
            }

        return target;
    }
}
#endif
