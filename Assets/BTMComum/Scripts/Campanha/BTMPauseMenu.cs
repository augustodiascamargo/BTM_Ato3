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
    int blockedFrame = -10;
    bool inGameplayScene = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AfterFirstScene() => Prepare(SceneManager.GetActiveScene());

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Prepare(scene);
    }

    static void OnActiveSceneChanged(Scene previous, Scene next) => Prepare(next);

    static bool IsGameplay(string sceneName) => System.Array.IndexOf(Scenes, sceneName) >= 0;

    static void Prepare(Scene scene)
    {
        if (!scene.IsValid()) return;
        bool gameplay = IsGameplay(scene.name);
        if (instance == null)
        {
            if (!gameplay) return;
            var go = new GameObject("Menu_Pausa");
            DontDestroyOnLoad(go);
            go.AddComponent<BTMPauseMenu>();
            Debug.Log("[Pausa] Menu de pausa pronto em " + scene.name);
        }
        instance.inGameplayScene = gameplay;
        instance.ForceClose();
    }

    void Awake() => instance = this;

    void ForceClose()
    {
        open = false;
        blockedFrame = Time.frameCount;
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

    static bool EscapePressed()
    {
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) return true;
        try { return Input.GetKeyDown(KeyCode.Escape); }
        catch (System.InvalidOperationException) { return false; }
    }

    void Update()
    {
        if (!inGameplayScene && IsGameplay(SceneManager.GetActiveScene().name)) inGameplayScene = true;
        if (!inGameplayScene) return;
        if (!EscapePressed())
        {
            if (open && canvas != null && (!canvas.enabled || !canvas.gameObject.activeInHierarchy))
            {
                canvas.gameObject.SetActive(true);
                Show();
            }
            return;
        }
        if (open)
        {
            SetOpen(false);
            return;
        }
        string reason = BlockReason();
        if (reason == null && blockedFrame >= Time.frameCount - 1) reason = "outra tela acabou de ser fechada com o mesmo Esc";
        if (reason != null)
        {
            Debug.Log("[Pausa] Esc ignorado em " + SceneManager.GetActiveScene().name + ": " + reason);
            return;
        }
        SetOpen(true);
    }

    static string BlockReason()
    {
        if (BTMLoadingScreen.IsLoading) return "tela de carregamento";
        if (GameObject.Find(BTMDefeatScreen.ObjectName) != null || GameObject.Find("Tela_Derrota") != null) return "tela de derrota aberta";
        if (Time.timeScale > 0f) return null;
        if (Act3Cards.IsPlaying) return "o jogo está parado pela cartela do Ato 3";
        if (Act3CombatIntro.IsPlaying) return "o jogo está parado pela apresentação de combate";
        if (MuseumDialogueUI.IsOpen) return "o jogo está parado pelo diálogo do Ato 1";
        if (PlayerInventory.IsOpen || Act2Inventory.IsOpen) return "o jogo está parado pelo inventário";
        if (A1PickupToastUI.IsOpen || PickupToastUI.IsOpen) return "o jogo está parado pelo cartão de leitura";
        if (MuseumExhibitUI.IsOpen) return "o jogo está parado pela placa de peça do museu";
        if ((A1JournalUI.Instance != null && A1JournalUI.Instance.IsReading) || (JournalUI.Instance != null && JournalUI.Instance.IsReading))
            return "o jogo está parado pelo diário";
        return "o jogo está parado (timeScale 0) por outra tela";
    }

    void LateUpdate()
    {
        if (open)
        {
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
            if (Time.timeScale != 0f) Time.timeScale = 0f;
            return;
        }
        if (inGameplayScene && BlockReason() != null) blockedFrame = Time.frameCount;
    }

    void SetOpen(bool value)
    {
        if (open == value) return;
        if (value)
        {
            try
            {
                Build();
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                if (canvas != null) Destroy(canvas.gameObject);
                canvas = null;
                BuildPlain();
            }
            try { BTMPaperUI.EnsureEventSystem(); }
            catch (System.Exception error) { Debug.LogException(error); }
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
            Debug.Log("[Pausa] Menu aberto em " + SceneManager.GetActiveScene().name + " (canvas ativo: " + canvas.isActiveAndEnabled + ")");
        }
    }

    void BuildPlain()
    {
        var go = new GameObject("Tela_Pausa", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5500;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        var back = new GameObject("Fundo", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        back.transform.SetParent(go.transform, false);
        back.color = new Color(0.04f, 0.05f, 0.05f, 0.85f);
        back.rectTransform.anchorMin = Vector2.zero;
        back.rectTransform.anchorMax = Vector2.one;
        back.rectTransform.offsetMin = back.rectTransform.offsetMax = Vector2.zero;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        string[] labels = { "Continuar", "Recomeçar a fase", "Menu inicial", "Sair do jogo" };
        UnityEngine.Events.UnityAction[] actions = { () => SetOpen(false), Restart, () => Leave("MenuInicial"), Quit };
        for (int i = 0; i < labels.Length; i++)
        {
            var buttonObject = new GameObject("Botao_" + labels[i], typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(go.transform, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(520f, 70f);
            rect.anchoredPosition = new Vector2(0f, 120f - i * 90f);
            buttonObject.GetComponent<Image>().color = new Color(0.3f, 0.22f, 0.14f, 0.95f);
            var button = buttonObject.GetComponent<Button>();
            button.onClick.AddListener(actions[i]);
            if (i == 0) continueButton = button;
            var text = new GameObject("Rotulo", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(buttonObject.transform, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.font = font;
            text.fontSize = 30;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.95f, 0.91f, 0.82f);
            text.text = labels[i];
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
