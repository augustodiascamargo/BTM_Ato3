using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

/// <summary>
/// Primeira Parte (Ato 2) no museu oficial do Ato 1 (prefab Resources/OfficialMuseum/MuseuJogavel, mapa
/// Part1Reformulado), no lugar do mapa antigo SegundoAtoReformulado: os dois atos se passam no mesmo museu e
/// precisam ter a mesma cara.
///
/// Os dois FBX são versões do mesmo prédio. A Sala das Revoltas (rotunda) e o Corredor 3 existem nos dois,
/// com as mesmas peças (pilar central, espelho de mão "pDisc2", coberturas SM_HSHFabricCover_B.mo1-6, câmeras
/// Camera6/7). Medindo essas peças nos dois arquivos, o museu do Ato 1 cai exatamente sobre o do Ato 2
/// (erro &lt; 1 cm) girado 90°, na escala 1/1,2 (o Ato 1 monta o mapa em 1,2 para o personagem de 2 unidades)
/// e na posição abaixo. Assim as coordenadas da rotunda, do posto do Ethan e do espelho continuam valendo.
/// A ala oeste do mapa antigo (faxineira, segunda sala da R.I., entrada) não existe no Ato 1: esses pontos
/// passam para as salas equivalentes do museu do Ato 1 (<see cref="Ato1"/>).
/// </summary>
public static class Act2MuseumOfficialMap
{
    public const string MapName = "Museu_Ato2Novo1";
    const string Resource = "OfficialMuseum/MuseuJogavel";
    static readonly Vector3 Position = new Vector3(25.0243f, -0.512f, 0.507f);
    const float Yaw = 90f;
    const float Scale = 1f / 1.2f;

    /// <summary>Verdadeiro quando a Primeira Parte está usando o museu do Ato 1.</summary>
    public static bool Active { get; private set; }

    /// <summary>
    /// Ponto do museu do Ato 1 (coordenadas de mundo das cenas do Ato 1, como em OfficialMuseumLayout.P × 1,2)
    /// convertido para a Primeira Parte.
    /// </summary>
    public static Vector3 Ato1(float x, float y, float z) =>
        Position + Quaternion.Euler(0f, Yaw, 0f) * (new Vector3(x, y, z) * Scale);

    /// <summary>Troca o mapa antigo pelo museu do Ato 1. Chamado no começo da montagem da Primeira Parte.</summary>
    public static void Install()
    {
        GameObject current = GameObject.Find(MapName);
        if (current == null) { Active = false; return; }
        if (current.GetComponent<OfficialMuseumLayout>() != null) { Active = true; return; }

        GameObject prefab = Resources.Load<GameObject>(Resource);
        if (prefab == null)
        {
            Debug.LogWarning("[Ato 2] Museu do Ato 1 não encontrado em Resources/" + Resource + ": a Primeira Parte fica no mapa antigo.");
            Active = false;
            return;
        }

        // O mapa antigo sai de cena (com colisões, luzes e a malha de navegação salva nele).
        current.name = MapName + "_Antigo";
        current.SetActive(false);
        NavMesh.RemoveAllNavMeshData();
        foreach (NavMeshSurface surface in Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None))
            surface.enabled = false;

        GameObject museum = Object.Instantiate(prefab);
        museum.name = MapName;
        museum.transform.SetPositionAndRotation(Position, Quaternion.Euler(0f, Yaw, 0f));
        museum.transform.localScale = Vector3.one * Scale;

        OpenDoors(museum.transform);
        TuneLights(museum.transform);
        HideStolenNecklace(museum.transform);
        Physics.SyncTransforms();
        Active = true;
        Debug.Log("[Ato 2] Primeira Parte montada no museu do Ato 1.");
    }

    /// <summary>
    /// As portas do Ato 1 abrem com a interação do Ato 1, que não existe aqui: as destrancadas ficam abertas
    /// (eram passagens livres no mapa antigo) e as trancadas continuam fechadas.
    /// </summary>
    static void OpenDoors(Transform museum)
    {
        foreach (MuseumDoor door in museum.GetComponentsInChildren<MuseumDoor>(true))
            if (!door.IsLocked) door.SetImmediateOpen(true);
    }

    /// <summary>Luzes do prefab foram ajustadas para o museu em escala 1,2: o alcance acompanha a nova escala.</summary>
    static void TuneLights(Transform museum)
    {
        foreach (Light light in museum.GetComponentsInChildren<Light>(true))
        {
            light.range *= Scale;
            if (light.name == "Luz_Interior")
            {
                light.intensity = 7.8f;
                light.color = new Color(1f, .84f, .66f);
                light.shadows = LightShadows.Soft;
                light.shadowStrength = .52f;
            }
        }
    }

    /// <summary>O colar foi levado pelo Ethan no Ato 1: a vitrine do mapa fica sem ele.</summary>
    static void HideStolenNecklace(Transform museum)
    {
        foreach (Renderer r in museum.GetComponentsInChildren<Renderer>(true))
            if (r.name.Contains(":colar:")) r.enabled = false;
    }

    /// <summary>Nome de peça do mapa, com ou sem o prefixo de sala do FBX do Ato 1 ("Revolução:").</summary>
    public static bool IsPiece(string objectName, string piece) =>
        objectName == piece || objectName.EndsWith(":" + piece, System.StringComparison.Ordinal);
}
