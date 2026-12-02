using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Monta a metalurgia com o modelo do time (Metalurgia.fbx) e o martelo a vapor (MarteloVapor.fbx).
///
/// O mapa foi modelado em miniatura (teto a 0,93 m), então é ampliado até o teto ficar a ~3,8 m,
/// proporcional à Elisa (1,18 m). As posições de jogo abaixo estão em metros do MODELO (como no Maya)
/// e são convertidas para a cena usando duas peças de referência (Forge1 e um armazém), o que já
/// resolve escala e espelhamento de eixo da importação.
///
/// Mapa visto de cima (coordenadas do modelo):
///   x 5,5 (parede oeste, com a porta dos fundos) ... 12,3 (parede leste, forjas)
///   z -2,2 (parede sul, armazéns) ... 1,95 (parede norte, bancada)
///   colunas de madeira em (7,64;-0,83) (10,79;-0,68) (10,64;0,89) (7,52;0,70) (9,20;-0,12)
/// </summary>
public static class Act3MapLayout
{
    public const string MapModel = "Assets/BTMAct3/Modelos/Metalurgia/Metalurgia.fbx";
    public const string HammerModel = "Assets/BTMAct3/Modelos/MarteloVapor/MarteloVapor.fbx";
    const string HammerFolder = "Assets/BTMAct3/Modelos/MarteloVapor/";
    const string MapMaterials = "Assets/BTMAct3/Materials/Mapa";
    const string HammerMaterial = "Assets/BTMAct3/Materials/Act3_MarteloVapor.mat";

    const float CeilingHeight = 3.8f;   // ~3,2 × a altura da Elisa
    const float HammerHeight = 3.0f;    // martelo a vapor proporcional à Elisa

    // Peças de referência e onde estão no modelo (centro, em metros do modelo).
    const string AnchorA = "Forge1";
    static readonly Vector2 AnchorAModel = new Vector2(12.177f, 0.253f);
    const string AnchorB = "ind_wooden_crates_01_tarp1";
    static readonly Vector2 AnchorBModel = new Vector2(8.409f, -1.939f);

    public static bool Available => File.Exists(MapModel);
    public static bool HammerAvailable => File.Exists(HammerModel);

    /// <summary>Converte posições do modelo (x,z em metros do Maya) para a cena.</summary>
    public sealed class Mapper
    {
        public float sx, sz, ox, oz, scale;
        public Vector3 P(float x, float z, float y = 0f) => new Vector3(sx * x + ox, y, sz * z + oz);
        public float Yaw(float dx, float dz) => Quaternion.LookRotation(new Vector3(sx * dx, 0f, sz * dz)).eulerAngles.y;
    }

    // ==================================================================
    // Posições do jogo no modelo
    // ==================================================================
    public static readonly Vector2[] Hammers = { new Vector2(8.45f, 1.10f), new Vector2(9.95f, 0.42f), new Vector2(8.45f, -0.85f), new Vector2(10.15f, -1.15f) };
    public static readonly Vector2 PlayerSpawn = new Vector2(6.70f, 1.15f);
    public static readonly Vector2[,] GuardRoutes =
    {
        { new Vector2(7.05f, -1.05f), new Vector2(7.05f, -0.20f) },  // corredor oeste (armazéns); termina longe do início da Elisa (6,70; 1,15)
        { new Vector2(7.95f, -0.42f), new Vector2(11.35f, -0.42f) }, // corredor central (martelos)
        { new Vector2(11.55f, -1.10f), new Vector2(11.55f, 0.45f) }, // frente das forjas
    };
    public static readonly Vector2[] Workers = { new Vector2(11.25f, 1.35f), new Vector2(11.55f, 1.15f), new Vector2(11.15f, 1.08f) };
    public static readonly Vector2[] WaveSpawns = { new Vector2(9.00f, 1.50f), new Vector2(11.65f, -0.20f), new Vector2(6.95f, -0.20f), new Vector2(9.30f, -1.75f) };
    public static readonly Vector2 Door = new Vector2(5.565f, -0.85f);
    public static readonly Vector2 Exit = new Vector2(5.90f, -0.85f);
    public static readonly Vector2 ExitBeyond = new Vector2(5.62f, -0.85f);
    public static readonly Vector2 Mirror = new Vector2(6.20f, -0.95f);
    public static readonly Vector2[] Throwables =
    {
        new Vector2(6.85f, 1.20f), new Vector2(7.90f, 0.15f), new Vector2(8.90f, 0.45f), new Vector2(9.55f, -0.60f),
        new Vector2(10.35f, 0.05f), new Vector2(11.15f, -0.30f), new Vector2(7.95f, -1.35f), new Vector2(10.40f, 1.45f)
    };
    public static readonly Vector2[] Brawls = { new Vector2(9.00f, 0.95f), new Vector2(11.20f, -0.95f), new Vector2(6.90f, 0.35f) };
    static readonly Vector2[] Lamps = { new Vector2(7.2f, 0.0f), new Vector2(9.0f, 0.9f), new Vector2(9.0f, -1.0f), new Vector2(10.8f, 0.0f) };
    static readonly Vector2[] AlarmLamps = { new Vector2(7.6f, 0.0f), new Vector2(9.4f, 0.4f), new Vector2(11.0f, -0.3f) };
    static readonly Vector2[] Fires = { new Vector2(11.95f, 0.253f), new Vector2(11.95f, -0.468f) };

