using UnityEngine.SceneManagement;
using UnityEngine;

/// <summary>
/// Jogo completo: grava a cena dos Atos 2 e 3 no mesmo save do Ato 1 (StoryProgression), para o
/// "Continuar" do menu retomar o ato mais adiantado.
/// </summary>
public static class CampaignProgress
{
    static readonly string[] Scenes = { "Primeira Parte", "Segunda Parte", "Act3_Fabrica_Metalurgia" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && System.Array.IndexOf(Scenes, scene.name) >= 0)
            StoryProgression.SetCurrentScene(scene.name);
    }
}
