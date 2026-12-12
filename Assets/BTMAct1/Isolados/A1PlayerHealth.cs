using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class A1PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1f)]
    private float maxHealth = 5f;
    [SerializeField, Min(0f)]
    private float hitFlashDuration = 0.22f;
    private float currentHealth;
    private bool gameOverShown;
    private bool phaseRestarting;
    private FuryMeter furyMeter;
    private GameObject healthHud;
    public OfficialPlayerHud Hud { get; private set; }
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDead => currentHealth <= 0f;

    private void Awake()
    {
        currentHealth = maxHealth;
        BuildHUD();
        if (GetComponent<PlayerInventory>() == null)
            gameObject.AddComponent<PlayerInventory>();
        furyMeter = GetComponent<FuryMeter>();
        if (furyMeter == null)
            furyMeter = gameObject.AddComponent<FuryMeter>();
        RefreshHUD();
    }

    private void Start() => ApplyCharacterRole();

    public void ApplyCharacterRole()
    {
        if (!Application.isPlaying)
            return;
        var controller = GetComponent<A1PlayerController>();
        bool stealthOnly = controller != null && !controller.CanFight;
        if (healthHud != null)
            healthHud.SetActive(true);
        if (furyMeter != null)
            furyMeter.enabled = !stealthOnly;
        var stealth = GetComponent<EthanStealthMeter>();
        if (stealthOnly && stealth == null)
            stealth = gameObject.AddComponent<EthanStealthMeter>();
        if (stealth != null)
            stealth.enabled = stealthOnly;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;
        var controller = GetComponent<A1PlayerController>();
        if (controller != null && controller.IsDodgeInvulnerable)
            return;
        if (controller != null && !controller.CanFight)
        {
            HandleSecurityDetection();
            return;
        }

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (furyMeter != null)
            furyMeter.NotifyDamage();
        Hud?.FlashDamage(hitFlashDuration);
        RefreshHUD();
        if (IsDead)
        {
            A1PlayerController playerController = GetComponent<A1PlayerController>();
            if (playerController != null)
                playerController.enabled = false;
            StartCoroutine(ShowDefeatAfterAnimation());
        }
        else
            CombatAnimationDriver.Ensure(gameObject).PlayDamage();
    }

    private IEnumerator ShowDefeatAfterAnimation()
    {
        var interaction = GetComponent<A1PlayerInteraction>();
        if (interaction != null)
            interaction.enabled = false;
        var pickup = GetComponent<A1PlayerPickup>();
        if (pickup != null)
            pickup.enabled = false;
        var inventory = GetComponent<PlayerInventory>();
        if (inventory != null)
            inventory.enabled = false;
        float duration = CombatAnimationDriver.Ensure(gameObject).PlayDeath();
        // Pausing or drawing the opaque game-over screen here would hide the fall.
        yield return new WaitForSeconds(duration + 0.25f);
        ShowGameOver("Você foi derrotado");
    }

    /// <summary>Elisa pode resistir à detecção; Ethan falha e reinicia a fase.</summary>
    public void HandleSecurityDetection(float damage = 1f)
    {
        if (IsDead || phaseRestarting)
            return;
        A1PlayerController playerController = GetComponent<A1PlayerController>();
        if (playerController != null && playerController.CharacterRole == A1PlayerCharacterRole.Ethan)
        {
            phaseRestarting = true;
            // Registro no Console (com a pilha de chamadas): mostra quem descobriu o Ethan (câmera, guarda ou vigia).
            Debug.Log("[Ato 1] Ethan foi descoberto: a infiltração vai reiniciar.", this);
            currentHealth = 0f;
            Hud?.FlashDamage(hitFlashDuration);
            RefreshHUD();
            GetComponent<EthanStealthMeter>()?.MarkCaught();
            playerController.enabled = false;
            var interaction = GetComponent<A1PlayerInteraction>();
            if (interaction != null)
                interaction.enabled = false;
            var pickup = GetComponent<A1PlayerPickup>();
            if (pickup != null)
                pickup.enabled = false;
            var inventory = GetComponent<PlayerInventory>();
            if (inventory != null)
                inventory.enabled = false;
            Time.timeScale = 0f;
            StartCoroutine(ShowCaughtThenRestart());
            return;
        }

        TakeDamage(damage);
    }

    private IEnumerator ShowCaughtThenRestart()
    {
        // Show the immediate 100 -> 0 change and red flash before the opaque defeat screen.
        yield return new WaitForSecondsRealtime(Mathf.Max(.4f, hitFlashDuration));
        ShowGameOver("Você foi descoberto");
        yield return RestartStealthPhase();
    }

    private IEnumerator RestartStealthPhase()
    {
        yield return new WaitForSecondsRealtime(2.5f);
        Time.timeScale = 1f;
        A1SecurityCamera.ResetForNewRun();
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
            SceneManager.LoadScene(activeScene.buildIndex);
        else
            SceneManager.LoadScene(activeScene.name);
    }

    public void TriggerSecurityGameOver()
    {
        var controller = GetComponent<A1PlayerController>();
        if (controller != null && !controller.CanFight)
        {
            HandleSecurityDetection();
            return;
        }

        if (IsDead || gameOverShown)
            return;
        currentHealth = 0f;
        RefreshHUD();
        A1PlayerController playerController = GetComponent<A1PlayerController>();
        if (playerController != null)
            playerController.enabled = false;
        ShowGameOver("As câmeras flagraram você");
    }

    private void BuildHUD()
    {
        Hud = OfficialPlayerHud.Create(this);
        healthHud = Hud.gameObject;
    }

    private void RefreshHUD()
    {
        Hud?.SetHealth(maxHealth > 0f ? currentHealth / maxHealth : 0f);
    }

    private void ShowGameOver(string reason)
    {
        if (gameOverShown)
            return;
        gameOverShown = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GameObject overlayObject = new GameObject("TelaGameOver", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas overlayCanvas = overlayObject.GetComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 1000;
        CanvasScaler scaler = overlayObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Image backdrop = CreateImage("FundoGameOver", overlayObject.transform, GamePalette.Ink);
        RectTransform backdropRect = backdrop.rectTransform;
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;
        backdrop.raycastTarget = true;
        GameObject card = new GameObject("CartaoGameOver", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(overlayObject.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(720f, 330f);
        card.GetComponent<Image>().color = GamePalette.MirrorGreen;
        Image accent = CreateImage("FileteGameOver", card.transform, GamePalette.Copper);
        SetRect(accent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(7f, 0f));
        TMP_Text title = CreateText("TituloGameOver", card.transform, "FIM DE JOGO", 44f, FontStyles.Bold, GamePalette.Warning);
        SetRect(
            title.rectTransform,
            new Vector2(0.5f, 0.68f),
            new Vector2(0.5f, 0.68f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(620f, 70f));
        title.alignment = TextAlignmentOptions.Center;
        title.characterSpacing = 3f;
        TMP_Text message = CreateText("MensagemGameOver", card.transform, reason, 30f, FontStyles.Normal, GamePalette.Ivory);
        SetRect(
            message.rectTransform,
            new Vector2(0.5f, 0.45f),
            new Vector2(0.5f, 0.45f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(640f, 54f));
        message.alignment = TextAlignmentOptions.Center;
        TMP_Text hint = CreateText(
            "DicaGameOver",
            card.transform,
            phaseRestarting ? "Tentando novamente…" : A1Sequence.Active != null ? "R — Tentar novamente" : "Reinicie a cena para tentar novamente",
            20f,
            FontStyles.Bold,
            GamePalette.Muted);
        SetRect(
            hint.rectTransform,
            new Vector2(0.5f, 0.2f),
            new Vector2(0.5f, 0.2f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(640f, 36f));
        hint.alignment = TextAlignmentOptions.Center;
        Canvas[] existingCanvases = FindObjectsOfType<Canvas>(true);
        foreach (Canvas existingCanvas in existingCanvases)
        {
            if (existingCanvas != overlayCanvas)
                existingCanvas.enabled = false;
        }
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        child.transform.SetParent(parent, false);
        Image image = child.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text CreateText(string name, Transform parent, string value, float size, FontStyles style, Color color)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        child.transform.SetParent(parent, false);
        TextMeshProUGUI text = child.GetComponent<TextMeshProUGUI>();
        text.font = name == "TituloGameOver" ? A1ProjectFonts.Title : name == "TituloVida" || name == "ValorVida" || name == "LegendaVida" ? A1ProjectFonts.DisplayBold : A1ProjectFonts.Display;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        text.enableWordWrapping = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
