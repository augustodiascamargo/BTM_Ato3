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
        // Tela comum aos três atos (moldura do inventário, botões Tentar novamente / Menu inicial).
        // Descoberto na furtividade, a fase recomeça sozinha: a tela só avisa.
        string title = phaseRestarting ? "Descoberto" : "Fim de jogo";
        BTMDefeatScreen.Show(title, reason, null, phaseRestarting);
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
