using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

public static class Act3CharacterImporter
{
    public const string SourceFolder = "ModelosParaRig/Rigados";
    public const string ModelRoot = "Assets/BTMAct3/Modelos/Personagens";
    public const string PrefabFolder = "Assets/BTMAct3/Prefabs/Personagens";
    const string ControllerFolder = "Assets/BTMAct3/Animation/Personagens";
    const string KevinAnims = "Assets/Kevin Iglesias/Human Animations/Animations/";

    public sealed class Spec
    {
        public string Name;
        public bool Female;
        public string Role;
        public float ArmDownMin;
    }

    public static readonly Spec[] Characters =
    {
        new Spec { Name = "Elisa", Female = true, Role = "Jogadora na fábrica" },
        new Spec { Name = "Ethan", Female = false, Role = "Protagonista no museu (Ethan.fbx de 09/11, rig automático)" },
        new Spec { Name = "GuardaMuseu1", Female = true, Role = "Guarda do museu 1 (guarda mulher)" },
        new Spec { Name = "GuardaMuseu2", Female = false, Role = "Guarda do museu 2 (guarda-museu-2-refeito de 03/12, rig automático)" },
        new Spec { Name = "GuardaMuseu3", Female = false, Role = "Guarda do museu 3 (corpo largo, rig feito no Blender)", ArmDownMin = -42f },
        new Spec { Name = "Faxineira", Female = true, Role = "Funcionária (faxineira de 01/12, rig automático)" },
        new Spec { Name = "GuardaFabrica1", Female = false, Role = "Guarda da metalurgia 1" },
        new Spec { Name = "GuardaFabrica2", Female = false, Role = "Guarda da metalurgia 2" },
        new Spec { Name = "GuardaFabrica3", Female = false, Role = "Guarda da metalurgia 3" },
        new Spec { Name = "TrabalhadoraFabrica", Female = true, Role = "Trabalhadora da metalurgia (escolta)" },
        new Spec { Name = "TrabalhadoraTextil", Female = true, Role = "Trabalhadora da tecelagem (npc da fabrica textil de 03/12; Ato 2)" },
    };

    public static string ModelPath(string name) => ModelRoot + "/" + name + "/" + name + ".fbx";
    public static string PrefabPath(string name) => PrefabFolder + "/" + name + ".prefab";

    [MenuItem("Beyond The Mirror/Ato 3/5. Importar personagens", priority = 6)]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes.");

        var report = new StringBuilder();
        var missing = new List<string>();
        Directory.CreateDirectory(PrefabFolder);
        Directory.CreateDirectory(ControllerFolder);
        AssetDatabase.Refresh();
        RuntimeAnimatorController female = BuildController("Act3_Personagem_F", "Female", "HumanF");
        RuntimeAnimatorController male = BuildController("Act3_Personagem_M", "Male", "HumanM");

        int ok = 0;
        foreach (Spec spec in Characters)
        {
            string source = Path.Combine(SourceFolder, spec.Name + ".fbx");
            if (!File.Exists(source))
            {
                missing.Add(source);
                continue;
            }
            try
            {
                string line = Import(spec, spec.Female ? female : male, missing);
                report.AppendLine(line);
                ok++;
            }
            catch (Exception e)
            {
                report.AppendLine(spec.Name + ": ERRO " + e.Message);
                Debug.LogException(e);
            }
        }
        AssetDatabase.SaveAssets();
        foreach (Spec spec in Characters)
            if (File.Exists(PrefabPath(spec.Name)))
                AssetDatabase.ImportAsset(PrefabPath(spec.Name), ImportAssetOptions.ForceUpdate);

        BuildLibrary();

