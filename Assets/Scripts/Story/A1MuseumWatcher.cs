using UnityEngine;

// Desligar as câmeras não interrompe a vigilância dos guardas.
public class A1MuseumWatcher : MonoBehaviour
{
    private float exposure;
    private A1PlayerController player;
    public float Exposure => Mathf.Clamp01(exposure / 1.5f);

    public static float GetPlayerExposure(Transform target)
    {
        float result = 0f;
        foreach (var watcher in FindObjectsByType<A1MuseumWatcher>(FindObjectsSortMode.None))
            if (watcher.isActiveAndEnabled && watcher.player != null && watcher.player.transform == target)
                result = Mathf.Max(result, watcher.Exposure);
        return result;
    }

    private void Update()
    {
        if (Time.timeScale <= 0)
            return;
        if (player == null)
            player = FindAnyObjectByType<A1PlayerController>();
        if (player == null)
            return;
        Vector3 eye = transform.position + Vector3.up * 1.65f;
        Vector3 target = player.GetComponent<CharacterController>().bounds.center;
        Vector3 direction = target - eye;
        float range = player.IsCrouching ? 4.5f : 8f;
        bool visible = direction.magnitude < range && Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(direction, Vector3.up)) < 48;
        if (visible && Physics.Raycast(eye, direction.normalized, out RaycastHit hit, range, ~0, QueryTriggerInteraction.Ignore))
            visible = hit.transform == player.transform || hit.transform.IsChildOf(player.transform);
        else
            visible = false;
        exposure = visible ? exposure + Time.deltaTime : Mathf.Max(0, exposure - Time.deltaTime * 2);
        if (exposure >= 1.5f)
            player.GetComponent<A1PlayerHealth>()?.HandleSecurityDetection();
    }
}
