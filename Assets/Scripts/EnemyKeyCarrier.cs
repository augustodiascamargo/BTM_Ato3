using UnityEngine;

/// <summary>Marca o inimigo que carrega a chave e a deixa no chão ao ser derrotado.</summary>
public class EnemyKeyCarrier : MonoBehaviour
{
    private bool dropped;

    private void Start()
    {
        // Distingue o portador da chave pela cor do uniforme, sem acessórios flutuantes.
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        Color uniformTint = new Color(0.8f, 0.48f, 0.2f, 1f);
        foreach (Renderer modelRenderer in renderers)
        {
            if (modelRenderer.transform == transform || modelRenderer.name == "BarraDeVidaInimigo")
                continue;

            foreach (Material material in modelRenderer.materials)
            {
                if (material.HasProperty("_BaseColor"))
                {
                    Color original = material.GetColor("_BaseColor");
                    material.SetColor("_BaseColor", Color.Lerp(original, uniformTint, 0.58f));
                }
                else if (material.HasProperty("_Color"))
                {
                    Color original = material.color;
                    material.color = Color.Lerp(original, uniformTint, 0.58f);
                }
            }
        }
    }

    public void DropKey()
    {
        if (dropped || KeyPickup.HasKey) return;
        dropped = true;
        GameObject key = new GameObject("Chave do galpão");
        key.transform.position = transform.position + Vector3.up * 0.18f + transform.forward * 0.65f;
        key.AddComponent<SphereCollider>().radius = 0.42f;
        key.AddComponent<KeyPickup>();
    }
}
