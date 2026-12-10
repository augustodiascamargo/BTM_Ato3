using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class BotaoJogar : MonoBehaviour
{
    public const string SaveKey = "BM.HasSave";
    // Primeira cena do jogo. Hoje é o Ato 2 (Primeira Parte); quando o Ato 1 entrar, troque aqui.
    public const string FirstScene = "Primeira Parte";
    private TMP_Text resolutionLabel;
    private int resolutionIndex;

    public void Jogar()
    {
        PlayerPrefs.SetInt(SaveKey, 1);
        PlayerPrefs.Save();
        SceneTransitionController.LoadWithIntro(FirstScene);
    }

    public void Continuar()
    {
        if (PlayerPrefs.GetInt(SaveKey, 0) != 1)
            return;
        SceneTransitionController.LoadWithIntro(FirstScene);
    }

    public void AbrirConfiguracoes()
    {
        Transform root = transform.parent;
        if (root == null) return;
        Transform mainPanel = root.Find("MenuPrincipal");
        Transform settingsPanel = root.Find("Configuracoes");
        if (mainPanel != null) mainPanel.gameObject.SetActive(false);
        if (settingsPanel != null) settingsPanel.gameObject.SetActive(true);
    }

    public void FecharConfiguracoes()
    {
        Transform root = transform.parent;
        if (root == null) return;
        Transform mainPanel = root.Find("MenuPrincipal");
        Transform settingsPanel = root.Find("Configuracoes");
        if (settingsPanel != null) settingsPanel.gameObject.SetActive(false);
        if (mainPanel != null) mainPanel.gameObject.SetActive(true);
    }

    public void Sair()
    {
        PlayerPrefs.Save();
        Application.Quit();
    }

    public void SetResolutionLabel(TMP_Text label)
    {
        resolutionLabel = label;
        if (resolutionLabel == null) return;
        resolutionLabel.text = Screen.width + " × " + Screen.height;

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
        if (available.Count == 0) return;

        resolutionIndex = (resolutionIndex + 1) % available.Count;
        Resolution resolution = available[resolutionIndex];
        bool fullscreen = PlayerPrefs.GetInt("BM.Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        Screen.SetResolution(resolution.width, resolution.height, fullscreen);
        PlayerPrefs.SetInt("BM.Width", resolution.width);
        PlayerPrefs.SetInt("BM.Height", resolution.height);
        PlayerPrefs.Save();
        if (resolutionLabel != null)
            resolutionLabel.text = resolution.width + " × " + resolution.height;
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
            if (!alreadyAdded) unique.Add(supported[i]);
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
