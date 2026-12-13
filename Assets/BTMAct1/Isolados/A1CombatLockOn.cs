using System.Collections.Generic;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(A1PlayerController))]
public sealed class A1CombatLockOn : MonoBehaviour
{
    [SerializeField, Min(1f)]
    private float range = 12f;
    [SerializeField, Min(1f)]
    private float breakRange = 16f;
    [SerializeField, Min(0f)]
    private float obstructionGrace = 0.4f;
    private A1PlayerController player;
    private A1EnemyHealth target;
    private bool locked;
    private float obstructedTime;
    // Trocar de alvo movendo o mouse para o lado (igual ao Ato 3): soma o movimento horizontal e,
    // passando do limite, trava no inimigo mais próximo daquele lado.
    [SerializeField, Min(0.5f)]
    private float flickAmount = 6f;
    [SerializeField, Min(0f)]
    private float switchCooldown = 0.35f;
    private float flick;
    private float lastSwitch = -10f;
    private TextMeshPro marker;
    private readonly List<Candidate> candidates = new List<Candidate>();
    private readonly HashSet<A1EnemyHealth> seen = new HashSet<A1EnemyHealth>();
    private struct Candidate
    {
        public A1EnemyHealth enemy;
        public float angle;
    }

    public A1EnemyHealth Target => CanControl && target != null && target.IsTargetable ? target : null;
    private bool CanFight => player != null && player.isActiveAndEnabled && player.CanFight && (player.GetComponent<A1PlayerHealth>() == null || !player.GetComponent<A1PlayerHealth>().IsDead);
    public bool CanControl => isActiveAndEnabled && CanFight && !A1PlayerController.IsGameplayBlocked;

    private void Awake() => player = GetComponent<A1PlayerController>();
    // Called before movement/attacks, so the rotation and hit selection use the same target.
    public void Tick()
    {
        if (!CanFight)
        {
            Release();
            return;
        }

        if (!CanControl)
            return;
        RefreshTarget();
        if (Input.GetMouseButtonDown(2))
            ToggleLock();
        else if (locked && Mathf.Abs(Input.mouseScrollDelta.y) > 0.1f)
            CycleTarget(Input.mouseScrollDelta.y > 0 ? 1 : -1);
        else if (locked)
        {
            flick = Mathf.MoveTowards(flick, 0f, flickAmount * 2f * Time.unscaledDeltaTime) + Input.GetAxis("Mouse X");
            if (Mathf.Abs(flick) >= flickAmount && Time.unscaledTime - lastSwitch >= switchCooldown)
            {
                if (SwitchToSide(flick > 0f ? 1 : -1))
                    lastSwitch = Time.unscaledTime;
                flick = 0f;
            }
        }
        else
            flick = 0f;
    }

    /// <summary>Trava no inimigo mais perto, na tela, do lado indicado (1 = direita, -1 = esquerda) do alvo atual.</summary>
    private bool SwitchToSide(int side)
    {
        if (!CanControl || !locked || target == null)
            return false;
        CollectCandidates();
        float current = 0f;
        foreach (Candidate candidate in candidates)
            if (candidate.enemy == target) { current = candidate.angle; break; }
        A1EnemyHealth best = null;
        float bestDelta = float.PositiveInfinity;
        foreach (Candidate candidate in candidates)
        {
            if (candidate.enemy == target) continue;
            float delta = (candidate.angle - current) * side;
            if (delta <= 0.5f || delta >= bestDelta) continue;
            bestDelta = delta;
            best = candidate.enemy;
        }
        return best != null && TryLock(best);
    }

    public void ToggleLock()
    {
        if (!CanControl)
            return;
        if (locked)
            Release();
        else
            TryLock(FindBest());
    }

    public bool TryLock(A1EnemyHealth enemy)
    {
        if (!CanControl || !IsCandidate(enemy, range) || !HasLineOfSight(enemy))
            return false;
        target = enemy;
        locked = true;
        obstructedTime = 0;
        return true;
    }

    public void Release()
    {
        target = null;
        locked = false;
        obstructedTime = 0;
        if (marker != null)
            marker.gameObject.SetActive(false);
    }

