using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Combate em fluxo (Ato 3), feito para lutar contra vários guardas ao mesmo tempo:
/// - COMBO é da Elisa, não de um guarda: cada soco que acerta, contra-ataque ou especial soma.
///   O combo continua trocando de alvo; zera se ela apanhar ou ficar sem acertar por "comboWindow" segundos.
/// - SALTO: o clique escolhe o guarda mais próximo na direção das setas (ou da câmera) e, se ele estiver
///   longe do alcance do soco, a Elisa avança rápido até ele antes de bater.
/// - CONTRA-ATAQUE: botão direito na hora em que um guarda pisca (amarelo ou laranja) anula o golpe,
///   derruba quem estava atacando (todos os que piscavam perto) e soma ao combo.
///   Segurar o botão continua sendo a defesa normal.
/// - ESPECIAL (F): com combo ×5, nocaute em um guarda; com ×8, onda de choque em todos em volta.
///   O especial gasta o combo.
/// </summary>
[DefaultExecutionOrder(-45)] // antes do Act3Combat (-40) e do PlayerController
[RequireComponent(typeof(PlayerController))]
public sealed class Act3FreeFlow : MonoBehaviour
{
    [Header("Combo")]
    [SerializeField] float comboWindow = 1.6f;
    [SerializeField] int takedownAt = 5;
    [SerializeField] int shockwaveAt = 8;
    [SerializeField] KeyCode specialKey = KeyCode.F;

    [Header("Salto até o alvo")]
    [SerializeField] float jumpRange = 5f;
    [Tooltip("Distância (até a borda do guarda) em que o salto para e o soco sai.")]
    [SerializeField] float jumpStopGap = 0.45f;
    [SerializeField] float jumpSpeed = 14f;
    [SerializeField, Range(10f, 180f)] float jumpAngle = 70f;

    [Header("Contra-ataque")]
    [SerializeField] float counterRange = 2.6f;
    [SerializeField] float counterInvulnerable = 0.5f;

    [Header("Onda de choque")]
    [SerializeField] float shockwaveRadius = 3.2f;

    public static Act3FreeFlow Instance { get; private set; }
    public int Combo { get; private set; }
    public bool IsDashing { get; private set; }
    /// <summary>A Elisa não leva dano logo depois de um contra-ataque ou especial.</summary>
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    PlayerController controller;
    CharacterController body;
    PlayerHealth health;
    PlayerPickup pickup;
    Animator animator;
    float lastHitAt = -10f;
    float lastHealth;
    float invulnerableUntil;
    int lastShownCombo = -1;
    bool hasAttackTrigger, hasAttackIndex;

    static readonly int AttackHash = Animator.StringToHash("Attack");
    static readonly int AttackIndexHash = Animator.StringToHash("AttackIndex");

