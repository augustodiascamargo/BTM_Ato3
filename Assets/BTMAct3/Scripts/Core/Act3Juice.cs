using System.Collections;
using UnityEngine;

/// <summary>
/// "Peso" do combate: pausa curta no impacto (hit stop), tremor de câmera e faíscas.
/// Roda depois das câmeras (ordem alta) para somar o tremor por cima delas.
/// </summary>
[DefaultExecutionOrder(1000)]
public sealed class Act3Juice : MonoBehaviour
{
    static Act3Juice instance;

    float shakeTime;
    float shakeDuration;
    float shakeStrength;
    Coroutine hitStop;

    static Act3Juice Get()
    {
        if (instance == null)
            instance = new GameObject("Act3_Juice").AddComponent<Act3Juice>();
        return instance;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    /// <summary>Congela o jogo por um instante para o golpe "pesar".</summary>
    public static void HitStop(float seconds)
    {
        Act3Juice juice = Get();
        if (Act3Cards.IsPlaying || Time.timeScale < 0.5f)
            return;
        if (juice.hitStop != null)
            juice.StopCoroutine(juice.hitStop);
        juice.hitStop = juice.StartCoroutine(juice.HitStopRoutine(seconds));
    }

    public static void Shake(float strength, float seconds)
    {
        Act3Juice juice = Get();
        juice.shakeStrength = Mathf.Max(juice.shakeTime > 0f ? juice.shakeStrength : 0f, strength);
        juice.shakeDuration = Mathf.Max(seconds, 0.01f);
        juice.shakeTime = seconds;
    }

    public static void Sparks(Vector3 position, Color color, int count = 18)
    {
        GameObject go = new GameObject("Impacto");
        go.transform.position = position;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = 0.25f;
        main.startSpeed = 3.5f;
        main.startSize = 0.05f;
        main.startColor = color;
        main.gravityModifier = 0.6f;
        main.useUnscaledTime = true;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.08f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Act3ParticleLook.Make(color, true);
        Act3ParticleLook.Fade(ps, 1f, false);
        ps.Play();
        Destroy(go, 1.2f);
    }

    IEnumerator HitStopRoutine(float seconds)
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(seconds);
        if (!Act3Cards.IsPlaying && Time.timeScale < 0.5f && Time.timeScale > 0f)
            Time.timeScale = 1f;
        hitStop = null;
    }

    void LateUpdate()
    {
        if (shakeTime <= 0f || Camera.main == null)
            return;
        shakeTime -= Time.unscaledDeltaTime;
        float fade = Mathf.Clamp01(shakeTime / shakeDuration);
        Camera.main.transform.position += Random.insideUnitSphere * shakeStrength * fade;
    }
}
