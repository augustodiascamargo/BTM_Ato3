using UnityEngine;

/// <summary>Item de cenário coletado pelo jogador usando a tecla de interação.</summary>
public class CollectibleItem : MonoBehaviour
{
    [SerializeField] private string itemName = "Bilhete encontrado";
    [TextArea(2, 5)]
    [SerializeField] private string message = "A tinta ainda está fresca. Alguém deixou isto aqui há pouco tempo.";

    private bool collected;

    public string ItemName => itemName;
    public string Message => message;

    public void Collect()
    {
        if (collected)
            return;

        collected = true;
        GameFlowManager.MarkNoteFound();
        PickupToastUI.Show(itemName, message);
        Destroy(gameObject);
    }

    public void Configure(string title, string clue)
    {
        if (!string.IsNullOrWhiteSpace(title)) itemName = title;
        if (!string.IsNullOrWhiteSpace(clue)) message = clue;
    }
}
