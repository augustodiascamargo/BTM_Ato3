using TMPro;
using UnityEngine;

public class A1MenuTitleAnimator : MonoBehaviour
{
    [SerializeField, Min(0.1f)]
    private float revealDuration = 1.35f;
    [SerializeField, Range(0f, 3f)]
    private float floatAmount = 2f;
    [SerializeField, Range(0f, 0.04f)]
    private float breathingAmount = 0.003f;
    private TMP_Text title;
    private RectTransform rect;
    private Vector2 basePosition;
    private Vector3 baseScale;
    private Color baseColor;
    private float startTime;

    private void Awake()
    {
        title = GetComponent<TMP_Text>();
        rect = GetComponent<RectTransform>();
        CacheBaseAppearance();
    }

    private void OnEnable() => RestartAnimation();

    private void Update()
    {
        if (title == null || rect == null)
            return;
        float elapsed = Time.unscaledTime - startTime;
        float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / revealDuration));
        // All three lines move together, with complete words visible throughout.
        float breathe = Mathf.Sin(elapsed * 1.15f) * breathingAmount * reveal;
        float floatOffset = Mathf.Sin(elapsed * 0.8f) * floatAmount * reveal;
        rect.localScale = baseScale * (1f + breathe);
        rect.anchoredPosition = basePosition + Vector2.up * (floatOffset - 6f * (1f - reveal));
        float warmShimmer = 0.5f + Mathf.Sin(elapsed * 0.7f) * 0.5f;
        Color warmGold = GamePalette.Alpha(GamePalette.Gold, baseColor.a);
        Color color = Color.Lerp(baseColor, warmGold, warmShimmer * 0.18f);
        color.a = baseColor.a * reveal;
        title.color = color;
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
            title.maxVisibleCharacters = int.MaxValue;
            title.color = new Color(baseColor.r, baseColor.g, baseColor.b, 0f);
            rect.localScale = baseScale;
            rect.anchoredPosition = basePosition - Vector2.up * 6f;
        }
    }

    private void OnDisable()
    {
        if (title != null)
            title.color = baseColor;
        if (rect == null)
            return;
        rect.anchoredPosition = basePosition;
        rect.localScale = baseScale;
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
