using UnityEngine;

/// <summary>
/// Fúria do Ato 1, com a mesma regra do Ato 3 (Act3Fury):
/// - carrega com os socos que acertam e com a furtividade; não enche sozinha com o tempo
///   (a regra antiga continua em "Encher com o tempo");
/// - cheia, fica esperando: o jogador aciona com R e os socos causam dano extra por alguns segundos.
///   Antes ela se acionava sozinha ao encher e a barra descia sem o jogador pedir.
/// </summary>
public class FuryMeter : MonoBehaviour
{
    [Tooltip("Regra antiga: a barra também enche sozinha com o tempo (secondsToFill).")]
    [SerializeField]
    private bool fillOverTime = false;
    [Tooltip("Regra antiga: aciona sozinha ao encher. Desligado, espera a tecla de ativação.")]
    [SerializeField]
    private bool autoActivate = false;
    [Tooltip("Tecla para acionar a fúria quando a barra estiver cheia.")]
    [SerializeField]
    private KeyCode activateKey = KeyCode.R;
    [SerializeField, Min(1f)]
    private float secondsToFill = 60f;
    [SerializeField, Min(0f)]
    private float recoveryDelayAfterDamage = 20f;
    [SerializeField, Min(0f)]
    private float fullChargeHoldSeconds = 0f;
    [SerializeField, Min(1f)]
    private float furyBuffDuration = 10f;
    [SerializeField, Min(1f)]
    private float furyDamageMultiplier = 2f;
    [SerializeField, Min(1f)]
    private float furySpeedMultiplier = 1f;
    [Tooltip("Quanto da barra cada soco que acerta um guarda carrega (igual ao Ato 3).")]
    [SerializeField, Range(0f, 1f)]
    private float hitBonus = 0.1f;
    private float charge;
    private float resumeChargingAt;
    private float fullChargeReadyAt = -1f;
    private float buffEndsAt;
    private bool furyBuffActive;
    private A1PlayerHealth playerHealth;
    public float Charge => charge;
    public bool IsFull => charge >= 1f;
    public bool IsEmpowered => furyBuffActive && Time.time < buffEndsAt;
    /// <summary>Barra cheia, esperando o jogador acionar.</summary>
    public bool IsReady => IsFull && !furyBuffActive;
    public KeyCode ActivateKey => activateKey;

    private void Awake()
    {
        playerHealth = GetComponent<A1PlayerHealth>();
    }

    private void Update()
    {
        A1PlayerController playerController = GetComponent<A1PlayerController>();
        bool canFight = playerController == null || playerController.CanFight;
        if (A1PlayerController.IsGameplayBlocked || (playerHealth != null && playerHealth.IsDead))
            return;
        if (fillOverTime && canFight && !furyBuffActive && charge < 1f && Time.time >= resumeChargingAt && (playerHealth == null || !playerHealth.IsDead))
        {
            charge = Mathf.Min(1f, charge + Time.deltaTime / secondsToFill);
            if (charge >= 1f && fullChargeReadyAt < 0f)
                fullChargeReadyAt = Time.time + fullChargeHoldSeconds;
        }

        if (canFight)
        {
            if (!autoActivate && IsReady && Input.GetKeyDown(activateKey))
                TryActivate();
            UpdateFuryReward();
        }
    }

    /// <summary>Aciona a fúria se a barra estiver cheia. Retorna se acionou.</summary>
    public bool TryActivate()
    {
        var controller = GetComponent<A1PlayerController>();
        if (!IsReady || (playerHealth != null && playerHealth.IsDead) || (controller != null && !controller.CanFight))
            return false;
        if (controller != null)
            controller.ActivateFuryBuff(furyBuffDuration, furyDamageMultiplier, furySpeedMultiplier);
        furyBuffActive = true;
        buffEndsAt = Time.time + furyBuffDuration;
        fullChargeReadyAt = -1f;
        return true;
    }

    public void NotifyDamage()
    {
        resumeChargingAt = Time.time + recoveryDelayAfterDamage;
    }

    public void AddStealthBonus(float amount)
    {
        var controller = GetComponent<A1PlayerController>();
        if (amount <= 0f || furyBuffActive || A1PlayerController.IsGameplayBlocked || (playerHealth != null && playerHealth.IsDead) || (controller != null && !controller.CanFight))
            return;
        bool wasFull = IsFull;
        charge = Mathf.Clamp01(charge + amount);
        if (!wasFull && IsFull && fullChargeReadyAt < 0f)
            fullChargeReadyAt = Time.time + fullChargeHoldSeconds;
    }

    public void AddHitBonus() => AddStealthBonus(hitBonus);

    private void UpdateFuryReward()
    {
        if (playerHealth == null || playerHealth.IsDead)
            return;
        if (furyBuffActive)
        {
            charge = Mathf.Clamp01((buffEndsAt - Time.time) / Mathf.Max(0.01f, furyBuffDuration));
            if (Time.time >= buffEndsAt)
            {
                charge = 0f;
                fullChargeReadyAt = -1f;
                furyBuffActive = false;
            }

            return;
        }

        // Cheia, a barra fica parada esperando o R (sem descer). Só a regra antiga aciona sozinha.
        if (!autoActivate || !IsFull)
            return;
        if (fullChargeReadyAt >= 0f && Time.time >= fullChargeReadyAt)
            TryActivate();
    }
}
