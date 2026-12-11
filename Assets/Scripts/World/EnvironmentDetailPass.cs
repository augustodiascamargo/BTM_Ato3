using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Os detalhes não recebem colisores para não alterar as rotas do cenário.
public sealed class EnvironmentDetailPass : MonoBehaviour
{
    private readonly List<Object> owned = new List<Object>();
    private Material brass, dark, ivory, glow;

    public static void Museum(Transform architecture, bool night)
    {
        if (architecture.Find("Acabamento_Visual") != null)
            return;
        var pass = Create(architecture);
        pass.BuildMuseum(night);
    }

    public static void Industrial(Transform architecture, bool dream)
    {
        if (architecture.Find("Acabamento_Visual") != null)
            return;
        var pass = Create(architecture);
        pass.BuildIndustrial(dream);
    }

    private static EnvironmentDetailPass Create(Transform parent)
    {
        var root = new GameObject("Acabamento_Visual");
        root.transform.SetParent(parent, false);
        var pass = root.AddComponent<EnvironmentDetailPass>();
        pass.brass = pass.Material("Latao_Escovado", new Color(.57f, .39f, .17f), .65f, .38f);
        pass.dark = pass.Material("Madeira_Escura", new Color(.095f, .12f, .14f), .12f, .3f);
        pass.ivory = pass.Material("Pedra_Marfim", new Color(.64f, .59f, .49f), .05f, .28f);
        pass.glow = pass.Material("Vidro_Iluminado", new Color(1f, .78f, .43f), 0, .4f);
        pass.glow.EnableKeyword("_EMISSION");
        pass.glow.SetColor("_EmissionColor", new Color(1f, .64f, .27f) * 2.2f);
        return pass;
    }

