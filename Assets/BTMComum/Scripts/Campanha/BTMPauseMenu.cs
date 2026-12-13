using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu de pausa dos três atos (Esc). Mesma moldura do inventário do Ato 1: Continuar, Recomeçar a fase,
/// Menu inicial e Sair do jogo. Ele se instala sozinho nas cenas jogáveis e só abre quando o jogo está
/// rodando (não abre por cima de diálogo, inventário, tela de derrota, apresentação de combate ou carregamento).
/// Fica em DontDestroyOnLoad: o Ato 1 apaga, ao montar o museu, os objetos-raiz que ele não conhece.
/// </summary>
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
    // O jogo precisa estar rodando no quadro anterior: o mesmo Esc que fecha o inventário não abre a pausa.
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

    /// <summary>Troca de cena com a pausa aberta: só esconde (quem trocou de cena já cuidou do tempo).</summary>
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
        // Lê o Esc pelos dois sistemas de entrada: se o projeto ficar só com o Input System novo, a pausa continua.
        bool escape = UnityEngine.InputSystem.Keyboard.current != null
            ? UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame
            : Input.GetKeyDown(KeyCode.Escape);
        if (open)
        {
            if (escape) SetOpen(false);
        }
        else if (escape && runningLastFrame && CanOpen())
        {
            SetOpen(true);
        }
        else if (escape && !open)
        {
            // Diagnóstico: diz no Console o que impediu a pausa (ajuda a achar painéis que ficam "abertos").
            string reason = BlockReason();
            if (reason != null) Debug.Log("[Pausa] Esc ignorado: " + reason);
        }
    }

    static string BlockReason()
    {
        if (Time.timeScale <= 0f) return "o jogo já está parado (timeScale 0) por outra tela";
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
        if (BTMLoadingScreen.IsLoading || Act3CombatIntro.IsPlaying) return false;
        if (GameObject.Find("TelaGameOver") != null || GameObject.Find("Tela_Derrota") != null) return false;
        if (MuseumDialogueUI.IsOpen || PlayerInventory.IsOpen || A1PickupToastUI.IsOpen || MuseumExhibitUI.IsOpen) return false;
        // Conversa "ao vivo" do Ato 2 (o jogo continua rodando) não impede a pausa.
        if ((PickupToastUI.IsOpen && !PickupToastUI.IsLiveConversation) || Act2Inventory.IsOpen) return false;
        if (A1JournalUI.Instance != null && A1JournalUI.Instance.IsReading) return false;
        if (JournalUI.Instance != null && JournalUI.Instance.IsReading) return false;
        return true;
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
        if (value) BTMPaperUI.Select(continueButton);
    }

    void Build()
    {
        if (canvas != null) return;
        canvas = BTMPaperUI.CreateCanvas("Tela_Pausa", 1500);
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
