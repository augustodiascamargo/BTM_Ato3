using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Guarda da fábrica no Ato 3 (substitui o EnemyAI no modelo de guarda do projeto).
/// Regras do GDD: leva 5 s vendo o jogador para detectar; detectar causa 1 de dano;
/// pisca em amarelo antes de cada soco (dá para esquivar no Q); soco = 1 de dano; 3 de vida.
/// </summary>
[RequireComponent(typeof(NavMeshAgent), typeof(EnemyVision), typeof(EnemyHealth))]
public sealed class FactoryGuardAI : MonoBehaviour
{
    enum State { Patrol, Suspicious, Investigate, Chase, Windup, Recover }

    [Header("Patrulha")]
    [SerializeField] Transform[] route;
    [SerializeField] float patrolSpeed = 1.4f;
    [SerializeField] float waitAtPoint = 2f;

    [Header("Detecção")]
    [SerializeField] float secondsToDetect = 5f;
    [SerializeField, Range(0.1f, 1f)] float crouchDetectionRate = 0.6f;
    [Tooltip("Velocidade da detecção com o jogador colado (×) e no limite da visão (×). Longe, demora bem mais.")]
    [SerializeField] float closeDetectionMultiplier = 1.6f;
    [SerializeField] float farDetectionMultiplier = 0.35f;
    [Tooltip("Distância em que vale o multiplicador de longe (o alcance da visão do guarda).")]
    [SerializeField] float farDetectionDistance = 9f;
    [SerializeField] bool startAggressive;

    [Header("Combate")]
    [SerializeField] int maxHealth = 7;
    [SerializeField] float damage = 1f;
    [SerializeField] float chaseSpeed = 3.2f;
    [SerializeField] float attackRange = 1.3f;
    [SerializeField] float windup = 0.65f;
    [SerializeField] float recover = 0.9f;
    [SerializeField] Color telegraphColor = new Color(1f, 0.85f, 0.1f);

    [Header("Equilíbrio (evita travar o guarda no combo)")]
    [Tooltip("Socos seguidos que fazem o guarda cambalear. No último (ou no empurrão do combo) ele firma o pé e contra-ataca.")]
    [SerializeField] int staggerHits = 3;
    [Tooltip("Sem apanhar por esse tempo, o equilíbrio volta inteiro.")]
    [SerializeField] float poiseRegenDelay = 1.5f;
    [Tooltip("Pausa curta depois de firmar o pé, antes do contra-ataque.")]
    [SerializeField] float braceTime = 0.25f;
    [Tooltip("Aviso do contra-ataque: mais curto que o soco normal, mas ainda dá para esquivar (Q) ou defender.")]
    [SerializeField] float counterWindup = 0.45f;
    [SerializeField] Color counterColor = new Color(1f, 0.35f, 0.08f);

    [Header("Revezamento (combate em fluxo)")]
    [Tooltip("Intervalo mínimo entre o começo de dois golpes de guardas diferentes: sempre dá tempo de contra-atacar.")]
    [SerializeField] float groupAttackSpacing = 0.9f;
    [Tooltip("Tempo atordoado depois de levar um contra-ataque.")]
    [SerializeField] float counteredStun = 1.4f;

    [Header("Barra de vida")]
    [Tooltip("Largura da barra de vida no mundo (metros). A do EnemyHealth tem 2,3 m, grande demais aqui.")]
    [SerializeField] float healthBarWidth = 0.7f;
    [Tooltip("Esconde a barra quando o guarda está colado na câmera.")]
    [SerializeField] float healthBarHideDistance = 1.6f;

    [Header("Vez de atacar")]
    [Tooltip("Quantos guardas podem atacar o jogador ao mesmo tempo; os outros rodeiam.")]
    [SerializeField] int maxSimultaneousAttackers = 2;

    [Header("Furtividade")]
    [SerializeField] float sneakPastDistance = 2.5f;

