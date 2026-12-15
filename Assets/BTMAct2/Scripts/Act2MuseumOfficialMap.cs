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
    public static bool MirrorInDisplay { get; private set; }

    public static Vector3 Ato1(float x, float y, float z) =>
        Position + Quaternion.Euler(0f, Yaw, 0f) * (new Vector3(x, y, z) * Scale);

    public static void Install()
    {
        GameObject current = GameObject.Find(MapName);
        if (current == null) { Active = false; return; }
        if (current.GetComponent<OfficialMuseumLayout>() != null) { Active = true; MirrorInDisplay = current.GetComponentInChildren<MirrorDisplayTag>() != null; return; }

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
        MirrorInDisplay = PlaceMirrorInDisplay(museum.transform);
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

    static bool PlaceMirrorInDisplay(Transform museum)
    {
        var layout = museum.GetComponent<OfficialMuseumLayout>();
        if (layout == null || layout.ReformulatedModel == null) return false;
        var handMirror = layout.FindReformulatedPiece("Espelho");
        var mirrorCase = layout.FindReformulatedPiece("pasted__DisplayCase");
        if (handMirror == null || mirrorCase == null) return false;
        var model = A1OfficialItems.ReplaceExhibit(handMirror, A1OfficialItems.Mirror, museum.rotation * Quaternion.Euler(90f, 24f, 0f));
        if (model == null) return false;
        A1MuseumStorySet.PlaceHandMirror(model, mirrorCase, true, museum);
        model.gameObject.AddComponent<MirrorDisplayTag>();
        return true;
    }

    public static Renderer MirrorGlass(Transform map)
    {
        if (map == null) return null;
        Renderer fallback = null;
        foreach (Renderer part in map.GetComponentsInChildren<Renderer>())
        {
            if (part.name.IndexOf("pDisc2", System.StringComparison.Ordinal) < 0) continue;
            if (part.enabled && part.GetComponentInParent<MirrorDisplayTag>() != null) return part;
            if (fallback == null && IsPiece(part.name, "Vishhhh:pDisc2")) fallback = part;
        }
        return fallback;
    }

    public static bool IsPiece(string objectName, string piece) =>
        objectName == piece || objectName.EndsWith(":" + piece, System.StringComparison.Ordinal);
}
