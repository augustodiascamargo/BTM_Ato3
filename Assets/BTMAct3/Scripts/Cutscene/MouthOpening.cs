using UnityEngine;

public sealed class MouthOpening : MonoBehaviour
{
    [Tooltip("Altura local da elipse com a boca toda aberta.")]
    public float openHeight = 0.05f;

    public void SetOpen(float amount)
    {
        Vector3 s = transform.localScale;
        s.y = openHeight * Mathf.Clamp01(amount);
        transform.localScale = s;
    }
}
