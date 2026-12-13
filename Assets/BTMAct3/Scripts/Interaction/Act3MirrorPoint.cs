using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Lugar onde Ethan tenta falar com Elisa pelo espelho no fim da fábrica (tecla E).
/// O espelho fica na cena desde o começo (parte do cenário, apagado) e só "acorda" quando a missão chama
/// <see cref="SetReady"/>: antes ele surgia do nada no fim da fuga, no meio do caminho da porta.
/// </summary>
public sealed class Act3MirrorPoint : MonoBehaviour
{
    [SerializeField] float radius = 2.2f;
    [SerializeField] Light glow;

    public event Action Used;

    Transform player;
    bool used;
    bool ready;
    float readyTime;
    Renderer glass;
    MaterialPropertyBlock block;

    void Awake()
    {
        Transform g = transform.Find("Espelho");
        if (g != null) glass = g.GetComponent<Renderer>();
        // Moldura com cara de espelho antigo (bronze escuro) em vez de madeira de caixote.
        Transform frame = transform.Find("Moldura");
        if (frame != null && frame.TryGetComponent(out Renderer fr))
        {
            var mpb = new MaterialPropertyBlock();
            fr.GetPropertyBlock(mpb);
            Color bronze = new Color(0.36f, 0.27f, 0.14f);
            mpb.SetColor("_BaseColor", bronze);
            mpb.SetColor("_Color", bronze);
            fr.SetPropertyBlock(mpb);
        }
        if (glow != null) glow.shadows = LightShadows.None;
        SetReady(false);
    }

    /// <summary>Liga/desliga o espelho: apagado ele é só cenário (sem marcador nem tecla).</summary>
    public void SetReady(bool value)
    {
        ready = value;
        readyTime = Time.time;
        if (glow != null) glow.enabled = value;
        SetGlass(value ? 1f : 0f);
    }

    void SetGlass(float lit)
    {
        if (glass == null) return;
        block ??= new MaterialPropertyBlock();
        glass.GetPropertyBlock(block);
        Color dim = new Color(0.22f, 0.25f, 0.3f), on = new Color(0.75f, 0.82f, 0.95f);
        block.SetColor("_BaseColor", Color.Lerp(dim, on, lit));
        block.SetColor("_EmissionColor", Color.Lerp(Color.black, new Color(0.35f, 0.45f, 0.7f), lit));
        glass.SetPropertyBlock(block);
    }

    /// <summary>
    /// Encosta o espelho numa parede ao lado da porta de saída, virado para dentro do galpão,
    /// fora da linha porta → saída por onde os trabalhadores passam. Mantém o lugar atual se nada servir.
    /// </summary>
    public void PlaceBesideDoor(Vector3 door, Vector3 outward)
    {
        outward.y = 0f;
        if (outward.sqrMagnitude < 0.0001f) return;
        outward.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, outward);
        Vector3 floor = new Vector3(door.x, transform.position.y, door.z);

        float[] offsets = { 1.7f, 2.2f, 2.8f, 3.4f };
        foreach (float off in offsets)
            foreach (int s in new[] { 1, -1 })
            {
                Vector3 c = floor - outward * 0.45f + side * (s * off);
                Quaternion rot = Quaternion.LookRotation(-outward, Vector3.up);
                if (!FreeSpot(c, rot)) continue;
                // Precisa de chão andável na frente (o jogador tem de chegar até ele).
                if (!NavMesh.SamplePosition(c - outward * 0.9f, out _, 0.7f, NavMesh.AllAreas)) continue;
                transform.SetPositionAndRotation(c, rot);
                return;
            }
    }

    static bool FreeSpot(Vector3 at, Quaternion rot)
    {
        // Caixa do tamanho do espelho (largura x altura x profundidade), já virada como ele vai ficar.
        Vector3 center = at + Vector3.up * 0.8f;
        Collider[] hits = Physics.OverlapBox(center, new Vector3(0.38f, 0.65f, 0.2f), rot, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider h in hits)
            if (h.GetComponentInParent<CharacterController>() == null && h.GetComponentInParent<NavMeshAgent>() == null)
                return false;
        return true;
    }

    void Update()
    {
        if (!ready)
            return;
        // Acende aos poucos quando a missão libera o espelho.
        float lit = Mathf.Clamp01((Time.time - readyTime) / 0.8f);
        SetGlass(lit);
        if (glow != null)
            glow.intensity = lit * (1.2f + Mathf.Sin(Time.time * 2.4f) * 0.6f);
        if (used || Act3Cards.IsPlaying)
            return;
        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        bool near = (player.position - transform.position).sqrMagnitude <= radius * radius;
        if (near)
            Act3InteractMarker.Request(transform.position + Vector3.up * 1.6f, "Chamar Elisa"); // logo acima da moldura do espelho de pé
        if (near && Input.GetKeyDown(KeyCode.E))
        {
            used = true;
            Used?.Invoke();
        }
    }
}
