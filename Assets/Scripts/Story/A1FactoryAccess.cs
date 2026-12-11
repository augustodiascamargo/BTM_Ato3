using UnityEngine;
using UnityEngine.AI;

internal static class A1FactoryAccess
{
    public static MuseumDoor[] Build(A1SceneProps props, Transform layout, Vector3 outside)
    {
        Bounds entrance = SealFacadeDoor(layout, "Solid_frame1", "Bloqueio_Entrada_Elisa");
        entrance.Encapsulate(SealFacadeDoor(layout, "Solid_frame", "Bloqueio_Outra_Porta_Fachada"));

        var backdrop = props.Mat("Fundo_Fachada", new Color(.012f, .014f, .017f));
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit != null) backdrop.shader = unlit;
        backdrop.color = new Color(.012f, .014f, .017f);
        Vector3 wall = entrance.center + outside * 1.65f;
        wall.y = 2.5f;
        props.Shape("Fundo_Exterior_Fachada", wall, new Vector3(entrance.size.x + 5f, 5.2f, .18f), backdrop, false);

        Bounds stairs = BoundsOf(layout.Find("Vis_Cube.109"));
        float stairHeight = Mathf.Max(2.55f, stairs.max.y + .2f);
        var stairBlock = new Vector3(stairs.center.x, stairHeight * .5f, stairs.center.z);
        AddBox(layout, "Bloqueio_Escada", stairBlock, new Vector3(stairs.size.x + .10f, stairHeight + .04f, stairs.size.z + .16f));

        return new[]
        {
            MountRoomDoor(layout, "Porta_Sala_Tecido", "Solid_frame_2", "Solid_L_2", -26f, "Solid_R_2", 67f),
            MountRoomDoor(layout, "Porta_Sala_Linha", "Solid_frame2", "Solid_R2", -11f, "Solid_L2", 33f)
        };
    }

    private static Bounds SealFacadeDoor(Transform layout, string frame, string blockerName)
    {
        Bounds bounds = BoundsOf(layout.Find(frame));
        var center = new Vector3(bounds.center.x, bounds.max.y * .5f, bounds.center.z);
        AddBox(layout, blockerName, center, new Vector3(bounds.size.x + .12f, bounds.max.y + .16f, .24f));
        return bounds;
    }

    private static MuseumDoor MountRoomDoor(Transform layout, string name, string frame,
        string lowerLeaf, float lowerAlignment, string upperLeaf, float upperAlignment)
    {
        Bounds bounds = BoundsOf(layout.Find(frame));
        float min = bounds.min.x + .10f;
        float max = bounds.max.x - .10f;
        float middle = bounds.center.x;
        float z = bounds.center.z - .08f;
        float height = bounds.max.y - .10f;

        var root = new GameObject(name).transform;
        root.SetParent(layout, false);
        root.position = new Vector3(middle, height * .5f, z);
        var interaction = root.gameObject.AddComponent<BoxCollider>();
        interaction.isTrigger = true;
        interaction.size = new Vector3(max - min, height, .32f);
        root.gameObject.AddComponent<A1Interactable>();

        // The leaves swing into the rooms. The fixed blocker holds the passage closed until both settle.
        var lower = MountLeaf(layout.Find(lowerLeaf), root, min, middle - .012f, min, z, lowerAlignment);
        var upper = MountLeaf(layout.Find(upperLeaf), root, middle + .012f, max, max, z, upperAlignment);
        var blocker = AddBox(root, "Vao_Fechado", root.position, new Vector3(max - min + .18f, height + .08f, .23f));
        var obstacle = blocker.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.size = blocker.size;
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;

        var door = root.gameObject.AddComponent<MuseumDoor>();
        door.ConfigureDoubleLeaves(lower, -90f, upper, 90f, blocker.gameObject);
        return door;
    }

    private static Transform MountLeaf(Transform leaf, Transform frame, float min, float max, float pivot,
        float z, float alignment)
    {
        var renderer = leaf.GetComponent<MeshRenderer>();
        leaf.GetComponent<MeshCollider>().enabled = false;
        leaf.RotateAround(renderer.bounds.center, Vector3.up, alignment);
        var hinge = new GameObject("Dobradica").transform;
        hinge.SetParent(frame, false);
        hinge.position = new Vector3(pivot, 0f, z);
        leaf.SetParent(hinge, true);

        // Scale along the frame before the hinge turns, so the original panels meet in the middle.
        var fitting = new GameObject("Encaixe_Folha").transform;
        fitting.SetParent(hinge, false);
        leaf.SetParent(fitting, true);
        fitting.localScale = new Vector3((max - min) / renderer.bounds.size.x, 1f, 1f);
        float center = (min + max) * .5f;
        leaf.position += new Vector3(center - renderer.bounds.center.x, 0f, z - renderer.bounds.center.z);

        return hinge;
    }

    private static BoxCollider AddBox(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var node = new GameObject(name);
        node.transform.SetParent(parent, false);
        node.transform.position = center;
        var box = node.AddComponent<BoxCollider>();
        box.size = size;
        return box;
    }

    private static Bounds BoundsOf(Transform mesh) => mesh.GetComponent<MeshRenderer>().bounds;
}
