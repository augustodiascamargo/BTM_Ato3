using UnityEngine;

[RequireComponent(typeof(Interactable))]
public sealed class Act2FactoryStation : MonoBehaviour
{
    private Act2FactoryGameplay mission;
    private bool exit;

    public void Configure(Act2FactoryGameplay flow, bool isExit)
    {
        mission = flow;
        exit = isExit;
    }

    public void Interact()
    {
        if (mission != null && mission.CanReach(GetComponent<Collider>())) mission.UseStation(exit);
    }
}
