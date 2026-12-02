using TMPro;
using UnityEngine;

/// <summary>Anima a entrada e o movimento do título sem ocultá-lo do jogador.</summary>
public class MenuTitleAnimator : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float revealDuration = 1.35f;
    [SerializeField, Range(0f, 8f)] private float floatAmount = 0.65f;
    [SerializeField, Range(0f, 0.04f)] private float breathingAmount = 0.003f;

    private TMP_Text title;
    private RectTransform rect;
    private Vector2 basePosition;
    private Vector3 baseScale;
    private Color baseColor;
    private float startTime;
    private int totalCharacters;

    private void Awake()
    {
        title = GetComponent<TMP_Text>();
        rect = GetComponent<RectTransform>();
        CacheBaseAppearance();
    }

    private void Update()
    {
        if (title == null || rect == null)
            return;

        float elapsed = Time.unscaledTime - startTime;
        float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / revealDuration));
        title.maxVisibleCharacters = Mathf.CeilToInt(totalCharacters * reveal);

        float breathe = Mathf.Sin(Time.unscaledTime * 1.15f) * breathingAmount;
        float floatOffset = Mathf.Sin(Time.unscaledTime * 0.8f) * floatAmount;
        rect.localScale = baseScale * (1f + breathe);
        rect.anchoredPosition = basePosition + Vector2.up * floatOffset;

        float warmShimmer = 0.5f + Mathf.Sin(Time.unscaledTime * 0.55f + 0.7f) * 0.5f;
        Color warmGold = new Color(0.48f, 0.34f, 0.14f, baseColor.a);
        title.color = Color.Lerp(baseColor, warmGold, warmShimmer * 0.12f);
    }

    public void RestartAnimation()
    {
        if (title == null)
        {
            title = GetComponent<TMP_Text>();
            rect = GetComponent<RectTransform>();
            CacheBaseAppearance();
        }

        startTime = Time.unscaledTime;
        if (title != null)
        {
            title.ForceMeshUpdate();
            totalCharacters = title.textInfo.characterCount;
            title.maxVisibleCharacters = 0;
        }
    }

    private void CacheBaseAppearance()
    {
        if (rect != null)
        {
            basePosition = rect.anchoredPosition;
            baseScale = rect.localScale;
        }

        if (title != null)
            baseColor = title.color;
    }
}
