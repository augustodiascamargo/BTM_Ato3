using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>Checks the factory map and mission without playing or saving the user's scene.</summary>
public static class Act2FactoryValidation
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Vector3 ValidationOffset = new Vector3(10000, 0, 10000);

    [InitializeOnLoadMethod]
    private static void QueueRequestedValidation()
    {
        if (File.Exists("Temp/Act2FactoryValidation.request"))
            EditorApplication.update += WaitForEditor;
    }

    private static void WaitForEditor()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        EditorApplication.update -= WaitForEditor;
        if (!File.Exists("Temp/Act2FactoryValidation.request")) return;
        File.Delete("Temp/Act2FactoryValidation.request");
        Validate();
    }

    [MenuItem("Beyond The Mirror/Ato 2/Validar segunda parte")]
    public static void Validate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            Debug.LogWarning("Pare o Play e aguarde a compilação para validar a segunda parte.");
            return;
        }

        var report = new StringBuilder("VALIDAÇÃO DA SEGUNDA PARTE\n");
        int failures = 0;
        Action<bool, string> check = (condition, message) =>
        {
            report.AppendLine((condition ? "PASS: " : "FAIL: ") + message);
            if (!condition) failures++;
        };
        var previousScene = SceneManager.GetActiveScene();
        var temporaryScene = default(Scene);
        Act2FactoryGameplay mission = null;
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/BTMAct2/Prefabs/Act2_PlayerRig.prefab");
            check(prefab != null, "Prefab reutilizado do player existe.");
            if (prefab != null)
            {
                var player = prefab.GetComponentInChildren<PlayerController>(true);
                check(player != null, "PlayerController presente.");
                check(prefab.GetComponentInChildren<CameraController>(true) != null, "Câmera orbital presente.");
                if (player != null)
                {
                    check(player.GetComponent<CharacterController>() != null, "Colisor CharacterController presente.");
                    check(player.GetComponent<PlayerInteraction>() != null, "Interação por E presente.");
                    check(player.GetComponent<PlayerPickup>() != null, "Sistema de pegar objetos presente.");
                    var animator = player.GetComponent<Animator>();
                    check(animator != null && animator.avatar != null && animator.avatar.isValid && animator.runtimeAnimatorController != null,
                        "Avatar e controlador de animação válidos.");
                }
            }
            check(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == Act2ElisaIntroduction.ScenePath),
                "Segunda Parte está habilitada no Build Settings para reiniciar.");

            // A temporary additive scene is never saved. The current scene remains loaded and untouched.
            temporaryScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temporaryScene);
            var root = new GameObject("VALIDACAO_TEMPORARIA_FABRICA");
            mission = root.AddComponent<Act2FactoryGameplay>();
            var build = typeof(Act2FactoryGameplay).GetMethod("BuildFactory", PrivateInstance);
            check(build != null, "Gerador da fábrica disponível.");
            if (build != null) build.Invoke(mission, null);
            var surface = root.GetComponent<NavMeshSurface>();
            // Keep generated NavMesh queries away from any data in the user's loaded scene.
            root.transform.position = ValidationOffset;
            if (surface != null) surface.BuildNavMesh();
            check(surface != null && surface.navMeshData != null, "NavMesh do cenário foi gerado.");

            var colliders = root.GetComponentsInChildren<Collider>();
            check(root.transform.Find("Fabrica_Textil_Oficial") != null || root.transform.Find("Fabrica_Textil") != null,
                "Mapa da fábrica instanciado (oficial do Ato 1: " + (root.transform.Find("Fabrica_Textil_Oficial") != null ? "sim" : "não, mapa antigo") + ").");
            check(colliders.Count(c => c is MeshCollider && c.enabled && !c.isTrigger) > 100, "Mapa com colisões sólidas.");
            check(Act2FactoryGameplay.InRestrictedArea(Act2FactoryGameplay.WorkerSpots[2]) &&
                  !Act2FactoryGameplay.InRestrictedArea(Act2FactoryGameplay.WorkerSpots[0]) &&
                  !Act2FactoryGameplay.InRestrictedArea(Act2FactoryGameplay.WorkerSpots[1]) &&
                  !Act2FactoryGameplay.InRestrictedArea(Act2FactoryGameplay.Spawn), "Só o contato do portão fica na área dos guardas.");

            string[] labels = { "máquinas", "linhas", "contato no portão de carga" };
            for (int i = 0; i < labels.Length; i++)
                CheckPath(Act2FactoryGameplay.Spawn, Act2FactoryGameplay.WorkerSpots[i], labels[i], check);
            CheckPath(Act2FactoryGameplay.Spawn, Act2FactoryGameplay.GuardAreaEntrance, "retomada antes da área dos guardas", check);
            CheckPath(Act2FactoryGameplay.WorkerSpots[2], Act2FactoryGameplay.ExitPoint, "retorno à saída", check);

            Vector3[] patrol = Act2FactoryGameplay.GuardRoute;
            for (int i = 0; i < patrol.Length; i++)
                CheckPath(patrol[i], patrol[(i + 1) % patrol.Length], "ronda " + (i + 1), check);

            check(mission.CanDeliver(0) && mission.CanDeliver(1), "As duas entregas das salas começam disponíveis.");
            check(!mission.CanDeliver(2), "Contato do portão de carga espera as duas primeiras entregas.");
            check(!mission.CanDeliver(-1) && !mission.CanDeliver(3), "IDs inválidos não podem receber cartas.");
            var delivered = typeof(Act2FactoryGameplay).GetField("delivered", PrivateInstance)?.GetValue(mission) as HashSet<int>;
            if (delivered != null)
            {
                delivered.Add(1);
                check(!mission.CanDeliver(1) && !mission.CanDeliver(2), "Uma carta não pode ser entregue duas vezes; falta uma nas salas.");
                delivered.Add(0);
                check(mission.FirstDeliveriesComplete && mission.CanDeliver(2) && !mission.AllLettersDelivered, "Duas entregas liberam o portão de carga sem concluir a missão.");
                delivered.Add(2);
                check(mission.AllLettersDelivered && !mission.Ended, "A terceira carta exige saída furtiva antes do encerramento.");
            }
            else report.AppendLine("SKIP: estrutura interna de progresso mudou; atualizar teste das transições.");
        }
        catch (Exception exception)
        {
            failures++;
            report.AppendLine("ERROR: " + exception);
        }
        finally
        {
            if (mission != null)
            {
                var materialField = typeof(Act2FactoryGameplay).GetField("materials", PrivateInstance);
                var materials = materialField?.GetValue(mission) as List<Material>;
                if (materials != null)
                {
                    foreach (var material in materials) if (material != null) UnityEngine.Object.DestroyImmediate(material);
                    materials.Clear(); // Runtime OnDestroy uses Destroy; avoid invoking it on editor materials.
                }
            }
            if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
            if (temporaryScene.IsValid() && temporaryScene.isLoaded) EditorSceneManager.CloseScene(temporaryScene, true);
            report.AppendLine("Falhas: " + failures);
            report.AppendLine("Não substitui teste visual de gameplay. Nenhuma cena salva ou alterada.");
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/Act2FactoryValidation.txt", report.ToString());
        }
        if (failures == 0) Debug.Log(report.ToString()); else Debug.LogError(report.ToString());
    }

    private static void CheckPath(Vector3 start, Vector3 end, string label, Action<bool, string> check)
    {
        start += ValidationOffset;
        end += ValidationOffset;
        bool foundStart = NavMesh.SamplePosition(start, out NavMeshHit from, 0.7f, NavMesh.AllAreas);
        bool foundEnd = NavMesh.SamplePosition(end, out NavMeshHit to, 0.7f, NavMesh.AllAreas);
        var path = new NavMeshPath();
        bool connected = foundStart && foundEnd && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)
            && path.status == NavMeshPathStatus.PathComplete;
        check(connected, "Percurso completo no NavMesh: " + label + ".");
    }
}