    private void RefreshTarget()
    {
        if (!locked)
            return;
        bool valid = IsCandidate(target, breakRange);
        if (valid)
        {
            obstructedTime = HasLineOfSight(target) ? 0 : obstructedTime + Time.deltaTime;
            valid = obstructedTime <= obstructionGrace;
        }

        if (valid)
            return;
        A1EnemyHealth next = FindBest();
        Release();
        TryLock(next);
    }

    public void CycleTarget(int direction)
    {
        if (!CanControl || !locked || direction == 0)
            return;
        CollectCandidates();
        if (candidates.Count == 0)
            return;
        candidates.Sort((a, b) =>
        {
            int order = a.angle.CompareTo(b.angle);
            return order != 0 ? order : a.enemy.GetEntityId().CompareTo(b.enemy.GetEntityId());
        });
        int index = candidates.FindIndex(candidate => candidate.enemy == target);
        int next = index < 0 ? (direction > 0 ? 0 : candidates.Count - 1) : (index + (direction > 0 ? 1 : -1) + candidates.Count) % candidates.Count;
        TryLock(candidates[next].enemy);
    }

    private A1EnemyHealth FindBest()
    {
        CollectCandidates();
        A1EnemyHealth best = null;
        float angle = float.PositiveInfinity;
        foreach (Candidate candidate in candidates)
        {
            float score = Mathf.Abs(candidate.angle);
            if (score >= angle)
                continue;
            angle = score;
            best = candidate.enemy;
        }

        return best;
    }

    private void CollectCandidates()
    {
        candidates.Clear();
        seen.Clear();
        Camera view = Camera.main;
        if (view == null)
            return;
        // Only queried on acquire/switch/loss, not a global scene search every frame.
        foreach (Collider body in Physics.OverlapSphere(transform.position, range, ~0, QueryTriggerInteraction.Ignore))
        {
            A1EnemyHealth enemy = body.GetComponentInParent<A1EnemyHealth>();
            if (enemy == null || !seen.Add(enemy) || !IsCandidate(enemy, range))
                continue;
            Vector3 screen = view.WorldToViewportPoint(enemy.AimPoint);
            if (screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1 || !HasLineOfSight(enemy))
                continue;
            Vector3 local = view.transform.InverseTransformDirection(enemy.AimPoint - view.transform.position);
            candidates.Add(new Candidate { enemy = enemy, angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg });
        }
    }

    private bool IsCandidate(A1EnemyHealth enemy, float maxDistance)
    {
        return enemy != null && enemy.IsTargetable && !enemy.transform.IsChildOf(transform) && (enemy.transform.position - transform.position).sqrMagnitude <= maxDistance * maxDistance;
    }

    public bool HasLineOfSight(A1EnemyHealth enemy)
    {
        if (enemy == null)
            return false;
        Vector3 origin = transform.position + Vector3.up * (player != null && player.IsCrouching ? 0.65f : 1f);
        Vector3 delta = enemy.AimPoint - origin;
        if (delta.sqrMagnitude < 0.0001f)
            return true;
        foreach (RaycastHit hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(transform) || hit.collider.GetComponentInParent<A1EnemyHealth>() == enemy)
                continue;
            return false;
        }

        return true;
    }

    private void LateUpdate()
    {
        if (!CanFight)
            Release();
        A1EnemyHealth current = Target;
        if (current == null)
        {
            if (marker != null)
                marker.gameObject.SetActive(false);
            return;
        }

        if (marker == null)
        {
            marker = new GameObject("Marcador_Mira").AddComponent<TextMeshPro>();
            marker.font = TMP_Settings.defaultFontAsset;
            marker.text = "<b>V</b>";
            marker.fontSize = 3.5f;
            marker.alignment = TextAlignmentOptions.Center;
            marker.color = GamePalette.Gold;
            marker.rectTransform.sizeDelta = new Vector2(1, 1);
        }

        marker.gameObject.SetActive(true);
        marker.transform.position = current.LockMarkerPosition;
        Camera view = Camera.main;
        if (view != null)
            marker.transform.rotation = view.transform.rotation;
    }

    private void OnDisable() => Release();

    private void OnDestroy()
    {
        if (marker != null)
            Destroy(marker.gameObject);
    }
}
