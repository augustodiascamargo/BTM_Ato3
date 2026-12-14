using UnityEngine;
using UnityEngine.SceneManagement;

public class A1MuseumEnding : A1Sequence
{
    public const string LeaveId = "leave_museum";

    protected override Beat[] CreateBeats() => new[]
    {
        new Beat(
            "hide_necklace",
            "Esconda o colar.",
            "Fim do turno",
            "Ethan — Amanhã eu volto aos arquivos. Tem que haver alguma coisa que ajude Elisa.",
            "Ethan esconde o colar."),
        new Beat(
            LeaveId,
            "Saia do museu pela entrada principal para encerrar o turno.",
            "Fim do turno",
            "Ethan apaga as luzes da recepção e fecha a porta principal atrás de si.",
            "Ethan — Amanhã eu descubro o que esse colar está fazendo com a gente.",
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
            step = 0;
            AdvanceAutomatic();
        }
    }

    protected override void OnCompleted(string id)
    {
        if (id != "hide_necklace")
            return;
        StoryProgression.CompleteActOne();
        FindAnyObjectByType<PlayerInventory>()?.RemoveItem("Colar de Elisa");
    }

    protected override void Finish()
    {
        ObjectiveMarker.Clear();
        SetObjective("Fim do Ato 1.");
        busy = true;
        Time.timeScale = 1;
        BTMLoadingScreen.Load(StoryProgression.ActTwoEntryScene, "Ato 2", "O dia seguinte no museu");
    }
}
