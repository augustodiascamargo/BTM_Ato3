using UnityEngine;

/// <summary>
/// Defesa (GDD): segurando o botão direito, os socos dos guardas que vêm pela frente são bloqueados.
/// No 3º soco bloqueado a defesa quebra e fica alguns segundos indisponível.
/// O botão direito continua sendo o arremesso quando há um objeto na mão.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public sealed class Act3Defense : MonoBehaviour
{
    [SerializeField] int hitsToBreak = 3;
    [SerializeField] float brokenSeconds = 3f;
    [Tooltip("Sem levar soco por esse tempo, a defesa volta inteira.")]
    [SerializeField] float recoverAfter = 4f;
    [Tooltip("Só bloqueia golpes vindos da frente (ângulo máximo).")]
    [SerializeField] float blockAngle = 75f;

    public bool IsBlocking { get; private set; }

    PlayerPickup pickup;
    Animator animator;
    bool hasBlockBool;
    int blockedHits;
    float brokenUntil;
    float lastBlockedAt;

    void Awake()
    {
        pickup = GetComponent<PlayerPickup>();
        animator = GetComponent<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.name == "Block" && p.type == AnimatorControllerParameterType.Bool)
                    hasBlockBool = true;
    }

    void Update()
    {
        if (blockedHits > 0 && Time.time - lastBlockedAt > recoverAfter)
            blockedHits = 0;

        bool broken = Time.time < brokenUntil;
        bool holdingObject = pickup != null && pickup.IsHolding;
        IsBlocking = !Act3Cards.IsPlaying && !broken && !holdingObject && Input.GetMouseButton(1);

        if (hasBlockBool)
            animator.SetBool("Block", IsBlocking);
        Act3Hud.SetDefense(hitsToBreak - blockedHits, hitsToBreak, broken, IsBlocking);
    }

    /// <summary>Chamado pelo guarda na hora do soco. Retorna true se o golpe foi bloqueado.</summary>
    public bool TryBlock(Vector3 attackerPosition)
    {
        if (!IsBlocking)
            return false;
        Vector3 toAttacker = attackerPosition - transform.position;
        toAttacker.y = 0f;
        if (Vector3.Angle(transform.forward, toAttacker) > blockAngle)
            return false;

        blockedHits++;
        lastBlockedAt = Time.time;
        if (blockedHits >= hitsToBreak)
        {
            blockedHits = 0;
            brokenUntil = Time.time + brokenSeconds;
            IsBlocking = false;
            Act3Hud.Flash("Defesa quebrada!", 1.8f);
        }
        return true;
    }
}
