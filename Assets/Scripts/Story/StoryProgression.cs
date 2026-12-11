using UnityEngine;

public static class StoryProgression
{
    private const string CurrentSceneKey = "BM.StoryScene";
    private const string FirstScene = "A1_Sonho_Ethan";
    // Jogo completo: o Ato 2 do time começa na Primeira Parte (museu).
    public const string ActTwoEntryScene = "Primeira Parte";
    public static bool ActOneComplete => PlayerPrefs.GetInt("BM.ActOneComplete", 0) == 1;
    public static bool MedallionHidden => ActOneComplete;
    public static bool ReadyForActTwo => ActOneComplete;

    public static void CompleteActOne()
    {
        PlayerPrefs.SetInt("BM.ActOneComplete", 1);
        SetCurrentScene("A1_Museu_Desfecho");
    }

    public static void BeginNewGame()
    {
        PlayerPrefs.SetInt(A1BotaoJogar.SaveKey, 1);
        PlayerPrefs.DeleteKey("BM.ActOneComplete");
        SetCurrentScene(FirstScene);
    }

    public static void SetCurrentScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || sceneName == "MenuInicial" || sceneName == "SampleScene")
            return;
        PlayerPrefs.SetString(CurrentSceneKey, sceneName);
        PlayerPrefs.Save();
    }

    public static string GetContinueScene()
    {
        string saved = PlayerPrefs.GetString(CurrentSceneKey, FirstScene);
        // Atos 2 e 3 também gravam a cena (CampaignProgress): Continuar retoma o ato mais adiantado.
        if (!string.IsNullOrEmpty(saved) && !saved.StartsWith("A1_") && Application.CanStreamedLevelBeLoaded(saved))
            return saved;
        if (ReadyForActTwo && Application.CanStreamedLevelBeLoaded(ActTwoEntryScene))
            return ActTwoEntryScene;
        return !string.IsNullOrEmpty(saved) && Application.CanStreamedLevelBeLoaded(saved) ? saved : FirstScene;
    }
}
