using UnityEngine;

public class A1KeyPickup : MonoBehaviour
{
    public static bool HasKey { get; private set; }

    private bool collected;

    private void Awake()
    {
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Chave — haste";
        body.transform.SetParent(transform, false);
        body.transform.localScale = new Vector3(0.38f, 0.07f, 0.07f);
        body.GetComponent<Renderer>().material.color = new Color(0.86f, 0.62f, 0.19f);
        Collider bodyCollider = body.GetComponent<Collider>();
        if (bodyCollider != null)
            Destroy(bodyCollider);
        GameObject bow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bow.name = "Chave — argola";
        bow.transform.SetParent(transform, false);
        bow.transform.localPosition = new Vector3(-0.2f, 0f, 0f);
        bow.transform.localScale = new Vector3(0.15f, 0.035f, 0.15f);
        bow.GetComponent<Renderer>().material.color = new Color(0.86f, 0.62f, 0.19f);
        Collider bowCollider = bow.GetComponent<Collider>();
        if (bowCollider != null)
            Destroy(bowCollider);
    }

    public void Collect(PlayerInventory inventory = null)
    {
        if (collected)
            return;
        collected = true;
        HasKey = true;
        if (inventory == null)
            inventory = FindAnyObjectByType<PlayerInventory>();
        if (inventory != null)
            inventory.AddItem("Chave do galpão");
        A1GameFlowManager.MarkKeyFound();
        A1PickupToastUI.Show("Chave do galpão", "A chave abre a porta da Fábrica Aurora.");
        Destroy(gameObject);
    }

    public static void ResetForNewRun()
    {
        HasKey = false;
    }
}
