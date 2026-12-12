using UnityEngine;

/// <summary>
/// Vira a personagem para a mira na hora do soco (e para o guarda mais perto da mira).
/// Ao andar, quem gira é o PlayerController, para a direção do movimento: andar "para trás" vira de costas
/// para a câmera e anda de frente (antes ela ficava sempre de frente para a mira e recuava de costas).
/// Com a mira travada (botão do meio do mouse), quem decide a direção é o Act3LockOn.
/// Roda antes do PlayerController para o soco já sair na direção certa no mesmo quadro do clique.
/// </summary>
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(PlayerController))]
public sealed class Act3AimFacing : MonoBehaviour
{
    [Tooltip("Ligado: fica sempre de frente para a mira (anda de costas ao recuar). Desligado: só vira no soco.")]
    [SerializeField] bool alwaysFaceAim = false;
    [SerializeField] float turnSpeed = 16f;

    [Header("Ajuste de mira no soco")]
    [Tooltip("No clique, vira para o guarda mais perto da mira dentro desta distância.")]
    [SerializeField] float assistRange = 2f;
    [SerializeField] float assistAngle = 70f;

    Act3LockOn lockOn;
    PlayerController controller;
    Quaternion aim;

    void Awake()
    {
        lockOn = GetComponent<Act3LockOn>();
        controller = GetComponent<PlayerController>();
    }

    void OnEnable()
    {
        if (controller != null) controller.BeforeAttack += OnBeforeAttack;
    }

    void OnDisable()
    {
        if (controller != null) controller.BeforeAttack -= OnBeforeAttack;
    }

    /// <summary>
    /// Na hora em que o soco sai de verdade (pode ser alguns quadros depois do clique, pelo buffer),
    /// vira para o guarda mais perto da mira. Antes isso só acontecia no quadro do clique e, como o
    /// LateUpdate volta a virar para a câmera, o soco guardado no buffer saía torto e errava.
    /// </summary>
    void OnBeforeAttack()
    {
        if (Act3Cards.IsPlaying || (lockOn != null && lockOn.Target != null))
            return;
        if (!AimRotation(out Quaternion aimRotation))
            aimRotation = transform.rotation;
        if (AssistTarget(aimRotation, out Quaternion toGuard))
            transform.rotation = toGuard;
    }

    void Update()
    {
        if (Act3Cards.IsPlaying || !AimRotation(out aim))
            return;
        if (lockOn == null)
            lockOn = GetComponent<Act3LockOn>();
        if (lockOn != null && lockOn.Target != null)
            return;

        // Na hora do clique, vira de uma vez: o PlayerController usa transform.forward neste mesmo quadro.
        // Se houver um guarda perto da mira, vira para ele (ajuste leve, como nos jogos de briga).
        if (Input.GetMouseButtonDown(0))
            transform.rotation = AssistTarget(aim, out Quaternion toGuard) ? toGuard : aim;
    }

    void LateUpdate()
    {
        if (!alwaysFaceAim || Act3Cards.IsPlaying || (lockOn != null && lockOn.Target != null))
            return;
        if (AimRotation(out aim))
            transform.rotation = Quaternion.Slerp(transform.rotation, aim, turnSpeed * Time.deltaTime);
    }

    bool AssistTarget(Quaternion aimRotation, out Quaternion rotation)
    {
        rotation = aimRotation;
        Vector3 aimForward = aimRotation * Vector3.forward;
        float best = float.MaxValue;
        foreach (FactoryGuardAI guard in FactoryGuardAI.All)
        {
            if (guard == null || guard.IsDead)
                continue;
            Vector3 to = guard.transform.position - transform.position;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance > assistRange || distance < 0.05f)
                continue;
            float angle = Vector3.Angle(aimForward, to);
            if (angle > assistAngle && distance > assistRange * 0.5f)
                continue; // fora da mira só vale se estiver colado
            float score = angle + distance * 20f; // prefere o que está na mira e perto
            if (score >= best)
                continue;
            best = score;
            rotation = Quaternion.LookRotation(to);
        }
        return best < float.MaxValue;
    }

    static bool AimRotation(out Quaternion rotation)
    {
        rotation = Quaternion.identity;
        Camera cam = Camera.main;
        if (cam == null)
            return false;
        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
            return false;
        rotation = Quaternion.LookRotation(forward);
        return true;
    }
}
