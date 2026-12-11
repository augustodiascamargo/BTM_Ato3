public class A1MuseumIntroFlow : A1Sequence
{
    public static A1MuseumIntroFlow Instance => Active as A1MuseumIntroFlow;

    public bool IsAvailable(A1StoryPoint.PointId id) => IsAvailable(id == A1StoryPoint.PointId.Colleague ? "colleague" : id == A1StoryPoint.PointId.Mirror ? "hand_mirror" : "unused_report");

    public void Activate(A1StoryPoint.PointId id) => Activate(id == A1StoryPoint.PointId.Colleague ? "colleague" : "hand_mirror");

    protected override Beat[] CreateBeats() => new[]
    {
        new Beat(
            "colleague",
            "Fale com Felipe no Corredor 3.",
            "Corredor 3", inPerson: true,
            "Cheguei a tempo para o trabalho. Aquele sonho acabou fazendo a manhã ser mais corrida do que o normal.",
            "Passo os dias cercado por exposições sobre fábricas e revoluções industriais. Talvez meu cérebro só tenha misturado tudo durante o sono.",
            "Ethan — Bom dia.",
            "Felipe — Ei, cara. Tudo bem contigo?",
            "Ethan — Tive uma péssima noite de sono, mas estou bem... E você?",
            "Felipe — Estou bem, inclusive... chegaram algumas novidades sobre o roubo da semana passada.",
            "Felipe se aproxima um pouco, abaixando o tom da voz.",
            "Ethan — Encontraram alguma coisa?",
            "Felipe — Ainda não. A polícia continua investigando, mas não parece que estejam chegando muito longe.",
            "Um artefato foi roubado na semana passada. Alguém adulterou as câmeras da sala, como se elas simplesmente tivessem parado de funcionar.",
            "Felipe — Colocaram alguns guardas novos no nosso turno. Pelo que ouvi, o chefe contratou eles para ficar de olho em nós.",
            "Ethan — Sério?",
            "Felipe — Pois é. Bom, é melhor isso do que simplesmente demitir todo mundo por causa de uma única pessoa.",
            "Felipe — Então fica no seu posto e evita sair de lá. Qualquer coisa pode virar motivo para desconfiar de você.",
            "Ethan — Realmente... Vou ficar atento. Hoje minha área é a Sala das Revoltas.",
            "Felipe — Então fica por lá mesmo. Sem causar confusão."),
        new Beat(
            "hand_mirror",
            "Examine o espelho na Sala das Revoltas.",
            "Sala das Revoltas",
            "Ethan — Não pode ser...",
            "Era o mesmo espelho do sonho. Talvez eu já tenha visto esse objeto por aqui e nem me lembrava.",
            "Uma imagem começa a se formar no vidro. Assim como no sonho, vejo o rosto da mulher ruiva da fábrica.",
            "Ethan — Que diabos...!",
            "Balanço a cabeça, tentando fazer a imagem desaparecer, mas a mulher continua ali. Ela parece tão confusa quanto eu.",
            "Elisa — Olá...?",
            "Ethan — Oi... Acho que estou ficando louco.",
            "Elisa — Sinto o mesmo. Se serve de alguma coisa.",
            "Ethan — Isso não faz sentido... Você consegue me ouvir bem?",
            "Elisa — Sim... Por que não conseguiria?",
            "Ethan — Você está dentro de um espelho, e eu estou conversando com você através dele. Acho que qualquer questionamento é válido.",
            "Ela parece cansada. Quando minha atenção se volta para o colar, reconheço o objeto que vi no sonho.",
            "Ethan — Não é possível... Esse colar…",
            "Elisa — O que tem ele?",
            "Ethan — Eu já vi esse colar antes... Como você conseguiu ele?",
            "Elisa explica que recebeu o colar de uma senhora durante um dia de trabalho. Foi a única vez que viu a mulher.",
            "Elisa — O estranho é que não foi a primeira vez que vi esse colar. Sonhei com ele algumas semanas atrás.",
            "Ethan — Como foi esse sonho?",
            "Elisa — Eu estava andando por um corredor muito elegante. As paredes eram amareladas e estavam cheias de objetos...",
            "Elisa — Alguns me lembraram os objetos da fábrica que trabalho. O colar estava em uma das salas, junto de outras peças, dentro de uma vitrine. Acho que havia nove vitrines naquela sala.",
            "Ethan — Essa é uma das salas do museu... Tem certeza de que foi isso que viu?",
            "Elisa — Era um sonho, não tenho como ter certeza de algo assim. Só sei que sonhei com aquele lugar.",
            "Não deveria sair do meu posto, ainda mais com os guardas novos por aqui. Mas, se eu for discreto...",
            "Ethan — Vou até essa sala procurar o colar. Assim podemos descobrir se é realmente o mesmo. Enquanto isso, tente ficar por perto do espelho, está bem?",
            "Não faço ideia de como ela vai fazer isso. Não é exatamente como se fosse um telefone…"),
        new Beat(
            "cleaner",
            "Fale com a faxineira na saída da sala.",
            "Saída da Sala das Revoltas", inPerson: true,
            "Faxineira — Conversando com alguém pelo telefone?",
            "Paro por um instante, olhando para ela.",
            "Ethan — Ah... Não era nada importante.",
            "Faxineira — Entendo...",
            "Ela volta a atenção para o corredor, como se estivesse apenas comentando algo sem importância.",
            "Faxineira — Sabe, o guarda responsável pelas câmeras costuma sair para fumar. Nessas horas, a sala de segurança fica aberta.",
            "Ethan — Como você sabe que...?",
            "Faxineira — Se pretende fazer alguma coisa, é melhor ir logo. Ele não deve demorar para sair.",
            "A mulher se afasta antes que eu consiga perguntar qualquer outra coisa.")
    };

    protected override void Finish() => GoTo("A1_Museu_Infiltracao");
}
