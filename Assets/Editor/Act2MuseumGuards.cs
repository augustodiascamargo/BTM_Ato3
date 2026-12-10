using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

public static class Act2MuseumGuards
{
    [MenuItem("Beyond The Mirror/Ato 2/Remover mapa temporário das cenas")]
    public static void RemoveTemporaryMuseumMapFromScenes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.Exception("Saia do Play antes de remover o mapa temporário.");

        string[] scenePaths =
        {
            "Assets/Scenes/Act2_Area01_Museu.unity",
            "Assets/BTMAct2/Scenes/Primeira Parte.unity"
        };

        foreach (string scenePath in scenePaths)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Transform map = GameObject.Find("Museu_MapaFornecido")?.transform;
            if (map == null)
            {
                Debug.Log("ACT2_TEMP_MAP_ALREADY_REMOVED: " + scenePath);
                continue;
            }

            GameObject stagingObject = GameObject.Find("Conteudo_Aguardando_Mapa_Definitivo");
            if (stagingObject == null)
                stagingObject = new GameObject("Conteudo_Aguardando_Mapa_Definitivo");
            SceneManager.MoveGameObjectToScene(stagingObject, scene);
            Transform stagingRoot = stagingObject.transform;

            Transform[] descendants = map.GetComponentsInChildren<Transform>(true);
            HashSet<Transform> preservedRoots = new HashSet<Transform>();
            foreach (Transform descendant in descendants)
            {
                if (descendant == map ||
                    (descendant.GetComponent<Act2MissionInteractable>() == null &&
                     descendant.GetComponent<MuseumGuard>() == null &&
                     descendant.GetComponent<PlayerController>() == null))
                    continue;

                Transform subtreeRoot = descendant;
                while (subtreeRoot.parent != null && subtreeRoot.parent != map)
                    subtreeRoot = subtreeRoot.parent;

                if (subtreeRoot == map || !preservedRoots.Add(subtreeRoot))
                    continue;

                subtreeRoot.SetParent(stagingRoot, true);
                if (subtreeRoot.GetComponentInChildren<Act2MissionInteractable>(true) != null)
                    subtreeRoot.gameObject.SetActive(false);
            }

