using System.Collections;
using UnityEngine;

public class A1FactoryTurnIntro : A1Sequence
{
    private bool exchanged;
    private bool combatStarted;
    protected override string Identity => exchanged ? "ETHAN NO CORPO DE ELISA · REVOLUÇÃO INDUSTRIAL" : "ELISA · FÁBRICA · REVOLUÇÃO INDUSTRIAL";

    protected override Beat[] CreateBeats() => new[]
    {
        new Beat(
            "clock", "Bata o ponto e fale com Tom.", "Relógio de ponto", inPerson: true,
            "Ao chegar ao relógio de ponto, Tom, um dos jovens trabalhadores, percebe minha aproximação.",
            "Tom — Demorou para chegar hoje, Elisa.",
            "Elisa — Tive uma manhã bem estranha…",
            "Pego o papel e procuro um espaço para assinar meu nome e registrar o horário de entrada.",
            "Tom — Toma cuidado hoje. Os guardas parecem estar irritados por causa das máquinas quebradas.",
            "Muitos acreditam que as máquinas foram danificadas por trabalhadores insatisfeitos. Desde então, qualquer atitude chama a atenção dos guardas.",
            "Elisa — Está bem, Tom. Qualquer coisa, me chama, você ou a sua mãe."),
        new Beat(
            "textile", "Volte ao seu tear na área de tecido.", "Área de tecido", inPerson: true,
            "Enquanto trabalho, escuto uma reclamação vinda da máquina ao lado.",
            "Trabalhadora — A alavanca está emperrada...",
            "Aproximo-me e tento ajudá-la a destravar a alavanca, mas ela não se move.",
            "Elisa — Ela também está quebrada...",
            "Um dos guardas se aproxima, olhando para nós duas com desconfiança."),
        new Beat(
            "foreman", "Fale com o guarda junto ao tear.", "O tear parado", inPerson: true,
            "Guarda — O que está acontecendo aqui?",
            "Trabalhadora — A alavanca está emperrada. Não se mexe.",
            "O guarda tenta puxar a alavanca. Depois de observar o mecanismo, parece perceber o problema.",
            "Guarda — Também quebraram essa…",
            "Guarda — Você! Vá buscar o guarda George. Agora!",
            "Não perco tempo. Qualquer oportunidade de me afastar daquele trabalho era bem-vinda."),
        new Beat(
            "line_entry", "Procure George na Sala de Linha.", "Sala de Linha", inPerson: true,
            "Guarda — Você não deveria estar na Sala de Tecidos?",
            "Elisa — Pediram para eu vir chamar o George. Uma das máquinas estava quebrada.",
            "Ele me olha desconfiado, mas não diz mais nada. Continuo andando pela sala."),
        new Beat(
            "worker", "Ouça a conversa junto às bobinas.", "Junto às bobinas", inPerson: true,
            "Trabalhadora — Ouvi dizer que quebraram mais duas máquinas hoje...",
            "Trabalhador — E vão culpar a gente de novo, como sempre.",
            "Mais adiante, outro trabalhador esfrega as mãos.",
            "Trabalhador — Mal consigo sentir minhas mãos depois de tantas horas trabalhando."),
        new Beat(
            "metalworkers", "Aproxime-se dos metalúrgicos na fiadeira.", "A fiadeira", inPerson: true,
            "Fred — Você não deveria estar aqui.",
            "Elisa — Uma das máquinas estava quebrada. Me mandaram chamar o George, mas posso enrolar um pouco.",
            "Fred — Cuidado, menina.",
            "Elisa — Por quê?",
            "Fred — Os guardas não estão muito pacientes ultimamente, ainda mais com tantas máquinas quebrando.",
            "Fred não está consertando a máquina. Ele retira algumas peças do mecanismo e as esconde no bolso.",
            "Elisa — Fico me perguntando por que alguém faria uma coisa dessas…",
            "Fred — Alguns de nós querem mudar a situação em que vivemos. Existem trabalhadores de outras fábricas se organizando também.",
            "Fred — Quebrar as máquinas é uma forma de demonstrar nossa insatisfação.",
            "Elisa — Mas isso só vai trazer mais raiva e violência. O que acha que vai acontecer com você se algum dos guardas descobrir?",
            "Fred — E o que você sugere? Continuar trabalhando até não aguentarmos mais? Aceitar tudo o que fazem conosco e fingir que está tudo bem?",
            "Elisa — Não é isso que estou dizendo. Só acho que uma revolta pode trazer consequências muito piores.",
            "Fred — Talvez. Mas ficar de cabeça baixa também não vai mudar nada.",
            "Fred — É melhor lutar por um futuro melhor do que passar a vida inteira aceitando as coisas como são."),
        new Beat(
            "sabotage", "Veja o que está acontecendo na fiadeira.", "A confusão na fábrica",
            "Antes que eu consiga responder, um guarda agarra Fred pelo braço. Algumas peças caem de seu bolso.",
            "Guarda — Então encontramos um deles!",
            "Fred tenta se soltar. Os outros trabalhadores começam a prestar atenção.",
            "Minha visão fica turva. Quando abro os olhos, já não estou no museu.",
            "Ethan (no corpo de Elisa) — Que diabos...?",
            "O guarda que segurava Fred acaba de acertá-lo. Dois outros guardas se aproximam. Percebo que também sou um dos alvos."),
        new Beat("combat", "Derrote os dois guardas.", "Combate"),
        new Beat(
            "aftermath", "Volte a falar com Fred.", "Depois da luta", inPerson: true,
            "Os trabalhadores se aproximam. Fred se levanta e chama a atenção de todos.",
            "Fred — Escutem bem. Ninguém viu nada além de uma discussão que saiu do controle.",
            "Fred — Se perguntarem, os guardas começaram a confusão e foram embora depois.",
            "Fred — E é melhor que essa história não saia desta sala. Não quero ninguém colocando os outros em risco por falar demais.",
            "A confusão se dissipa. Elisa volta a sentir o próprio corpo. Ethan está de volta ao museu.",
            "Fred — Você, volte a procurar o George e leve-o até a Sala de Tecidos. Não esteve aqui, entendeu?",
            "Elisa — Certo…"),
        new Beat(
            "george", "Encontre George no corredor.", "Corredor da fábrica", inPerson: true,
            "Elisa — George? O guarda da Sala de Tecidos pediu para você ir até lá. A alavanca de um dos teares emperrou.",
            "George — Está bem. Pode deixar comigo.",
            "Depois de encontrar George, sigo pelo corredor à procura do espelho. Ainda preciso falar com Ethan."),
        new Beat(
            "factory_mirror", "Use o espelho de mão no corredor.", "O espelho de mão",
            "Aproximo-me do espelho e espero alguns instantes. A imagem de Ethan surge no reflexo.",
            "Elisa — Ethan? Está aí?",
            "Ethan — Elisa! Finalmente. Você está bem?",
            "Elisa — Estou... Mas que diabos aconteceu? Por alguns instantes, eu estava naquele lugar estranho, no seu corpo. Depois, tudo voltou ao normal.",
            "Ethan — Eu também passei por isso. Quando consegui pegar o colar, simplesmente pisquei e, quando abri os olhos, estava no meio daquela confusão de guardas.",
            "Elisa — Foi o colar? Ele está ficando cada vez mais estranho…",
            "Elisa — Quando me deram esse colar, disseram que ele iria me ajudar.",
            "Ethan — Então é bem possível que ele seja responsável por essa ligação entre nós.",
            "Ethan — Mas me conta, o que estava acontecendo para aquela confusão começar?",
            "Explico que trabalhadores de diferentes fábricas estavam se organizando e danificando máquinas como forma de protesto. Fred era um dos envolvidos.",
            "Ethan — Elisa, em que ano você está?",
            "Elisa — Estamos em 1812.",
            "Ethan — Pelo que conheço da história, movimentos como este tiveram um papel importante nas mudanças que aconteceram no futuro.",
            "Ethan — Talvez seja justamente o que vocês precisam para mudar essa situação.",
            "Elisa — Você está falando sério? Isso só vai aumentar a raiva dos guardas contra nós. Não temos nenhuma garantia de que vai dar certo.",
            "Ethan — Eu estou em 2010. Trabalho em um museu que estuda a Revolução Industrial, como chamamos essa época que você está vivendo.",
            "Ethan — Posso tentar descobrir mais sobre o que aconteceu naquele período. Talvez existam informações que possam ajudar vocês.",
            "Ethan — Mas acho que deveria considerar a ideia do Fred.",
            "Ethan — Por algum motivo, temos essa ligação. Ela deve servir para alguma coisa... Talvez possamos usá-la para ajudar vocês.",
            "Elisa — Quero saber como essa revolução aconteceu e o que os trabalhadores fizeram para conseguir mudar as coisas.",
            "Ethan — Tudo bem. Amanhã vou procurar essas informações no museu. Só preciso que tenha um pouco de paciência.",
            "Concordo com a cabeça.",
            "Ethan — Ótimo. Mas tome cuidado. Vou manter o colar comigo. Aparentemente, ele é mais útil do que imaginávamos.")
    };

