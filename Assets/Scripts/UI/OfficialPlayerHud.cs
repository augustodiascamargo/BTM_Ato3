using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public sealed class OfficialPlayerHud : MonoBehaviour
{
    [Serializable]
    private class SpriteBounds
    {
        public string name;
        public int x, y, width, height;
    }

    [Serializable]
    private class Catalog
    {
        public SpriteBounds[] sprites;
    }

    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
    private static Catalog catalog;
    private static readonly int FlashAmount = Shader.PropertyToID("_FlashAmount");
    private A1PlayerHealth owner;
    private A1PlayerController controller;
    private Image healthImage, meterImage, mirrorImage;
    private Material damageMaterial;
    private float flashRemaining, flashDuration;
    private CanvasGroup visibility;
    private TMP_Text meterLabel;
    // Ícone de câmera (mesma arte oficial do Ato 2): aparece quando há câmeras ligadas na cena
    // e pisca aceso enquanto alguma delas vê o jogador.
    private Image cameraImage;
    private Sprite cameraOn, cameraOff;
    private bool ownsCameraSprites;
    private string MirrorSpriteName => controller == null ? "Mirror"
        : controller.CharacterRole == A1PlayerCharacterRole.Ethan ? "MirrorEthan" : "MirrorElisa";

    public static OfficialPlayerHud Create(A1PlayerHealth owner)
    {
        var go = new GameObject("HealthHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.layer = 5;
        go.transform.SetParent(owner.transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var hud = go.AddComponent<OfficialPlayerHud>();
        hud.owner = owner;
        hud.controller = owner.GetComponent<A1PlayerController>();
        hud.visibility = go.AddComponent<CanvasGroup>();
        hud.visibility.blocksRaycasts = false;
        hud.visibility.interactable = false;
        var meters = new GameObject("ConjuntoVidaMedidor", typeof(RectTransform));
        meters.layer = 5;
        meters.transform.SetParent(go.transform, false);
        var metersRect = meters.GetComponent<RectTransform>();
        metersRect.anchorMin = metersRect.anchorMax = metersRect.pivot = new Vector2(0, 1);
        metersRect.anchoredPosition = new Vector2(30, -26);
        metersRect.sizeDelta = new Vector2(844, 104);
        metersRect.localScale = Vector3.one * .78f;
        // Draw life first: its left tip tucks under the circular frame, as one connected HUD.
        hud.healthImage = hud.Art("BarraDeVida", "Health100", new Vector2(124, -34), new Vector2(720, 44.4f), meters.transform);
        hud.meterImage = hud.Art("MedidorCircular", "Fury0", Vector2.zero, new Vector2(148, 104), meters.transform);
        hud.mirrorImage = hud.Art("EspelhoDoPersonagem", hud.MirrorSpriteName, new Vector2(-64, -24), new Vector2(112, 160));
        hud.mirrorImage.rectTransform.anchorMin = hud.mirrorImage.rectTransform.anchorMax = hud.mirrorImage.rectTransform.pivot = Vector2.one;
        var label = new GameObject("EstadoDoMedidor", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(go.transform, false);
        hud.meterLabel = label.GetComponent<TMP_Text>();
        var labelRect = hud.meterLabel.rectTransform;
        labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0, 1);
        labelRect.anchoredPosition = new Vector2(158, -96);
        labelRect.sizeDelta = new Vector2(500, 32);
        hud.meterLabel.font = A1ProjectFonts.Body;
        hud.meterLabel.fontSize = 18;
        hud.meterLabel.characterSpacing = 1.2f;
        hud.meterLabel.color = GamePalette.Ivory;
        hud.meterLabel.raycastTarget = false;
        // Mesmo estilo nos três atos (fonte de título com contorno), em vez da fonte simples.
        BTMHudStatus.Style(hud.meterLabel);
        var labelShadow = label.AddComponent<Shadow>();
        labelShadow.effectColor = new Color(0, 0, 0, .9f);
        labelShadow.effectDistance = new Vector2(1, -1);
        hud.BuildCameraIcon(go.transform);
        var shader = Resources.Load<Shader>("OfficialHUD/DamageFlash");
        if (shader != null)
        {
            hud.damageMaterial = new Material(shader)
            {
                name = "HUD Damage Flash",
                hideFlags = HideFlags.DontSave
            };
            hud.healthImage.material = hud.damageMaterial;
        }
        else
            Debug.LogError("Official HUD damage shader is missing.", hud);
        return hud;
    }

    public void SetHealth(float ratio)
    {
        // Only a dead character uses the empty sprite; intermediate health uses the nearest supplied step.
        int level = ratio <= 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(ratio * 4), 1, 4) * 25;
        healthImage.sprite = LoadSprite("Health" + level);
    }

    public void FlashDamage(float duration)
    {
        // The opaque red silhouette masks the sprite change in this same frame.
        flashDuration = Mathf.Max(.01f, duration);
        flashRemaining = flashDuration;
        if (damageMaterial != null)
            damageMaterial.SetFloat(FlashAmount, 1f);
    }

    private void LateUpdate()
    {
        if (owner == null)
            return;
        mirrorImage.sprite = LoadSprite(MirrorSpriteName);
        bool stealth = controller != null && !controller.CanFight;
        visibility.alpha = A1PlayerController.IsGameplayBlocked ? 0 : 1;
        float amount;
        FuryMeter fury = null;
        if (stealth)
        {
            var meter = owner.GetComponent<EthanStealthMeter>();
            amount = meter != null ? meter.Exposure : 0;
        }
        else
        {
            fury = owner.GetComponent<FuryMeter>();
            amount = fury != null ? fury.Charge : 0;
        }

        // Reserve the full sprite for actual full charge / detection.
        int level = amount >= 1 ? 100 : Mathf.Clamp(Mathf.FloorToInt(amount * 4), 0, 3) * 25;
        meterImage.sprite = LoadSprite((stealth ? "Stealth" : "Fury") + level);
        string status = stealth
            ? BTMHudStatus.Stealth(amount)
            : BTMHudStatus.Fury(amount, fury != null && fury.IsReady, fury != null && fury.IsEmpowered, fury != null ? fury.ActivateKey.ToString() : "R");
        if (meterLabel.text != status) meterLabel.text = status;
        UpdateCameraIcon(stealth);
        meterLabel.color = stealth ? BTMHudStatus.StealthColor(amount)
            : BTMHudStatus.FuryColor(fury != null && fury.IsReady, fury != null && fury.IsEmpowered);
        if (flashRemaining <= 0 || damageMaterial == null)
            return;
        flashRemaining = Mathf.Max(0, flashRemaining - Time.unscaledDeltaTime);
        float elapsed = 1 - flashRemaining / flashDuration;
        // Hold the red peak briefly, then reveal the new health sprite smoothly.
        damageMaterial.SetFloat(FlashAmount, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.2f, 1, elapsed)));
    }

    private void BuildCameraIcon(Transform parent)
    {
        var on = Resources.Load<Texture2D>("OfficialHUD/CameraOn");
        var off = Resources.Load<Texture2D>("OfficialHUD/CameraOff");
        if (on == null || off == null)
        {
            // A arte da câmera do time fica em HUD/ (a mesma do Ato 3), já importada como sprite.
            Sprite onSprite = Resources.Load<Sprite>("HUD/Camera_Ligada");
            Sprite offSprite = Resources.Load<Sprite>("HUD/Camera_Desligada");
            if (onSprite == null || offSprite == null)
                return;
            CreateCameraImage(parent, onSprite, offSprite, false);
            return;
        }
        // Mesmo recorte (sem as margens transparentes) para os dois estados: a luz não desloca a carcaça.
        Rect shared = new Rect(0, 0, on.width, on.height);
        if (on.isReadable && off.isReadable && on.width == off.width && on.height == off.height)
        {
            Rect a = VisibleRect(on), b = VisibleRect(off);
            shared = Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
                Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        }
        CreateCameraImage(parent,
            Sprite.Create(on, shared, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect),
            Sprite.Create(off, shared, new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect),
            true);
    }

    private void CreateCameraImage(Transform parent, Sprite on, Sprite off, bool owned)
    {
        cameraOn = on;
        cameraOff = off;
        ownsCameraSprites = owned;
        var go = new GameObject("AvisoCamera", typeof(RectTransform), typeof(Image));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        cameraImage = go.GetComponent<Image>();
        cameraImage.sprite = cameraOff;
        cameraImage.preserveAspect = true;
        cameraImage.raycastTarget = false;
        var rect = cameraImage.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        // Logo abaixo do medidor circular, à esquerda do texto de estado.
        rect.anchoredPosition = new Vector2(30, -112);
        rect.sizeDelta = new Vector2(118, 82);
        cameraImage.enabled = false;
    }

    private static Rect VisibleRect(Texture2D texture)
    {
        var pixels = texture.GetPixels32();
        int minX = texture.width, minY = texture.height, maxX = 0, maxY = 0;
        for (int y = 0; y < texture.height; y++)
            for (int x = 0; x < texture.width; x++)
                if (pixels[y * texture.width + x].a > 0)
                {
                    minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y);
                }
        return maxX < minX ? new Rect(0, 0, texture.width, texture.height) : new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    private void UpdateCameraIcon(bool stealth)
    {
        if (cameraImage == null)
            return;
        bool show = stealth && A1SecurityCamera.AnyActive;
        if (cameraImage.enabled != show)
            cameraImage.enabled = show;
        if (!show)
            return;
        bool blinkOn = Mathf.Repeat(Time.unscaledTime, .6f) < .3f;
        cameraImage.sprite = A1SecurityCamera.AnySeesPlayer && blinkOn ? cameraOn : cameraOff;
    }

    private void OnDisable()
    {
        flashRemaining = 0;
        if (damageMaterial != null)
            damageMaterial.SetFloat(FlashAmount, 0);
    }

    private void OnDestroy()
    {
        if (damageMaterial != null)
            Destroy(damageMaterial);
        if (ownsCameraSprites && cameraOn != null) Destroy(cameraOn);
        if (ownsCameraSprites && cameraOff != null) Destroy(cameraOff);
    }

    private Image Art(string name, string spriteName, Vector2 position, Vector2 size, Transform parent = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = 5;
        go.transform.SetParent(parent != null ? parent : transform, false);
        var image = go.GetComponent<Image>();
        image.sprite = LoadSprite(spriteName);
        image.preserveAspect = true;
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return image;
    }

    internal static Sprite LoadSprite(string name)
    {
        if (Sprites.TryGetValue(name, out var sprite) && sprite != null)
            return sprite;
        if (catalog == null)
            catalog = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("OfficialHUD/Bounds").text);
        var bounds = Array.Find(catalog.sprites, item => item.name == name);
        var texture = Resources.Load<Texture2D>("OfficialHUD/" + name);
        if (texture == null || bounds == null)
        {
            Debug.LogError("Missing official HUD artwork: " + name);
            return null;
        }

        // Original PNGs stay intact. Exclude their transparent margins to align every state.
        sprite = Sprite.Create(texture, new Rect(bounds.x, bounds.y, bounds.width, bounds.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        sprite.name = name;
        Sprites[name] = sprite;
        return sprite;
    }
}
