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
        if (!UseOfficialModel())
        {
            // Sem o modelo oficial (arquivo faltando): fica o espelho de pé montado pelo construtor.
            Transform g = transform.Find("Espelho");
            if (g != null) glass = g.GetComponent<Renderer>();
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
        }
        if (glow != null) glow.shadows = LightShadows.None;
        SetReady(false);
    }

    const float SupportHeight = 0.55f, MirrorHeight = 0.62f;
    Renderer[] official;

    /// <summary>
    /// Troca as peças primitivas pelo espelho de mão oficial do jogo (o mesmo da fábrica do Ato 1,
    /// <c>FactoryStoryArt/EspelhoDeMao</c>), em pé sobre um apoio de madeira, virado para quem chega.
    /// </summary>
    bool UseOfficialModel()
    {
        var holder = new GameObject("Espelho_Oficial").transform;
        holder.SetParent(transform, false);
        holder.localPosition = Vector3.up * SupportHeight;
        // Como no Ato 1: o vidro do modelo olha para o -Z dele.
        holder.localRotation = Quaternion.Euler(0f, 180f, 0f);
        GameObject model = A1OfficialItems.Create(A1OfficialItems.Mirror, holder);
        if (model == null)
        {
            Destroy(holder.gameObject);
            return false;
        }
        foreach (Collider c in model.GetComponentsInChildren<Collider>()) Destroy(c);
        official = model.GetComponentsInChildren<Renderer>();
        // Cópias dos materiais (r.materials) com emissão ligada: o asset original fica intacto.
        foreach (Renderer r in official)
            foreach (Material mat in r.materials)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
        Bounds b = BoundsOf(official);
        if (b.size.y > 0.001f)
        {
            model.transform.localScale *= MirrorHeight / b.size.y;
            b = BoundsOf(official);
            // Base do cabo encostada no tampo do apoio, centrado nele.
            Vector3 top = holder.position;
            model.transform.position += new Vector3(top.x - b.center.x, top.y - b.min.y, top.z - b.center.z);
        }

        // A antiga moldura vira o apoio de madeira; o resto do espelho de pé some.
        Transform frame = transform.Find("Moldura");
        if (frame != null)
        {
            frame.localPosition = Vector3.up * (SupportHeight * 0.5f);
            frame.localRotation = Quaternion.identity;
            frame.localScale = new Vector3(0.46f, SupportHeight, 0.34f);
            frame.name = "Apoio_Espelho";
        }
        foreach (string part in new[] { "Espelho", "Pe_Esquerdo", "Pe_Direito", "Apoio_Traseiro" })
        {
            Transform t = transform.Find(part);
            if (t != null) t.gameObject.SetActive(false);
        }
        if (glow != null) glow.transform.localPosition = new Vector3(0f, SupportHeight + MirrorHeight * 0.6f, 0.45f);
        return true;
    }

    static Bounds BoundsOf(Renderer[] renderers)
    {
        Bounds b = new Bounds();
        bool any = false;
        foreach (Renderer r in renderers)
        {
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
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
        if (official != null)
        {
            // Modelo oficial: um brilho azulado leve em todo o espelho (sem trocar a cor da arte).
            block ??= new MaterialPropertyBlock();
            Color e = Color.Lerp(Color.black, new Color(0.16f, 0.22f, 0.36f), lit);
            foreach (Renderer r in official)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_EmissionColor", e);
                r.SetPropertyBlock(block);
            }
            return;
        }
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
            Act3InteractMarker.Request(transform.position + Vector3.up * (official != null ? SupportHeight + MirrorHeight + 0.25f : 1.6f), "Chamar Elisa"); // logo acima do espelho
        if (near && Input.GetKeyDown(KeyCode.E))
        {
            used = true;
            Used?.Invoke();
        }
    }
}
