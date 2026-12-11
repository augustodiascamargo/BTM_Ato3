using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class MirrorMenuFadeIn : MonoBehaviour
{
    [SerializeField, Min(0.1f)]
    private float duration = 1.4f;
    private CanvasGroup controls;

    public void Play(CanvasGroup menuControls)
    {
        controls = menuControls;
        controls.interactable = false;
        Image overlay = GetComponent<Image>();
        overlay.color = Color.black;
        overlay.raycastTarget = true;
        StartCoroutine(Reveal(overlay));
    }

    private IEnumerator Reveal(Image overlay)
    {
        // A scene-load frame can take longer than the entire fade. Advance only
        // after a rendered frame, and never consume that loading stall at once.
        var renderedFrame = new WaitForEndOfFrame();
        yield return renderedFrame;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            overlay.color = new Color(0f, 0f, 0f, 1f - t);
            yield return renderedFrame;
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        }

        overlay.color = Color.clear;
        overlay.raycastTarget = false;
        controls.interactable = true;
        Destroy(gameObject);
    }

    private void OnDisable()
    {
        if (controls != null)
            controls.interactable = true;
    }
}
