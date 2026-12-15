#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEngine;
using Object = UnityEngine.Object;

internal static class ReformulatedMuseumDoors
{
    public const string RootName = "Portas_Reformuladas";

    public static void Mount(OfficialMuseumLayout layout, Transform services)
    {
        var old = services.Find(RootName);
        var access = old != null
            ? old.GetComponentsInChildren<MuseumDoor>().ToDictionary(door => door.name, door => (door.IsLocked, door.StartsOpen))
            : new Dictionary<string, (bool IsLocked, bool StartsOpen)>();
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var doors = new GameObject(RootName).transform;
        doors.SetParent(services, false);
        var rotunda = layout.FindReformulatedPiece("group30");
        MountDouble(doors, "Porta_03", rotunda, "", access, exterior: true);
        MountDouble(doors, "Porta_04", rotunda, "1", access);
        MountDouble(doors, "Porta_05", rotunda, "2", access);
        MountDouble(doors, "Porta_06", layout.FindReformulatedPiece("Event_Door_Double1"), "", access);
        MountDouble(doors, "Porta_07", layout.FindReformulatedPiece("Event_Door_Double2"), "", access);
        MountDouble(doors, "Porta_08", layout.FindReformulatedPiece("Event_Door_Double3"), "", access, exterior: true);
    }

    static void MountDouble(Transform parent, string name, Transform authored, string suffix,
        Dictionary<string, (bool IsLocked, bool StartsOpen)> access, bool exterior = false)
    {
        var left = FindMesh(authored, "Door_L" + suffix);
        var right = FindMesh(authored, "Door_R" + suffix);
        var frame = FindMesh(authored, "DoubleDoorframe" + suffix);
        var worldBounds = frame.GetComponent<MeshRenderer>().bounds;
        var across = Vector3.ProjectOnPlane(right.GetComponent<MeshRenderer>().bounds.center - left.GetComponent<MeshRenderer>().bounds.center, Vector3.up).normalized;
        var axis = WidthAxis(frame);
        if (Vector3.Dot(across, axis) < 0f) axis = -axis;
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.SetPositionAndRotation(new Vector3(worldBounds.center.x, 0f, worldBounds.center.z),
            Quaternion.LookRotation(Vector3.Cross(axis, Vector3.up), Vector3.up));

        var frameBounds = BoundsIn(frame, root);
        float firstEdge = frameBounds.min.x + .17f;
        float lastEdge = frameBounds.max.x - .17f;
        float middle = (firstEdge + lastEdge) * .5f;
        var passage = root.gameObject.AddComponent<BoxCollider>();
        passage.isTrigger = true;
        passage.center = new Vector3(middle, 1.05f, 0f);
        passage.size = new Vector3(lastEdge - firstEdge, .75f, .4f);
        root.gameObject.AddComponent<A1Interactable>();

        if (!access.TryGetValue(name, out var state)) state = (exterior, !exterior);
        var first = MountLeaf(left, root, firstEdge, middle, firstEdge, state.IsLocked);
        var second = MountLeaf(right, root, middle, lastEdge, lastEdge, state.IsLocked);
        var door = root.gameObject.AddComponent<MuseumDoor>();
        door.ConfigureDoubleLeaves(first, 96f, second, -96f, null, passage);
        door.ConfigureAccess(state.IsLocked, state.StartsOpen);
    }

    static MeshFilter FindMesh(Transform authored, string name) => authored.Cast<Transform>()
        .Single(piece => piece.name == name || piece.name.EndsWith(":" + name, StringComparison.Ordinal)).GetComponent<MeshFilter>();

    static Transform MountLeaf(MeshFilter leaf, Transform door, float min, float max, float pivot, bool locked)
    {
        var hinge = new GameObject("Dobradiça").transform;
        hinge.SetParent(door, false);
        hinge.localPosition = new Vector3(pivot, 0f, 0f);
        var fitting = new GameObject("Encaixe").transform;
        fitting.SetParent(hinge, false);
        var axis = WidthAxis(leaf);
        if (Vector3.Dot(axis, door.right) < 0f) axis = -axis;
        leaf.transform.RotateAround(leaf.GetComponent<MeshRenderer>().bounds.center, Vector3.up,
            Vector3.SignedAngle(axis, door.right, Vector3.up));
        leaf.transform.SetParent(fitting, true);

        fitting.localScale = new Vector3((max - min) / BoundsIn(leaf, fitting).size.x, 1f, 1f);
        var fitted = BoundsIn(leaf, hinge);
        float center = (min + max) * .5f - pivot;
        leaf.transform.position += hinge.TransformVector(new Vector3(center - fitted.center.x, 0f, -fitted.center.z));
        var hull = hinge.gameObject.AddComponent<BoxCollider>();
        hull.center = new Vector3(center, fitted.center.y, 0f);
        hull.size = new Vector3(max - min + .012f, fitted.size.y, Mathf.Max(.15f, fitted.size.z));
        if (!locked) hinge.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        return hinge;
    }

    static Vector3 WidthAxis(MeshFilter filter)
    {
        Vector3 size = filter.sharedMesh.bounds.size;
        Vector3 width = Vector3.ProjectOnPlane(filter.transform.TransformVector(Vector3.right * size.x), Vector3.up);
        Vector3 depth = Vector3.ProjectOnPlane(filter.transform.TransformVector(Vector3.forward * size.z), Vector3.up);
        return (width.sqrMagnitude > depth.sqrMagnitude ? width : depth).normalized;
    }

    static Bounds BoundsIn(MeshFilter filter, Transform space)
    {
        Bounds source = filter.sharedMesh.bounds;
        Matrix4x4 matrix = space.worldToLocalMatrix * filter.transform.localToWorldMatrix;
        var result = new Bounds(matrix.MultiplyPoint3x4(source.min), Vector3.zero);
        for (int i = 1; i < 8; i++)
            result.Encapsulate(matrix.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? source.min.x : source.max.x,
                (i & 2) == 0 ? source.min.y : source.max.y, (i & 4) == 0 ? source.min.z : source.max.z)));
        return result;
    }
}
#endif