    // ==================================================================
    // Importação
    // ==================================================================
    public static void ConfigureImporters()
    {
        if (AssetImporter.GetAtPath(MapModel) is ModelImporter map)
        {
            bool changed = !map.addCollider || map.importAnimation || map.importCameras || map.importLights ||
                           map.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            map.addCollider = true;          // paredes, colunas e móveis bloqueiam o jogador e a NavMesh
            map.importAnimation = false;
            map.importCameras = false;
            map.importLights = false;
            map.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            if (changed) map.SaveAndReimport();
        }

        if (AssetImporter.GetAtPath(HammerModel) is ModelImporter hammer)
        {
            hammer.animationType = ModelImporterAnimationType.Legacy; // o martelo sobe e desce sozinho
            hammer.importAnimation = true;
            hammer.materialImportMode = ModelImporterMaterialImportMode.None;
            ModelImporterClipAnimation[] clips = hammer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.loopTime = true;
                clip.wrapMode = WrapMode.Loop;
            }
            hammer.clipAnimations = clips;
            hammer.SaveAndReimport();
        }

        Texture(HammerFolder + "MarteloVapor_BaseColor.png", false, true);
        Texture(HammerFolder + "MarteloVapor_Normal.png", true, false);
        Texture(HammerFolder + "MarteloVapor_MetallicSmoothness.png", false, false);

