#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Inspect the received model without replacing the campaign character or adding a synthetic rig.</summary>
public static class ElisaCandidateValidation
{
    public const string Folder = "Assets/Characters/ElisaTest";
    public const string Model = Folder + "/ElisaTeste.fbx";
    public const string Output = "Logs/ElisaCandidateReview";
    static StringBuilder report;

    [MenuItem("Beyond The Mirror/Elisa/Testar FBX recebido (isolado) %#F9")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var previous = SceneManager.GetActiveScene();
        if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
        {
            Debug.LogWarning("Salve as alterações nas cenas antes de testar o FBX da Elisa.");
            return;
        }
        Directory.CreateDirectory(Output);
        Directory.CreateDirectory(Folder + "/Textures");
        Directory.CreateDirectory(Folder + "/Materials");
        report = new StringBuilder("Elisa teste.fbx — inspeção isolada no Unity\n" + DateTime.Now.ToString("s") + "\n");
        Scene preview = default;
        try
        {
            AssetDatabase.Refresh();
            var importer = AssetImporter.GetAtPath(Model) as ModelImporter;
            if (importer == null) throw new Exception("ModelImporter não encontrado.");
            importer.isReadable = true;
            importer.optimizeGameObjects = false;
            importer.importAnimation = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            importer.ExtractTextures(Folder + "/Textures");
            AssetDatabase.Refresh();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (model == null) throw new Exception("Modelo não importado.");
            report.AppendLine("PASS: FBX importado como modelo 3D.");
            preview = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(preview);
            var instance = UnityEngine.Object.Instantiate(model);
            instance.name = "ElisaTeste_OriginalSemRig";
            var renderers = instance.GetComponentsInChildren<Renderer>();
            var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
            var meshes = instance.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh)
                .Concat(skins.Select(s => s.sharedMesh)).Where(m => m != null).Distinct().ToArray();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            report.AppendLine($"INFO: {renderers.Length} renderizadores; {skins.Length} SkinnedMeshRenderer; {skins.Sum(s => s.bones.Length)} vínculos de ossos.");
            report.AppendLine($"INFO: Dimensões importadas (metros): {bounds.size.ToString("F4")}; mínimo {bounds.min.ToString("F4")}; máximo {bounds.max.ToString("F4")}.");
            report.AppendLine($"INFO: Escala do importador: {importer.globalScale}; conversão de unidade: {importer.useFileScale}.");
            bool deformable = skins.Any(s => s.bones.Length > 0 && s.sharedMesh.bindposes.Length > 0);
            report.AppendLine(deformable ? "PASS: Existe malha ligada a ossos." : "BLOCKED: Nenhuma malha ligada a esqueleto. Caminhada, corrida, agachamento e combate humanoide não podem ser validados neste arquivo.");
            var animator = instance.GetComponent<Animator>();
            var avatar = animator != null ? animator.avatar : null;
            report.AppendLine($"INFO: Avatar presente: {avatar != null}; humanoide: {avatar != null && avatar.isHuman}; válido: {avatar != null && avatar.isValid}.");
            foreach (var mesh in meshes)
            {
                var vertices = mesh.vertices;
                var triangles = mesh.triangles;
                var degenerate = 0;
                for (int i = 0; i + 2 < triangles.Length; i += 3)
                    if (Vector3.Cross(vertices[triangles[i+1]] - vertices[triangles[i]], vertices[triangles[i+2]] - vertices[triangles[i]]).sqrMagnitude < 1e-16f) degenerate++;
                report.AppendLine($"INFO: Mesh '{mesh.name}': {mesh.vertexCount} vértices importados; {triangles.Length / 3} triângulos; {mesh.subMeshCount} slots; {mesh.blendShapeCount} blendshapes; {mesh.bindposes.Length} bindposes.");
                report.AppendLine((vertices.All(v => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z)) ? "PASS" : "FAIL") + ": Coordenadas finitas.");
                report.AppendLine((mesh.uv.Length == mesh.vertexCount ? "PASS" : "WARN") + ": UVs presentes em todos os vértices.");
                report.AppendLine((mesh.normals.Length == mesh.vertexCount ? "PASS" : "WARN") + ": Normais presentes em todos os vértices.");
                report.AppendLine($"INFO: Triângulos de área praticamente zero: {degenerate}.");
            }
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
            {
                var bindings = AnimationUtility.GetCurveBindings(clip);
                report.AppendLine($"INFO: Clip '{clip.name}', {clip.length:F3}s; humanoide: {clip.humanMotion}; {bindings.Length} curvas.");
                foreach (var binding in bindings.Take(24)) report.AppendLine($"  {binding.path}: {binding.propertyName}");
            }
            foreach (var renderer in renderers)
                renderer.sharedMaterials = renderer.sharedMaterials.Select(MaterialFor).ToArray();
            PrefabUtility.SaveAsPrefabAsset(instance, Folder + "/ElisaTeste.prefab");
            // Only the review instance is repositioned; imported scale, geometry and prefab remain intact.
            instance.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "PisoDeInspecao";
            floor.transform.position = Vector3.down * .005f;
            floor.transform.localScale = Vector3.one * Mathf.Max(.6f, bounds.size.y * .5f);
            var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            floorMat.SetColor("_BaseColor", new Color(.16f, .19f, .18f));
            var floorPath = Folder + "/Materials/PisoDeInspecao.mat";
            var savedFloor = AssetDatabase.LoadAssetAtPath<Material>(floorPath);
            if (savedFloor == null) { AssetDatabase.CreateAsset(floorMat, floorPath); savedFloor = floorMat; }
            else UnityEngine.Object.DestroyImmediate(floorMat);
            floor.GetComponent<Renderer>().sharedMaterial = savedFloor;
            var key = new GameObject("LuzPrincipal").AddComponent<Light>();
            key.type = LightType.Directional; key.intensity = 1.3f;
            key.transform.rotation = Quaternion.Euler(35, -35, 0);
            var fill = new GameObject("LuzPreenchimento").AddComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = .6f;
            fill.transform.rotation = Quaternion.Euler(25, 145, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.48f, .48f, .48f);
            RenderSettings.fog = false;
            var camera = new GameObject("CameraDeInspecao").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.08f, .11f, .10f);
            camera.fieldOfView = 32;
            camera.nearClipPlane = .01f;
            camera.farClipPlane = Mathf.Max(100, bounds.size.y * 10);
            float distance = Mathf.Max(bounds.size.y, bounds.size.x) * 2.5f;
            var center = bounds.center;
            foreach (var pair in new[] { ("01-front", new Vector3(.2f,.04f,1)), ("02-back", new Vector3(-.2f,.04f,-1)), ("03-side", new Vector3(1,.04f,0)) })
            {
                camera.transform.position = center + pair.Item2.normalized * distance;
                camera.transform.LookAt(center);
                Capture(camera, pair.Item1);
            }
            var face = new Vector3(bounds.center.x, bounds.max.y - bounds.size.y * .11f, bounds.center.z);
            camera.transform.position = face + Vector3.forward * bounds.size.y * .48f;
            camera.transform.LookAt(face);
            Capture(camera, "04-face");
            camera.transform.position = center + new Vector3(.2f,.04f,1).normalized * distance;
            camera.transform.LookAt(center);
            EditorSceneManager.SaveScene(preview, Folder + "/ElisaTeste.unity");
            AssetDatabase.SaveAssets();
            report.AppendLine("INFO: Materiais de prévia em URP e texturas extraídas do FBX; nenhum rig artificial foi adicionado.");
            report.AppendLine("INFO: Personagem atual, cenas da campanha e arquivos de origem não foram substituídos.");
            report.AppendLine(deformable ? "RESULT: IMPORT_REVIEW_COMPLETE" : "RESULT: NOT_READY_FOR_HUMANOID_ANIMATION");
        }
        catch (Exception e) { report.AppendLine("FAIL: " + e); Debug.LogException(e); }
        finally
        {
            File.WriteAllText(Output + "/report.txt", report.ToString());
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (preview.IsValid() && preview.isLoaded) EditorSceneManager.CloseScene(preview, true);
            Debug.Log("Revisão da Elisa recebida: " + Output + "/report.txt");
        }
    }

    static Material MaterialFor(Material source)
    {
        if (source == null) { report.AppendLine("WARN: Slot sem material."); return null; }
        string name = source.name;
        var path = Folder + "/Materials/" + name.Replace(':', '_') + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, path); }
        string texture = name switch
        {
            "Elisa_skin" => "Elisa-skin", "Elisa_crease" => "Elisa-skin", "Elisa_apron" => "Elisa-apron", "Elisa_cloth" => "Elisa-cloth",
            "Elisa_Hair" => "Elisa-hair", "Elisa_franja" => "Elisa-franja", "Elisa_boots" => "Elisa-boots", "Elisa_eye" => "Victor_eyes", _ => null
        };
        var tex = texture == null ? null : AssetDatabase.FindAssets("t:Texture2D", new[] { Folder + "/Textures" })
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Texture2D>).FirstOrDefault(t => t.name == texture);
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", tex != null ? Color.white : name.Contains("crease") ? new Color(.32f,.16f,.12f) : new Color(.045f,.025f,.018f));
        mat.SetFloat("_Smoothness", name == "Elisa_eye" ? .55f : .18f);
        mat.SetFloat("_Cull", 0);
        if (name == "Elisa_Hair" || name == "Elisa_franja")
        { mat.SetFloat("_AlphaClip", 1); mat.SetFloat("_Cutoff", .35f); mat.EnableKeyword("_ALPHATEST_ON"); }
        if (texture != null) report.AppendLine((tex != null ? "PASS" : "WARN") + $": Textura {texture} para {name}.");
        else report.AppendLine($"INFO: {name} usa cor sólida na prévia (sem mapa associado).");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Capture(Camera camera, string name)
    {
        var target = new RenderTexture(1200, 1000, 24);
        var old = camera.targetTexture;
        var active = RenderTexture.active;
        var image = new Texture2D(1200, 1000, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1200, 1000), 0, 0); image.Apply();
            File.WriteAllBytes(Output + "/" + name + ".png", image.EncodeToPNG());
        }
        finally
        { camera.targetTexture = old; RenderTexture.active = active; UnityEngine.Object.DestroyImmediate(image); target.Release(); UnityEngine.Object.DestroyImmediate(target); }
    }
}
#endif