    private void BuildMuseum(bool night)
    {
        // Panels follow the existing wall bounds, including both sides of the corridors.
        var walls = transform.parent.GetComponentsInChildren<MeshRenderer>();
        foreach (var wall in walls)
        {
            string n = wall.name;
            if (!(n.StartsWith("Parede_") || n.Contains("_Parede_") || n.StartsWith("Fachada_")))
                continue;
            Vector3 p = wall.transform.localPosition;
            Vector3 s = wall.transform.localScale;
            bool alongX = s.x > s.z;
            Vector3 trimSize = alongX ? new Vector3(s.x, .13f, s.z + .10f) : new Vector3(s.x + .10f, .13f, s.z);
            Box("Rodape", new Vector3(p.x, .16f, p.z), new Vector3(trimSize.x, .3f, trimSize.z), dark);
            Box("Friso_Boiserie", new Vector3(p.x, 1.35f, p.z), trimSize, brass);
            Box("Cornija", new Vector3(p.x, s.y - .18f, p.z), trimSize + new Vector3(.08f, .08f, .08f), ivory);
            float length = alongX ? s.x : s.z;
            int count = Mathf.FloorToInt(length / 3f);
            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * .5f) * 3f;
                Box(
                    "Montante_Boiserie",
                    new Vector3(p.x + (alongX ? offset : 0), .78f, p.z + (alongX ? 0 : offset)),
                    alongX ? new Vector3(.06f, 1.05f, s.z + .07f) : new Vector3(s.x + .07f, 1.05f, .06f),
                    brass);
            }
        }

        var floor = transform.parent.Find("Piso_Geral");
        if (floor != null)
        {
            var stone = Material("Marmore_Ladrilhado", new Color(.48f, .47f, .45f), .12f, .5f);
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, true)
            {
                name = "Veios_Pedra",
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 4
            };
            owned.Add(texture);
            var pixels = new Color[128 * 128];
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float noise = Mathf.PerlinNoise(x * .055f, y * .055f);
                    float vein = Mathf.Pow(Mathf.Abs(Mathf.Sin((x + y * .6f) * .095f + noise * 5f)), 18f);
                    float value = x < 2 || y < 2 ? .35f : .82f - vein * .15f + noise * .12f;
                    pixels[y * 128 + x] = new Color(value, value, value, 1);
                }

            texture.SetPixels(pixels);
            texture.Apply(true, true);
            stone.mainTexture = texture;
            stone.mainTextureScale = new Vector2(24, 18);
            floor.GetComponent<Renderer>().sharedMaterial = stone;
        }

        // A thin gold rim, with the stone mosaic above it rather than hidden underneath.
        var mosaic = transform.parent.Find("Campo_Mosaico");
        if (mosaic != null)
            mosaic.localPosition = new Vector3(0, .115f, 3);
        for (int i = 0; i < 5; i++)
        {
            float x = -9 + i * 4.5f;
            if (Mathf.Abs(x) < 2)
                continue;
            // Existing canvas sat behind its solid frame; move it to the visible face.
            foreach (Transform item in transform.parent)
                if (item.name == "Quadro_Galeria" && Mathf.Abs(item.localPosition.x - x) < .1f)
                    item.localPosition = new Vector3(x, 2.9f, -22.35f);
            Box("Paisagem_Obra", new Vector3(x, 2.68f, -22.27f), new Vector3(1.24f, .25f, .025f), dark);
            Shape("Sol_Obra", PrimitiveType.Sphere, new Vector3(x + .25f, 3.18f, -22.26f), new Vector3(.3f, .3f, .025f), brass);
            Box("Legenda_Obra", new Vector3(x, 1.97f, -22.25f), new Vector3(.5f, .12f, .04f), ivory);
        }

        // Pendants cast shadows from inside the roof, so the ceiling cannot block the key light.
        for (int i = 0; i < 6; i++)
        {
            float x = i % 2 == 0 ? -8f : 8f;
            float z = -15f + (i / 2) * 14f;
            Box("Haste_Lustre", new Vector3(x, 5.85f, z), new Vector3(.045f, .9f, .045f), brass);
            Shape("Cupula_Lustre", PrimitiveType.Cylinder, new Vector3(x, 5.37f, z), new Vector3(1.15f, .09f, 1.15f), dark);
            Shape("Difusor_Lustre", PrimitiveType.Cylinder, new Vector3(x, 5.27f, z), new Vector3(.9f, .035f, .9f), glow);
            Spot(new Vector3(x, 5.15f, z), Vector3.down, night ? 8f : 15f, 18f, 108f, i < 4);
            Fill(new Vector3(x, 4.5f, z), night ? 2.8f : 4.5f, 12f, new Color(1f, .91f, .77f));
        }

        Spot(new Vector3(0, 5.6f, 13f), new Vector3(0, -2.8f, 3.7f), night ? 8 : 13, 14, 65, true);
        Fill(new Vector3(-18.8f, 3.8f, -8f), night ? 3f : 5f, 12f, new Color(1f, .90f, .76f));
        Fill(new Vector3(18.8f, 3.8f, -8f), night ? 3f : 5f, 12f, new Color(1f, .90f, .76f));
        Fill(new Vector3(24f, 4f, 15.5f), night ? 3f : 5f, 11f, new Color(1f, .90f, .76f));
        // Narrow runners reinforce the paths without covering the central medallion.
        var velvet = Material("Veludo_Vinho", new Color(.19f, .055f, .09f), 0, .12f);
        Box("Passadeira_Recepcao", new Vector3(0, .025f, -12f), new Vector3(3.2f, .025f, 10.5f), velvet);
        for (int side = -1; side <= 1; side += 2)
            Box("Borda_Passadeira", new Vector3(side * 1.48f, .043f, -12), new Vector3(.045f, .009f, 10.3f), brass);
        var ink = Material("Pintura_Petroleo", new Color(.10f, .23f, .25f), 0, .18f);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 6.4f;
            Box("Moldura_Painel_Historico", new Vector3(x, 2.95f, 17.02f), new Vector3(3.4f, 2.55f, .12f), brass);
            Box("Tela_Painel_Historico", new Vector3(x, 2.95f, 16.94f), new Vector3(3.18f, 2.33f, .055f), ink);
            Shape("Lua_Pintura", PrimitiveType.Sphere, new Vector3(x + .8f, 3.54f, 16.89f), new Vector3(.66f, .66f, .025f), ivory);
            for (int building = 0; building < 5; building++)
            {
                float height = .45f + (building % 3) * .22f;
                Box(
                    "Silhueta_Fabrica_Pintura",
                    new Vector3(x - 1.2f + building * .57f, 2.01f + height * .5f, 16.88f),
                    new Vector3(.51f, height, .03f),
                    dark);
                Box("Chamine_Pintura", new Vector3(x - 1.02f + building * .57f, 2.5f + height * .5f, 16.88f), new Vector3(.08f, .7f, .03f), dark);
            }

            Box("Placa_Curadoria", new Vector3(x, 1.42f, 16.93f), new Vector3(1.9f, .28f, .04f), dark);
            var caption = new GameObject("Legenda_Curadoria", typeof(TMPro.TextMeshPro));
            caption.transform.SetParent(transform, false);
            caption.transform.localPosition = new Vector3(x, 1.42f, 16.88f);
            var label = caption.GetComponent<TMPro.TextMeshPro>();
            label.font = A1ProjectFonts.Body;
            label.fontSize = 1.3f;
            label.color = new Color(.8f, .72f, .52f);
            label.text = side < 0 ? "01  /  MEMÓRIA INDUSTRIAL" : "02  /  ECOS DO PASSADO";
            label.alignment = TMPro.TextAlignmentOptions.Center;
            WorldSignText.Fit(label, new Vector2(1.7f, .20f));
            Spot(new Vector3(x, 5.3f, 15), new Vector3(0, -2.5f, 1.9f), night ? 5f : 9f, 10, 65, false);
        }

        // Turn the library blocks into shelves with individually bound volumes.
        for (int shelf = 0; shelf < 4; shelf++)
        {
            float x = 18.65f + shelf % 2 * 8;
            float z = 11 + shelf / 2 * 7;
            for (int row = 0; row < 3; row++)
            {
                Box("Prateleira", new Vector3(x - .1f, .45f + row * .78f, z), new Vector3(.55f, .07f, 3.65f), brass);
                for (int book = 0; book < 10; book++)
                    Box(
                        "Lombada_Livro",
                        new Vector3(x - .12f, .73f + row * .78f, z - 1.55f + book * .33f),
                        new Vector3(.44f, .42f + (book % 3) * .06f, .23f),
                        book % 3 == 0 ? velvet : book % 3 == 1 ? ivory : ink);
            }
        }

        StartCoroutine(CaptureReflection());
    }

    private void BuildIndustrial(bool dream)
    {
        float wallX = dream ? 16.6f : 27.8f;
        float length = dream ? 22f : 54f;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int level = 0; level < 2; level++)
            {
                var pipe = Shape(
                    "Tubulacao_Industrial",
                    PrimitiveType.Cylinder,
                    new Vector3(side * wallX, 3.4f + level * .45f, 0),
                    new Vector3(.16f, length * .5f, .16f),
                    brass);
                pipe.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }

            for (int i = -2; i <= 2; i++)
            {
                float z = i * (dream ? 4.2f : 10f);
                Box("Suporte_Tubulacao", new Vector3(side * wallX, 3.65f, z), new Vector3(.27f, .85f, .12f), dark);
                Box("Arandela_Industrial", new Vector3(side * (wallX - .2f), 4.5f, z), new Vector3(.3f, .55f, .38f), glow);
                if (i % 2 == 0)
                    Spot(new Vector3(side * (wallX - .55f), 4.4f, z), new Vector3(-side * .45f, -1, 0), 10f, 18, 90, i == 0);
            }
        }

        if (dream)
        {
            // Raised machine housings, flywheels and gauges break up the original solid blocks.
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 5.4f;
                Box("Cabecote_Maquina", new Vector3(x, 2.25f, 1.4f), new Vector3(2.9f, .28f, 4.8f), dark);
                for (int rib = 0; rib < 6; rib++)
                    Box("Aleta_Maquina", new Vector3(x - 1.15f + rib * .46f, 2.45f, 1.4f), new Vector3(.09f, .2f, 4.5f), brass);
                var wheel = Shape("Volante_Maquina", PrimitiveType.Cylinder, new Vector3(x, 1.3f, -1.6f), new Vector3(1.05f, .09f, 1.05f), dark);
                wheel.transform.localRotation = Quaternion.Euler(90, 0, 0);
                Shape("Eixo_Volante", PrimitiveType.Sphere, new Vector3(x, 1.3f, -1.73f), new Vector3(.24f, .24f, .12f), brass);
                Box("Painel_Manometro", new Vector3(x + .9f, 1.55f, -1.6f), new Vector3(.5f, .62f, .1f), brass);
                Shape("Mostrador", PrimitiveType.Sphere, new Vector3(x + .9f, 1.65f, -1.68f), new Vector3(.33f, .33f, .04f), ivory);
                Box("Ponteiro", new Vector3(x + .9f, 1.68f, -1.71f), new Vector3(.025f, .2f, .02f), dark);
            }

            Spot(new Vector3(-5, 5.8f, -3), new Vector3(.2f, -1, .45f), 28, 22, 105, true);
            Spot(new Vector3(6, 5.8f, 4), new Vector3(-.3f, -1, .2f), 24, 20, 100, true);
            Fill(new Vector3(0, 4f, -4), 7f, 19f, new Color(1f, .83f, .64f));
            Fill(new Vector3(4, 3.7f, 6), 5f, 13f, new Color(.60f, .79f, 1f));
            var mirror = transform.parent.Find("Espelho_Antigo");
            if (mirror != null)
            {
                var material = Material("Reflexo_Onirico", new Color(.17f, .42f, .49f), .65f, .9f);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(.08f, .36f, .48f) * 1.4f);
                mirror.GetComponent<Renderer>().sharedMaterial = material;
            }
        }
        else
        {
            for (int side = -1; side <= 1; side += 2)
                for (int row = -1; row <= 1; row += 2)
                    Fill(new Vector3(side * 12f, 5f, row * 12f), 5f, 22f, new Color(1f, .88f, .71f));
        }
    }

    private Material Material(string label, Color color, float metallic, float smoothness)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
        {
            name = label,
            color = color,
            enableInstancing = true
        };
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        owned.Add(material);
        return material;
    }

    private GameObject Box(string label, Vector3 position, Vector3 scale, Material material) => Shape(label, PrimitiveType.Cube, position, scale, material);

    private GameObject Shape(string label, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = label;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        var collider = go.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        return go;
    }

    private void Spot(Vector3 position, Vector3 direction, float intensity, float range, float angle, bool shadows)
    {
        var go = new GameObject("Luz_Arquitetonica");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.LookRotation(direction);
        var light = go.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = new Color(1f, .83f, .61f);
        light.intensity = intensity;
        light.range = range * transform.lossyScale.x;
        light.spotAngle = angle;
        light.innerSpotAngle = angle * .55f;
        light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        light.shadowBias = .025f;
        light.shadowNormalBias = .15f;
        light.shadowResolution = LightShadowResolution.Medium;
        light.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier = 1;
    }

    // Broad bounce-light approximation; keep shadows on the existing key lights
    // rather than allocating another six shadow maps for each point light.
    private void Fill(Vector3 position, float intensity, float range, Color color)
    {
        var go = new GameObject("Luz_Preenchimento");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = position;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range * transform.lossyScale.x;
        light.shadows = LightShadows.None;
    }

    private System.Collections.IEnumerator CaptureReflection()
    {
        yield return null;
        var go = new GameObject("Reflexos_Galeria");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0, 2.8f, 1);
        var probe = go.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.resolution = 128;
        probe.size = new Vector3(62, 14, 48);
        probe.boxProjection = true;
        probe.intensity = .65f;
        probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
        probe.backgroundColor = RenderSettings.ambientEquatorColor;
        probe.RenderProbe();
    }

    private void OnDestroy()
    {
        foreach (var asset in owned)
            if (asset != null)
                Destroy(asset);
    }
}
