using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Máquina da metalurgia que pode ser sabotada.
/// Segurar E perto dela ou acertá-la com um objeto arremessado conta um golpe; cada golpe faz barulho.
/// </summary>
public sealed class BreakableMachine : MonoBehaviour
{
    [SerializeField] int hitsToBreak = 3;
    [SerializeField] float sabotageHoldSeconds = 1.4f;
    [SerializeField] float interactRadius = 2.4f;
    [SerializeField] float throwImpactSpeed = 3f;
    [SerializeField] float noiseRadius = 8f;

    [Header("Visual")]
    [SerializeField] Renderer[] bodyRenderers;
    [SerializeField] Light runningLight;
    [SerializeField] Transform spinningPart;
    [SerializeField] float spinSpeed = 180f;
    [SerializeField] Color brokenColor = new Color(0.08f, 0.08f, 0.09f);

    public static event Action<BreakableMachine> Broken;
    public bool IsBroken { get; private set; }

    Transform player;
    TextMeshPro prompt;
    ParticleSystem sparks;
    ParticleSystem smoke;
    MaterialPropertyBlock block;
    int hits;
    float hold;
    float shake;
    Vector3 basePosition;

    void Awake()
    {
        block = new MaterialPropertyBlock();
        basePosition = transform.localPosition;
        sparks = BuildParticles("Faiscas", new Color(1f, 0.75f, 0.3f), false);
        smoke = BuildParticles("Fumaca", new Color(0.42f, 0.42f, 0.44f, 0.7f), true);
        BuildPrompt();
    }

    void Update()
    {
        if (shake > 0f)
        {
            shake -= Time.deltaTime;
            transform.localPosition = basePosition + UnityEngine.Random.insideUnitSphere * 0.04f * Mathf.Clamp01(shake / 0.25f);
            if (shake <= 0f)
                transform.localPosition = basePosition;
        }

        if (IsBroken)
            return;

        if (spinningPart != null)
            spinningPart.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);

        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        bool near = !Act3Cards.IsPlaying && (player.position - transform.position).sqrMagnitude <= interactRadius * interactRadius;
        if (!near)
        {
            hold = 0f;
            prompt.text = "";
            return;
        }

        if (Input.GetKey(KeyCode.E))
        {
            hold += Time.deltaTime;
            if (hold >= sabotageHoldSeconds)
            {
                hold = 0f;
                Hit();
            }
        }
        else
        {
            hold = 0f;
        }

        if (IsBroken)
            return;
        string bar = hold > 0f ? "\n" + Bar(hold / sabotageHoldSeconds) : "";
        prompt.text = "Segure E para sabotar  (" + hits + "/" + hitsToBreak + ")" + bar;
        if (Camera.main != null)
            prompt.transform.rotation = Camera.main.transform.rotation;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (IsBroken || collision.rigidbody == null || !collision.collider.CompareTag("Throwable"))
            return;
        if (collision.relativeVelocity.magnitude >= throwImpactSpeed)
            Hit();
    }

    public void Hit()
    {
        if (IsBroken)
            return;
        hits++;
        shake = 0.25f;
        sparks.Play();
        Act3Noise.Emit(transform.position, noiseRadius);
        if (hits >= hitsToBreak)
            Break();
    }

    void Break()
    {
        IsBroken = true;
        prompt.text = "";
        foreach (Renderer r in bodyRenderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", brokenColor);
            block.SetColor("_Color", brokenColor);
            r.SetPropertyBlock(block);
        }
        if (runningLight != null)
            runningLight.enabled = false;
        // Martelo a vapor: o martelo para de bater quando a máquina quebra.
        foreach (Animation legacy in GetComponentsInChildren<Animation>())
            legacy.Stop();
        foreach (Animator animator in GetComponentsInChildren<Animator>())
            animator.speed = 0f;
        smoke.Play();
        Broken?.Invoke(this);
    }

    static string Bar(float t)
    {
        int filled = Mathf.RoundToInt(Mathf.Clamp01(t) * 12f);
        return "<color=#FFC860>" + new string('I', filled) + "</color><color=#5A5A5A>" + new string('I', 12 - filled) + "</color>";
    }

    void BuildPrompt()
    {
        GameObject go = new GameObject("Aviso_Sabotagem");
        go.transform.SetParent(transform, false);
        float top = 2.5f;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            top = Mathf.Max(top, r.bounds.max.y - transform.position.y);
        go.transform.position = transform.position + Vector3.up * (top + 0.4f);
        prompt = go.AddComponent<TextMeshPro>();
        prompt.font = TMP_Settings.defaultFontAsset;
        prompt.fontSize = 2.6f;
        prompt.alignment = TextAlignmentOptions.Center;
        prompt.color = new Color(0.95f, 0.9f, 0.78f);
        prompt.text = "";
    }

    ParticleSystem BuildParticles(string name, Color color, bool loop)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        // Fumaça sai do topo da máquina; faíscas no meio, onde o martelo bate.
        float top = 1.2f;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            if (!(r is ParticleSystemRenderer))
                top = Mathf.Max(top, r.bounds.max.y - transform.position.y);
        go.transform.position = transform.position + Vector3.up * (loop ? top * 0.9f : Mathf.Min(1.4f, top * 0.5f));
        go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, transform.lossyScale.x), 1f / Mathf.Max(0.01f, transform.lossyScale.y), 1f / Mathf.Max(0.01f, transform.lossyScale.z));
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = loop;
        main.startColor = color;
        main.startLifetime = loop ? 2.5f : 0.4f;
        main.startSpeed = loop ? 0.8f : 4f;
        main.startSize = loop ? 0.7f : 0.08f;
        main.gravityModifier = loop ? -0.05f : 1f;
        main.duration = loop ? 3f : 0.2f;
        main.maxParticles = 200;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = loop ? 6f : 0f;
        if (!loop)
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)25) });
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = loop ? 0.4f : 0.2f;
        ParticleSystemRenderer psRenderer = go.GetComponent<ParticleSystemRenderer>();
        psRenderer.sharedMaterial = Act3ParticleLook.Make(color, !loop);
        // Fumaça não pode ocupar a tela inteira quando a câmera chega perto.
        psRenderer.maxParticleSize = 0.25f;
        Act3ParticleLook.Fade(ps, loop ? 0.55f : 1f, loop);
        return ps;
    }
}
