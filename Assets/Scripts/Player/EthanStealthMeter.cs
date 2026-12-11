using UnityEngine;

[DisallowMultipleComponent]
public sealed class EthanStealthMeter : MonoBehaviour
{
    private bool caught;
    public float Exposure { get; private set; }

    private void LateUpdate()
    {
        if (caught || Time.timeScale <= 0f)
            return;
        float detected = Mathf.Max(
            A1SecurityCamera.GetPlayerExposure(transform),
            A1MuseumWatcher.GetPlayerExposure(transform),
            A1EnemyAI.GetPlayerStealthExposure(transform));
        // Recupera a furtividade gradualmente fora da vigilância.
        Exposure = detected > 0f ? Mathf.Max(Exposure, detected) : Mathf.MoveTowards(Exposure, 0f, Time.deltaTime * .2f);
        if (Exposure >= 1f)
            GetComponent<A1PlayerHealth>()?.HandleSecurityDetection();
    }

    public void MarkCaught()
    {
        caught = true;
        Exposure = 1f;
    }
}
