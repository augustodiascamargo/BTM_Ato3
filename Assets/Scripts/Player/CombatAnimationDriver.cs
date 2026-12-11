using UnityEngine;

public enum CombatAnimationStyle
{
    Unarmed,
    OneHand,
    TwoHands,
    Polearm,
    Shield
}

// A morte tem prioridade sobre ataques e reações a dano.
[DisallowMultipleComponent]
public sealed class CombatAnimationDriver : MonoBehaviour
{
    [SerializeField]
    private CombatAnimationStyle style;
    private Animator animator;
    private bool dead;
    private bool rightHand;
    private float reactingUntil;
    public bool IsReacting => !dead && Time.time < reactingUntil;
    public bool IsDead => dead;
    public CombatAnimationStyle Style { get => style; set => style = value; }

    public static CombatAnimationDriver Ensure(GameObject owner)
    {
        var driver = owner.GetComponent<CombatAnimationDriver>();
        if (driver == null)
            driver = owner.AddComponent<CombatAnimationDriver>();
        driver.Bind();
        return driver;
    }

    private void Awake() => Bind();

    private void Bind()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);
        if (animator == null)
            return;
        // As animações seguem o corpo, mesmo quando a consciência troca de personagem.
        if (animator.avatar != null && animator.avatar.name.Contains("HumanF"))
        {
            var female = Resources.Load<AnimatorOverrideController>("CombatFemale");
            if (female != null && animator.runtimeAnimatorController == female.runtimeAnimatorController)
                animator.runtimeAnimatorController = female;
        }
    }

    private bool Ready => animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null && animator.HasState(0, Animator.StringToHash("Base Layer.Death"));

    public void SetCombat(bool active)
    {
        if (!Ready || dead)
            return;
        animator.SetBool("InCombat", active);
        animator.SetFloat("CombatStyle", (float)style);
    }

    public void PlayAttack()
    {
        if (!Ready || dead || IsReacting)
            return;
        string state;
        switch (style)
        {
            case CombatAnimationStyle.TwoHands:
                state = "AttackTwoHands";
                break;
            case CombatAnimationStyle.Polearm:
                state = "AttackPolearm";
                break;
            case CombatAnimationStyle.Shield:
                state = "AttackShield";
                break;
            default:
                state = rightHand ? "AttackRight" : "AttackLeft";
                rightHand = !rightHand;
                break;
        }

        animator.ResetTrigger("Attack");
        animator.CrossFadeInFixedTime("Base Layer." + state, 0.07f, 0, 0f);
    }

    public void PlayComboAttack(int index)
    {
        if (style != CombatAnimationStyle.Unarmed)
        {
            PlayAttack();
            return;
        }

        if (!Ready || dead || IsReacting)
            return;
        string state = index == 2 ? "AttackTwoHands" : index == 1 ? "AttackRight" : "AttackLeft";
        animator.ResetTrigger("Attack");
        animator.CrossFadeInFixedTime("Base Layer." + state, 0.07f, 0, 0f);
    }

    public void PlayDamage()
    {
        if (!Ready || dead)
            return;
        reactingUntil = Time.time + ClipDuration("CombatDamage01", 0.4f);
        animator.ResetTrigger("Attack");
        animator.SetBool("IsJumping", false);
        animator.CrossFadeInFixedTime("Base Layer.Damage", 0.04f, 0, 0f);
    }

    public float PlayDeath()
    {
        if (dead)
            return 0f;
        dead = true;
        if (!Ready)
            return 0f;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.ResetTrigger("Attack");
        animator.SetBool("IsJumping", false);
        animator.SetBool("InCombat", false);
        animator.SetBool("IsDead", true);
        animator.SetFloat("Speed", 0f);
        animator.CrossFadeInFixedTime("Base Layer.Death", 0.06f, 0, 0f);
        return ClipDuration("Death01", 1f) + 0.1f;
    }

    private float ClipDuration(string suffix, float fallback)
    {
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            if (clip != null && clip.name.EndsWith("@" + suffix))
                return clip.length;
        return fallback;
    }
}
