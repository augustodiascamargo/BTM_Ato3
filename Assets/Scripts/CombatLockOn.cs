using UnityEngine;

/// <summary>Enquadramento opcional de inimigos existentes; não altera ataques ou IA.</summary>
public sealed class CombatLockOn : MonoBehaviour
{
    [Min(1f)] public float acquisitionRange = 12f;
    [Min(1f)] public float releaseRange = 16f;
    [Range(10f, 180f)] public float acquisitionAngle = 75f;
    [Min(0f)] public float obstructionGrace = 0.5f;
    public LayerMask obstacleLayers = Physics.DefaultRaycastLayers;
    public int mouseButton = 2;
    public EnemyHealth CurrentTarget { get; private set; }
    public Vector3 TargetPoint => CurrentTarget != null ? AimPoint(CurrentTarget) : transform.position;
    private float obstructedFor;

    private static Vector3 AimPoint(EnemyHealth enemy)
    {
        var body = enemy.GetComponentInChildren<Collider>();
        return body != null ? body.bounds.center : enemy.transform.position + Vector3.up;
    }

    public bool TryLock(EnemyHealth enemy)
    {
        if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy ||
            Vector3.Distance(transform.position, enemy.transform.position) > acquisitionRange || !HasSight(enemy)) return false;
        CurrentTarget = enemy;
        obstructedFor = 0f;
        return true;
    }

    public void Release() { CurrentTarget = null; obstructedFor = 0f; }
    private void OnDisable() => Release();

    private bool HasSight(EnemyHealth enemy)
    {
        Vector3 origin = transform.position + Vector3.up;
        Vector3 delta = AimPoint(enemy) - origin;
        foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, obstacleLayers, QueryTriggerInteraction.Ignore))
            if (!hit.transform.IsChildOf(transform) && hit.transform != transform &&
                !hit.transform.IsChildOf(enemy.transform) && hit.transform != enemy.transform) return false;
        return true;
    }

    private void Update()
    {
        if (CurrentTarget != null)
        {
            if (CurrentTarget.IsDead || !CurrentTarget.gameObject.activeInHierarchy ||
                Vector3.Distance(transform.position, CurrentTarget.transform.position) > releaseRange) Release();
            else
            {
                obstructedFor = HasSight(CurrentTarget) ? 0f : obstructedFor + Time.deltaTime;
                if (obstructedFor > obstructionGrace) Release();
            }
        }
        if (PlayerController.IsGameplayBlocked || !Application.isFocused || Act2BodySwapTransition.IsPlaying) return;
        var controller = GetComponent<PlayerController>();
        if (controller != null && (!controller.enabled || !controller.combatEnabled)) { Release(); return; }
        if (!Input.GetMouseButtonDown(mouseButton)) return;
        if (CurrentTarget != null) { Release(); return; }
        Camera view = Camera.main;
        if (view == null) return;
        EnemyHealth best = null;
        float bestScore = float.PositiveInfinity;
        foreach (var enemy in FindObjectsByType<EnemyHealth>())
        {
            if (enemy.IsDead) continue;
            Vector3 delta = AimPoint(enemy) - view.transform.position;
            float angle = Vector3.Angle(view.transform.forward, delta);
            float range = Vector3.Distance(transform.position, enemy.transform.position);
            float score = angle + range * 0.5f;
            if (angle <= acquisitionAngle * 0.5f && range <= acquisitionRange && score < bestScore && HasSight(enemy))
            { best = enemy; bestScore = score; }
        }
        if (best != null) TryLock(best);
    }
}