        // Texturas embutidas do mapa → materiais URP (o importador sozinho deixa tudo sem textura).
        Act3MapMaterials.Apply();
    }

    static void Texture(string path, bool normal, bool srgb)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter t)) return;
        t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.sRGBTexture = srgb;
        t.maxTextureSize = 2048;
        t.SaveAndReimport();
    }

    // ==================================================================
    // Mapa
    // ==================================================================
    public static Mapper PlaceMap(Transform parent)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(MapModel);
        GameObject map = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        map.name = "Metalurgia (modelo do time)";
        map.transform.SetParent(parent);
        map.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        float floor = TopOf(map, "Chão", "Chao", "ChÃ£o");
        float ceiling = TopOf(map, "teto");
        float scale = !float.IsNaN(floor) && !float.IsNaN(ceiling) && ceiling - floor > 0.05f
            ? CeilingHeight / (ceiling - floor) : 4f;
        map.transform.localScale = Vector3.one * scale;
        floor = TopOf(map, "Chão", "Chao", "ChÃ£o");
        map.transform.position = new Vector3(0f, float.IsNaN(floor) ? 0f : -floor, 0f);

        Vector3 a = CenterOf(map, AnchorA);
        Vector3 b = CenterOf(map, AnchorB);
        var mapper = new Mapper { scale = scale };
        mapper.sx = (a.x - b.x) / (AnchorAModel.x - AnchorBModel.x);
        mapper.ox = a.x - mapper.sx * AnchorAModel.x;
        mapper.sz = (a.z - b.z) / (AnchorAModel.y - AnchorBModel.y);
        mapper.oz = a.z - mapper.sz * AnchorAModel.y;
        if (Mathf.Abs(Mathf.Abs(mapper.sx) - scale) > scale * 0.1f || Mathf.Abs(Mathf.Abs(mapper.sz) - scale) > scale * 0.1f)
            Debug.LogWarning("ACT3_MAP: as peças de referência não bateram com a escala (" + mapper.sx + ", " + mapper.sz + " vs " + scale + "). Confira se o FBX mudou.");

        FixMaterials(map);
        Debug.Log("ACT3_MAP: mapa ampliado " + scale.ToString("0.00") + "x, eixos x" + Mathf.Sign(mapper.sx) + " z" + Mathf.Sign(mapper.sz) + ".");
        return mapper;
    }

    /// <summary>Troca materiais que o URP não entendeu (rosa/sem shader) por URP Lit com a mesma cor e textura.</summary>
    static void FixMaterials(GameObject map)
    {
        Directory.CreateDirectory(MapMaterials);
        AssetDatabase.Refresh();
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        var cache = new Dictionary<Material, Material>();
        int fixedCount = 0;
        foreach (Renderer r in map.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material source = mats[i];
                if (source != null && source.shader != null && source.shader.name.StartsWith("Universal Render Pipeline") && source.shader.isSupported)
                    continue;
                Material copy = null;
                if (source == null || !cache.TryGetValue(source, out copy))
                {
                    copy = new Material(lit) { name = source != null ? source.name : "SemMaterial" };
                    if (source != null)
                    {
                        Texture main = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap")
                            : source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
                        if (main != null) copy.SetTexture("_BaseMap", main);
                        if (source.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", source.GetColor("_BaseColor"));
                        else if (source.HasProperty("_Color")) copy.SetColor("_BaseColor", source.GetColor("_Color"));
                    }
                    copy.SetFloat("_Smoothness", 0.25f);
                    string path = AssetDatabase.GenerateUniqueAssetPath(MapMaterials + "/" + Safe(copy.name) + ".mat");
                    AssetDatabase.CreateAsset(copy, path);
                    if (source != null) cache[source] = copy;
                    fixedCount++;
                }
                mats[i] = copy;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
        if (fixedCount > 0)
            Debug.Log("ACT3_MAP: " + fixedCount + " material(is) do mapa convertidos para URP Lit em " + MapMaterials + ".");
    }

    static string Safe(string name) => string.Join("_", name.Split(Path.GetInvalidFileNameChars()));

    // ==================================================================
    // Martelos a vapor (as 4 máquinas da sabotagem)
    // ==================================================================
    public static BreakableMachine[] BuildHammers(Transform env, Mapper mp)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(HammerModel);
        Material material = HammerMat();
        Transform group = new GameObject("Martelos_a_Vapor").transform;
        group.SetParent(env);
        var machines = new List<BreakableMachine>();
        for (int i = 0; i < Hammers.Length; i++)
        {
            Vector3 position = mp.P(Hammers[i].x, Hammers[i].y);
            GameObject root = new GameObject("Martelo_Vapor_" + (i + 1));
            root.transform.SetParent(group);
            root.transform.position = position;

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.name = "Modelo";
            model.transform.SetParent(root.transform, false);
            Bounds b = Bounds(model);
            if (b.size.y > 0.01f) model.transform.localScale *= HammerHeight / b.size.y;
            b = Bounds(model);
            model.transform.position += new Vector3(position.x - b.center.x, -b.min.y, position.z - b.center.z);
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(material, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();

            // Colisor da máquina inteira (o golpe de objeto arremessado precisa acertar a raiz).
            b = Bounds(model);
            BoxCollider box = root.AddComponent<BoxCollider>();
            box.center = root.transform.InverseTransformPoint(b.center);
            box.size = b.size;

            Light light = new GameObject("Luz_Funcionando").AddComponent<Light>();
            light.transform.SetParent(root.transform);
            light.transform.position = position + Vector3.up * (HammerHeight * 0.75f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.62f, 0.3f);
            light.intensity = 2f;
            light.range = 4f;

            // O comprimento do martelo fica no eixo x do modelo, como na planta.
            root.transform.rotation = Quaternion.Euler(0f, mp.Yaw(1f, 0f) - 90f, 0f);

            BreakableMachine machine = root.AddComponent<BreakableMachine>();
            SerializedObject so = new SerializedObject(machine);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            SerializedProperty array = so.FindProperty("bodyRenderers");
            array.arraySize = renderers.Length;
            for (int r = 0; r < renderers.Length; r++)
                array.GetArrayElementAtIndex(r).objectReferenceValue = renderers[r];
            so.FindProperty("runningLight").objectReferenceValue = light;
            so.FindProperty("interactRadius").floatValue = 2.8f;
            so.ApplyModifiedPropertiesWithoutUndo();
            machines.Add(machine);
        }
        return machines.ToArray();
    }

    static Material HammerMat()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(HammerMaterial);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Act3_MarteloVapor" };
            AssetDatabase.CreateAsset(material, HammerMaterial);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(HammerFolder + "MarteloVapor_BaseColor.png"));
        material.SetColor("_BaseColor", Color.white);
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(HammerFolder + "MarteloVapor_Normal.png");
        if (normal != null)
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        Texture2D ms = AssetDatabase.LoadAssetAtPath<Texture2D>(HammerFolder + "MarteloVapor_MetallicSmoothness.png");
        if (ms != null)
        {
            material.SetTexture("_MetallicGlossMap", ms);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Smoothness", 1f);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    // ==================================================================
    // Porta dos fundos, luzes e peças soltas
    // ==================================================================
    /// <summary>Porta na parede oeste: some na escolta e deixa o vão escuro por onde os trabalhadores fogem.</summary>
    public static GameObject BuildDoor(Transform env, Mapper mp, Material wood, Material dark)
    {
        Transform group = new GameObject("Porta_dos_Fundos").transform;
        group.SetParent(env);
        Vector3 at = mp.P(Door.x, Door.y);
        GameObject hole = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hole.name = "Vao_Escuro";
        hole.transform.SetParent(group);
        hole.transform.position = at + Vector3.up * 1.3f - new Vector3(Mathf.Sign(mp.sx) * 0.06f, 0f, 0f);
        hole.transform.localScale = new Vector3(0.05f, 2.6f, 1.9f);
        hole.GetComponent<Renderer>().sharedMaterial = dark;
        Object.DestroyImmediate(hole.GetComponent<Collider>());

        GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "Portao_Fundos";
        door.transform.SetParent(group);
        door.transform.position = at + Vector3.up * 1.3f + new Vector3(Mathf.Sign(mp.sx) * 0.12f, 0f, 0f);
        door.transform.localScale = new Vector3(0.2f, 2.6f, 1.9f);
        door.GetComponent<Renderer>().sharedMaterial = wood;
        return door;
    }

    public static Light[] BuildLights(Transform env, Mapper mp)
    {
        Transform group = new GameObject("Iluminacao").transform;
        group.SetParent(env);
        float ceiling = CeilingHeight;
        foreach (Vector2 p in Lamps)
            Point(group, "Lampiao", mp.P(p.x, p.y, ceiling - 0.6f), new Color(1f, 0.72f, 0.42f), 6f, 11f, true);
        foreach (Vector2 p in Fires)
            Point(group, "Fogo_Forja", mp.P(p.x, p.y, 1.0f), new Color(1f, 0.45f, 0.15f), 4f, 6f, false);

        var alarms = new List<Light>();
        foreach (Vector2 p in AlarmLamps)
        {
            Light alarm = Point(group, "Luz_Alarme", mp.P(p.x, p.y, ceiling - 0.3f), new Color(1f, 0.12f, 0.08f), 3f, 14f, false);
            alarm.enabled = false;
            alarms.Add(alarm);
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.2f, 0.21f, 0.25f);
        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.08f, 0.09f, 0.12f);
        RenderSettings.fogDensity = 0.02f;
        return alarms.ToArray();
    }

    static Light Point(Transform parent, string name, Vector3 position, Color color, float intensity, float range, bool shadows)
    {
        Light light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent);
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = shadows ? LightShadows.Soft : LightShadows.None; // poucas luzes com sombra (evita o aviso de atlas)
        return light;
    }

    public static void BuildThrowables(Transform env, Mapper mp, Material metal)
    {
        Transform loose = new GameObject("Pecas_Arremessaveis").transform;
        loose.SetParent(env);
        foreach (Vector2 p in Throwables)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Peca_de_Ferro";
            piece.transform.SetParent(loose);
            piece.transform.position = mp.P(p.x, p.y, 0.3f);
            piece.transform.localScale = new Vector3(0.38f, 0.26f, 0.38f);
            piece.GetComponent<Renderer>().sharedMaterial = metal;
            piece.tag = "Throwable";
            piece.AddComponent<Rigidbody>().mass = 1f;
            piece.AddComponent<NoiseEmitter>();
        }
    }

    // ==================================================================
    // Utilidades
    // ==================================================================
    static IEnumerable<Renderer> Named(GameObject root, params string[] names) =>
        root.GetComponentsInChildren<Renderer>(true).Where(r => names.Contains(r.gameObject.name));

    static float TopOf(GameObject root, params string[] names)
    {
        Renderer[] found = Named(root, names).ToArray();
        return found.Length == 0 ? float.NaN : found.Max(r => r.bounds.max.y);
    }

    static Vector3 CenterOf(GameObject root, string name)
    {
        Renderer r = Named(root, name).FirstOrDefault();
        if (r == null) throw new System.Exception("Peça de referência '" + name + "' não encontrada no Metalurgia.fbx.");
        return r.bounds.center;
    }

    static Bounds Bounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(go.transform.position, Vector3.zero);
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
