using UnityEngine;

public sealed class BTMListenerGuard : MonoBehaviour
{
    static BTMListenerGuard instance;
    AudioListener fallback;
    float nextCheck;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("Ouvinte_Reserva");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BTMListenerGuard>();
    }

    void Awake()
    {
        fallback = gameObject.AddComponent<AudioListener>();
        fallback.enabled = false;
    }

    void LateUpdate()
    {
        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 0.25f;
            bool other = false;
            foreach (AudioListener listener in FindObjectsByType<AudioListener>())
                if (listener != fallback && listener.isActiveAndEnabled) { other = true; break; }
            if (fallback.enabled == other) fallback.enabled = !other;
        }
        if (!fallback.enabled) return;
        Camera cam = Camera.main;
        if (cam != null) transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
    }
}