    void Awake()
    {
        Instance = this;
        controller = GetComponent<PlayerController>();
        body = GetComponent<CharacterController>();
        health = GetComponent<PlayerHealth>();
        pickup = GetComponent<PlayerPickup>();
        animator = GetComponent<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.nameHash == AttackHash) hasAttackTrigger = true;
                if (p.nameHash == AttackIndexHash) hasAttackIndex = true;
            }
    }

    void OnEnable() => controller.Attacked += OnPunch;
    void OnDisable()
    {
        controller.Attacked -= OnPunch;
        IsDashing = false;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        if (health != null) lastHealth = health.CurrentHealth;
        ShowCombo();
    }

    void Update()
    {
        // Apanhou: o combo cai.
        if (health != null)
        {
            if (health.CurrentHealth < lastHealth)
                Break();
            lastHealth = health.CurrentHealth;
        }
        if (Combo > 0 && Time.time - lastHitAt > comboWindow)
            Break();

        bool free = !Act3Cards.IsPlaying && !CutsceneDirector.IsPlaying && controller.enabled &&
                    (pickup == null || !pickup.IsHolding);
        if (free && !IsDashing)
        {
            if (Input.GetMouseButtonDown(1))
                TryCounter();
            if (Input.GetMouseButtonDown(0))
                TryJump();
            if (Input.GetKeyDown(specialKey))
                TrySpecial();
        }
        ShowCombo();
    }

    // ------------------------------------------------------------------ soco e salto
    void OnPunch(EnemyHealth target)
    {
        if (target != null)
            Add(1);
    }

    /// <summary>Guarda mais perto na direção das setas (ou da câmera), até jumpRange.</summary>
    FactoryGuardAI PickTarget(float range, float maxAngle)
    {
        // Sem seta apertada: o guarda mais perto, em qualquer direção. Com seta: o mais perto naquela direção.
        bool aiming = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).sqrMagnitude > 0.01f;
        if (!aiming) maxAngle = 180f;
        Vector3 wanted = InputDirection();
        FactoryGuardAI best = null;
        float bestScore = float.MaxValue;
        foreach (FactoryGuardAI g in FactoryGuardAI.All)
        {
            if (g == null || g.IsDead || !g.isActiveAndEnabled)
                continue;
            Vector3 to = g.transform.position - transform.position;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance > range)
                continue;
            float angle = distance > 0.01f ? Vector3.Angle(wanted, to) : 0f;
            if (angle > maxAngle && distance > 1.2f)
                continue;
            float score = distance + angle * 0.03f;
            if (score < bestScore) { bestScore = score; best = g; }
        }
        return best;
    }

    Vector3 InputDirection()
    {
        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        Camera cam = Camera.main;
        Vector3 forward = cam != null ? cam.transform.forward : transform.forward;
        Vector3 right = cam != null ? cam.transform.right : transform.right;
        forward.y = 0f; right.y = 0f;
        forward.Normalize(); right.Normalize();
        Vector3 dir = input.sqrMagnitude > 0.01f ? forward * input.y + right * input.x : forward;
        return dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
    }

    void TryJump()
    {
        FactoryGuardAI target = PickTarget(jumpRange, jumpAngle);
        if (target == null)
            return;
        float reach = controller.attackForwardOffset + controller.attackRadius;
        if (Gap(target) <= reach * 0.85f)
            return; // já está no alcance: o soco normal resolve
        StartCoroutine(Jump(target));
    }

    /// <summary>Distância até a borda do corpo do guarda.</summary>
    float Gap(FactoryGuardAI g)
    {
        Vector3 to = g.transform.position - transform.position;
        to.y = 0f;
        Collider c = g.GetComponent<Collider>();
        float radius = c != null ? Mathf.Max(c.bounds.extents.x, c.bounds.extents.z) : 0.3f;
        return Mathf.Max(0f, to.magnitude - radius);
    }

    IEnumerator Jump(FactoryGuardAI target)
    {
        IsDashing = true;
        controller.attackSuppressed = true; // o clique fica guardado e o soco sai na chegada
        float limit = 0.45f;
        while (limit > 0f && target != null && !target.IsDead)
        {
            Vector3 to = target.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(to);
            float gap = Gap(target);
            if (gap <= jumpStopGap)
                break;
            float step = Mathf.Min(gap - jumpStopGap, jumpSpeed * Time.deltaTime);
            body.Move(to.normalized * step);
            limit -= Time.deltaTime;
            yield return null;
        }
        IsDashing = false;
        controller.attackSuppressed = false;
        controller.QueueAttack(); // o clique foi engolido durante o salto: o soco sai agora
    }

    // ------------------------------------------------------------------ contra-ataque
    void TryCounter()
    {
        var hits = new List<FactoryGuardAI>();
        foreach (FactoryGuardAI g in FactoryGuardAI.All)
            if (g != null && !g.IsDead && g.IsTelegraphing && Gap(g) <= counterRange)
                hits.Add(g);
        if (hits.Count == 0)
            return; // ninguém atacando: o botão vira defesa normal (Act3Defense)

        hits.Sort((a, b) => Gap(a).CompareTo(Gap(b)));
        FaceTowards(hits[0].transform.position);
        foreach (FactoryGuardAI g in hits)
        {
            g.Countered(transform.position);
            Add(1);
        }
        invulnerableUntil = Time.time + counterInvulnerable;
        PlayStrike(2);
        Act3Juice.HitStop(0.08f);
        Act3Juice.Shake(0.1f, 0.18f);
        Act3Hud.Flash(hits.Count > 1 ? "CONTRA-ATAQUE ×" + hits.Count + "!" : "CONTRA-ATAQUE!", 0.9f);
    }

    // ------------------------------------------------------------------ especial
    void TrySpecial()
    {
        if (Combo >= shockwaveAt)
        {
            int n = 0;
            foreach (FactoryGuardAI g in new List<FactoryGuardAI>(FactoryGuardAI.All))
            {
                if (g == null || g.IsDead || Gap(g) > shockwaveRadius)
                    continue;
                g.Shockwave(transform.position);
                n++;
            }
            invulnerableUntil = Time.time + 0.8f;
            PlayStrike(2);
            Act3Juice.Sparks(transform.position + Vector3.up * 0.5f, new Color(1f, 0.75f, 0.3f), 60);
            Act3Juice.HitStop(0.14f);
            Act3Juice.Shake(0.25f, 0.35f);
            Act3Hud.Flash("ONDA DE CHOQUE" + (n > 0 ? " ×" + n : "") + "!", 1.2f);
            Spend();
            return;
        }
        if (Combo >= takedownAt)
        {
            FactoryGuardAI target = PickTarget(2.8f, 120f);
            if (target == null)
            {
                Act3Hud.Flash("Chegue perto de um guarda", 0.9f);
                return;
            }
            FaceTowards(target.transform.position);
            target.TakenDown();
            invulnerableUntil = Time.time + 0.6f;
            PlayStrike(2);
            Act3Juice.HitStop(0.16f);
            Act3Juice.Shake(0.22f, 0.3f);
            Act3Hud.Flash("NOCAUTE!", 1f);
            Spend();
        }
    }

    // ------------------------------------------------------------------ utilidades
    void Add(int amount)
    {
        Combo += amount;
        lastHitAt = Time.time;
    }

    void Break()
    {
        if (Combo >= 3)
            Act3Hud.Flash("Combo ×" + Combo, 0.8f);
        Combo = 0;
    }

    void Spend()
    {
        Combo = 0;
        lastHitAt = Time.time;
    }

    void FaceTowards(Vector3 point)
    {
        Vector3 to = point - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(to);
    }

    void PlayStrike(int index)
    {
        if (animator == null) return;
        if (hasAttackIndex) animator.SetInteger(AttackIndexHash, index);
        if (hasAttackTrigger) animator.SetTrigger(AttackHash);
    }

    void ShowCombo()
    {
        float timeLeft = Combo > 0 ? Mathf.Clamp01(1f - (Time.time - lastHitAt) / comboWindow) : 0f;
        string hint = Combo >= shockwaveAt ? "F: ONDA DE CHOQUE"
                    : Combo >= takedownAt ? "F: NOCAUTE"
                    : "";
        Act3Hud.SetCombo(Combo, timeLeft, hint, Combo != lastShownCombo);
        lastShownCombo = Combo;
    }
}
