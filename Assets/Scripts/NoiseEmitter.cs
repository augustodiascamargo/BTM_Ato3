using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NoiseEmitter : MonoBehaviour
{
    public static event Action<Vector3, float> NoiseMade;
    public static event Action<Rigidbody> ThrowableThrown;

    [Header("Ruído do impacto")]
    [SerializeField] private float minimumImpactSpeed = 3f;
    [SerializeField] private float minimumNoiseRadius = 3f;
    [SerializeField] private float maximumNoiseRadius = 10f;
    [SerializeField] private float noiseCooldown = 0.25f;

    private Rigidbody body;
    private float nextNoiseTime;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (body.isKinematic || Time.time < nextNoiseTime)
            return;

        float impactSpeed = collision.relativeVelocity.magnitude;

        if (impactSpeed < minimumImpactSpeed)
            return;

        float speedPercent = Mathf.InverseLerp(
            minimumImpactSpeed,
            minimumImpactSpeed * 2f,
            impactSpeed
        );

        float noiseRadius = Mathf.Lerp(
            minimumNoiseRadius,
            maximumNoiseRadius,
            speedPercent
        );

        EmitNoise(noiseRadius);
    }

    private void EmitNoise(float noiseRadius)
    {
        nextNoiseTime = Time.time + noiseCooldown;
        NoiseMade?.Invoke(transform.position, noiseRadius);
    }

    /// <summary>Notifies nearby enemies as soon as this throwable is launched.</summary>
    public void NotifyThrown()
    {
        if (body == null)
            body = GetComponent<Rigidbody>();

        if (body != null)
            ThrowableThrown?.Invoke(body);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.65f, 0f, 0.25f);
        Gizmos.DrawSphere(transform.position, maximumNoiseRadius);
    }
}
