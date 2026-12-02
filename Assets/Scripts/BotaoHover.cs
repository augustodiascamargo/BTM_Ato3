using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Realça o botão sem ampliar o texto para fora da moldura.</summary>
public class BotaoHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public TextMeshProUGUI texto;

    [SerializeField, Min(1f)] private float velocidadeAnimacao = 12f;

    private bool hovered;
    private Color corBase = Color.white;
    private Color corDestaque = new Color(1f, 0.84f, 0.57f, 1f);
    private RectTransform accent;
    private Vector3 accentBaseScale = Vector3.one;

    private void Awake()
    {
        if (texto == null)
            texto = GetComponentInChildren<TextMeshProUGUI>();
        if (texto != null)
            corBase = texto.color;

        Transform accentTransform = transform.Find("Acento");
        if (accentTransform != null)
        {
            accent = accentTransform as RectTransform;
            accentBaseScale = accent.localScale;
        }
    }

    private void Update()
    {
        float blend = 1f - Mathf.Exp(-velocidadeAnimacao * Time.unscaledDeltaTime);
        if (texto != null)
            texto.color = Color.Lerp(texto.color, hovered ? corDestaque : corBase, blend);

        if (accent != null)
        {
            float targetScale = hovered ? 1.35f : 1f;
            Vector3 target = new Vector3(accentBaseScale.x * targetScale,
                accentBaseScale.y, accentBaseScale.z);
            accent.localScale = Vector3.Lerp(accent.localScale, target, blend);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
    }

    public void ApplyMenuStyle(float baseSize, float hoverSize, Color baseColor)
    {
        corBase = baseColor;
        corDestaque = new Color(1f, 0.84f, 0.57f, baseColor.a);
        if (texto != null)
            texto.color = baseColor;
    }
}
