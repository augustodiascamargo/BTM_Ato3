using UnityEngine;

public class A1WarehouseDoor : MonoBehaviour
{
    public bool IsOpen => isOpen || (partner != null && partner.isOpen);

    private bool isOpen;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private float animation;
    private float openingDirection = 1f;
    private A1WarehouseDoor partner;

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
        if (isOpen || (partner != null && partner.isOpen))
            return;
        if (!A1KeyPickup.HasKey)
        {
            A1PickupToastUI.Show("Porta trancada", "Encontre a chave que está com um dos inimigos.");
            return;
        }

        isOpen = true;
        if (partner != null)
            partner.isOpen = true;
        A1GameFlowManager.MarkWarehouseOpened();
        A1PickupToastUI.Show("Galpão aberto", "A porta de aço range e se abre.");
    }

    public void ConfigureLeaf(float direction)
    {
        openingDirection = Mathf.Sign(direction);
    }

    public void SetPartner(A1WarehouseDoor other)
    {
        partner = other;
    }
}