    protected override void OnCompleted(string id)
    {
        if (id == "textile")
            FindAnyObjectByType<A1FactoryScene>()?.BreakTextileMachine();
        if (id == "sabotage")
            FindAnyObjectByType<A1FactoryScene>()?.Sabotage();
        if (id == "aftermath")
            exchanged = false;
    }

    protected override void OnEnter(string id)
    {
        if (id != "combat")
            return;
        exchanged = true;
        StartCoroutine(WarnBeforeCombat());
    }

    private IEnumerator WarnBeforeCombat()
    {
        const float preparationTime = 5f; // tempo para ler o cartão de comandos
        SetObjective("Prepare-se para enfrentar os guardas.");
        // Mesma apresentação de entrada em combate do Ato 3: a câmera passa pelos guardas e pelo herói.
        yield return new WaitWhile(() => A1PlayerController.IsGameplayBlocked && !Act3CombatIntro.IsPlaying);
        var factory = FindAnyObjectByType<A1FactoryScene>();
        if (factory != null && factory.PlayerTransform != null)
        {
            bool introDone = false;
            Act3CombatIntro.Play(factory.PlayerTransform, factory.CombatGuards,
                "ETHAN", "No corpo de Elisa", "GUARDAS DA FÁBRICA", "Dois contra um", () => introDone = true);
            yield return new WaitUntil(() => introDone);
        }
        var (banner, timer) = FactoryCombatWarning.Create(Hud);
        float elapsed = 0f;
        while (elapsed < preparationTime || A1PlayerController.IsGameplayBlocked)
        {
            bool canPrepare = !A1PlayerController.IsGameplayBlocked;
            banner.alpha = canPrepare ? 1f : 0f;
            if (canPrepare)
                elapsed += Time.unscaledDeltaTime;
            timer.anchorMax = Vector2.right * (1f - Mathf.Clamp01(elapsed / preparationTime));
            yield return null;
        }

        banner.gameObject.SetActive(false);
        Destroy(banner.gameObject);
        SetObjective(beats[step].Objective);
        combatStarted = true;
        FindAnyObjectByType<A1FactoryScene>()?.BeginCombat();
    }

    protected override void Update()
    {
        base.Update();
        if (CurrentId == "combat" && combatStarted && !busy)
        {
            var factory = FindAnyObjectByType<A1FactoryScene>();
            if (factory != null && factory.AllGuardsDefeated)
                AdvanceAutomatic();
        }
    }

    protected override void Finish() => GoTo("A1_Museu_Desfecho");
}
