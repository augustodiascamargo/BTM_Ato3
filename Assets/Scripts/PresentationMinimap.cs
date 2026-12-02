using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Minimapa superior em tempo real para orientar e apresentar a cena.</summary>
public class PresentationMinimap : MonoBehaviour
{
    [SerializeField, Min(5f)] private float mapViewSize = 13f;
    [SerializeField, Min(10f)] private float cameraHeight = 30f;
    [SerializeField, Min(64)] private int textureResolution = 320;

    private Camera mapCamera;
    private RenderTexture mapTexture;

    private void Awake()
    {
        BuildMinimap();
    }

    private void LateUpdate()
    {
        if (mapCamera == null)
            return;

        mapCamera.transform.position = transform.position + Vector3.up * cameraHeight;
        mapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    private void OnDestroy()
    {
        if (mapTexture != null)
        {
            mapTexture.Release();
            Destroy(mapTexture);
        }

        if (mapCamera != null)
            Destroy(mapCamera.gameObject);
    }

    private void BuildMinimap()
    {
        GameObject cameraObject = new GameObject("CameraMinimapa", typeof(Camera));
        mapCamera = cameraObject.GetComponent<Camera>();
        mapCamera.enabled = true;
        mapCamera.clearFlags = CameraClearFlags.SolidColor;
        mapCamera.backgroundColor = new Color(0.035f, 0.05f, 0.055f, 1f);
        mapCamera.orthographic = true;
        mapCamera.orthographicSize = mapViewSize;
        mapCamera.aspect = 1f;
        mapCamera.depth = -2f;
        mapCamera.useOcclusionCulling = false;
        mapCamera.allowHDR = false;
        mapCamera.allowMSAA = false;

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0)
            mapCamera.cullingMask &= ~(1 << uiLayer);

        int roofLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (roofLayer >= 0)
            mapCamera.cullingMask &= ~(1 << roofLayer);

        mapTexture = new RenderTexture(textureResolution, textureResolution, 16, RenderTextureFormat.ARGB32)
        {
            name = "MinimapRenderTexture",
            filterMode = FilterMode.Bilinear,
            antiAliasing = 2
        };
        mapTexture.Create();
        mapCamera.targetTexture = mapTexture;

        GameObject canvasObject = new GameObject("HUDMinimapa", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 22;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("MolduraMinimapa", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(-32f, -32f);
        panelRect.sizeDelta = new Vector2(258f, 286f);
        panel.GetComponent<Image>().color = new Color(0.035f, 0.045f, 0.05f, 0.92f);
        Outline panelOutline = panel.AddComponent<Outline>();
        panelOutline.effectColor = new Color(0.2f, 0.72f, 0.82f, 0.62f);
        panelOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Image accent = CreateImage("AcentoMinimapa", panel.transform, new Color(0.72f, 0.52f, 0.25f, 1f));
        RectTransform accentRect = accent.rectTransform;
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.sizeDelta = new Vector2(5f, 0f);

        TMP_Text heading = CreateText("TituloMinimapa", panel.transform, "MAPA     •     NORTE ↑", 13f, FontStyles.Bold, new Color(0.9f, 0.84f, 0.7f, 1f));
        RectTransform headingRect = heading.rectTransform;
        headingRect.anchorMin = new Vector2(0f, 1f);
        headingRect.anchorMax = new Vector2(1f, 1f);
        headingRect.pivot = new Vector2(0.5f, 1f);
        headingRect.anchoredPosition = new Vector2(0f, -13f);
        headingRect.sizeDelta = new Vector2(-28f, 24f);
        heading.alignment = TextAlignmentOptions.Center;
        heading.characterSpacing = 1.5f;

        GameObject mapView = new GameObject("VisaoDoMapa", typeof(RectTransform), typeof(RawImage));
        mapView.transform.SetParent(panel.transform, false);
        RectTransform mapRect = mapView.GetComponent<RectTransform>();
        mapRect.anchorMin = new Vector2(0.5f, 0.5f);
        mapRect.anchorMax = new Vector2(0.5f, 0.5f);
        mapRect.pivot = new Vector2(0.5f, 0.5f);
        mapRect.anchoredPosition = new Vector2(0f, -15f);
        mapRect.sizeDelta = new Vector2(226f, 226f);

        RawImage mapImage = mapView.GetComponent<RawImage>();
        mapImage.texture = mapTexture;
        mapImage.raycastTarget = false;

        Image playerMarker = CreateImage("MarcadorJogador", mapView.transform, new Color(0.92f, 0.72f, 0.38f, 1f));
        RectTransform markerRect = playerMarker.rectTransform;
        markerRect.anchorMin = new Vector2(0.5f, 0.5f);
        markerRect.anchorMax = new Vector2(0.5f, 0.5f);
        markerRect.pivot = new Vector2(0.5f, 0.5f);
        markerRect.anchoredPosition = Vector2.zero;
        markerRect.sizeDelta = new Vector2(10f, 10f);
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, float size, FontStyles style, Color color)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        return text;
    }
}
