using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Detalhes industriais para o cenário temporário. Não altera a planta nem cria colisões.
/// Instalar no controlador da missão e chamar Build(transform) após construir a fábrica.
/// </summary>
public sealed class Act2FactoryAtmosphere : MonoBehaviour
{
    private readonly List<Material> materials = new List<Material>();
    private readonly List<Transform> wheels = new List<Transform>();
    private Transform decor;
    private AudioClip machineHum;
    private AudioSource source;

    public void Build(Transform factoryRoot)
    {
        if (decor != null) return;
        decor = new GameObject("Detalhes_Industriais").transform;
        decor.SetParent(factoryRoot, false);
        var iron = MakeMaterial(new Color(0.13f, 0.17f, 0.18f), 0.65f);
        var brass = MakeMaterial(new Color(0.46f, 0.30f, 0.13f), 0.55f);
        var wood = MakeMaterial(new Color(0.32f, 0.19f, 0.10f), 0f);
        var cloth = MakeMaterial(new Color(0.62f, 0.57f, 0.43f), 0f);
        var lamp = MakeMaterial(new Color(0.9f, 0.7f, 0.37f), 0f, new Color(0.9f, 0.55f, 0.18f));
        var glass = MakeMaterial(new Color(0.34f, 0.42f, 0.45f), 0.1f, new Color(0.12f, 0.17f, 0.20f));

        for (int i = 0; i < 3; i++)
        {
            float machineZ = -13 + i * 4;
            // Todos os detalhes se prendem aos blocos de máquinas já existentes.
            Part("Base_Maquina", PrimitiveType.Cube, new Vector3(-10, 0.12f, machineZ), new Vector3(4.05f, 0.24f, 2.05f), iron);
            Part("Cilindro_Vapor", PrimitiveType.Cylinder, new Vector3(-10, 3.15f, machineZ), new Vector3(1.1f, 0.35f, 1.1f), iron);
            Part("Saida_Vapor", PrimitiveType.Cylinder, new Vector3(-10, 3.85f, machineZ), new Vector3(0.24f, 0.4f, 0.24f), brass);
            Wheel(new Vector3(-7.94f, 1.6f, machineZ), iron, brass);
            for (int rivet = 0; rivet < 4; rivet++)
                Part("Rebite_Maquina", PrimitiveType.Sphere, new Vector3(-7.97f, 0.5f + rivet * 0.6f, machineZ - 0.8f), Vector3.one * 0.12f, brass);

            float lineZ = -8 + i * 5;
            // Carretéis e travessas identificam as linhas como teares, sem ocupar corredores.
            Part("Travessa_Tear", PrimitiveType.Cube, new Vector3(9, 3.2f, lineZ), new Vector3(7.6f, 0.18f, 0.18f), wood);
            Part("Suporte_Tear_Esquerdo", PrimitiveType.Cube, new Vector3(5.3f, 2.8f, lineZ), new Vector3(0.18f, 0.85f, 0.25f), wood);
            Part("Suporte_Tear_Direito", PrimitiveType.Cube, new Vector3(12.7f, 2.8f, lineZ), new Vector3(0.18f, 0.85f, 0.25f), wood);
            for (int spool = 0; spool < 6; spool++)
            {
                float x = 6 + spool * 1.2f;
                Part("Carretel", PrimitiveType.Cylinder, new Vector3(x, 2.64f, lineZ), new Vector3(0.43f, 0.24f, 0.43f), cloth);
                Part("Eixo_Carretel", PrimitiveType.Cylinder, new Vector3(x, 2.68f, lineZ), new Vector3(0.12f, 0.34f, 0.12f), wood);
            }
            Part("Tecido_Bancada", PrimitiveType.Cube, new Vector3(13.8f, 1.63f, -12 + i * 5), new Vector3(1.6f, 0.06f, 1.5f), cloth);
        }

        // Tubos junto às paredes e acima da circulação.
        var pipe = Part("Tubulacao_Oeste", PrimitiveType.Cylinder, new Vector3(-15.45f, 5.7f, -5), new Vector3(0.2f, 17, 0.2f), iron);
        pipe.localRotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < 4; i++)
        {
            float z = -16 + i * 7;
            Part("Abracadeira_Tubo", PrimitiveType.Cube, new Vector3(-15.45f, 5.7f, z), new Vector3(0.4f, 0.4f, 0.16f), brass);
            Window(new Vector3(15.74f, 5.4f, z), iron, glass);
        }
        for (int i = 0; i < 3; i++)
        {
            Lamp(new Vector3(0, 6.7f, -14 + i * 14), iron, lamp, i != 1);
        }
        Lamp(new Vector3(9, 7.3f, 24), iron, lamp, false);

