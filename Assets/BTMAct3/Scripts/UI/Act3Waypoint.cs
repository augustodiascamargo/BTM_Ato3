using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Marcador de objetivo na tela: losango + nome + distância em cima do alvo.
/// Se o alvo está fora da tela (ou atrás da câmera), o marcador gruda na borda apontando para ele.
/// No mundo, uma luz pulsante marca o lugar (ex.: a porta dos fundos).
/// </summary>
// Depois da câmera, da colisão (50) e do tremor (Act3Juice, 1000): projeta com a câmera final do quadro.
[DefaultExecutionOrder(1100)]
public sealed class Act3Waypoint : MonoBehaviour
{
    static Act3Waypoint instance;

    RectTransform root;
    RectTransform diamond;
    TMP_Text label;
    CanvasGroup group;
    Light beacon;
    Transform target;
    GameObject player;
    Vector3 point;
    bool hasTarget;
    string title;

    const float nearHide = 2.5f;
    static readonly Color MarkColor = new Color(0.55f, 0.85f, 1f);

    static Act3Waypoint Get()
    {
        if (instance == null)
            instance = new GameObject("Act3_Waypoint").AddComponent<Act3Waypoint>();
        return instance;
    }

    /// <summary>Segue um objeto (ex.: trabalhador que anda).</summary>
    public static void Show(Transform follow, string name, bool lightUp = false)
    {
        Act3Waypoint w = Get();
        w.target = follow;
        w.point = follow != null ? follow.position : Vector3.zero;
        w.title = name;
        w.hasTarget = follow != null;
        w.beacon.enabled = lightUp && follow != null;
    }

    /// <summary>Marca um ponto fixo (ex.: saída).</summary>
    public static void Show(Vector3 position, string name, bool lightUp = true)
    {
        Act3Waypoint w = Get();
        w.target = null;
        w.point = position;
        w.title = name;
        w.hasTarget = true;
        w.beacon.enabled = lightUp;
    }

    public static void Hide()
    {
        if (instance == null) return;
        instance.hasTarget = false;
        instance.beacon.enabled = false;
    }

    void Awake()
    {
        instance = this;
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject r = new GameObject("Marcador", typeof(RectTransform), typeof(CanvasGroup));
        r.transform.SetParent(transform, false);
        root = (RectTransform)r.transform;
        root.anchorMin = root.anchorMax = Vector2.zero;
        root.sizeDelta = new Vector2(260f, 90f);
        group = r.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.alpha = 0f;

        GameObject d = new GameObject("Losango", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        d.transform.SetParent(root, false);
        diamond = (RectTransform)d.transform;
        diamond.sizeDelta = new Vector2(22f, 22f);
        diamond.anchoredPosition = new Vector2(0f, -14f);
        diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image img = d.GetComponent<Image>();
        img.color = MarkColor;
        img.raycastTarget = false;

        GameObject t = new GameObject("Texto", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        t.transform.SetParent(root, false);
        label = t.GetComponent<TMP_Text>();
        label.font = Act3Fonts.Body;
        label.fontSize = 22f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = MarkColor;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform lr = (RectTransform)t.transform;
        lr.sizeDelta = new Vector2(260f, 50f);
        lr.anchoredPosition = new Vector2(0f, 22f);

        GameObject l = new GameObject("Luz_Objetivo");
        beacon = l.AddComponent<Light>();
        beacon.type = LightType.Point;
        beacon.color = new Color(0.45f, 0.8f, 1f);
        beacon.range = 9f;
        beacon.shadows = LightShadows.None;
        beacon.enabled = false;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        if (beacon != null) Destroy(beacon.gameObject);
    }

    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (target != null) point = target.position;
        float dist = 0f;
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player"); // procura uma vez e guarda
        if (player != null)
        {
            Vector3 d = point - player.transform.position; d.y = 0f;
            dist = d.magnitude;
        }
        // Já ao lado do alvo, quem avisa é o selo de interação (Act3InteractMarker).
        bool visible = hasTarget && cam != null && !Act3Cards.IsPlaying && (player == null || dist > nearHide);
        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        if (beacon.enabled)
        {
            beacon.transform.position = point + Vector3.up * 1.6f;
            beacon.intensity = 6f + 3f * Mathf.Sin(Time.time * 4f);
        }
        if (!visible)
            return;

        Vector3 aim = point + Vector3.up * 2.2f;
        Vector3 sp = cam.WorldToScreenPoint(aim);
        bool behind = sp.z < 0f;
        if (behind) { sp.x = Screen.width - sp.x; sp.y = 0f; }

        float scale = root.lossyScale.x > 0f ? root.lossyScale.x : 1f;
        float marginX = 170f * scale, marginY = 70f * scale;
        bool off = behind || sp.x < marginX || sp.x > Screen.width - marginX || sp.y < marginY || sp.y > Screen.height - marginY;
        sp.x = Mathf.Clamp(sp.x, marginX, Screen.width - marginX);
        sp.y = Mathf.Clamp(sp.y, marginY, Screen.height - marginY);
        root.position = new Vector3(sp.x, sp.y, 0f);

        // Fora da tela: setas indicam para que lado virar a câmera.
        bool left = sp.x < Screen.width * 0.5f;
        string arrow = off && left ? "<< " : "";
        string arrowR = off && !left ? " >>" : "";
        label.text = arrow + title + "  " + Mathf.RoundToInt(dist) + " m" + arrowR;
        float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f);
        diamond.localScale = Vector3.one * pulse;
    }
}
