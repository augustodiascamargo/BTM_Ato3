using TMPro;
using UnityEngine;

/// <summary>Exibe um alerta vermelho sobre o inimigo enquanto ele vê o jogador.</summary>
public class EnemyAlert : MonoBehaviour
{
    private TextMeshPro alertText;
    private EnemyVision vision;
    private EnemyHealth health;

    private void Awake()
    {
        vision = GetComponent<EnemyVision>();
        health = GetComponent<EnemyHealth>();

        Transform existing = transform.Find("Alerta de visão");
        GameObject alertObject;
        if (existing != null)
        {
            alertObject = existing.gameObject;
            alertText = alertObject.GetComponent<TextMeshPro>();
        }
        else
        {
            alertObject = new GameObject("Alerta de visão");
            alertObject.transform.SetParent(transform, false);
            alertText = alertObject.AddComponent<TextMeshPro>();
        }

        alertText.text = "!";
        alertText.fontSize = 16f;
        alertText.fontStyle = FontStyles.Bold;
        alertText.alignment = TextAlignmentOptions.Center;
        alertText.color = new Color(1f, 0.035f, 0.025f, 1f);
        alertText.outlineWidth = 0.08f;
        alertText.outlineColor = new Color(0.12f, 0.015f, 0.015f, 1f);
        alertText.enableWordWrapping = false;
        alertText.rectTransform.sizeDelta = new Vector2(2.5f, 2.5f);
        alertObject.transform.localScale = Vector3.one * 0.22f;
        alertObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (alertText == null)
            return;

        bool visible = vision != null && vision.enabled && vision.CanSeePlayer
            && (health == null || !health.IsDead);
        if (alertText.gameObject.activeSelf != visible)
            alertText.gameObject.SetActive(visible);
        if (!visible)
            return;

        alertText.transform.position = transform.position + Vector3.up * 3.2f;
        Camera camera = Camera.main;
        if (camera != null)
            alertText.transform.rotation = camera.transform.rotation;
    }
}
