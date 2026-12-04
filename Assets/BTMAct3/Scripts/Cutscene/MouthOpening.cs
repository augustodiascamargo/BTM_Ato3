using UnityEngine;

/// <summary>
/// Abertura escura da boca (criada pelo "5. Importar personagens"), presa ao osso da cabeça.
/// O CutsceneActor abre e fecha junto com a fala; fechada, tem altura zero e não aparece.
/// </summary>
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
