using UnityEngine;

/// <summary>Guarda temporário da abertura do Ato 2: conversa e reage ao jogador.</summary>
public sealed class MuseumGuard : MonoBehaviour
{
    [SerializeField] private string guardName = "Guarda do museu";
    [TextArea(2, 5)]
    [SerializeField] private string firstLine = "Bom dia, Ethan. O museu reabriu, mas a equipe ainda está atenta depois do roubo.";
    [SerializeField] private float viewDistance = 7f;
    [SerializeField, Range(1f, 180f)] private float viewAngle = 95f;
    [SerializeField, Min(1f)] private float witnessedSwapSuspicionMultiplier = 1.75f;
    private bool witnessedBodySwap;
    private int dialogueIndex;
    private Quaternion patrolStartRotation;
    private float patrolPhase;
    private float attentionUntil;
    // Olhar fixo tem limite: antes o guarda virava para o jogador e, como continuava vendo, ficava encarando
    // para sempre e não sobrava janela para investigar. Agora encara no máximo MaxStare segundos e volta à ronda.
    private const float MaxStare = 2.5f;
    private const float StareRest = 6f;
    private float stareStarted = -1f;
    private float ignoreAttentionUntil;
    private Vector3 lastSeenPosition;
    private MuseumPassiveGuard patrol;

    public string GuardName => guardName;

    private void Awake()
    {
        patrolStartRotation = transform.rotation;
        patrolPhase = Random.Range(0f, Mathf.PI * 2f);
    }

    public void Interact()
    {
        if (PickupToastUI.IsOpen) return;

        string[] followUpLines = GetFollowUpLines();
        string line;
        if (dialogueIndex == 0)
        {
            line = firstLine;
        }
        else
        {
            int followUpIndex = Mathf.Min(dialogueIndex - 1, followUpLines.Length - 1);
            line = followUpLines[followUpIndex];
        }

        dialogueIndex++;
        PickupToastUI.ShowSpeech(guardName, line);
        if (Act2MissionFlow.Instance != null)
            Act2MissionFlow.Instance.RegisterGuardConversation(guardName);
    }

    private string[] GetFollowUpLines()
    {
        if (guardName.Contains("Corredor 3"))
        {
            return new[]
            {
                "A polícia confirmou que as imagens da noite do roubo foram alteradas. Por isso colocaram guardas novos acompanhando os turnos antigos.",
                "Eu sei que você conhece este museu há anos, Ethan. Mesmo assim, evita circular sozinho perto das áreas restritas; agora qualquer coisa vira motivo de pergunta."
            };
        }

        if (guardName.Contains("Revoltas"))
        {
            return new[]
            {
                "A equipe pediu que ninguém toque nos expositores. Se notar algo fora do lugar, avise a segurança e deixe tudo como está.",
                "O expositor central está na lista de verificação do turno. Estou registrando as rondas por aqui desde que o museu reabriu."
            };
        }

        if (guardName.Contains("Seguranca") || guardName.Contains("Segurança"))
        {
            return new[]
            {
                "A sala de monitoramento continua restrita. Depois da adulteração das imagens, toda consulta às gravações precisa ser autorizada.",
                "Se veio tratar do seu turno, fale com o supervisor. Não posso liberar o acesso aos monitores por conta própria."
            };
        }

        return new[]
        {
            "Desde o roubo, estamos conferindo os registros e mantendo os objetos sob observação.",
            "Se encontrar algo suspeito durante sua ronda, avise a segurança antes de mexer em qualquer coisa."
        };
    }

    public static readonly System.Collections.Generic.List<MuseumGuard> Guards = new System.Collections.Generic.List<MuseumGuard>();
    private void OnEnable() { Guards.Add(this); }
    private void OnDisable() { Guards.Remove(this); }

    public void SetWatchDirection(float yaw)
    {
        viewDistance = 10f;
        viewAngle = 110f;
        patrolStartRotation = Quaternion.Euler(0, yaw, 0);
        transform.rotation = patrolStartRotation;
    }

    /// <summary>
    /// O que chama a atenção de um guarda: correr, examinar a Sala das Revoltas ou pegar o pertence enquanto observado.
    /// Andar ou ficar parado perto dele não é suspeito.
    /// </summary>
    public static bool IsActingSuspicious(GameObject player, out bool running, out bool investigating, out bool stealing)
    {
        var controller = player.GetComponent<CharacterController>();
        running = controller != null && controller.velocity.magnitude > 4.3f;
        var flow = Act2MissionFlow.Instance;
        investigating = flow != null && flow.CurrentStepId == "investigar_sala_revoltas" && flow.IsPerformingSuspiciousAction;
        stealing = flow != null && flow.CurrentStepId == "conseguir_objeto_guarda" && flow.IsPerformingSuspiciousAction;
        return running || investigating || stealing;
    }

    public static bool AnyWatching(Transform target)
    {
        foreach (var guard in Guards)
            if (guard != null && guard.isActiveAndEnabled && guard.CanSee(target)) return true;
        return false;
    }

