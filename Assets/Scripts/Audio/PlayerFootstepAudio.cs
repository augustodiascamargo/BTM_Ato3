using UnityEngine;
using UnityEngine.SceneManagement;

// Os passos seguem a distância percorrida, já descontadas as colisões.
[DisallowMultipleComponent]
public sealed class PlayerFootstepAudio : MonoBehaviour
{
    private AudioSource source;
    private AudioClip[] clips;
    private float distance;
    private bool walking;
    private int previous = -1;

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        source.priority = 80;
        string scene = SceneManager.GetActiveScene().name;
        string prefix = scene.Contains("Fabrica") ? "MetalStep" : scene.Contains("Museu") ? "ConcreteStep" : null;
        if (prefix == null)
        {
            clips = new AudioClip[0];
            return;
        }

        clips = new AudioClip[4];
        for (int i = 0; i < clips.Length; i++)
            clips[i] = GameAudio.LoadClip(prefix + (i + 1).ToString("00"));
    }

    /// <summary>Troca o piso dos passos ("ConcreteStep" no museu, "MetalStep" na fábrica). Usado pelos Atos 2 e 3,
    /// cujas cenas não têm "Museu"/"Fabrica" no nome.</summary>
    public void UseSurface(string prefix)
    {
        Halt();
        clips = new AudioClip[4];
        for (int i = 0; i < clips.Length; i++)
            clips[i] = GameAudio.LoadClip(prefix + (i + 1).ToString("00"));
    }

    public void TickMovement(float actualSpeed, bool grounded, bool crouching, float deltaTime)
    {
        if (clips.Length == 0 || !grounded || actualSpeed < .15f || deltaTime <= 0f)
        {
            Halt();
            return;
        }

        float stride = crouching ? 1.1f : Mathf.Lerp(1.5f, 2f, Mathf.InverseLerp(3f, 6f, actualSpeed));
        if (!walking)
        {
            distance = stride * .65f;
            walking = true;
        }

        distance += actualSpeed * deltaTime;
        if (distance < stride)
            return;
        distance %= stride;
        // Avoid consecutive repeats, with only a small pitch variation.
        int index = (previous + 1 + Random.Range(0, clips.Length - 1)) % clips.Length;
        previous = index;
        if (clips[index] == null)
            return;
        float level = GameAudio.Instance != null ? GameAudio.Instance.Mix.footsteps : .42f;
        source.volume = Mathf.Clamp01(level) * (crouching ? .35f : actualSpeed > 4f ? 1f : .8f);
        source.pitch = Random.Range(.96f, 1.04f);
        source.clip = clips[index];
        source.Play();
    }

    public void Halt()
    {
        distance = 0f;
        walking = false;
        if (source != null && source.isPlaying)
            source.Stop();
    }

    private void OnDisable() => Halt();
}
