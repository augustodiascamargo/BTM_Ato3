using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ObjectiveMarker : MonoBehaviour
{
    private static ObjectiveMarker activeMarker;
    private static Transform interactionTarget;
    private Canvas markerCanvas;
    private RectTransform markerRect;
    private float bobPhase;

    public static void ShowFor(GameObject target)
    {
        if (activeMarker != null)
            activeMarker.SetVisible(false);
        activeMarker = null;
        if (target == null)
            return;
        activeMarker = target.GetComponent<ObjectiveMarker>();
        if (activeMarker == null)
            activeMarker = target.AddComponent<ObjectiveMarker>();
        activeMarker.SetVisible(true);
    }

    public static void Clear()
    {
        if (activeMarker == null)
            return;
        activeMarker.SetVisible(false);
        activeMarker = null;
    }

    internal static void SetInteractionTarget(Transform target)
    {
        if (interactionTarget == target)
            return;
        interactionTarget = target;
        if (activeMarker != null)
            activeMarker.RefreshVisibility();
    }

    internal static bool TryGetInteractionPosition(Transform target, out Vector3 position)
    {
        if (activeMarker != null && activeMarker.markerCanvas != null && activeMarker.OwnsTarget(target))
        {
            position = activeMarker.GetMarkerPosition() - Vector3.up * .18f;
            return true;
        }

        position = default;
        return false;
    }

    private bool OwnsTarget(Transform target) => target != null && target.IsChildOf(transform);

    private void RefreshVisibility()
    {
        if (markerCanvas != null)
            markerCanvas.enabled = !A1PlayerController.IsGameplayBlocked && !OwnsTarget(interactionTarget);
    }

    private void SetVisible(bool visible)
    {
        if (visible)
        {
            EnsureMarker();
            markerCanvas.gameObject.SetActive(true);
            RefreshVisibility();
        }
        else if (markerCanvas != null)
        {
            markerCanvas.gameObject.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (activeMarker != this || markerCanvas == null || !markerCanvas.gameObject.activeSelf)
            return;
        RefreshVisibility();
        if (!markerCanvas.enabled)
            return;

        Vector3 position = GetMarkerPosition();
        markerRect.position = position;
        Camera viewCamera = Camera.main;
        if (viewCamera != null)
            markerRect.rotation = Quaternion.LookRotation(viewCamera.transform.position - position, Vector3.up);
    }

    private Vector3 GetMarkerPosition()
    {
        Bounds bounds = GetTargetBounds();
        float bob = Mathf.Sin(Time.unscaledTime * 1.8f + bobPhase) * 0.025f;
        return new Vector3(transform.position.x, bounds.max.y + 0.38f + bob, transform.position.z);
    }

    private void OnDestroy()
    {
        if (activeMarker == this)
            activeMarker = null;
        if (markerCanvas != null)
            Destroy(markerCanvas.gameObject);
    }

    private Bounds GetTargetBounds()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled)
                continue;
            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
                bounds.Encapsulate(renderer.bounds);
        }

        if (!hasBounds)
        {
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            foreach (Collider collider in colliders)
            {
                if (!collider.enabled)
                    continue;
                if (!hasBounds)
                {
                    bounds = collider.bounds;
                    hasBounds = true;
                }
                else
                    bounds.Encapsulate(collider.bounds);
            }
        }

        return hasBounds ? bounds : new Bounds(transform.position, Vector3.one);
    }

    private void EnsureMarker()
    {
        if (markerCanvas != null)
            return;
        bobPhase = Random.value * Mathf.PI * 2f;
        GameObject canvasObject = new GameObject("Marcador_Objetivo_Exclamacao", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        markerCanvas = canvasObject.GetComponent<Canvas>();
        markerCanvas.renderMode = RenderMode.WorldSpace;
        markerCanvas.sortingOrder = 80;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 12f;
        markerRect = canvasObject.GetComponent<RectTransform>();
        markerRect.sizeDelta = new Vector2(100f, 100f);
        markerRect.localScale = Vector3.one * 0.0045f;
        GameObject badge = new GameObject("Fundo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        badge.transform.SetParent(markerCanvas.transform, false);
        RectTransform badgeRect = badge.GetComponent<RectTransform>();
        badgeRect.anchorMin = Vector2.zero;
        badgeRect.anchorMax = Vector2.one;
        badgeRect.offsetMin = new Vector2(9f, 5f);
        badgeRect.offsetMax = new Vector2(-9f, -5f);
        Image badgeImage = badge.GetComponent<Image>();
        badgeImage.color = GamePalette.Alpha(GamePalette.MirrorGreen, .96f);
        badgeImage.raycastTarget = false;
        Outline outline = badge.GetComponent<Outline>();
        outline.effectColor = GamePalette.Alpha(GamePalette.Gold, .85f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        GameObject glyph = new GameObject("Exclamacao", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        glyph.transform.SetParent(badge.transform, false);
        TMP_Text text = glyph.GetComponent<TMP_Text>();
        text.text = "!";
        text.font = A1ProjectFonts.Body;
        text.fontSize = 72f;
        text.fontStyle = FontStyles.Bold;
        text.color = GamePalette.Ivory;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        RectTransform textRect = glyph.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }
}
