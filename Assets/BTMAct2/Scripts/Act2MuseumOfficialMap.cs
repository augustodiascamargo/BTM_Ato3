using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public static class Act2MuseumOfficialMap
{
    public const string MapName = "Museu_Ato2Novo1";
    const string Resource = "OfficialMuseum/MuseuJogavel";
    static readonly Vector3 Position = new Vector3(25.0243f, -0.512f, 0.507f);
    const float Yaw = 90f;
    const float Scale = 1f / 1.2f;

    public static bool Active { get; private set; }

    public static Vector3 Ato1(float x, float y, float z) =>
        Position + Quaternion.Euler(0f, Yaw, 0f) * (new Vector3(x, y, z) * Scale);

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

        current.name = MapName + "_Antigo";
        current.SetActive(false);
        NavMesh.RemoveAllNavMeshData();
        foreach (NavMeshSurface surface in Object.FindObjectsByType<NavMeshSurface>())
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

    static void OpenDoors(Transform museum)
    {
        foreach (MuseumDoor door in museum.GetComponentsInChildren<MuseumDoor>(true))
            if (!door.IsLocked) door.SetImmediateOpen(true);
    }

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

    static void HideStolenNecklace(Transform museum)
    {
        foreach (Renderer r in museum.GetComponentsInChildren<Renderer>(true))
            if (r.name.Contains(":colar:")) r.enabled = false;
    }

    public static bool IsPiece(string objectName, string piece) =>
        objectName == piece || objectName.EndsWith(":" + piece, System.StringComparison.Ordinal);
}
