using System.Collections;
using UnityEngine;

/// <summary>
/// Quem está controlando o corpo de Elisa no Ato 3.
/// Elisa: mais ágil e silenciosa. Ethan: mais lento e barulhento (a fúria é o bônus de dano dele).
/// </summary>
[RequireComponent(typeof(PlayerController))]
public sealed class Act3Character : MonoBehaviour
{
    public enum Who { Elisa, Ethan }

    [SerializeField] Who startAs = Who.Elisa;

    [Header("Dano do soco (GDD: 1 por soco)")]
    [SerializeField, Min(0.1f)] float punchDamage = 1f;

    [Header("Soco (o padrão do PlayerController é do tamanho original, 1,05 m + raio 1,5 m)")]
    [Tooltip("Alcance até a borda do corpo do guarda. Precisa cobrir o recuo que ele leva a cada soco.")]
    [SerializeField] float punchReach = 1.45f;
    [Tooltip("Abertura à frente da Elisa em que o soco acerta (a mira já vira para o guarda no clique).")]
    [SerializeField, Range(30f, 360f)] float punchArc = 140f;
    [Tooltip("Intervalo entre socos: menor que a janela do combo para os 3 golpes saírem em sequência.")]
    [SerializeField] float punchCooldown = 0.42f;
    [Tooltip("Passo curto em direção ao guarda a cada soco, para o combo acompanhar quando ele recua.")]
    [SerializeField] float punchLunge = 0.45f;

    [Header("Velocidade relativa ao jogador base")]
    [SerializeField] float elisaSpeedMultiplier = 1.1f;
    [SerializeField] float ethanSpeedMultiplier = 0.88f;

    [Header("Ethan é barulhento")]
    [SerializeField] float ethanStepNoiseRadius = 5f;
    [SerializeField] float ethanStepInterval = 0.6f;

    public static Act3Character Instance { get; private set; }
    public Who Current { get; private set; }
    public float BaseDamage => punchDamage;

    PlayerController controller;
    PlayerPickup pickup;
    float baseWalk, baseSprint, baseCrouch;
    float nextStepNoise;

    static readonly Color ElisaColor = new Color(0.75f, 0.84f, 0.95f);
    static readonly Color EthanColor = new Color(0.96f, 0.76f, 0.45f);

    void Awake()
    {
        Instance = this;
        controller = GetComponent<PlayerController>();
        baseWalk = controller.walkSpeed;
        baseSprint = controller.sprintSpeed;
        baseCrouch = controller.crouchSpeed;
        controller.canJump = false; // o Ato 3 não tem pulo
        BTMSkirtClearance.Ensure(gameObject); // barris e caixotes não entram na saia da Elisa
        // O aviso "[ E ] PEGAR OBJETO" no centro da tela vira o selo em cima do objeto (Act3InteractMarker).
        pickup = GetComponent<PlayerPickup>();
        if (pickup != null)
            pickup.showCenterPrompt = false;
        // A câmera do time (versão do Ato 2) já tem colisão própria: o Act3CameraCollision não entra mais.
        // Ela também cria um CombatLockOn (mira do Ato 2, botão do meio) no jogador. No Ato 3 a mira é o
        // Act3LockOn, que usa o botão do meio (o Tab é do objetivo): o do Ato 2 fica desligado para não haver duas miras.
        CombatLockOn act2LockOn = GetComponent<CombatLockOn>();
        if (act2LockOn == null) act2LockOn = gameObject.AddComponent<CombatLockOn>();
        act2LockOn.enabled = false;
        controller.attackForwardOffset = 0f;
        controller.attackRadius = punchReach;
        controller.attackArc = punchArc;
        controller.attackCooldown = punchCooldown;
        controller.attackLunge = punchLunge;
        // Defesa e mira travada entram junto, sem precisar recriar a cena.
        if (GetComponent<Act3Defense>() == null) gameObject.AddComponent<Act3Defense>();
        if (GetComponent<Act3LockOn>() == null) gameObject.AddComponent<Act3LockOn>();
        if (GetComponent<Act3Combat>() == null) gameObject.AddComponent<Act3Combat>();
        if (GetComponent<Act3AimFacing>() == null) gameObject.AddComponent<Act3AimFacing>();
        if (GetComponent<Act3FreeFlow>() == null) gameObject.AddComponent<Act3FreeFlow>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        Apply(startAs, false);
    }

    public void Apply(Who who, bool announce)
    {
        Current = who;
        float multiplier = who == Who.Elisa ? elisaSpeedMultiplier : ethanSpeedMultiplier;
        controller.walkSpeed = baseWalk * multiplier;
        controller.sprintSpeed = baseSprint * multiplier;
        controller.crouchSpeed = baseCrouch * multiplier;
        controller.attackDamage = punchDamage;

        if (who == Who.Elisa)
            Act3Hud.SetCharacter("ELISA", ElisaColor);
        else
            Act3Hud.SetCharacter("ETHAN (no corpo de Elisa)", EthanColor);

        if (announce)
        {
            Act3Hud.Flash(who == Who.Ethan ? "Ethan assumiu o controle" : "Elisa está de volta", 3f);
            // O modelo continua o da Elisa: um brilho rápido mostra que outra pessoa assumiu o corpo.
            StartCoroutine(SwapGlow(who == Who.Ethan ? EthanGlow : ElisaGlow));
        }
    }

    static readonly Color EthanGlow = new Color(0.35f, 0.6f, 1f);
    static readonly Color ElisaGlow = new Color(1f, 0.82f, 0.55f);

    IEnumerator SwapGlow(Color color)
    {
        Animator animator = GetComponent<Animator>();
        Transform chest = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Chest) : null;
        Vector3 center = chest != null ? chest.position : transform.position + Vector3.up * 0.5f;
        Act3Juice.Sparks(center, color, 36);

        Light glow = new GameObject("Brilho_Troca").AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = color;
        glow.range = 2.5f;
        glow.shadows = LightShadows.None;
        const float duration = 0.7f;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (chest != null) center = chest.position;
            glow.transform.position = center;
            glow.intensity = Mathf.Lerp(6f, 0f, t / duration);
            yield return null;
        }
        Destroy(glow.gameObject);
    }

    void Update()
    {
        ShowPickupMarker();
        if (Current != Who.Ethan || Act3Cards.IsPlaying)
            return;
        if (!controller.IsMoving() || controller.IsCrouching || Time.time < nextStepNoise)
            return;
        nextStepNoise = Time.time + ethanStepInterval;
        Act3Noise.Emit(transform.position, ethanStepNoiseRadius);
    }

    /// <summary>Selo "E · Pegar" em cima da peça que seria pega agora.</summary>
    void ShowPickupMarker()
    {
        if (pickup == null || !pickup.enabled)
            return;
        Rigidbody target = pickup.PickupTarget;
        if (target == null)
            return;
        Vector3 top = target.position;
        Renderer r = target.GetComponentInChildren<Renderer>();
        if (r != null)
            top = new Vector3(r.bounds.center.x, r.bounds.max.y, r.bounds.center.z);
        Act3InteractMarker.Request(top + Vector3.up * 0.35f, "Pegar");
    }
}
