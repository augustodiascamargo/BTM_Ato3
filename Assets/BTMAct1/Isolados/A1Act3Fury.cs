using UnityEngine;

// Compartilha a carga de fúria com o FuryMeter.
[DisallowMultipleComponent, RequireComponent(typeof(FuryMeter))]
public sealed class A1Act3Fury : MonoBehaviour
{
    public static A1Act3Fury Instance { get; private set; }

    FuryMeter meter;
    public float Value => meter != null ? meter.Charge : 0f;
    public bool Empowered => meter != null && meter.IsEmpowered;

    void Awake()
    {
        Instance = this;
        meter = GetComponent<FuryMeter>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void AddStealthBonus() => meter.AddStealthBonus(0.5f);

    public void AddHitBonus() => meter.AddHitBonus();
}
