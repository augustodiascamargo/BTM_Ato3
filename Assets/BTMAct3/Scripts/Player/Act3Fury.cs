using UnityEngine;

/// <summary>
/// Barra de fúria (regras do GDD):
/// - enche por completo em 1 minuto sem levar dano;
/// - ao levar dano, para de encher (sem zerar) e volta depois de 20 segundos;
/// - cada guarda ultrapassado na furtividade soma 50%;
/// - cheia, os socos causam dano extra por alguns segundos.
/// </summary>
[RequireComponent(typeof(PlayerHealth), typeof(PlayerController))]
public sealed class Act3Fury : MonoBehaviour
{
    [SerializeField] float secondsToFill = 60f;
    [SerializeField] float pauseAfterDamage = 20f;
    [SerializeField, Range(0f, 1f)] float stealthBonus = 0.5f;
    [Tooltip("Quanto da barra cada soco que acerta um guarda carrega.")]
    [SerializeField, Range(0f, 1f)] float hitBonus = 0.06f;
    [SerializeField] float empoweredSeconds = 10f;
    [SerializeField] float damageMultiplier = 2f;

    public static Act3Fury Instance { get; private set; }
    public float Value { get; private set; }
    public bool Empowered => Time.time < empoweredUntil;

    PlayerHealth health;
    PlayerController controller;
    Act3Defense defense;
    float lastHealth;
    float pausedUntil;
    float empoweredUntil;
    bool wasEmpowered;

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
            // A fúria é do Ethan: com a Elisa (fase furtiva) ela só guarda o bônus de passar despercebida.
            bool ethan = Act3Character.Instance == null || Act3Character.Instance.Current == Act3Character.Who.Ethan;
            if (ethan && Time.time >= pausedUntil)
                Value = Mathf.Min(1f, Value + Time.deltaTime / secondsToFill);
            if (ethan && Value >= 1f)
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
        Value = Mathf.Min(1f, Value + hitBonus);
    }

    void Activate()
    {
        empoweredUntil = Time.time + empoweredSeconds;
        Value = 1f;
        Act3Hud.Flash("FÚRIA! Os socos causam o dobro de dano", 2.5f);
    }
}