            Undo.DestroyObjectImmediate(map.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.Exception("Não consegui salvar a cena sem o mapa: " + scenePath);
            Debug.Log("ACT2_TEMP_MAP_REMOVED: mapa removido de " + scenePath +
                "; conteúdo de missão/NPC preservado em Conteudo_Aguardando_Mapa_Definitivo.");
        }
    }

    [MenuItem("Beyond The Mirror/Ato 2/Recalcular passagens circulares nas duas cenas")]
    public static void RebuildCircularPassagesForProject()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.Exception("Saia do Play antes de recalcular a passagem circular.");

        string[] scenePaths =
        {
            "Assets/Scenes/Act2_Area01_Museu.unity",
            "Assets/BTMAct2/Scenes/Primeira Parte.unity"
        };

        foreach (string scenePath in scenePaths)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            OpenCircularAreaPassage();
        }

        Debug.Log("ACT2_ROTUNDA_REBUILT: passagem estreita recalculada nas duas cenas do Ato 2.");
    }

    [MenuItem("Beyond The Mirror/Ato 2/Restaurar colisão física dos guardas")]
    public static void RestoreGuardBodyCollisions()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.Exception("Saia do Play antes de restaurar as colisões dos guardas.");

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Primeira Parte")
            throw new System.Exception("Abra a cena Primeira Parte antes de restaurar as colisões.");

        Transform group = GameObject.Find("Guardas_Iniciais_Ato2")?.transform;
        if (group == null)
            throw new System.Exception("Não encontrei Guardas_Iniciais_Ato2 na cena.");

        int restored = 0;
        foreach (Transform guard in group)
        {
            CapsuleCollider bodyCollider = guard.GetComponent<CapsuleCollider>();
            if (bodyCollider == null) continue;
            Undo.RecordObject(bodyCollider, "Restaurar colisão física dos guardas");
            bodyCollider.enabled = true;
            EditorUtility.SetDirty(bodyCollider);
            restored++;
        }
        if (restored == 0)
            throw new System.Exception("Não encontrei CapsuleColliders nos guardas.");

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.Exception("Não consegui salvar as colisões dos guardas.");

        Debug.Log("ACT2_GUARD_COLLISIONS_RESTORED: colisões físicas restauradas em " + restored + " guardas.");
    }

    [MenuItem("Beyond The Mirror/Ato 2/Liberar acesso à área circular")]
    public static void OpenCircularAreaPassage()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.Exception("Saia do Play antes de ajustar a passagem da área circular.");

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Primeira Parte")
            throw new System.Exception("Abra a cena Primeira Parte antes de ajustar a área circular.");

        Transform map = GameObject.Find("Museu_MapaFornecido")?.transform;
        Transform cylinder = map != null ? map.Find("pCylinder3") : null;
        MeshCollider barrier = cylinder != null ? cylinder.GetComponent<MeshCollider>() : null;
        if (barrier == null)
            throw new System.Exception("Não encontrei o MeshCollider pCylinder3 da área circular.");

        Transform playerStart = GameObject.Find("Act2_PlayerRig")?.transform;
        if (playerStart == null)
            throw new System.Exception("Não encontrei o ponto inicial Act2_PlayerRig para alinhar a abertura com a rota de entrada.");

        MeshFilter sourceFilter = cylinder.GetComponent<MeshFilter>();
        Mesh sourceMesh = sourceFilter != null ? sourceFilter.sharedMesh : null;
        if (sourceMesh == null)
            throw new System.Exception("O pCylinder3 não tem uma malha de colisão para recortar.");

        Renderer sourceRenderer = cylinder.GetComponent<Renderer>();
        if (sourceRenderer == null)
            throw new System.Exception("Não encontrei o Renderer que delimita a malha da rotunda.");
        Bounds bounds = sourceRenderer.bounds;
        Vector3 center = bounds.center;
        Vector3 direction = playerStart.position - center;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f)
            throw new System.Exception("Não consegui determinar a direção da entrada circular.");
        direction.Normalize();

        float halfX = Mathf.Max(0.01f, bounds.extents.x);
        float halfZ = Mathf.Max(0.01f, bounds.extents.z);
        float radialEdge = 1f / Mathf.Sqrt(direction.x * direction.x / (halfX * halfX) + direction.z * direction.z / (halfZ * halfZ));
        Vector3 openingCenter = center + direction * radialEdge;
        float openingBottom = bounds.min.y - 0.05f;
        float openingTop = Mathf.Min(bounds.max.y, openingBottom + 2.35f);
        const float openingHalfWidth = 0.72f;
        const float openingHalfDepth = 0.9f;

        Vector3 tangent = new Vector3(-direction.z, 0f, direction.x);
        const string folder = "Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Models";
        Bounds openingBounds = GetOpeningBounds(openingCenter, direction, tangent, openingBottom, openingTop, openingHalfWidth, openingHalfDepth);

        // Recomeça das malhas importadas para cada execução; assim o recorte é determinístico.
        MeshCollider[] allMeshColliders = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None)
            .Where(c => c.gameObject.scene == scene)
            .ToArray();
        foreach (MeshCollider candidate in allMeshColliders)
        {
            MeshFilter filter = candidate.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null &&
                (candidate.transform == cylinder || candidate.name == "polySurface1" || candidate.name == "polySurface3") &&
                candidate.sharedMesh != filter.sharedMesh)
                candidate.sharedMesh = filter.sharedMesh;
        }

        List<string> cutReport = new List<string>();
        foreach (MeshCollider candidate in allMeshColliders)
        {
            if (!candidate.enabled || candidate.isTrigger || !openingBounds.Intersects(candidate.bounds)) continue;
            MeshFilter filter = candidate.GetComponent<MeshFilter>();
            Mesh originalMesh = filter != null ? filter.sharedMesh : null;
            if (originalMesh == null || originalMesh.vertexCount < 3) continue;

            int removedTriangles;
            Mesh cutMesh = BuildMeshWithOpening(originalMesh, candidate.transform, openingCenter, direction, tangent,
                openingBottom, openingTop, openingHalfWidth, openingHalfDepth, out removedTriangles);
            if (removedTriangles == 0 || cutMesh == null) continue;

            string safeName = string.Concat(candidate.name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_'));
            string assetName = candidate.transform == cylinder ? "Act2_Rotunda_Collider_Com_Abertura" : "Act2_Rotunda_Abertura_" + safeName + "_Collider";
            string collisionPath = folder + "/" + assetName + ".asset";
            Mesh storedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(collisionPath);
            if (storedMesh == null)
            {
                storedMesh = new Mesh { name = assetName };
                AssetDatabase.CreateAsset(storedMesh, collisionPath);
            }
            storedMesh.Clear();
            storedMesh.indexFormat = cutMesh.indexFormat;
            storedMesh.vertices = cutMesh.vertices;
            storedMesh.triangles = cutMesh.triangles;
            storedMesh.RecalculateBounds();
            Object.DestroyImmediate(cutMesh);

            Undo.RecordObject(candidate, "Liberar somente a abertura da área circular");
            candidate.sharedMesh = null;
            candidate.sharedMesh = storedMesh;
            candidate.enabled = true;
            EditorUtility.SetDirty(candidate);
            cutReport.Add(candidate.name + ": " + removedTriangles + " faces recortadas");
        }

        if (cutReport.Count == 0 || !cutReport.Any(line => line.StartsWith("pCylinder3:")))
            throw new System.Exception("Nenhuma malha da área circular foi recortada. Nenhum acesso foi salvo.");

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.Exception("Não consegui salvar o acesso à área circular.");
        Collider[] remainingOverlaps = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
            .Where(c => c.enabled && !c.isTrigger && c.gameObject.scene == scene &&
                c is not MeshCollider && openingBounds.Intersects(c.bounds))
            .ToArray();
        Debug.Log("ACT2_ROTUNDA_PASSAGE_OK: vão alinhado ao ponto inicial " + playerStart.position.ToString("F2") + " em " + openingCenter.ToString("F2") +
            "; malhas recortadas: " + string.Join(" | ", cutReport) + ". Colisores não mesh sobrepostos ao vão: " +
            (remainingOverlaps.Length == 0 ? "nenhum" : string.Join(" | ", remainingOverlaps.Select(c => c.name + " [" + c.GetType().Name + "]"))));
    }

    private static Bounds GetOpeningBounds(Vector3 center, Vector3 direction, Vector3 tangent, float bottom, float top, float halfWidth, float halfDepth)
    {
        Vector3 extents = new Vector3(
            Mathf.Abs(direction.x) * halfDepth + Mathf.Abs(tangent.x) * halfWidth,
            (top - bottom) * 0.5f,
            Mathf.Abs(direction.z) * halfDepth + Mathf.Abs(tangent.z) * halfWidth);
        return new Bounds(new Vector3(center.x, (bottom + top) * 0.5f, center.z), extents * 2f);
    }

    private static Mesh BuildMeshWithOpening(Mesh source, Transform meshTransform, Vector3 center, Vector3 direction, Vector3 tangent,
        float bottom, float top, float halfWidth, float halfDepth, out int removedTriangles)
    {
        List<Vector3> outputVertices = new List<Vector3>();
        List<int> outputTriangles = new List<int>();
        Vector3[] sourceVertices = source.vertices;
        int[] sourceTriangles = source.triangles;
        removedTriangles = 0;

        for (int i = 0; i < sourceTriangles.Length; i += 3)
        {
            List<Vector3> remaining = new List<Vector3>(3);
            for (int v = 0; v < 3; v++)
            {
                Vector3 world = meshTransform.TransformPoint(sourceVertices[sourceTriangles[i + v]]) - center;
                remaining.Add(new Vector3(Vector3.Dot(world, tangent), world.y, Vector3.Dot(world, direction)));
            }

            List<List<Vector3>> outsidePieces = new List<List<Vector3>>();
            List<Vector3> inside;
            List<Vector3> outside;
            SplitByOpeningPlane(remaining, 0, -halfWidth, false, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);
            SplitByOpeningPlane(remaining, 0, halfWidth, true, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);
            SplitByOpeningPlane(remaining, 1, bottom - center.y, false, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);
            SplitByOpeningPlane(remaining, 1, top - center.y, true, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);
            SplitByOpeningPlane(remaining, 2, -halfDepth, false, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);
            SplitByOpeningPlane(remaining, 2, halfDepth, true, out inside, out outside);
            remaining = inside;
            AddPolygon(outsidePieces, outside);

            float remainingArea = PolygonArea(remaining);
            if (remainingArea > 0.000001f) removedTriangles++;
            foreach (List<Vector3> polygon in outsidePieces)
            {
                if (polygon.Count < 3) continue;
                int first = outputVertices.Count;
                foreach (Vector3 point in polygon)
                {
                    Vector3 world = center + tangent * point.x + Vector3.up * point.y + direction * point.z;
                    outputVertices.Add(meshTransform.InverseTransformPoint(world));
                }
                for (int p = 1; p < polygon.Count - 1; p++)
                {
                    outputTriangles.Add(first);
                    outputTriangles.Add(first + p);
                    outputTriangles.Add(first + p + 1);
                }
            }
        }

        if (removedTriangles == 0 || outputTriangles.Count == 0) return null;
        Mesh result = new Mesh { name = source.name + "_Abertura" };
        result.indexFormat = outputVertices.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : source.indexFormat;
        result.SetVertices(outputVertices);
        result.SetTriangles(outputTriangles, 0);
        result.RecalculateBounds();
        return result;
    }

    private static void SplitByOpeningPlane(List<Vector3> polygon, int axis, float plane, bool keepLess,
        out List<Vector3> inside, out List<Vector3> outside)
    {
        inside = new List<Vector3>();
        outside = new List<Vector3>();
        if (polygon == null || polygon.Count == 0) return;
        for (int i = 0; i < polygon.Count; i++)
        {
            Vector3 a = polygon[i];
            Vector3 b = polygon[(i + 1) % polygon.Count];
            float av = axis == 0 ? a.x : axis == 1 ? a.y : a.z;
            float bv = axis == 0 ? b.x : axis == 1 ? b.y : b.z;
            bool aInside = keepLess ? av <= plane : av >= plane;
            bool bInside = keepLess ? bv <= plane : bv >= plane;
            if (aInside && bInside) inside.Add(b);
            else if (aInside && !bInside)
            {
                Vector3 cross = Vector3.LerpUnclamped(a, b, (plane - av) / (bv - av));
                inside.Add(cross);
                outside.Add(cross);
                outside.Add(b);
            }
            else if (!aInside && bInside)
            {
                Vector3 cross = Vector3.LerpUnclamped(a, b, (plane - av) / (bv - av));
                outside.Add(cross);
                inside.Add(cross);
                inside.Add(b);
            }
            else outside.Add(b);
        }
    }

    private static void AddPolygon(List<List<Vector3>> polygons, List<Vector3> polygon)
    {
        if (polygon != null && polygon.Count >= 3 && PolygonArea(polygon) > 0.000001f) polygons.Add(polygon);
    }

    private static float PolygonArea(List<Vector3> polygon)
    {
        if (polygon == null || polygon.Count < 3) return 0f;
        Vector3 sum = Vector3.zero;
        for (int i = 0; i < polygon.Count; i++) sum += Vector3.Cross(polygon[i], polygon[(i + 1) % polygon.Count]);
        return sum.magnitude * 0.5f;
    }

    [MenuItem("Beyond The Mirror/Ato 2/Deixar guardas em repouso natural")]
    public static void ApplyNaturalIdleToGuards()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.Exception("Saia do Play antes de atualizar a pose dos guardas.");

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Primeira Parte")
            throw new System.Exception("Abra a cena Primeira Parte antes de atualizar os guardas.");

        const string idlePath = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle01.fbx";
        AnimationClip idleClip = AssetDatabase.LoadAllAssetsAtPath(idlePath).OfType<AnimationClip>()
            .FirstOrDefault(clip => clip.name == "HumanM@Idle01");
        if (idleClip == null)
            throw new System.Exception("Não encontrei a animação HumanM@Idle01.");

        const string folder = "Assets/BTMAct2/Animations";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/BTMAct2", "Animations");

        const string controllerPath = folder + "/Act2_Guard_Idle.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorState idleState = controller.layers[0].stateMachine.AddState("Repouso Natural");
            idleState.motion = idleClip;
            controller.layers[0].stateMachine.defaultState = idleState;
            AnimatorControllerLayer baseLayer = controller.layers[0];
            baseLayer.defaultWeight = 1f;
            controller.layers = new[] { baseLayer };
        }

        Transform group = GameObject.Find("Guardas_Iniciais_Ato2")?.transform;
        if (group == null)
            throw new System.Exception("Não encontrei Guardas_Iniciais_Ato2 na cena.");

        Animator[] animators = group.GetComponentsInChildren<Animator>(true);
        if (animators.Length == 0)
            throw new System.Exception("Não encontrei modelos com Animator nos guardas.");

        foreach (Animator animator in animators)
        {
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.enabled = true;
            EditorUtility.SetDirty(animator);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.Exception("Não consegui salvar a cena com a pose natural dos guardas.");
        AssetDatabase.SaveAssets();
        Debug.Log("ACT2_GUARD_IDLE_OK: animação de repouso natural aplicada a " + animators.Length + " guardas.");
    }

    [MenuItem("Beyond The Mirror/Ato 2/Usar modelo humano vermelho nos guardas")]
    public static void ApplyRedHumanGuardModel()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new System.Exception("Saia do Play antes de atualizar os modelos dos guardas.");

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "Primeira Parte")
            throw new System.Exception("Abra a cena Primeira Parte antes de aplicar os modelos.");

        const string modelPath = "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Melee Animations/Prefabs/Characters/HumanM_Dummy_Red.prefab";
        GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (modelPrefab == null)
            throw new System.Exception("Não encontrei o prefab HumanM_Dummy_Red.");

        Transform group = GameObject.Find("Guardas_Iniciais_Ato2")?.transform;
        if (group == null)
            throw new System.Exception("Não encontrei Guardas_Iniciais_Ato2 na cena aberta.");

        Transform[] guards = group.GetComponentsInChildren<Transform>(true)
            .Where(t => t != group && t.name.StartsWith("Guarda_"))
            .ToArray();
        if (guards.Length == 0)
            throw new System.Exception("Não encontrei guardas para atualizar.");

        foreach (Transform guard in guards)
            ReplaceGuardVisual(guard.gameObject, modelPrefab);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.Exception("O modelo foi aplicado, mas não consegui salvar a cena do museu.");
        AssetDatabase.SaveAssets();
        Debug.Log("ACT2_SCENE_SAVE_PATH: " + scene.path + "; objetos na cena: " + scene.rootCount + ".");
        Debug.Log("ACT2_RED_GUARDS_OK: modelo humano vermelho aplicado a " + guards.Length + " guardas; filhos visuais: " + guards[0].childCount + ".");
    }

    static void ReplaceGuardVisual(GameObject guard, GameObject modelPrefab)
    {
        MeshRenderer placeholder = guard.GetComponent<MeshRenderer>();
        if (placeholder != null) placeholder.enabled = false;

        for (int i = guard.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(guard.transform.GetChild(i).gameObject);

        GameObject visual = Object.Instantiate(modelPrefab);
        visual.name = "Modelo_Humano_Vermelho";
        visual.transform.SetParent(guard.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;

        RuntimeAnimatorController locomotion = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Player Animator.controller");
        Animator animator = visual.GetComponentInChildren<Animator>(true);
        if (animator != null && locomotion != null)
        {
            animator.runtimeAnimatorController = locomotion;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            EditorUtility.SetDirty(animator);
        }
        else
        {
            Debug.LogWarning("Não foi possível ligar o controlador de movimento ao modelo do guarda.");
        }

        EditorUtility.SetDirty(guard);
    }

    [MenuItem("Beyond The Mirror/Ato 2/Adicionar guardas iniciais")]
    public static void AddGuards()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new System.Exception("Salve a cena e saia do Play antes de adicionar os guardas.");
        Scene scene = EditorSceneManager.OpenScene("Assets/BTMAct2/Scenes/Primeira Parte.unity", OpenSceneMode.Single);
        Transform existingGroup = GameObject.Find("Guardas_Iniciais_Ato2")?.transform;
        if (existingGroup != null)
        {
            for (int i = existingGroup.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(existingGroup.GetChild(i).gameObject);
        }
        Transform group = existingGroup != null ? existingGroup : new GameObject("Guardas_Iniciais_Ato2").transform;
        Scene source = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Additive);
        GameObject template = source.GetRootGameObjects().First(go => go.GetComponent<EnemyAI>() != null);
        AddGuard(scene, group, template, "Guarda_Corredor_3", new Vector3(-1.9f, 0.5f, -2f), 180f,
            "Bom dia, Ethan. O museu reabriu, mas a equipe continua atenta depois do roubo.");
        AddGuard(scene, group, template, "Guarda_Sala_das_Revoltas", new Vector3(3f, 0.5f, 4f), 270f,
            "A sala está aberta ao público. Evite tocar nos objetos em exposição.");
        AddGuard(scene, group, template, "Guarda_Area_de_Seguranca", new Vector3(-6f, 0.5f, 8f), 0f,
            "A área de segurança é restrita. Funcionários devem aguardar autorização.");
        EditorSceneManager.CloseScene(source, true);
        NavMeshSurface surface = Object.FindObjectOfType<NavMeshSurface>();
        if (surface == null) surface = new GameObject("NavMesh_Museu").AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.BuildNavMesh();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("ACT2_GUARDS_OK: três guardas com modelo original, visão e patrulha passiva, sem combate.");
    }

    static void AddGuard(Scene destination, Transform parent, GameObject template, string name, Vector3 position, float yaw, string line)
    {
        GameObject guard = Object.Instantiate(template);
        SceneManager.MoveGameObjectToScene(guard, destination);
        guard.name = name;
        guard.transform.SetParent(parent);
        guard.transform.localPosition = position;
        guard.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        foreach (Component component in guard.GetComponents<Component>())
            if (component is EnemyAI || component is EnemyHealth || component is EnemyHearing || component is EnemyKeyCarrier)
                Object.DestroyImmediate(component);
        UnityEngine.AI.NavMeshAgent agent = guard.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.speed = 1.35f;
        Interactable interactable = guard.AddComponent<Interactable>();
        interactable.promptOverride = "FALAR COM " + name.Replace('_', ' ').ToUpperInvariant();
        MuseumGuard conversation = guard.AddComponent<MuseumGuard>();
        SerializedObject serialized = new SerializedObject(conversation);
        serialized.FindProperty("guardName").stringValue = name.Replace('_', ' ');
        serialized.FindProperty("firstLine").stringValue = line;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        Transform[] route = new Transform[2];
        for (int i = 0; i < route.Length; i++)
        {
            GameObject point = new GameObject(name + "_Rota_" + (i + 1));
            point.transform.SetParent(parent, true);
            point.transform.localPosition = position + new Vector3(i == 0 ? -1.2f : 1.2f, 0f, 0f);
            route[i] = point.transform;
        }
        MuseumPassiveGuard passive = guard.AddComponent<MuseumPassiveGuard>();
        SerializedObject patrol = new SerializedObject(passive);
        SerializedProperty points = patrol.FindProperty("route");
        points.arraySize = route.Length;
        for (int i = 0; i < route.Length; i++) points.GetArrayElementAtIndex(i).objectReferenceValue = route[i];
        patrol.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(guard, "Assets/BTMAct2/Prefabs/" + name + ".prefab");
    }
}
