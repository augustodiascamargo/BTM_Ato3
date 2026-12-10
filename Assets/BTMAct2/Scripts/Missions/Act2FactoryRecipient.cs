using UnityEngine;

[RequireComponent(typeof(Interactable))]
public sealed class Act2FactoryRecipient : MonoBehaviour
{
    private Act2FactoryGameplay flow;
    private GameObject marker;
    public int Id { get; private set; }
    public bool Available => flow != null && flow.CanDeliver(Id);
    public void Configure(Act2FactoryGameplay mission, int id)
    {
        flow = mission; Id = id;
        marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "Destinatario_Carta"; marker.transform.SetParent(transform, false);
        marker.transform.localPosition = Vector3.up * 1.9f; marker.transform.localScale = Vector3.one * 0.2f;
        Destroy(marker.GetComponent<Collider>());
        Refresh();
    }
    public void Refresh()
    {
        GetComponent<Interactable>().promptOverride = "ENTREGAR CARTA";
        if (marker != null) marker.SetActive(Available);
    }
    public void Delivered() { Refresh(); }
    public void Interact() { if (Available) flow.Deliver(this); }
}
