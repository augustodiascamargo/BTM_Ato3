#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Requests run in the existing editor, preserving its scene and save through the test suites.
[InitializeOnLoad]
public static class MuseumDeliveryReview
{
    static MuseumDeliveryReview() => EditorApplication.update += Check;
    static void Check()
    {
        const string request = "Logs/Museum20261130/review.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string action = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            if (action == "map") OfficialMuseumValidation.Run();
            else if (action == "photos") OfficialMuseumValidation.CaptureGuide();
            else if (action == "campaign") A1CampaignValidation.Run();
            else if (action == "textures") MuseumTextureUXValidation.Run();
            else if (action == "prepare") OfficialMuseumPreparation.Prepare();
            else if (action == "prepare-security") A1SecurityRoomPreparation.Prepare();
            else if (action == "geometry") InspectRotunda();
            else throw new ArgumentException("Unknown review: " + action);
        }
        catch (Exception e) { Debug.LogException(e); }
    }

    [Serializable] class Geometry { public string name; public Vector3[] vertices; public int[] triangles; }
    static void InspectRotunda()
    {
        var player = UnityEngine.Object.FindAnyObjectByType<A1PlayerController>();
        if (player != null)
        {
            var renderers = player.GetComponentsInChildren<Renderer>();
            File.WriteAllText("Logs/MuseumOriginalRestore/player.txt", "Root scale=" + player.transform.localScale +
                " Controller=" + player.GetComponent<CharacterController>().bounds + "\n" +
                string.Join("\n", renderers.Select(r => r.name + " bounds=" + r.bounds + " scale=" + r.transform.localScale)));
        }
        var root = PrefabUtility.LoadPrefabContents("Assets/Resources/OfficialMuseum/MuseuJogavel.prefab");
        try
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "pTorus2" || f.name == "pTorus1"))
            {
                var mesh = filter.sharedMesh;
                File.WriteAllText("Logs/Museum20261130/" + filter.name + "_geometry.json", JsonUtility.ToJson(new Geometry {
                    name = filter.name, vertices = mesh.vertices.Select(v => filter.transform.TransformPoint(v)).ToArray(), triangles = mesh.triangles }));
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
#endif
