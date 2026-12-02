using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>Vida do inimigo, barra de vida sobre a cabeça e remoção ao ser derrotado.</summary>
public class EnemyHealth : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxHealth = 100f;
    [SerializeField, Min(0f)] private float deathDespawnDelay = 0.75f;

    private float currentHealth;
    private Image healthFill;
    private Image healthTrail;
    private Canvas healthCanvas;
    private float displayedRatio = 1f;
    private float trailRatio = 1f;
    private bool isDead;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDead => isDead;

    private void Awake()
    {
        currentHealth = maxHealth;
        BuildHealthBar();
        RefreshHealthBar();
    }

    private void Update()
    {
        if (isDead)
            return;

        float target = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        displayedRatio = Mathf.MoveTowards(displayedRatio, target, 1.05f * Time.deltaTime);
        trailRatio = Mathf.MoveTowards(trailRatio, target, 0.3f * Time.deltaTime);

        if (healthFill != null)
            SetVisibleFill(healthFill, displayedRatio);
        if (healthTrail != null)
            SetVisibleFill(healthTrail, trailRatio);
    }

    private void LateUpdate()
    {
        if (healthCanvas == null || isDead)
            return;

        float topY = GetHeadHeight();
        healthCanvas.transform.position = new Vector3(transform.position.x, topY + 0.38f, transform.position.z);

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
            healthCanvas.transform.rotation = mainCamera.transform.rotation;
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        RefreshHealthBar();

        if (currentHealth <= 0f)
            Die();
    }

    public void SetMaxHealth(float value)
    {
        maxHealth = Mathf.Max(1f, value);
        currentHealth = maxHealth;
        displayedRatio = 1f;
        trailRatio = 1f;
        RefreshHealthBar();
    }

    public void RemoveDuplicateHealthBars()
    {
        Canvas[] canvases = GetComponentsInChildren<Canvas>(true);
        foreach (Canvas canvas in canvases)
        {
            if (canvas != healthCanvas && canvas.gameObject.name == "BarraDeVidaInimigo")
                Destroy(canvas.gameObject);
        }
    }

    private void BuildHealthBar()
    {
        GameObject canvasObject = new GameObject("BarraDeVidaInimigo", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        healthCanvas = canvasObject.GetComponent<Canvas>();
        healthCanvas.renderMode = RenderMode.WorldSpace;
        healthCanvas.worldCamera = Camera.main;
        healthCanvas.sortingOrder = 5;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(230f, 30f);
        canvasRect.localScale = Vector3.one * 0.01f;

        Image background = CreateImage("FundoBarra", canvasObject.transform, new Color(0.025f, 0.03f, 0.035f, 0.88f));
        Stretch(background.rectTransform);

        healthTrail = CreateImage("RastroVida", canvasObject.transform, new Color(0.32f, 0.08f, 0.07f, 1f));
        ConfigureFill(healthTrail.rectTransform, healthTrail);

        healthFill = CreateImage("Vida", canvasObject.transform, new Color(0.82f, 0.16f, 0.12f, 1f));
        ConfigureFill(healthFill.rectTransform, healthFill);

        Image topLine = CreateImage("DestaqueBarra", canvasObject.transform, new Color(0.96f, 0.42f, 0.24f, 1f));
        RectTransform lineRect = topLine.rectTransform;
        lineRect.anchorMin = new Vector2(0f, 1f);
        lineRect.anchorMax = new Vector2(1f, 1f);
        lineRect.pivot = new Vector2(0.5f, 1f);
        lineRect.anchoredPosition = Vector2.zero;
        lineRect.sizeDelta = new Vector2(0f, 3f);
    }

    private void RefreshHealthBar()
    {
        if (healthFill == null)
            return;

        float ratio = maxHealth > 0f ? currentHealth / maxHealth : 0f;
        healthFill.color = ratio > 0.5f
            ? new Color(0.82f, 0.16f, 0.12f, 1f)
            : new Color(0.98f, 0.34f, 0.12f, 1f);
    }

    private float GetHeadHeight()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        Transform alertVisual = transform.Find("Alerta de visão");
        bool foundRenderer = false;
        float highestPoint = float.NegativeInfinity;

        foreach (Renderer modelRenderer in renderers)
        {
            if (modelRenderer.transform == transform || !modelRenderer.enabled)
                continue;
            if (alertVisual != null && (modelRenderer.transform == alertVisual
                || modelRenderer.transform.IsChildOf(alertVisual)))
                continue;

            highestPoint = foundRenderer
                ? Mathf.Max(highestPoint, modelRenderer.bounds.max.y)
                : modelRenderer.bounds.max.y;
            foundRenderer = true;
        }

        if (foundRenderer)
            return highestPoint;

        Collider bodyCollider = GetComponent<Collider>();
        return bodyCollider != null ? bodyCollider.bounds.max.y : transform.position.y + 2f;
    }

    private void Die()
    {
        isDead = true;

        EnemyKeyCarrier keyCarrier = GetComponent<EnemyKeyCarrier>();
        if (keyCarrier != null)
            keyCarrier.DropKey();

        EnemyAI enemyAI = GetComponent<EnemyAI>();
        if (enemyAI != null)
            enemyAI.enabled = false;

        EnemyVision enemyVision = GetComponent<EnemyVision>();
        if (enemyVision != null)
            enemyVision.enabled = false;

        EnemyHearing enemyHearing = GetComponent<EnemyHearing>();
        if (enemyHearing != null)
            enemyHearing.enabled = false;

        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null)
            agent.enabled = false;

        Collider[] colliders = GetComponents<Collider>();
        foreach (Collider enemyCollider in colliders)
            enemyCollider.enabled = false;

        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null)
            animator.enabled = false;

        Destroy(gameObject, deathDespawnDelay);
    }

    private static void ConfigureFill(RectTransform rect, Image image)
    {
        image.type = Image.Type.Simple;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0f, 0.5f);
        rect.offsetMin = new Vector2(4f, 4f);
        rect.offsetMax = new Vector2(-4f, -4f);
    }

    private static void SetVisibleFill(Image fill, float amount)
    {
        RectTransform fillRect = fill.rectTransform;
        Vector3 scale = fillRect.localScale;
        scale.x = Mathf.Clamp01(amount);
        fillRect.localScale = scale;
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

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
