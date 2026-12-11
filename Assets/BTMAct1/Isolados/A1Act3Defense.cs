using UnityEngine;

// A defesa e seus comandos ficam no A1PlayerController.
[DisallowMultipleComponent, RequireComponent(typeof(A1PlayerController))]
public sealed class A1Act3Defense : MonoBehaviour
{
    A1PlayerController controller;

    void Awake() => controller = GetComponent<A1PlayerController>();
    public bool IsBlocking => isActiveAndEnabled && controller != null && controller.IsDefending;

    public bool TryBlock(Vector3 attackerPosition) => isActiveAndEnabled && controller != null && controller.TryBlockIncomingHit(attackerPosition);
}
