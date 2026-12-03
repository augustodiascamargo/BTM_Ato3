using System;
using TMPro;
using UnityEngine;

/// <summary>Lugar onde Ethan tenta falar com Elisa pelo espelho no fim da fábrica (tecla E).</summary>
public sealed class Act3MirrorPoint : MonoBehaviour
{
    [SerializeField] float radius = 2.2f;
    [SerializeField] Light glow;

    public event Action Used;

    Transform player;
    TextMeshPro prompt;
    bool used;

    void Awake()
    {
        GameObject go = new GameObject("Aviso_Espelho");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * 2.2f;
        prompt = go.AddComponent<TextMeshPro>();
        prompt.font = TMP_Settings.defaultFontAsset;
        prompt.fontSize = 0.9f; // 2,6 cobria a tela inteira na escala da fábrica
        prompt.alignment = TextAlignmentOptions.Center;
        prompt.color = new Color(0.86f, 0.9f, 1f);
        prompt.text = "";
    }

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
        prompt.text = near ? "E — Chamar Elisa pelo espelho" : "";
        if (Camera.main != null)
            prompt.transform.rotation = Camera.main.transform.rotation;
        if (near && Input.GetKeyDown(KeyCode.E))
        {
            used = true;
            prompt.text = "";
            Used?.Invoke();
        }
    }
}
