using UnityEngine;

public class FuryMeter : MonoBehaviour
{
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
    [SerializeField, Range(0f, 1f)]
    private float hitBonus = 0.06f;
    private float charge;
    private float resumeChargingAt;
    private float fullChargeReadyAt = -1f;
    private float buffEndsAt;
    private bool furyBuffActive;
    private A1PlayerHealth playerHealth;
    public float Charge => charge;
    public bool IsFull => charge >= 1f;
    public bool IsEmpowered => furyBuffActive && Time.time < buffEndsAt;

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
        if (canFight && !furyBuffActive && charge < 1f && Time.time >= resumeChargingAt && (playerHealth == null || !playerHealth.IsDead))
        {
            charge = Mathf.Min(1f, charge + Time.deltaTime / secondsToFill);
            if (charge >= 1f && fullChargeReadyAt < 0f)
                fullChargeReadyAt = Time.time + fullChargeHoldSeconds;
        }

        if (canFight)
            UpdateFuryReward();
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

        if (!IsFull)
            return;
        if (fullChargeReadyAt >= 0f && Time.time >= fullChargeReadyAt)
        {
            A1PlayerController controller = GetComponent<A1PlayerController>();
            if (controller != null)
                controller.ActivateFuryBuff(furyBuffDuration, furyDamageMultiplier, furySpeedMultiplier);
            furyBuffActive = true;
            buffEndsAt = Time.time + furyBuffDuration;
        }
    }
}
