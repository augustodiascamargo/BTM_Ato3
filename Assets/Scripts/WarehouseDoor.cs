using UnityEngine;

/// <summary>Portão giratório do galpão, liberado pela chave do inimigo.</summary>
public class WarehouseDoor : MonoBehaviour
{
    public bool IsOpen => isOpen || (partner != null && partner.isOpen);

    private bool isOpen;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private float animation;
    private float openingDirection = 1f;
    private WarehouseDoor partner;

    private void Start()
    {
        closedRotation = transform.rotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openingDirection * 105f, 0f);
    }

    private void Update()
    {
        animation = Mathf.MoveTowards(animation, isOpen ? 1f : 0f, Time.deltaTime * 1.8f);
        transform.rotation = Quaternion.Slerp(closedRotation, openRotation, animation);
    }

    public void TryOpen()
    {
        if (isOpen || (partner != null && partner.isOpen)) return;
        if (!KeyPickup.HasKey)
        {
            PickupToastUI.Show("Porta trancada", "Encontre a chave que está com um dos inimigos.");
            return;
        }

        isOpen = true;
        if (partner != null)
            partner.isOpen = true;
        GameFlowManager.MarkWarehouseOpened();
        PickupToastUI.Show("Galpão aberto", "A porta de aço range e se abre.");
    }

    public void ConfigureLeaf(float direction)
    {
        openingDirection = Mathf.Sign(direction);
    }

    public void SetPartner(WarehouseDoor other)
    {
        partner = other;
    }
}
