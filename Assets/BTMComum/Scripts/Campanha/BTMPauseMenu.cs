using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BTMPauseMenu : MonoBehaviour
{
    static readonly string[] Scenes =
    {
        "A1_Museu_Turno", "A1_Museu_Infiltracao", "A1_Fabrica_Turno", "A1_Museu_Desfecho",
        "Primeira Parte", "Segunda Parte", "Act3_Fabrica_Metalurgia"
    };

    public static bool IsOpen => instance != null && instance.open;
    static BTMPauseMenu instance;

    Canvas canvas;
    Button continueButton;
    bool open;
    float previousTimeScale = 1f;
    bool previousCursorVisible;
    CursorLockMode previousCursorLock;
    bool runningLastFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        bool gameplay = System.Array.IndexOf(Scenes, scene.name) >= 0;
        if (instance == null)
        {
            if (!gameplay) return;
            var go = new GameObject("Menu_Pausa");
            DontDestroyOnLoad(go);
            go.AddComponent<BTMPauseMenu>();
        }
        instance.inGameplayScene = gameplay;
        instance.ForceClose();
    }

    bool inGameplayScene = true;

    void Awake() => instance = this;

    void ForceClose()
    {
        open = false;
        runningLastFrame = false;
        AudioListener.pause = false;
        if (canvas != null) canvas.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance != this) return;
        if (open) Time.timeScale = previousTimeScale;
        instance = null;
        if (canvas != null) Destroy(canvas.gameObject);
    }

    void Update()
    {
        if (!inGameplayScene) return;
        bool escape = UnityEngine.InputSystem.Keyboard.current != null
            ? UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame
            : Input.GetKeyDown(KeyCode.Escape);
        if (open)
        {
            if (escape) SetOpen(false);
            else if (canvas != null && (!canvas.enabled || !canvas.gameObject.activeInHierarchy))
            {
                canvas.gameObject.SetActive(true);
                Show();
            }
        }
        else if (escape && runningLastFrame && CanOpen())
        {
            SetOpen(true);
        }
        else if (escape && !open)
        {
            string reason = BlockReason();
            if (reason != null) Debug.Log("[Pausa] Esc ignorado: " + reason);
        }
    }

    static string BlockReason()
    {
        if (Time.timeScale <= 0f) return "o jogo já está parado (timeScale 0) por outra tela";
        if (Act3Cards.IsPlaying) return "cartela do Ato 3";
        if (BTMLoadingScreen.IsLoading) return "tela de carregamento";
        if (Act3CombatIntro.IsPlaying) return "apresentação de combate";
        if (GameObject.Find("TelaGameOver") != null || GameObject.Find("Tela_Derrota") != null) return "tela de derrota aberta";
        if (MuseumDialogueUI.IsOpen) return "diálogo do Ato 1 aberto";
        if (PlayerInventory.IsOpen || Act2Inventory.IsOpen) return "inventário aberto";
        if (A1PickupToastUI.IsOpen || (PickupToastUI.IsOpen && !PickupToastUI.IsLiveConversation)) return "cartão de leitura aberto";
        if (MuseumExhibitUI.IsOpen) return "placa de peça do museu aberta";
        if ((A1JournalUI.Instance != null && A1JournalUI.Instance.IsReading) || (JournalUI.Instance != null && JournalUI.Instance.IsReading))
            return "diário aberto";
        return null;
    }

    void LateUpdate() => runningLastFrame = !open && Time.timeScale > 0f && CanOpen();

    static bool CanOpen()
    {
        if (BTMLoadingScreen.IsLoading || Act3CombatIntro.IsPlaying || Act3Cards.IsPlaying) return false;
        if (GameObject.Find("TelaGameOver") != null || GameObject.Find("Tela_Derrota") != null) return false;
        return Time.timeScale > 0f;
    }

    void SetOpen(bool value)
    {
        if (open == value) return;
        if (value)
        {
            Build();
            BTMPaperUI.EnsureEventSystem();
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            previousCursorVisible = Cursor.visible;
            previousCursorLock = Cursor.lockState;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Time.timeScale = previousTimeScale;
            AudioListener.pause = false;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
        }
        open = value;
        canvas.gameObject.SetActive(value);
        if (value)
        {
            Show();
            BTMPaperUI.Select(continueButton);
            Debug.Log("[Pausa] Menu aberto em " + SceneManager.GetActiveScene().name + " (canvas ativo: " + canvas.isActiveAndEnabled + ", ordem " + canvas.sortingOrder + ")");
        }
    }

    void Show()
    {
        canvas.enabled = true;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5500;
        canvas.transform.localScale = Vector3.one;
        foreach (var group in canvas.GetComponentsInChildren<CanvasGroup>(true))
        {
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }
        foreach (var child in canvas.GetComponentsInChildren<Canvas>(true)) child.enabled = true;
        foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true)) graphic.enabled = true;
    }

    void Build()
    {
        if (canvas != null) return;
        canvas = BTMPaperUI.CreateCanvas("Tela_Pausa", 5500);
        canvas.transform.SetParent(transform, false);
        BTMPaperUI.Backdrop(canvas.transform);
        var sheet = BTMPaperUI.Sheet(canvas.transform);
        BTMPaperUI.Title(sheet, "Pausa");
        BTMPaperUI.Rule(sheet, 155f, .62f);
        BTMPaperUI.Heading(sheet, "BEYOND THE MIRROR", 181f).alignment = TMPro.TextAlignmentOptions.Center;
        continueButton = BTMPaperUI.Button(sheet, "Continuar", 250f, () => SetOpen(false));
        BTMPaperUI.Button(sheet, "Recomeçar a fase", 330f, Restart);
        BTMPaperUI.Button(sheet, "Menu inicial", 410f, () => Leave("MenuInicial"));
        BTMPaperUI.Button(sheet, "Sair do jogo", 490f, Quit);
        BTMPaperUI.Rule(sheet, 655f, .45f);
        var hint = BTMPaperUI.Text("Atalho", sheet, "ESC  ·  CONTINUAR", 19f, GamePalette.Muted, 688f, 44f);
        hint.alignment = TMPro.TextAlignmentOptions.Center;
    }

    void Restart() => Leave(SceneManager.GetActiveScene().path);

    void Leave(string scene)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        open = false;
        SceneManager.LoadScene(scene);
    }

    static void Quit()
    {
        AudioListener.pause = false;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
