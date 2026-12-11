using UnityEngine;
using UnityEngine.SceneManagement;

public class A1MuseumEnding : A1Sequence
{
    protected override Beat[] CreateBeats() => new[]
    {
        new Beat(
            "hide_necklace",
            "Esconda o colar.",
            "Fim do turno",
            "Ethan — Amanhã eu volto aos arquivos. Tem que haver alguma coisa que ajude Elisa.",
            "Ethan esconde o colar.",
            "Fim do Ato 1")
    };

    protected override void Start()
    {
        var player = FindAnyObjectByType<A1PlayerController>();
        if (player != null)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = OfficialMuseumLayout.BathroomArrival;
            body.enabled = true;
            player.GetComponent<PlayerInventory>()?.AddItem("Colar de Elisa");
        }

        base.Start();
        if (StoryProgression.ActOneComplete)
        {
            step = beats.Length;
            Finish();
        }
    }

    protected override void Finish()
    {
        StoryProgression.CompleteActOne();
        FindAnyObjectByType<PlayerInventory>()?.RemoveItem("Colar de Elisa");
        ObjectiveMarker.Clear();
        SetObjective("Colar guardado. Amanhã, os arquivos.\nEnter: continuar para o dia seguinte.");
    }

    protected override void Update()
    {
        base.Update();
        if (CurrentId == "complete" && !MuseumDialogueUI.IsOpen && Input.GetKeyDown(KeyCode.Return))
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(StoryProgression.ActTwoEntryScene); // jogo completo: segue para o Ato 2
        }
    }
}
