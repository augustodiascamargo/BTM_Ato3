using UnityEngine;
using UnityEngine.UI;

/// <summary>Artes oficiais registradas pelas bordas visíveis, sem padding variável.</summary>
public sealed class Act2OfficialHUD : MonoBehaviour
{
    private readonly Sprite[] stealth = new Sprite[5];
    private Image stealthImage;
    private Image surveillanceImage;
    private Image controllerIndicator;
    private TMPro.TMP_Text statusText;
    private Sprite cameraOn, cameraOff;
    private Sprite ethanIndicator, elisaIndicator;
    private Canvas canvas;
    private bool captured;
    public float Suspicion { get; set; }
    private void Start()
    {
        var root = new GameObject("HUD_Oficial_Ato2", typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 95;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        var group = new GameObject("Furtividade", typeof(RectTransform)).GetComponent<RectTransform>();
        group.SetParent(root.transform, false); group.anchorMin = group.anchorMax = group.pivot = new Vector2(0, 1);
        group.anchoredPosition = new Vector2(20, -20); group.sizeDelta = new Vector2(150, 125);
        for (int i = 0; i < 5; i++) stealth[i] = Load("Stealth" + i * 25);
        stealthImage = CreateImage("Furtividade_Cinza", group);
        Place(stealthImage, stealth[0], Vector2.zero, 0.30f);
        if (gameObject.scene.name == "Primeira Parte")
        {
            var on = Resources.Load<Texture2D>("OfficialHUD/CameraOn");
            var off = Resources.Load<Texture2D>("OfficialHUD/CameraOff");
            if (on != null && off != null && on.width == off.width && on.height == off.height)
            {
                // Mesmo recorte para os dois estados: a luz não desloca a carcaça.
                Rect a = VisibleRect(on), b = VisibleRect(off);
                Rect shared = Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
                    Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
                cameraOn = Sprite.Create(on, shared, Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
                cameraOff = Sprite.Create(off, shared, Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
                surveillanceImage = CreateImage("Aviso_Camera", group);
                // Embaixo do orbe, como nos Atos 1 e 3 (o lado direito fica com o texto de estado).
                Place(surveillanceImage, cameraOff, new Vector2(28f, -stealthImage.rectTransform.sizeDelta.y - 6f), 90f / shared.width);
            }
            else Debug.LogWarning("HUD: confira as duas artes oficiais de câmera e suas dimensões.");
        }
        // "DISCRETO" / "SENDO OBSERVADO · 40%" / "DETECTADO" ao lado do orbe, igual aos outros atos.
        var status = new GameObject("EstadoDoMedidor", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
        status.transform.SetParent(root.transform, false);
        statusText = status.GetComponent<TMPro.TMP_Text>();
        var statusRect = statusText.rectTransform;
        statusRect.anchorMin = statusRect.anchorMax = statusRect.pivot = new Vector2(0, 1);
        statusRect.anchoredPosition = new Vector2(20f + stealthImage.rectTransform.sizeDelta.x + 12f,
            -20f - stealthImage.rectTransform.sizeDelta.y * 0.5f + 16f);
        statusRect.sizeDelta = new Vector2(520f, 32f);
        BTMHudStatus.Style(statusText);

        var ethanTexture = Resources.Load<Texture2D>("OfficialHUD/CharacterEthan");
        var elisaTexture = Resources.Load<Texture2D>("OfficialHUD/CharacterElisa");
        if (ethanTexture == null || elisaTexture == null ||
            ethanTexture.width != elisaTexture.width || ethanTexture.height != elisaTexture.height)
            throw new System.InvalidOperationException("Confira as duas artes do indicador de controle.");
        Rect ethanBounds = VisibleRect(ethanTexture), elisaBounds = VisibleRect(elisaTexture);
        Rect sharedBounds = Rect.MinMaxRect(Mathf.Min(ethanBounds.xMin, elisaBounds.xMin),
            Mathf.Min(ethanBounds.yMin, elisaBounds.yMin), Mathf.Max(ethanBounds.xMax, elisaBounds.xMax),
            Mathf.Max(ethanBounds.yMax, elisaBounds.yMax));
        ethanIndicator = Sprite.Create(ethanTexture, sharedBounds, Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        elisaIndicator = Sprite.Create(elisaTexture, sharedBounds, Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        controllerIndicator = CreateImage("Indicador_Controle", root.transform);
        controllerIndicator.rectTransform.anchorMin = controllerIndicator.rectTransform.anchorMax =
            controllerIndicator.rectTransform.pivot = Vector2.one;
        controllerIndicator.rectTransform.sizeDelta = new Vector2(148, 212);
        controllerIndicator.rectTransform.anchoredPosition = new Vector2(-55, -20);
        RefreshControllerIndicator();
    }
    private Sprite Load(string name)
    {
        var texture = Resources.Load<Texture2D>("OfficialHUD/" + name);
        if (texture == null) throw new System.InvalidOperationException("Arte oficial ausente: " + name);
        return Sprite.Create(texture, VisibleRect(texture), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
    }
    private static Rect VisibleRect(Texture2D texture)
    {
        var pixels = texture.GetPixels32(); int minX = texture.width, minY = texture.height, maxX = 0, maxY = 0;
        for (int y = 0; y < texture.height; y++) for (int x = 0; x < texture.width; x++)
            if (pixels[y * texture.width + x].a > 0) { minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y); maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y); }
        return new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }
    private static Image CreateImage(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>(); image.raycastTarget = false; image.preserveAspect = true;
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = image.rectTransform.pivot = new Vector2(0, 1);
        return image;
    }
    private static void Place(Image image, Sprite sprite, Vector2 topLeft, float scale)
    {
        image.sprite = sprite; image.rectTransform.sizeDelta = sprite.rect.size * scale;
        image.rectTransform.anchoredPosition = topLeft;
    }
    private void LateUpdate()
    {
        if (canvas == null || stealthImage == null) return;
        RefreshControllerIndicator();
        if (surveillanceImage != null)
        {
            bool cameraWatching = SecurityCamera.MuseumCameraSeesPlayer;
            bool blinkOn = Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.3f;
            surveillanceImage.sprite = cameraWatching && blinkOn ? cameraOn : cameraOff;
        }
        float suspicion = captured ? 1 : Act2StealthMeter.Instance != null ? Act2StealthMeter.Instance.Suspicion : Suspicion;
        suspicion = Mathf.Clamp01(suspicion);
        int stage = Mathf.FloorToInt(suspicion * 4);
        // A primeira arte parcial avisa assim que a exposição começa. A última exige 100%.
        if (stage == 0 && suspicion > 0f) stage = 1;
        stealthImage.sprite = stealth[stage];
        if (statusText != null)
        {
            // Fora da parte de furtividade (conversa, posto) o estado fica escondido.
            bool active = captured || (Act2StealthMeter.Instance != null ? Act2StealthMeter.Instance.IsActive : suspicion > 0f) ||
                gameObject.scene.name == "Segunda Parte";
            statusText.text = active ? BTMHudStatus.Stealth(suspicion) : "";
            statusText.color = BTMHudStatus.StealthColor(suspicion);
        }
    }
    public void Captured() { captured = true; Suspicion = 1; }
    private void RefreshControllerIndicator()
    {
        if (controllerIndicator == null) return;
        bool elisaControls = gameObject.scene.name == "Segunda Parte" ||
            (Act2MissionFlow.Instance != null && Act2MissionFlow.Instance.ElisaControlsEthan);
        Sprite current = elisaControls ? elisaIndicator : ethanIndicator;
        if (controllerIndicator.sprite != current) controllerIndicator.sprite = current;
    }
    private void OnDestroy()
    {
        foreach (var sprite in stealth) if (sprite != null) Destroy(sprite);
        if (cameraOn != null) Destroy(cameraOn);
        if (cameraOff != null) Destroy(cameraOff);
        if (ethanIndicator != null) Destroy(ethanIndicator);
        if (elisaIndicator != null) Destroy(elisaIndicator);
    }
}