    [Header("Investigar onde viu o jogador")]
    [Tooltip("Desconfiança mínima (segundos vendo) para ir conferir. Uma olhadinha rápida não faz ele sair da rota.")]
    [SerializeField] float investigateThreshold = 0.8f;
    [Tooltip("Tempo encarando o lugar depois que o jogador some, antes de ir até lá.")]
    [SerializeField] float lostSightPause = 0.7f;
    [SerializeField] float investigateSpeedMultiplier = 1.25f;
    [Tooltip("Tempo olhando em volta no ponto investigado antes de voltar à patrulha.")]
    [SerializeField] float lookAroundSeconds = 3.5f;
    [SerializeField] float lookAroundAngle = 70f;

    public static readonly List<FactoryGuardAI> All = new List<FactoryGuardAI>();
    static int attackersNow;
    /// <summary>Hora em que o próximo guarda pode começar um golpe (os ataques do grupo vêm em revezamento).</summary>
    static float nextGroupAttackAt;

    /// <summary>Zera o estado estático a cada Play (necessário com "Enter Play Mode Options" sem recarregar o domínio).</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        attackersNow = 0;
        nextGroupAttackAt = 0f;
        All.Clear();
    }
    bool hasAttackToken;
    float circleSign;
    public bool IsDead => health != null && health.IsDead;
    public bool HasDetectedPlayer { get; private set; }

    NavMeshAgent agent;
    EnemyVision vision;
    EnemyHealth health;
    Animator animator;
    bool hasAttackTrigger, hasHitTrigger, hasDieTrigger;
    float lastHealthValue;
    float flashUntil;
    bool deathPlayed;
    Renderer[] renderers;
    MaterialPropertyBlock block;
    TextMeshPro indicator;
    SkinnedMeshRenderer bodyRenderer;

    Transform player;
    PlayerHealth playerHealth;
    PlayerController playerController;
    Act3Dodge playerDodge;
    Act3Defense playerDefense;

    State state;
    float detection;
    float timer;
    int routeIndex;
    Vector3 investigatePoint;
    Vector3 lastSeenPosition;
    float lostSightTimer;
    bool lookingAround;
    float lookBaseYaw;
    float lookStartedAt;
    bool stealthCredited;
    float alertShownUntil;
    int poise;
    float lastHurtAt;
    bool armored;       // firmou o pé: socos dão dano mas não interrompem até ele atacar
    bool counterReady;  // ao fim da pausa, contra-ataca
    float stunnedUntil; // contra-ataque/onda de choque: o próximo OnHurt não encurta o atordoamento
    Canvas healthBar;

    /// <summary>Quanto ele já percebeu o jogador (0 a 1; 1 = detectado). Usado pelo HUD de furtividade.</summary>
    public float Detection01 => HasDetectedPlayer ? 1f : Mathf.Clamp01(detection / secondsToDetect);
    /// <summary>Está vendo o jogador agora (HUD: câmera acesa).</summary>
    public bool SeesPlayer => !IsDead && vision != null && vision.CanSeePlayer;

    /// <summary>O mais desconfiado dos guardas vivos (0 a 1) e se algum está vendo o jogador agora.</summary>
    public static float HighestDetection(out bool anyoneSees)
    {
        float best = 0f;
        anyoneSees = false;
        foreach (FactoryGuardAI g in All)
        {
            if (g == null || g.IsDead) continue;
            best = Mathf.Max(best, g.Detection01);
            anyoneSees |= g.SeesPlayer;
        }
        return best;
    }

    /// <summary>Piscando antes do golpe: é a hora do contra-ataque (botão direito).</summary>
    public bool IsTelegraphing => !IsDead && state == State.Windup;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<EnemyVision>();
        health = GetComponent<EnemyHealth>();
        if (GetComponent<Act3CharacterFit>() == null)
            gameObject.AddComponent<Act3CharacterFit>().HeightRatio = 1.05f; // guardas um pouco maiores que Elisa
        renderers = GetComponentsInChildren<Renderer>(true);
        block = new MaterialPropertyBlock();
        circleSign = Random.value < 0.5f ? -1f : 1f;
        windup += Random.Range(-0.08f, 0.08f); // evita que todos ataquem no mesmo ritmo
        BuildIndicator();
    }

    void OnEnable()
    {
        All.Add(this);
        Act3Noise.Made += OnNoise;
        NoiseEmitter.NoiseMade += OnNoise;
    }

    void OnDisable()
    {
        All.Remove(this);
        ReleaseToken();
        Act3Noise.Made -= OnNoise;
        NoiseEmitter.NoiseMade -= OnNoise;
    }

    void Start()
    {
        health.SetMaxHealth(maxHealth);
        poise = staggerHits;
        // O EnemyModelAnimator coloca o controlador no Awake; por isso a checagem fica no Start.
        animator = GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (parameter.type != AnimatorControllerParameterType.Trigger) continue;
                if (parameter.name == "Attack") hasAttackTrigger = true;
                if (parameter.name == "Hit") hasHitTrigger = true;
                if (parameter.name == "Die") hasDieTrigger = true;
            }
        lastHealthValue = health.CurrentHealth;
        agent.speed = patrolSpeed;
        if (!startAggressive)
            NextPoint();
    }

    public void SetRoute(Transform[] points) => route = points;

    /// <summary>Faz o guarda partir para cima do jogador (alarme e reforços).</summary>
    public void MakeAggressive() => startAggressive = true;

    void Update()
    {
        if (IsDead)
        {
            PlayDeath();
            return;
        }

        if (health.CurrentHealth < lastHealthValue)
            OnHurt();
        lastHealthValue = health.CurrentHealth;

        if (!FindPlayer() || !agent.isOnNavMesh)
            return;

        if (startAggressive && !HasDetectedPlayer)
            Engage();

        if (!armored && poise < staggerHits && Time.time - lastHurtAt > poiseRegenDelay)
            poise = staggerHits;

        if (playerHealth != null && playerHealth.IsDead)
        {
            agent.isStopped = true;
            ClearTint();
            return;
        }

        switch (state)
        {
            case State.Patrol:
            case State.Suspicious:
            case State.Investigate:
                UpdateUnaware();
                break;
            case State.Chase:
                UpdateChase();
                break;
            case State.Windup:
                UpdateWindup();
                break;
            case State.Recover:
                if (Time.time < flashUntil) Tint(Color.white); else ClearTint();
                FacePlayer();
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    if (counterReady)
                    {
                        counterReady = false;
                        TakeToken(); // o contra-ataque não espera a vez (pode passar do limite por um golpe)
                        if (FlatDistance() <= attackRange * 1.5f)
                            StartWindup();
                        else
                            SetChase(); // longe (empurrão do combo): vem para cima ainda firme
                        break;
                    }
                    ReleaseToken(); // passa a vez para outro guarda
                    SetChase();
                }
                break;
        }
        UpdateIndicator();
    }

    void LateUpdate()
    {
        if (indicator == null || Camera.main == null)
            return;
        // Acompanha a cabeça mesmo depois do ajuste de altura (Act3CharacterFit).
        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        if (bodyRenderer != null)
            indicator.transform.position = new Vector3(transform.position.x, bodyRenderer.bounds.max.y + 0.35f, transform.position.z);
        // Encolhe perto da câmera (senão o "!!" de um guarda colado cobre a tela).
        float toCamera = Vector3.Distance(Camera.main.transform.position, indicator.transform.position);
        indicator.transform.localScale = Vector3.one * Mathf.Clamp(toCamera / 5f, 0.3f, 1f) / Mathf.Max(0.01f, transform.lossyScale.y);
        indicator.transform.rotation = Camera.main.transform.rotation;
        FitHealthBar();
    }

    /// <summary>
    /// Barra de vida do EnemyHealth (script do time) no tamanho da fábrica: largura fixa no mundo e
    /// escondida quando o guarda encosta na câmera (no vídeo ela cobria metade da tela).
    /// </summary>
    void FitHealthBar()
    {
        if (healthBar == null)
        {
            Transform t = transform.Find("BarraDeVidaInimigo");
            if (t == null) return;
            healthBar = t.GetComponent<Canvas>();
            if (healthBar == null) return;
        }
        RectTransform rect = (RectTransform)healthBar.transform;
        float parentScale = Mathf.Max(0.0001f, transform.lossyScale.x);
        rect.localScale = Vector3.one * (healthBarWidth / Mathf.Max(1f, rect.sizeDelta.x) / parentScale);
        float toCamera = Vector3.Distance(Camera.main.transform.position, rect.position);
        healthBar.enabled = !IsDead && toCamera > healthBarHideDistance;
    }

    bool FindPlayer()
    {
        if (player != null)
            return true;
        GameObject found = GameObject.FindGameObjectWithTag("Player");
        if (found == null)
            return false;
        player = found.transform;
        playerHealth = Find<PlayerHealth>(found);
        playerController = Find<PlayerController>(found);
        playerDodge = Find<Act3Dodge>(found);
        playerDefense = Find<Act3Defense>(found);
        return true;
    }

    static T Find<T>(GameObject root) where T : Component
    {
        T component = root.GetComponentInParent<T>();
        if (component == null)
            component = root.GetComponentInChildren<T>();
        return component;
    }

    // ---------- Sem ter detectado o jogador ----------
    void UpdateUnaware()
    {
        if (vision.CanSeePlayer)
        {
            float rate = playerController != null && playerController.IsCrouching ? crouchDetectionRate : 1f;
            // Perto ele percebe rápido; no fundo do campo de visão, devagar (dá tempo de sair da vista).
            float closeness = Mathf.InverseLerp(1.5f, farDetectionDistance, FlatDistance());
            rate *= Mathf.Lerp(closeDetectionMultiplier, farDetectionMultiplier, closeness);
            detection += Time.deltaTime * rate;
            lastSeenPosition = player.position;
            lostSightTimer = 0f;
            lookingAround = false;
            state = State.Suspicious;
            agent.isStopped = true;
            FacePlayer();
            if (detection >= secondsToDetect)
                Detected();
            return;
        }

        detection = Mathf.Max(0f, detection - Time.deltaTime * 0.5f);
        CheckSneakPast();

        if (state == State.Suspicious)
        {
            // Perdeu de vista: encara o lugar um instante e, se desconfiou o bastante, vai conferir.
            lostSightTimer += Time.deltaTime;
            if (detection >= investigateThreshold)
            {
                if (lostSightTimer >= lostSightPause)
                    BeginInvestigate(lastSeenPosition, investigateSpeedMultiplier);
                return;
            }
            if (detection > 0f)
                return;
            state = State.Patrol;
            agent.isStopped = false;
            NextPoint();
            return;
        }

        if (state == State.Investigate)
        {
            agent.isStopped = false;
            if (agent.pathPending || agent.remainingDistance > 0.6f)
                return;
            LookAround();
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                lookingAround = false;
                state = State.Patrol;
                agent.speed = patrolSpeed;
                NextPoint();
            }
            return;
        }

        if (route == null || route.Length == 0 || agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.15f)
            return;
        timer += Time.deltaTime;
        if (timer >= waitAtPoint)
            NextPoint();
    }

    /// <summary>Vai até o ponto (último lugar onde viu o jogador, ou de onde veio um barulho) e olha em volta.</summary>
    void BeginInvestigate(Vector3 position, float speedMultiplier)
    {
        if (!agent.isOnNavMesh)
            return;
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, agent.areaMask))
            position = hit.position;
        investigatePoint = position;
        state = State.Investigate;
        timer = lookAroundSeconds;
        lookingAround = false;
        agent.isStopped = false;
        agent.updateRotation = true;
        agent.speed = patrolSpeed * speedMultiplier;
        agent.stoppingDistance = 0.3f;
        agent.SetDestination(investigatePoint);
    }

    /// <summary>Parado no ponto investigado: vira a cabeça para um lado e para o outro (a visão vai junto).</summary>
    void LookAround()
    {
        if (!lookingAround)
        {
            lookingAround = true;
            lookBaseYaw = transform.eulerAngles.y;
            lookStartedAt = Time.time;
        }
        float yaw = lookBaseYaw + Mathf.Sin((Time.time - lookStartedAt) * 1.6f) * lookAroundAngle;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, yaw, 0f), 4f * Time.deltaTime);
    }

    void CheckSneakPast()
    {
        if (stealthCredited || HasDetectedPlayer || Act3Fury.Instance == null)
            return;
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.magnitude > sneakPastDistance)
            return;
        if (Vector3.Angle(transform.forward, toPlayer) < 110f)
            return; // só conta passando por trás dele
        stealthCredited = true;
        Act3Fury.Instance.AddStealthBonus();
    }

    void Detected()
    {
        if (playerHealth != null && (playerDodge == null || !playerDodge.IsInvulnerable))
            playerHealth.TakeDamage(damage);
        Act3Hud.Flash("Um guarda te viu!", 2f);
        Engage();
    }

    void Engage()
    {
        HasDetectedPlayer = true;
        detection = secondsToDetect;
        alertShownUntil = Time.time + 1.5f;
        SetChase();
    }

    void OnNoise(Vector3 position, float radius)
    {
        if (HasDetectedPlayer || IsDead || state == State.Suspicious)
            return;
        if ((position - transform.position).sqrMagnitude > radius * radius)
            return;
        BeginInvestigate(position, 1.4f);
    }

    // ---------- Combate ----------
    void SetChase()
    {
        state = State.Chase;
        agent.isStopped = false;
        agent.speed = chaseSpeed;
        agent.stoppingDistance = attackRange * 0.8f;
    }

    void UpdateChase()
    {
        float distance = FlatDistance();
        if (!hasAttackToken && !armored && attackersNow >= maxSimultaneousAttackers)
        {
            Circle(distance);
            return;
        }
        agent.updateRotation = true;
        if (distance <= attackRange)
        {
            // Revezamento: espera a vez do grupo (o contra-ataque do guarda firme não espera).
            if (!armored && Time.time < nextGroupAttackAt)
            {
                agent.isStopped = true;
                FacePlayer();
                return;
            }
            TakeToken();
            StartWindup();
            return;
        }
        agent.isStopped = false;
        agent.SetDestination(player.position);
    }

    void StartWindup()
    {
        state = State.Windup;
        timer = armored ? counterWindup : windup;
        nextGroupAttackAt = Time.time + groupAttackSpacing;
        agent.isStopped = true;
        if (hasAttackTrigger)
            animator.SetTrigger("Attack"); // o golpe da animação cai no fim do aviso
    }

    void UpdateWindup()
    {
        FacePlayer();
        timer -= Time.deltaTime;
        bool on = Mathf.Repeat(timer, 0.16f) > 0.08f;
        if (on) Tint(armored ? counterColor : telegraphColor); else ClearTint();
        if (timer > 0f)
            return;

        ClearTint();
        bool dodged = (playerDodge != null && playerDodge.IsInvulnerable) ||
                      (Act3FreeFlow.Instance != null && Act3FreeFlow.Instance.IsInvulnerable);
        bool inReach = FlatDistance() <= attackRange * 1.3f;
        bool blocked = !dodged && inReach && playerDefense != null && playerDefense.TryBlock(transform.position);
        if (!dodged && !blocked && inReach && playerHealth != null)
            playerHealth.TakeDamage(damage);
        state = State.Recover;
        timer = recover;
        armored = false;          // atacou: volta a poder ser interrompido
        poise = staggerHits;
        if (blocked)
        {
            // Bateu na guarda: faísca fria e o guarda fica desequilibrado por mais tempo.
            Act3Juice.Sparks(Chest(), new Color(0.7f, 0.85f, 1f), 12);
            Act3Juice.Shake(0.06f, 0.15f);
            timer += 0.5f;
        }
    }

    // ---------- Reações ----------
    void OnHurt()
    {
        bool finisher = Act3Combat.Instance != null && Act3Combat.Instance.LastWasFinisher;
        if (Act3Fury.Instance != null)
            Act3Fury.Instance.AddHitBonus();
        lastHurtAt = Time.time;
        if (!HasDetectedPlayer)
            Engage();

        // Firme: o soco dá dano e brilho, mas não empurra nem interrompe o ataque dele.
        if (armored)
        {
            flashUntil = Time.time + 0.05f;
            if (state != State.Windup) Tint(Color.white);
            Act3Juice.Sparks(Chest(), new Color(1f, 0.55f, 0.3f), 8);
            Act3Juice.HitStop(0.03f);
            Act3Juice.Shake(0.04f, 0.1f);
            return;
        }

        poise = finisher ? 0 : poise - 1;
        if (hasHitTrigger)
            animator.SetTrigger("Hit");
        flashUntil = Time.time + 0.08f;
        Tint(Color.white);

        if (player != null && agent.isOnNavMesh)
        {
            Vector3 away = transform.position - player.position;
            away.y = 0f;
            agent.Move(away.normalized * (finisher ? 1.2f : 0.35f));
        }

        Act3Juice.Sparks(Chest(), new Color(1f, 0.7f, 0.35f), finisher ? 30 : 16);
        Act3Juice.HitStop(finisher ? 0.1f : 0.05f);
        Act3Juice.Shake(finisher ? 0.14f : 0.07f, 0.15f);

        // Apanhar interrompe o golpe dele e o deixa atordoado um instante.
        state = State.Recover;
        timer = Mathf.Max(finisher ? 0.6f : 0.35f, stunnedUntil - Time.time);
        if (poise <= 0)
        {
            // Perdeu o equilíbrio de vez: firma o pé e devolve logo em seguida.
            armored = true;
            counterReady = true;
            timer = finisher ? 0.6f : braceTime;
        }
        if (agent.isOnNavMesh) agent.isStopped = true;
    }

    // ---------- Combate em fluxo (Act3FreeFlow) ----------
    /// <summary>Contra-atacado: perde o golpe, leva 1 de dano, recua e fica atordoado.</summary>
    public void Countered(Vector3 from)
    {
        if (IsDead) return;
        Stagger(from, 0.7f, counteredStun);
        health.TakeDamage(1f);
    }

    /// <summary>Onda de choque do especial: empurrado para longe, 1 de dano.</summary>
    public void Shockwave(Vector3 from)
    {
        if (IsDead) return;
        Stagger(from, 1.6f, counteredStun + 0.4f);
        health.TakeDamage(1f);
    }

    /// <summary>Nocaute do especial: cai de uma vez.</summary>
    public void TakenDown()
    {
        if (IsDead) return;
        if (!HasDetectedPlayer) Engage();
        health.TakeDamage(health.CurrentHealth + 1f);
    }

    void Stagger(Vector3 from, float push, float seconds)
    {
        if (!HasDetectedPlayer) Engage();
        ClearTint();
        armored = false;
        counterReady = false;
        poise = staggerHits;
        stunnedUntil = Time.time + seconds;
        state = State.Recover;
        timer = seconds;
        if (agent.isOnNavMesh)
        {
            Vector3 away = transform.position - from;
            away.y = 0f;
            agent.Move(away.normalized * push);
            agent.isStopped = true;
        }
        if (hasHitTrigger) animator.SetTrigger("Hit");
    }

    void PlayDeath()
    {
        if (deathPlayed)
            return;
        deathPlayed = true;
        ReleaseToken();
        ClearTint();
        indicator.text = "";
        Act3Juice.Sparks(Chest(), new Color(1f, 0.7f, 0.35f), 30);
        Act3Juice.HitStop(0.12f);
        Act3Juice.Shake(0.18f, 0.25f);
        if (animator != null)
        {
            animator.enabled = true; // o EnemyHealth desliga o Animator ao morrer
            if (hasDieTrigger)
                animator.SetTrigger("Die");
        }
        enabled = false;
    }

    Vector3 Chest()
    {
        if (bodyRenderer == null)
            bodyRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        if (bodyRenderer == null)
            return transform.position + Vector3.up;
        Bounds b = bodyRenderer.bounds;
        return new Vector3(b.center.x, b.min.y + b.size.y * 0.7f, b.center.z);
    }

    // ---------- Vez de atacar ----------
    void TakeToken()
    {
        if (hasAttackToken) return;
        hasAttackToken = true;
        attackersNow++;
    }

    void ReleaseToken()
    {
        if (!hasAttackToken) return;
        hasAttackToken = false;
        attackersNow = Mathf.Max(0, attackersNow - 1);
    }

    /// <summary>Sem a vez de atacar: rodeia o jogador a uma distância segura, sempre de frente para ele.</summary>
    void Circle(float distance)
    {
        Vector3 from = transform.position - player.position;
        from.y = 0f;
        if (from.sqrMagnitude < 0.01f)
            from = -player.forward;
        float ring = attackRange * 2.3f;
        Vector3 direction = Quaternion.Euler(0f, circleSign * 30f, 0f) * from.normalized;
        agent.isStopped = false;
        agent.updateRotation = false;
        agent.speed = distance > ring * 1.5f ? chaseSpeed : patrolSpeed * 1.1f;
        agent.stoppingDistance = 0.2f;
        agent.SetDestination(player.position + direction * ring);
        FacePlayer();
    }

    // ---------- Utilidades ----------
    void NextPoint()
    {
        timer = 0f;
        if (route == null || route.Length == 0 || !agent.isOnNavMesh)
            return;
        for (int attempt = 0; attempt < route.Length; attempt++)
        {
            Transform point = route[routeIndex % route.Length];
            routeIndex = (routeIndex + 1) % route.Length;
            if (point == null || !NavMesh.SamplePosition(point.position, out NavMeshHit hit, 2f, agent.areaMask))
                continue;
            agent.isStopped = false;
            agent.speed = patrolSpeed;
            agent.stoppingDistance = 0.2f;
            agent.SetDestination(hit.position);
            return;
        }
    }

    float FlatDistance()
    {
        Vector3 delta = player.position - transform.position;
        delta.y = 0f;
        return delta.magnitude;
    }

    void FacePlayer()
    {
        Vector3 direction = player.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
            return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 8f * Time.deltaTime);
    }

    void Tint(Color color)
    {
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            r.SetPropertyBlock(block);
        }
    }

    void ClearTint()
    {
        foreach (Renderer r in renderers)
            if (r != null)
                r.SetPropertyBlock(null);
    }

    void BuildIndicator()
    {
        GameObject go = new GameObject("Indicador_Alerta");
        go.transform.SetParent(transform, false);
        float top = 2f;
        foreach (Renderer r in renderers)
            if (r != null)
                top = Mathf.Max(top, r.bounds.max.y - transform.position.y);
        go.transform.localPosition = Vector3.up * ((top + 0.45f) / Mathf.Max(0.01f, transform.lossyScale.y));
        indicator = go.AddComponent<TextMeshPro>();
        indicator.font = TMP_Settings.defaultFontAsset;
        indicator.alignment = TextAlignmentOptions.Center;
        indicator.fontSize = 6f;
        indicator.fontStyle = FontStyles.Bold;
        indicator.text = "";
        go.transform.localScale = Vector3.one / Mathf.Max(0.01f, transform.lossyScale.y);
    }

    void UpdateIndicator()
    {
        if (state == State.Windup)
        {
            // Hora do contra-ataque.
            indicator.text = "!!";
            indicator.color = armored ? counterColor : telegraphColor;
            return;
        }
        if (HasDetectedPlayer)
        {
            indicator.text = Time.time < alertShownUntil ? "!" : "";
            indicator.color = new Color(0.9f, 0.15f, 0.1f);
            return;
        }
        if (detection <= 0.01f)
        {
            // Indo conferir algo sem desconfiança acumulada: "?" apagado, para o jogador saber que ele está atento.
            indicator.text = state == State.Investigate ? "?" : "";
            indicator.color = new Color(1f, 1f, 1f, 0.45f);
            return;
        }
        indicator.text = "?";
        float t = Mathf.Clamp01(detection / secondsToDetect);
        indicator.color = Color.Lerp(new Color(1f, 1f, 1f, 0.5f), new Color(1f, 0.55f, 0.1f, 1f), t);
    }
}
