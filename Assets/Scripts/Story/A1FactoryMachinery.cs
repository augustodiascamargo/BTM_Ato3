using System.Collections.Generic;
using UnityEngine;

internal static class A1FactoryMachinery
{
    private static readonly Dictionary<int, Vector2> LoomPositions = new Dictionary<int, Vector2>
    {
        { 17, new Vector2(-1.36f, -1.30f) }, { 19, new Vector2(.55f, -1.30f) },
        { 21, new Vector2(-1.36f, .15f) }, { 23, new Vector2(.55f, .15f) },
        { 25, new Vector2(-1.36f, 1.75f) }, { 27, new Vector2(.55f, 1.75f) }
    };

    private static readonly Dictionary<string, float> SpinnerRowShifts = new Dictionary<string, float>
    {
        { "Block_pTorus5", .30f }, { "Block_pTorus5.001", .30f },
        { "Block_pTorus15", 0f }, { "Block_pTorus21", 0f },
        { "Block_pTorus32", -.20f }, { "Block_pTorus38", -.20f }
    };

    internal static Vector3 Arrange(Transform layout)
    {
        Vector3 workstationShift = PlaceLooms(layout);
        PlaceSpinningMachines(layout);
        return workstationShift;
    }

    private static Vector3 PlaceLooms(Transform layout)
    {
        Vector3 workstationShift = Vector3.zero;
        for (int id = 12; id <= 33; id++)
        {
            var loom = layout.Find("Block_pasted__Loom" + id);
            if (loom == null) continue;
            if (!LoomPositions.TryGetValue(id, out var position))
            {
                loom.gameObject.SetActive(false);
                continue;
            }

            Vector3 center = loom.GetComponent<MeshRenderer>().bounds.center;
            var shift = new Vector3(position.x - center.x, 0f, position.y - center.z);
            loom.position += shift;
            if (id == 17) workstationShift = shift;
        }
        return workstationShift;
    }

    private static void PlaceSpinningMachines(Transform layout)
    {
        // The textile FBX imports the machines as loose parts. Group the parts in the spinning bay
        // around their original drive wheels before moving or hiding whole machines.
        var sourceBay = new Bounds();
        sourceBay.SetMinMax(new Vector3(-11.90f, -.12f, -4.39f), new Vector3(-7.80f, 1.03f, 3.54f));
        var parts = new List<(MeshRenderer Renderer, Vector3 Center)>();
        var wheels = new List<(string Name, Vector3 Center)>();
        foreach (var renderer in layout.GetComponentsInChildren<MeshRenderer>(true))
        {
            Bounds bounds = renderer.bounds;
            if ((!renderer.name.StartsWith("Vis_") && !renderer.name.StartsWith("Block_")) ||
                !sourceBay.Contains(bounds.min) || !sourceBay.Contains(bounds.max)) continue;

            Vector3 center = Vector3.ProjectOnPlane(bounds.center, Vector3.up);
            parts.Add((renderer, center));
            if (renderer.name.StartsWith("Block_pTorus")) wheels.Add((renderer.name, center));
        }
        if (wheels.Count == 0) return;

        foreach (var part in parts)
        {
            string nearestWheel = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (var wheel in wheels)
            {
                float distance = (part.Center - wheel.Center).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearestDistance = distance;
                nearestWheel = wheel.Name;
            }

            bool keep = SpinnerRowShifts.TryGetValue(nearestWheel, out float shift);
            part.Renderer.gameObject.SetActive(keep);
            if (keep) part.Renderer.transform.position += Vector3.forward * shift;
        }
    }
}
