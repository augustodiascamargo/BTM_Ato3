using UnityEngine;

/// <summary>
/// Barra de fúria do Ethan:
/// - carrega com os socos que acertam e com cada guarda ultrapassado na furtividade (+50%);
/// - não enche sozinha com o tempo (dá para ligar em "Encher com o tempo", regra antiga do GDD);
/// - cheia, fica esperando: o jogador aciona com a tecla (R) e os socos causam dano extra por alguns segundos.
/// </summary>
[RequireComponent(typeof(PlayerHealth), typeof(PlayerController))]
public sealed class Act3Fury : MonoBehaviour
{
    [SerializeField] float secondsToFill = 60f;
    [SerializeField] float pauseAfterDamage = 20f;
    [SerializeField, Range(0f, 1f)] float stealthBonus = 0.5f;
    [Tooltip("Quanto da barra cada soco que acerta um guarda carrega.")]
    [SerializeField, Range(0f, 1f)] float hitCharge = 0.1f;
    [Tooltip("Regra antiga: a barra também enche sozinha com o tempo (secondsToFill).")]
    [SerializeField] bool fillOverTime = false;
    [Tooltip("Tecla para acionar a fúria quando a barra estiver cheia.")]
    [SerializeField] KeyCode activateKey = KeyCode.R;
    [SerializeField] float empoweredSeconds = 10f;
    [SerializeField] float damageMultiplier = 2f;

    public static Act3Fury Instance { get; private set; }
    public float Value { get; private set; }
    public bool Empowered => Time.time < empoweredUntil;
    /// <summary>Barra cheia, esperando o jogador acionar.</summary>
    public bool Ready => !Empowered && Value >= 1f && IsEthan;
    public KeyCode ActivateKey => activateKey;
    static bool IsEthan => Act3Character.Instance == null || Act3Character.Instance.Current == Act3Character.Who.Ethan;

    PlayerHealth health;
    PlayerController controller;
    Act3Defense defense;
    float lastHealth;
    float pausedUntil;
    float empoweredUntil;
    bool wasEmpowered;
    bool wasReady;

    void Awake()
    {
        Instance = this;
        health = GetComponent<PlayerHealth>();
        controller = GetComponent<PlayerController>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        lastHealth = health.CurrentHealth;
        Act3Hud.SetFury(0f, false);
    }

    void Update()
    {
        if (health.CurrentHealth < lastHealth)
            pausedUntil = Time.time + pauseAfterDamage;
        lastHealth = health.CurrentHealth;

        bool empowered = Empowered;
        if (empowered)
        {
            Value = Mathf.Clamp01((empoweredUntil - Time.time) / empoweredSeconds);
        }
        else
        {
            if (wasEmpowered)
                Value = 0f;
            if (fillOverTime && IsEthan && Time.time >= pausedUntil)
                Value = Mathf.Min(1f, Value + Time.deltaTime / secondsToFill);
            bool ready = Ready;
            if (ready && !wasReady)
                Act3Hud.Flash("Fúria pronta — aperte " + activateKey, 2.2f);
            wasReady = ready;
            bool busy = Act3Cards.IsPlaying || Act3CombatIntro.IsPlaying;
            if (ready && !busy && Input.GetKeyDown(activateKey))
                Activate();
        }
        wasEmpowered = Empowered;

        float baseDamage = Act3Character.Instance != null ? Act3Character.Instance.BaseDamage : 1f;
        // Defendendo não dá para bater.
        if (defense == null) defense = GetComponent<Act3Defense>();
        bool blocking = defense != null && defense.IsBlocking;
        controller.attackDamage = blocking ? 0f : baseDamage * (Empowered ? damageMultiplier : 1f);
        Act3Hud.SetFury(Value, Empowered);
    }

    public void AddStealthBonus()
    {
        if (Empowered)
            return;
        Value = Mathf.Min(1f, Value + stealthBonus);
        Act3Hud.Flash("Passou despercebida  +" + Mathf.RoundToInt(stealthBonus * 100f) + "% de fúria", 2f);
    }

    /// <summary>Soco acertado num guarda: carrega um pouco da fúria.</summary>
    public void AddHitBonus()
    {
        if (Empowered)
            return;
        Value = Mathf.Min(1f, Value + hitCharge);
    }

    void Activate()
    {
        empoweredUntil = Time.time + empoweredSeconds;
        Value = 1f;
        wasReady = false;
        Act3Juice.Shake(0.25f, 0.35f);
        Act3Hud.Flash("FÚRIA! Os socos causam o dobro de dano", 2.5f);
    }
}