    public bool CanSee(Transform target)
    {
        return CanSee(target, viewDistance, viewAngle, true);
    }

    public bool CanNoticeBodySwap(Transform target)
    {
        return CanSee(target, Mathf.Max(viewDistance, 12f), 150f, false);
    }

    public bool CanHearMirrorConversation(Transform target)
    {
        // Voz próxima chama atenção mesmo de costas, mas não através de paredes.
        return CanSee(target, 6f, 360f, false);
    }

    public void NoticeBodySwap(Transform target)
    {
        // Memória individual do comportamento estranho, sem acumular bônus em novas trocas.
        witnessedBodySwap = true;
        Act2MissionFlow.Instance?.RegisterDetection(this, "swap");
        lastSeenPosition = target.position;
        attentionUntil = Time.time + 3f;
        var movement = GetComponent<MuseumPassiveGuard>();
        if (movement != null) movement.NoticeBodySwap(target);
    }

    private bool CanSee(Transform target, float range, float angle, bool crouchReducesRange)
    {
        if (target == null || Act2HidingSpot.IsHidden) return false;
        if (Act2FinalMuseumGameplay.IsRevoltsSafeZone(target.position)) return false;
        var controller = target.GetComponent<CharacterController>();
        Vector3 targetPoint = controller != null ? controller.bounds.center : target.position;
        var movement = target.GetComponent<PlayerController>();
        bool crouching = crouchReducesRange && movement != null && movement.IsCrouching;
        Vector3 origin = transform.position + Vector3.up * 1.55f;
        Vector3 delta = targetPoint - origin;
        if (delta.magnitude > (crouching ? range * 0.85f : range)) return false;
        if (Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(delta, Vector3.up)) > angle * 0.5f) return false;
        if (HasClearSight(origin, targetPoint, target)) return true;
        // Cobertura parcial do tronco não esconde a cabeça que continua exposta.
        return controller != null && HasClearSight(origin,
            controller.bounds.center + Vector3.up * controller.bounds.extents.y * 0.8f, target);
    }

    private bool HasClearSight(Vector3 origin, Vector3 targetPoint, Transform target)
    {
        Vector3 delta = targetPoint - origin;
        // Ignora o próprio guarda e os volumes de interação; paredes continuam bloqueando a visão.
        foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform) ||
                hit.transform == target || hit.transform.IsChildOf(target)) continue;
            return false;
        }
        return true;
    }

    private void Update()
    {
        if (Act2BodySwapTransition.IsPlaying || PickupToastUI.IsOpen || Act2Inventory.IsOpen) return;
        // Ronda visual no posto: abre janelas para investigar sem depender de NavMesh do mapa definitivo.
        bool stealthActive = Act2StealthMeter.Instance != null && Act2StealthMeter.Instance.IsActive;
        if (patrol == null) patrol = GetComponent<MuseumPassiveGuard>();
        bool patrolOwnsRotation = patrol != null && patrol.enabled && patrol.ControlsFacing;
        bool staring = stealthActive && Time.time < attentionUntil && Time.time >= ignoreAttentionUntil;
        if (staring && stareStarted < 0f) stareStarted = Time.time;
        if (staring && Time.time - stareStarted > MaxStare)
        {
            // Já encarou o bastante: volta a varrer o salão por alguns segundos (janela para o jogador agir).
            ignoreAttentionUntil = Time.time + StareRest;
            attentionUntil = 0f;
            staring = false;
        }
        if (!staring) stareStarted = -1f;
        if (!patrolOwnsRotation && staring)
        {
            Vector3 direction = Vector3.ProjectOnPlane(lastSeenPosition - transform.position, Vector3.up);
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 120f * Time.deltaTime);
        }
        else if (!patrolOwnsRotation)
            transform.rotation = patrolStartRotation * Quaternion.Euler(0f,
                Mathf.Sin(Time.time * 0.42f + patrolPhase) * 110f, 0f);
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (stealthActive && player != null && CanSee(player.transform))
        {
            var movement = player.GetComponent<PlayerController>();
            // Na Sala das Revoltas, presença e caminhada normal não são infrações (nem motivo para encarar).
            // Só correr ou examinar enquanto está sendo observado chama a atenção e aumenta a suspeita.
            if (!IsActingSuspicious(player, out bool running, out bool investigating, out bool stealing)) return;
            lastSeenPosition = player.transform.position;
            if (Time.time >= ignoreAttentionUntil) attentionUntil = Time.time + 2.5f;
            float rate = running ? 0.8f : movement != null && movement.IsCrouching ? 0.28f : 0.48f;
            float distance = Vector3.Distance(transform.position, player.transform.position);
            rate *= Mathf.Lerp(3f, 1f, Mathf.InverseLerp(1.5f, viewDistance, distance));
            if (stealing) rate *= 1.35f;
            if (witnessedBodySwap) rate *= witnessedSwapSuspicionMultiplier;
            Act2StealthMeter.Instance.ReportExposure(Time.deltaTime * rate, this);
        }
    }
}
