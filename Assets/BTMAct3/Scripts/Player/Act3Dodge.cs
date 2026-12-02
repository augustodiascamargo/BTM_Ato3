using UnityEngine;

/// <summary>Esquiva no Q (GDD): avanço curto na direção do movimento, com invulnerabilidade breve.</summary>
[RequireComponent(typeof(CharacterController))]
public sealed class Act3Dodge : MonoBehaviour
{
    [SerializeField] KeyCode key = KeyCode.Q;
    [SerializeField] float distance = 1.8f;
    [SerializeField] float duration = 0.22f;
    [SerializeField] float invulnerableSeconds = 0.35f;
    [SerializeField] float cooldown = 0.75f;

    CharacterController controller;
    Animator animator;
    bool hasDodgeTrigger;
    Vector3 direction;
    float dashUntil;
    float invulnerableUntil;
    float readyAt;

    public bool IsInvulnerable => Time.time < invulnerableUntil;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        if (animator != null)
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                if (parameter.name == "Dodge" && parameter.type == AnimatorControllerParameterType.Trigger)
                    hasDodgeTrigger = true;
    }

    void Update()
    {
        if (Input.GetKeyDown(key) && Time.time >= readyAt && controller.enabled)
            Begin();

        if (Time.time < dashUntil && controller.enabled)
            controller.Move(direction * (distance / duration) * Time.deltaTime);
    }

    void Begin()
    {
        Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (input.sqrMagnitude > 0.01f && Camera.main != null)
        {
            Vector3 forward = Camera.main.transform.forward;
            Vector3 right = Camera.main.transform.right;
            forward.y = 0f;
            right.y = 0f;
            direction = (right.normalized * input.x + forward.normalized * input.y).normalized;
        }
        else
        {
            direction = -transform.forward; // sem direção: recua
        }

        dashUntil = Time.time + duration;
        invulnerableUntil = Time.time + invulnerableSeconds;
        readyAt = Time.time + cooldown;
        if (hasDodgeTrigger)
            animator.SetTrigger("Dodge");
    }
}
