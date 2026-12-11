using UnityEngine;

public class A1CollectibleDemoSpawner : MonoBehaviour
{
    [SerializeField]
    private Vector3 worldPosition = new Vector3(14.25f, 1.69f, -10.5f);

    private void Start()
    {
        // O bilhete fica no caminho entre o posto de controle e os inimigos,
        // apoiado sobre as caixas de carga em vez de surgir junto ao jogador.
        Vector3 position = worldPosition;
        GameObject note = GameObject.CreatePrimitive(PrimitiveType.Cube);
        note.name = "Bilhete para coletar";
        note.transform.position = position;
        note.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
        note.transform.localScale = Vector3.one;
        Renderer noteRenderer = note.GetComponent<Renderer>();
        if (noteRenderer != null)
            noteRenderer.enabled = false;
        BoxCollider noteCollider = note.GetComponent<BoxCollider>();
        if (noteCollider != null)
            noteCollider.size = new Vector3(0.88f, 0.1f, 0.68f);
        // Aumenta o papel e cria uma borda escura para destacá-lo das caixas do pátio.
        Transform paperArt = new GameObject("Arte ampliada do bilhete").transform;
        paperArt.SetParent(note.transform, false);
        paperArt.localScale = Vector3.one * 1.6f;
        CreateDetail(
            paperArt,
            "Contracapa escura",
            new Vector3(0f, 0f, 0f),
            new Vector3(0.51f, 0.055f, 0.39f),
            CreateMaterial("Borda do bilhete", new Color(0.16f, 0.12f, 0.08f)));
        CreateDetail(
            paperArt,
            "Folha do bilhete",
            new Vector3(0f, 0.04f, 0f),
            new Vector3(0.46f, 0.025f, 0.34f),
            CreateMaterial("Papel claro do bilhete", new Color(1f, 0.93f, 0.72f)));
        Material ink = CreateMaterial("Tinta azul do bilhete", new Color(0.12f, 0.22f, 0.27f));
        Material stamp = CreateMaterial("Carimbo vermelho do bilhete", new Color(0.78f, 0.18f, 0.08f));
        CreateDetail(paperArt, "Dobra do papel", new Vector3(-0.19f, 0.056f, 0f), new Vector3(0.045f, 0.006f, 0.34f), stamp);
        for (int line = 0; line < 4; line++)
        {
            CreateDetail(
                paperArt,
                "Linha de escrita",
                new Vector3(0.015f, 0.057f, 0.105f - line * 0.065f),
                new Vector3(0.32f - (line % 2) * 0.045f, 0.006f, 0.012f),
                ink);
        }

        CreateDetail(paperArt, "Selo vermelho do bilhete", new Vector3(0.15f, 0.057f, -0.105f), new Vector3(0.075f, 0.008f, 0.075f), stamp);
        A1CollectibleItem item = note.AddComponent<A1CollectibleItem>();
        item.Configure(
            "Bilhete amassado",
            "Se encontrou o registro, já sabe: o vigia do pátio está com a chave do galpão. " + "As câmeras chamam os outros guardas quando detectam alguém. Pegue a chave e procure " + "o espelho antigo atrás do portão — ele não reflete a fábrica.");
    }

    private static void CreateDetail(Transform parent, string objectName, Vector3 localPosition, Vector3 localScale, Material material)
    {
        GameObject detail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        detail.name = objectName;
        detail.transform.SetParent(parent, false);
        detail.transform.localPosition = localPosition;
        detail.transform.localScale = localScale;
        Renderer renderer = detail.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        Collider collider = detail.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);
    }

    private static Material CreateMaterial(string materialName, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        return new Material(shader)
        {
            name = materialName,
            color = color
        };
    }
}
