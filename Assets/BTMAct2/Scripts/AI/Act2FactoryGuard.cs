using UnityEngine;

/// <summary>Na área dos guardas (portão de carga), um único flagrante encerra a tentativa de Elisa.</summary>
public sealed class Act2FactoryGuard : MonoBehaviour
{
    private Act2FactoryGameplay flow;
    private MuseumGuard perception;
    private Transform player;
    public void Configure(Act2FactoryGameplay mission, MuseumGuard guard, Transform target)
    { flow = mission; perception = guard; player = target; }
    public bool DetectsPlayer() => flow != null && !flow.Ended && !flow.Suspended && flow.PlayerInRestrictedArea && perception.CanSee(player);
    private void Update()
    {
        if (PickupToastUI.IsOpen || Act2Inventory.IsOpen || (JournalUI.Instance != null && JournalUI.Instance.IsReading)) return;
        if (DetectsPlayer()) flow.Fail();
    }
}