        string summary = "ACT3_CHARACTERS: " + ok + "/" + Characters.Length + " personagens importados.\n" + report;
        if (missing.Count > 0)
            summary += "\nFaltando: " + string.Join(", ", missing);
        if (ok == Characters.Length && missing.Count == 0)
            Debug.Log(summary.Replace("ACT3_CHARACTERS:", "ACT3_CHARACTERS_OK:"));
        else
            Debug.LogWarning(summary);
    }

    public const string LibraryPath = "Assets/BTMAct3/Resources/TeamCharacterLibrary.asset";
    public const string OfficialElisaPath = "Assets/Characters/Elisa/Elisa.prefab";

    [MenuItem("Beyond The Mirror/Ato 3/5b. Atualizar biblioteca de personagens", priority = 7)]
    public static void BuildLibrary()
    {
        var library = AssetDatabase.LoadAssetAtPath<TeamCharacterLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<TeamCharacterLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        var entries = new List<TeamCharacterLibrary.Entry>();
        foreach (Spec spec in Characters)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(spec.Name));
            if (prefab != null) entries.Add(new TeamCharacterLibrary.Entry { name = spec.Name, prefab = prefab });
        }
        GameObject official = AssetDatabase.LoadAssetAtPath<GameObject>(OfficialElisaPath);
        if (official != null) entries.Add(new TeamCharacterLibrary.Entry { name = "ElisaOficial", prefab = official });
        library.characters = entries.ToArray();
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        Debug.Log("TEAM_LIBRARY_OK: " + entries.Count + " personagens em " + LibraryPath);
    }

    public const string TestScene = "Assets/BTMAct3/Scenes/Act3_Teste_Personagens.unity";

    [MenuItem("Beyond The Mirror/Ato 3/5c. Montar cena de teste dos personagens", priority = 8)]
    public static void BuildTestScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new Exception("Saia do Play Mode antes.");
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        AssetDatabase.DeleteAsset(TestScene);
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects, UnityEditor.SceneManagement.NewSceneMode.Single);
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Chao";
        ground.transform.localScale = new Vector3(2f, 1f, 2f);
        var floor = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        floor.SetColor("_BaseColor", new Color(0.35f, 0.36f, 0.38f));
        ground.GetComponent<Renderer>().sharedMaterial = floor;
        for (int i = 0; i < Characters.Length; i++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(Characters[i].Name));
            if (prefab == null) continue;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(new Vector3((i - (Characters.Length - 1) * 0.5f) * 1.25f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f));
        }
        Camera cam = Camera.main;
        cam.transform.SetPositionAndRotation(new Vector3(0f, 1.1f, -6.2f), Quaternion.Euler(4f, 0f, 0f));
        cam.fieldOfView = 45f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.17f, 0.2f);
        Light light = Object.FindAnyObjectByType<Light>();
        light.transform.rotation = Quaternion.Euler(35f, 160f, 0f);
        light.intensity = 1.6f;
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, TestScene);
        Debug.Log("ACT3_CHARACTERS: cena de teste montada em " + TestScene + " (dê Play para ver as animações).");
    }

    static string Import(Spec spec, RuntimeAnimatorController controller, List<string> missing)
    {
        string folder = ModelRoot + "/" + spec.Name;
        string textures = folder + "/Texturas";
        string materials = folder + "/Materiais";
        string model = ModelPath(spec.Name);

        string source = Path.Combine(SourceFolder, spec.Name + ".fbx");
        bool replaced = File.Exists(model) && (new FileInfo(model).Length != new FileInfo(source).Length ||
                        File.GetLastWriteTimeUtc(source) > File.GetLastWriteTimeUtc(model));
        bool changed = !File.Exists(model) || replaced;
        if (replaced)
        {
            AssetDatabase.DeleteAsset(textures);
            AssetDatabase.DeleteAsset(materials);
        }
        Directory.CreateDirectory(textures);
        Directory.CreateDirectory(materials);
        if (changed)
            File.Copy(source, model, true);
        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(model, ImportAssetOptions.ForceUpdate);

        var importer = (ModelImporter)AssetImporter.GetAtPath(model);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importAnimation = false;
        importer.importBlendShapes = true;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        if (replaced)
        {
            importer.humanDescription = new HumanDescription();
            importer.autoGenerateAvatarMappingIfUnspecified = true;
            foreach (var remap in importer.GetExternalObjectMap().Keys.ToArray())
                importer.RemoveRemap(remap);
        }
        importer.SaveAndReimport();

        if (Directory.GetFiles(textures).All(f => f.EndsWith(".meta")))
        {
            importer.ExtractTextures(textures);
            AssetDatabase.Refresh();
        }
        importer = (ModelImporter)AssetImporter.GetAtPath(model);
        foreach (var remap in importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).ToArray())
            importer.RemoveRemap(remap);
        importer.SaveAndReimport();
        Act3CharacterMaterialProbe.Found.TryGetValue(model, out var probe);
        probe ??= new Dictionary<string, Act3CharacterMaterialProbe.Info>();

        string[] textureFiles = Directory.GetFiles(textures).Where(f => !f.EndsWith(".meta"))
            .Select(f => f.Replace('\\', '/')).ToArray();

        importer = (ModelImporter)AssetImporter.GetAtPath(model);
        string[] embedded = AssetDatabase.LoadAllAssetsAtPath(model).OfType<Material>().Select(m => m.name)
            .Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).Select(k => k.name))
            .Distinct().ToArray();
        var notes = new List<string>();
        foreach (string matName in embedded)
        {
            probe.TryGetValue(matName, out var info);
            string texture = FindTexture(textureFiles, info?.BaseTexture) ?? GuessTexture(textureFiles, matName);
            if (texture == null && info?.BaseTexture != null)
                missing.Add(spec.Name + "/" + matName + " → " + info.BaseTexture);
            Material material = BuildMaterial(materials, matName, texture, info, notes);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), matName), material);
        }
        importer.SaveAndReimport();
        var wanted = importer.GetExternalObjectMap().Where(k => k.Key.type == typeof(Material)).ToArray();
        for (int attempt = 0; attempt < 3; attempt++)
        {
            var check = (ModelImporter)AssetImporter.GetAtPath(model);
            var map = check.GetExternalObjectMap();
            if (wanted.All(w => map.TryGetValue(w.Key, out var o) && o == w.Value))
                break;
            System.Threading.Thread.Sleep(500);
            foreach (var w in wanted)
                check.AddRemap(w.Key, w.Value);
            check.SaveAndReimport();
            if (attempt == 2)
                missing.Add(spec.Name + " (materiais não gravados no .meta)");
        }

        if (spec.ArmDownMin < 0f)
        {
            importer = (ModelImporter)AssetImporter.GetAtPath(model);
            HumanDescription description = importer.humanDescription;
            HumanBone[] bones = description.human;
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i].humanName != "LeftUpperArm" && bones[i].humanName != "RightUpperArm")
                    continue;
                HumanBodyBones forearm = bones[i].humanName == "LeftUpperArm" ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm;
                string forearmName = bones.FirstOrDefault(b => b.humanName == forearm.ToString()).boneName;
                Transform upper = FindBone(asset.transform, bones[i].boneName.Split(':').Last());
                Transform lower = forearmName != null ? FindBone(asset.transform, forearmName.Split(':').Last()) : null;
                float length = upper != null && lower != null ? Vector3.Distance(upper.position, lower.position) : 0.3f;
                bones[i].limit = new HumanLimit
                {
                    useDefaultValues = false,
                    min = new Vector3(-90f, -100f, spec.ArmDownMin),
                    max = new Vector3(90f, 100f, 100f),
                    center = Vector3.zero,
                    axisLength = length,
                };
            }
            description.human = bones;
            importer.humanDescription = description;
            importer.SaveAndReimport();
        }

        Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(model).OfType<Avatar>().FirstOrDefault();
        bool avatarOk = avatar != null && avatar.isValid && avatar.isHuman;
        if (!avatarOk)
            throw new Exception("Avatar inválido (confira o rig no Mixamo).");

        float height = BuildPrefab(spec, model, avatar, controller);
        return spec.Name + ": Avatar ok, " + embedded.Length + " materiais (" + string.Join(", ", notes) + "), altura " +
               height.ToString("0.00") + " m";
    }

    static string FindTexture(string[] files, string wanted)
    {
        if (string.IsNullOrEmpty(wanted))
            return null;
        string exact = files.FirstOrDefault(f => Path.GetFileName(f).Equals(wanted, StringComparison.OrdinalIgnoreCase));
        if (exact != null)
            return exact;
        string stem = Path.GetFileNameWithoutExtension(wanted);
        return files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Equals(stem, StringComparison.OrdinalIgnoreCase));
    }

    static string GuessTexture(string[] files, string material)
    {
        string key = Key(material);
        string best = null;
        int bestScore = 0;
        foreach (string f in files)
        {
            string tk = Key(Path.GetFileNameWithoutExtension(f));
            int score = tk == key ? 100 : tk.Contains(key) || key.Contains(tk) ? 50 : 0;
            if (score > bestScore) { bestScore = score; best = f; }
        }
        return best;
    }

    static string Key(string s) => Regex.Replace(s.ToLowerInvariant(), "[^a-z]", "");

    static bool IsCutout(string material, string texture)
    {
        string s = (material + " " + Path.GetFileName(texture ?? "")).ToLowerInvariant();
        return s.Contains("hair") || s.Contains("cabelo") || s.Contains("franja") || s.Contains("lash") ||
               s.Contains("cilio") || s.Contains("brow") || s.Contains("sobrancelha");
    }

    static Material BuildMaterial(string folder, string name, string texturePath, Act3CharacterMaterialProbe.Info info, List<string> notes)
    {
        string path = folder + "/" + Safe(name) + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (material == null)
        {
            material = new Material(lit) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = lit;

        string lower = name.ToLowerInvariant();
        bool eye = lower.Contains("eye") && !lower.Contains("lash") && !lower.Contains("brow");

        Texture2D baseMap = null;
        if (texturePath != null)
        {
            if (AssetImporter.GetAtPath(texturePath) is TextureImporter t)
            {
                bool cutout = IsCutout(name, texturePath);
                bool dirty = false;
                if (t.maxTextureSize > 2048) { t.maxTextureSize = 2048; dirty = true; }
                if (cutout && !t.alphaIsTransparency && t.DoesSourceTextureHaveAlpha()) { t.alphaIsTransparency = true; dirty = true; }
                if (dirty) t.SaveAndReimport();
            }
            baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        }
        material.SetTexture("_BaseMap", baseMap);
        material.SetTexture("_MainTex", baseMap);
        Color color = baseMap != null ? Color.white : info != null && info.HasBaseColor ? info.BaseColor : new Color(0.8f, 0.8f, 0.8f);
        if (baseMap == null && (name.ToLowerInvariant().Contains("shoe") || name.ToLowerInvariant().Contains("sapato")))
            color = new Color(0.06f, 0.05f, 0.05f);
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);

        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", eye ? 0.75f : lower.Contains("skin") ? 0.35f : 0.2f);

        bool clip = IsCutout(name, texturePath);
        material.SetFloat("_AlphaClip", clip ? 1f : 0f);
        material.SetFloat("_Cutoff", 0.45f);
        material.SetFloat("_Cull", 0f);
        material.SetFloat("_Surface", 0f);
        if (clip)
        {
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            material.SetOverrideTag("RenderType", "TransparentCutout");
            notes.Add(name + " recorte");
        }
        else
        {
            material.DisableKeyword("_ALPHATEST_ON");
            material.renderQueue = -1;
            material.SetOverrideTag("RenderType", "");
        }
        if (baseMap == null)
            notes.Add(name + " sem textura");
        EditorUtility.SetDirty(material);
        return material;
    }

    static float BuildPrefab(Spec spec, string modelPath, Avatar avatar, RuntimeAnimatorController controller)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        try
        {
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = spec.Name;
            Act3EyeBuilder.Apply(instance, ModelRoot + "/" + spec.Name);
            Animator animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            Act3CharacterFit fit = instance.GetComponent<Act3CharacterFit>() ?? instance.AddComponent<Act3CharacterFit>();
            SerializedObject so = new SerializedObject(fit);
            so.FindProperty("matchPlayerHeight").boolValue = false;
            so.FindProperty("fixedHeight").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();

            foreach (SkinnedMeshRenderer r in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.updateWhenOffscreen = true;
                r.skinnedMotionVectors = true;
            }

            float height = 0f;
            Transform head = FindBone(instance.transform, "Head");
            if (head != null)
                height = (head.position.y - instance.transform.position.y) * 1.12f;

            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath(spec.Name));
            return height;
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    static Transform FindBone(Transform root, string suffix)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name.EndsWith(":" + suffix) || t.name == suffix)
                return t;
        return null;
    }

    static RuntimeAnimatorController BuildController(string name, string gender, string prefix)
    {
        string path = ControllerFolder + "/" + name + ".controller";
        AnimationClip idle = Clip(KevinAnims + gender + "/Idles/" + prefix + "@Idle01.fbx");
        AnimationClip walk = Clip(KevinAnims + gender + "/Movement/Walk/" + prefix + "@Walk01_Forward.fbx");
        AssetDatabase.DeleteAsset(path);
        AnimatorController c = AnimatorController.CreateAnimatorControllerAtPath(path);
        c.AddParameter("Speed", AnimatorControllerParameterType.Float);
        AnimatorStateMachine sm = c.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Parado");
        idleState.motion = idle;
        AnimatorState walkState = sm.AddState("Andar", new Vector3(300f, 0f, 0f));
        walkState.motion = walk;
        sm.defaultState = idleState;
        var toWalk = idleState.AddTransition(walkState);
        toWalk.hasExitTime = false;
        toWalk.duration = 0.2f;
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        var toIdle = walkState.AddTransition(idleState);
        toIdle.hasExitTime = false;
        toIdle.duration = 0.25f;
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        EditorUtility.SetDirty(c);
        return c;
    }

    static AnimationClip Clip(string path)
    {
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview"));
        if (clip == null)
            throw new Exception("Animação não encontrada: " + path);
        return clip;
    }

    static string Safe(string name) => string.Join("_", name.Split(Path.GetInvalidFileNameChars()));
}
