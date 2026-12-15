using UnityEngine;

public class A1CollectibleItem : MonoBehaviour
{
    [SerializeField]
    private string itemName = "Bilhete encontrado";
    [TextArea(2, 5)]
    [SerializeField]
    private string message = "A tinta ainda está fresca. Alguém deixou isto aqui há pouco tempo.";
    private bool collected;
    public string ItemName => itemName;
    public string Message => message;

    public void Collect(PlayerInventory inventory = null)
    {
        if (collected)
            return;
        collected = true;
        if (inventory == null)
            inventory = FindAnyObjectByType<PlayerInventory>();
        if (inventory != null)
            inventory.AddItem(itemName);
        A1GameFlowManager.MarkNoteFound();
        A1PickupToastUI.Show(itemName, message);
        Destroy(gameObject);
    }

    public void Configure(string title, string clue)
    {
        if (!string.IsNullOrWhiteSpace(title))
            itemName = title;
        if (!string.IsNullOrWhiteSpace(clue))
            message = clue;
    }
}
