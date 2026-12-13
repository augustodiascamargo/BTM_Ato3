using UnityEngine;
using TMPro;

public class A1BotaoJogar : MonoBehaviour
{
    public const string SaveKey = "BM.HasSave";
    private TMP_Text resolutionLabel;
    private int resolutionIndex;
    private string activePanelName = "MenuPrincipal";

    public void Jogar()
    {
        if (StartGame("A1_Sonho_Ethan"))
            StoryProgression.BeginNewGame();
    }

    public void Continuar()
    {
        if (PlayerPrefs.GetInt(SaveKey, 0) != 1)
            return;
        StartGame(StoryProgression.GetContinueScene());
    }

    private bool StartGame(string sceneName)
    {
        if (!A1SceneTransitionController.LoadWithIntro(sceneName))
            return false;

        CanvasGroup controls = GetComponentInParent<CanvasGroup>();
        if (controls != null)
            controls.interactable = false;
        return true;
    }

    public void AbrirConfiguracoes()
    {
        MostrarPainel("Configuracoes");
    }

    public void AbrirCreditos()
    {
        MostrarPainel("Creditos");
    }

    public void FecharConfiguracoes()
    {
        MostrarPainel("MenuPrincipal");
    }

    public void MostrarPainel(string nome)
    {
        activePanelName = nome;
        Transform root = transform.parent;
        if (root == null)
            return;
        foreach (string panelName in new[]
        {
            "MenuPrincipal",
            "Configuracoes",
            "Creditos",
            "ListaResolucoes"
        }

        )
        {
            Transform panel = root.Find(panelName);
            if (panel != null)
                panel.gameObject.SetActive(panelName == nome);
        }

        var events = UnityEngine.EventSystems.EventSystem.current;
        if (events != null)
        {
            events.SetSelectedGameObject(null);
            Transform activePanel = root.Find(nome);
            var first = activePanel != null ? activePanel.GetComponentInChildren<UnityEngine.UI.Selectable>() : null;
            if (activePanel != null && nome == "MenuPrincipal" && PlayerPrefs.GetInt(SaveKey, 0) == 1)
                first = activePanel.Find("ContinuarJogo")?.GetComponent<UnityEngine.UI.Selectable>() ?? first;
            if (first != null)
            {
                events.firstSelectedGameObject = first.gameObject;
                events.SetSelectedGameObject(first.gameObject);
            }
            var module = events.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (module != null) module.deselectOnBackgroundClick = false;
        }
    }

    private void Update()
    {
        if (A1SceneTransitionController.IsRunning)
            return;

        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (keyboard != null && events != null && events.currentSelectedGameObject == null &&
            (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame || keyboard.tabKey.wasPressedThisFrame))
            MostrarPainel(activePanelName);
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            FecharConfiguracoes();
    }

    public void Sair()
    {
        PlayerPrefs.Save();
        StartCoroutine(QuitAfterClick());
    }

    private System.Collections.IEnumerator QuitAfterClick()
    {
        yield return new WaitForSecondsRealtime(.08f);
        Application.Quit();
    }

    public void SetResolutionLabel(TMP_Text label)
    {
        resolutionLabel = label;
        if (resolutionLabel == null)
            return;
        resolutionLabel.text = Screen.width + " × " + Screen.height + "  ▾";
        System.Collections.Generic.List<Resolution> available = GetUniqueResolutions();
        for (int i = 0; i < available.Count; i++)
        {
            if (available[i].width == Screen.width && available[i].height == Screen.height)
            {
                resolutionIndex = i;
                break;
            }
        }
    }

    public void CycleResolution()
    {
        System.Collections.Generic.List<Resolution> available = GetUniqueResolutions();
        if (available.Count == 0)
            return;
        resolutionIndex = (resolutionIndex + 1) % available.Count;
        ApplyResolution(available[resolutionIndex]);
    }

    /// <summary>Resoluções do monitor sem repetição (a mesma em várias taxas de atualização), da maior para a menor.</summary>
    public static System.Collections.Generic.List<Resolution> AvailableResolutions()
    {
        var list = GetUniqueResolutions();
        list.Sort((a, b) => b.width != a.width ? b.width.CompareTo(a.width) : b.height.CompareTo(a.height));
        return list;
    }

    /// <summary>Aplica a resolução escolhida na lista (mantém tela cheia/janela) e grava.</summary>
    public void ApplyResolution(Resolution resolution)
    {
        bool fullscreen = PlayerPrefs.GetInt("BM.Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        Screen.SetResolution(resolution.width, resolution.height, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        PlayerPrefs.SetInt("BM.Width", resolution.width);
        PlayerPrefs.SetInt("BM.Height", resolution.height);
        PlayerPrefs.Save();
        var available = GetUniqueResolutions();
        resolutionIndex = Mathf.Max(0, available.FindIndex(r => r.width == resolution.width && r.height == resolution.height));
        if (resolutionLabel != null)
            resolutionLabel.text = resolution.width + " × " + resolution.height + "  ▾";
    }

    private static System.Collections.Generic.List<Resolution> GetUniqueResolutions()
    {
        var unique = new System.Collections.Generic.List<Resolution>();
        Resolution[] supported = Screen.resolutions;
        for (int i = 0; supported != null && i < supported.Length; i++)
        {
            bool alreadyAdded = false;
            for (int j = 0; j < unique.Count; j++)
            {
                if (unique[j].width == supported[i].width && unique[j].height == supported[i].height)
                {
                    alreadyAdded = true;
                    break;
                }
            }

            if (!alreadyAdded)
                unique.Add(supported[i]);
        }

        if (unique.Count == 0)
        {
            unique.Add(new Resolution { width = 1280, height = 720 });
            unique.Add(new Resolution { width = 1600, height = 900 });
            unique.Add(new Resolution { width = 1920, height = 1080 });
        }

        return unique;
    }
}
