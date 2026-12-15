using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(A1CombatLockOn))]
public sealed class A1Act3LockOn : MonoBehaviour
{
    A1CombatLockOn lockOn;

    void Awake() => lockOn = GetComponent<A1CombatLockOn>();
    public A1EnemyHealth Target => lockOn != null ? lockOn.Target : null;

    public void ToggleLock() => lockOn.ToggleLock();

    public void Unlock() => lockOn.Release();

    void OnDisable()
    {
        if (lockOn != null)
            lockOn.Release();
    }
}
