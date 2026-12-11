using UnityEngine;

[RequireComponent(typeof(Interactable))]
public sealed class Act2FactoryRecipient : MonoBehaviour
{
    private Act2FactoryGameplay flow;
    private GameObject marker;
    private Material markerMaterial;
    private Camera view;
    public int Id { get; private set; }
    public bool Available => flow != null && flow.CanDeliver(Id);
    public void Configure(Act2FactoryGameplay mission, int id)
    {
        flow = mission; Id = id;
        // Mesmo losango dourado dos objetivos do museu (Act2MissionInteractable), em vez de uma esfera sem material.
        marker = new GameObject("Destinatario_Carta");
        marker.transform.SetParent(transform, false);
        marker.transform.localPosition = Vector3.up * 1.9f;
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        if (shader != null) markerMaterial = new Material(shader) { color = new Color(1f, 0.78f, 0.27f) };
        var diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
        diamond.name = "Losango";
        diamond.transform.SetParent(marker.transform, false);
        diamond.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        diamond.transform.localScale = new Vector3(0.22f, 0.22f, 0.06f);
        if (markerMaterial != null) diamond.GetComponent<Renderer>().sharedMaterial = markerMaterial;
        Destroy(diamond.GetComponent<Collider>());
        Refresh();
    }
    public void Refresh()
    {
        GetComponent<Interactable>().promptOverride = "ENTREGAR CARTA";
        if (marker != null) marker.SetActive(Available);
    }
    private void LateUpdate()
    {
        if (marker == null || !marker.activeSelf) return;
        marker.transform.localPosition = Vector3.up * (1.9f + Mathf.Sin(Time.unscaledTime * 2.8f) * 0.06f);
        if (view == null) view = Camera.main;
        if (view != null) marker.transform.rotation = view.transform.rotation;
    }
    private void OnDestroy() { if (markerMaterial != null) Destroy(markerMaterial); }
    public void Delivered() { Refresh(); }
    public void Interact() { if (Available) flow.Deliver(this); }
}
