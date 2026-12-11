using UnityEngine;

// Act3 é o nome do pacote de combate; os componentes também são usados no Ato 1.
[DisallowMultipleComponent, RequireComponent(typeof(A1PlayerController))]
public sealed class A1Act3Character : MonoBehaviour
{
    public enum Who
    {
        Elisa,
        Ethan
    }

    public static A1Act3Character Instance { get; private set; }

    A1PlayerController controller;
    public Who Current => controller.CharacterRole == A1PlayerCharacterRole.Elisa ? Who.Elisa : Who.Ethan;
    public float BaseDamage => controller.attackDamage;

    void Awake()
    {
        Instance = this;
        controller = GetComponent<A1PlayerController>();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Apply(Who who, bool announce)
    {
        controller.SetCharacterRole(who == Who.Elisa ? A1PlayerCharacterRole.Elisa : A1PlayerCharacterRole.Ethan);
        if (announce)
            Debug.Log(who == Who.Elisa ? "Elisa assumiu o controle" : "Ethan assumiu o controle", this);
    }

    public static void Ensure(GameObject owner)
    {
        Add<A1Act3Character>(owner);
        Add<A1Act3Defense>(owner);
        Add<A1Act3Dodge>(owner);
        Add<A1Act3LockOn>(owner);
        Add<A1Act3Combat>(owner);
        Add<A1Act3AimFacing>(owner);
        if (owner.GetComponent<A1PlayerHealth>() != null)
            Add<A1Act3Fury>(owner);
    }

    static void Add<T>(GameObject owner)
        where T : Component
    {
        if (owner.GetComponent<T>() == null)
            owner.AddComponent<T>();
    }
}
