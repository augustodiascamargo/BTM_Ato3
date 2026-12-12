using System;
using UnityEngine;

/// <summary>Lugar onde Ethan tenta falar com Elisa pelo espelho no fim da fábrica (tecla E).</summary>
public sealed class Act3MirrorPoint : MonoBehaviour
{
    [SerializeField] float radius = 2.2f;
    [SerializeField] Light glow;

    public event Action Used;

    Transform player;
    bool used;

    void Update()
    {
        if (glow != null)
            glow.intensity = 1.2f + Mathf.Sin(Time.time * 2.4f) * 0.6f;
        if (used || Act3Cards.IsPlaying)
            return;
        if (player == null)
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        bool near = (player.position - transform.position).sqrMagnitude <= radius * radius;
        if (near)
            Act3InteractMarker.Request(transform.position + Vector3.up * 1.6f, "Chamar Elisa"); // logo acima da moldura do espelho de pé
        if (near && Input.GetKeyDown(KeyCode.E))
        {
            used = true;
            Used?.Invoke();
        }
    }
}
