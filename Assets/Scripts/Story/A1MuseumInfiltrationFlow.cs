using UnityEngine;

public class A1MuseumInfiltrationFlow : A1Sequence
{
    public static A1MuseumInfiltrationFlow Instance => Active as A1MuseumInfiltrationFlow;

    private bool exchanged;
    protected override string Identity => exchanged ? "ELISA NO CORPO DE ETHAN · PRESENTE" : "ETHAN · MUSEU · PRESENTE";

    public void Activate(A1InfiltrationPoint.PointId id) => Activate(id == A1InfiltrationPoint.PointId.SecurityArchive ? "security" : "bathroom");

    protected override Beat[] CreateBeats() => new[]
    {
        new Beat(
            "security",
            "Desligue as câmeras na sala de segurança. Evite os guardas. Ctrl: agachar.",
            "Sala de segurança",
            "Ethan — Porta aberta. Ela sabia mesmo.",
            "As telas se apagam. Ainda há passos nos corredores."),
        new Beat(
            "case",
            "Abra a vitrine do colar na primeira sala da Revolução Industrial.",
            "A vitrine",
            "Ethan — As máquinas, os tecidos... É a sala que ela descreveu. E ali está o colar."),
        new Beat(
            "necklace",
            "Pegue o colar.",
            "O colar",
            "Assim que meus dedos tocam o colar, uma sensação estranha percorre meu corpo. Por um instante, tudo parece perder o sentido.",
            "Ethan / Elisa — Que diabos...",
            "Elisa está no corpo de Ethan. Ela guarda o colar e procura um lugar onde possa ver o próprio reflexo."),
        new Beat(
            "bathroom",
            "Encontre o espelho no sanitário do corredor das exposições sem ser vista.",
            "Banheiro do museu",
            "Entro rapidamente e me aproximo do espelho. Por alguns segundos, fico imóvel, encarando meu próprio reflexo.",
            "Elisa (no corpo de Ethan) — Meu Deus...",
            "Elisa permanece no banheiro do museu, longe dos guardas. Na fábrica, tudo começou alguns minutos antes.")
    };

    protected override void BeforeDialogue(string id)
    {
        if (id == "bathroom")
        {
            var player = FindAnyObjectByType<A1PlayerController>();
            if (player != null)
                player.transform.rotation = Quaternion.Euler(0, A1MuseumServiceRooms.BathroomFacing + 180f, 0);
        }

        if (id != "necklace")
            return;
        exchanged = true;
        FindAnyObjectByType<OfficialMuseumLayout>()?.OriginalNecklace?.gameObject.SetActive(false);
        FindAnyObjectByType<PlayerInventory>()?.AddItem("Colar de Elisa");
    }

    protected override void OnCompleted(string id)
    {
        if (id != "security") return;
        A1SecurityCamera.DisableAllInScene();
        A1SecurityCamera.ResetForNewRun();
    }

    protected override void Finish() => GoTo("A1_Fabrica_Turno");
}