        // Marcas curtas no piso orientam o corredor principal sem indicar a solução furtiva.
        for (int i = 0; i < 6; i++)
        {
            float z = -17 + i * 4;
            Part("Faixa_Circulacao_E", PrimitiveType.Cube, new Vector3(-1.9f, 0.012f, z), new Vector3(0.08f, 0.02f, 1.1f), brass);
            Part("Faixa_Circulacao_D", PrimitiveType.Cube, new Vector3(1.9f, 0.012f, z), new Vector3(0.08f, 0.02f, 1.1f), brass);
        }
        if (Application.isPlaying) CreateHum();
    }

    private void Wheel(Vector3 position, Material iron, Material brass)
    {
        var pivot = new GameObject("Volante_Em_Movimento").transform;
        pivot.SetParent(decor, false); pivot.localPosition = position;
        pivot.localRotation = Quaternion.Euler(0, 90, 0);
        var disk = Part("Disco_Volante", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.25f, 0.04f, 1.25f), iron, pivot);
        disk.localRotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < 4; i++)
        {
            var spoke = Part("Raio_Volante", PrimitiveType.Cube, new Vector3(0, 0, 0.05f), new Vector3(1.16f, 0.07f, 0.05f), brass, pivot);
            spoke.localRotation = Quaternion.Euler(0, 0, 45 * i);
        }
        Part("Centro_Volante", PrimitiveType.Sphere, new Vector3(0, 0, 0.09f), Vector3.one * 0.19f, brass, pivot);
        wheels.Add(pivot);
    }

    private void Window(Vector3 position, Material iron, Material glass)
    {
        Part("Janela_Alta", PrimitiveType.Cube, position, new Vector3(0.06f, 2.5f, 3), glass);
        Part("Caixilho_Vertical", PrimitiveType.Cube, position + Vector3.left * 0.05f, new Vector3(0.08f, 2.6f, 0.1f), iron);
        Part("Caixilho_Horizontal", PrimitiveType.Cube, position + Vector3.left * 0.05f, new Vector3(0.08f, 0.1f, 3.1f), iron);
    }

    private void Lamp(Vector3 position, Material iron, Material glow, bool addLight)
    {
        Part("Haste_Luminaria", PrimitiveType.Cylinder, position + Vector3.up * 0.35f, new Vector3(0.05f, 0.35f, 0.05f), iron);
        Part("Cúpula_Luminaria", PrimitiveType.Cylinder, position, new Vector3(0.75f, 0.12f, 0.75f), iron);
        Part("Vidro_Luminaria", PrimitiveType.Sphere, position + Vector3.down * 0.16f, new Vector3(0.45f, 0.17f, 0.45f), glow);
        if (!addLight) return;
        var go = new GameObject("Luz_Quente_Local"); go.transform.SetParent(decor, false);
        go.transform.localPosition = position + Vector3.down * 0.35f;
        var light = go.AddComponent<Light>(); light.type = LightType.Point;
        light.color = new Color(1, 0.75f, 0.43f); light.intensity = 1.5f; light.range = 12;
        light.shadows = LightShadows.None;
    }

    private Material MakeMaterial(Color color, float metallic, Color? emission = null)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        material.color = color;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.28f);
        if (emission.HasValue && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", emission.Value);
        }
        materials.Add(material); return material;
    }

    private Transform Part(string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.SetParent(parent != null ? parent : decor, false);
        go.transform.localPosition = position; go.transform.localScale = scale;
        var collider = go.GetComponent<Collider>();
        // Desativar imediatamente também evita interferência no bake feito no mesmo frame.
        collider.enabled = false; Release(collider);
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go.transform;
    }

    private void CreateHum()
    {
        const int rate = 22050;
        const int seconds = 4;
        var samples = new float[rate * seconds];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            // Frequências inteiras no período geram um loop contínuo, sem estalo na emenda.
            samples[i] = 0.22f * Mathf.Sin(2 * Mathf.PI * 55 * t) +
                0.08f * Mathf.Sin(2 * Mathf.PI * 110 * t) +
                0.035f * Mathf.Sin(2 * Mathf.PI * 165 * t) * (0.7f + 0.3f * Mathf.Cos(2 * Mathf.PI * 2 * t));
        }
        machineHum = AudioClip.Create("Maquinas_Ambiente_Original", samples.Length, 1, rate, false);
        machineHum.SetData(samples, 0);
        var go = new GameObject("Ambiente_Maquinas"); go.transform.SetParent(decor, false);
        go.transform.localPosition = new Vector3(-10, 2, -7);
        source = go.AddComponent<AudioSource>(); source.clip = machineHum; source.loop = true;
        source.playOnAwake = false; source.volume = 0.09f; source.spatialBlend = 1;
        source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = 2; source.maxDistance = 24;
        source.Play();
    }

    private void Update()
    {
        foreach (var wheel in wheels)
            if (wheel != null) wheel.Rotate(0, 0, 36 * Time.deltaTime, Space.Self);
        if (source != null) source.volume = Time.timeScale > 0 ? 0.09f : 0;
    }

    private static void Release(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
    }

    private void OnDestroy()
    {
        if (source != null) source.Stop();
        foreach (var material in materials) Release(material);
        Release(machineHum);
    }
}
