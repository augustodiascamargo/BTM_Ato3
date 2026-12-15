using UnityEngine;

public sealed class A1NecklaceFit : MonoBehaviour
{
    A1PlayerController player;
    Transform neck, chest;
    Renderer[] renderers;
    int framesLeft = 3;

    internal void Configure(A1PlayerController owner, Transform neckBone, Transform chestBone)
    {
        player = owner;
        neck = neckBone;
        chest = chestBone;
        renderers = GetComponentsInChildren<Renderer>(true);
        foreach (var renderer in renderers) renderer.enabled = false;
    }

    void LateUpdate()
    {
        if (player == null || neck == null || chest == null)
        {
            Destroy(this);
            return;
        }
        if (--framesLeft > 0) return;
        A1OfficialItems.FitNecklace(player, transform, neck, chest);
        foreach (var renderer in renderers) if (renderer != null) renderer.enabled = true;
        Destroy(this);
    }
}
