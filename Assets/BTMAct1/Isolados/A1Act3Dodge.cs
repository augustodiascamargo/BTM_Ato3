using UnityEngine;

// O A1PlayerController executa o movimento da esquiva.
[DisallowMultipleComponent, RequireComponent(typeof(A1PlayerController))]
public sealed class A1Act3Dodge : MonoBehaviour
{
    A1PlayerController controller;

    void Awake() => controller = GetComponent<A1PlayerController>();
    public bool IsInvulnerable => isActiveAndEnabled && controller != null && controller.IsDodgeInvulnerable;

    public bool TryDodge(Vector3 direction) => isActiveAndEnabled && controller.TryDodge(direction);
}
