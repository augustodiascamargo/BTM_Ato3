/// <summary>
/// Textos das peças expostas no museu (enviados pelo time) e os nomes dos objetos de cada mapa que as representam.
/// Um nome em <see cref="Entry.Objects"/> é o nome exato de um objeto do mapa (a peça inteira fica sob ele);
/// terminado em "*", vale qualquer objeto cujo nome comece assim. Peças sem modelo no mapa só aparecem quando
/// algum mapa tiver um objeto com esse nome.
/// </summary>
public static class MuseumExhibitCatalog
{
    public const string Riots = "Objetos das revoltas da Revolução Industrial";
    public const string FirstEra = "Primeira era da Revolução Industrial";
    public const string SecondEra = "Segunda era da Revolução Industrial";
    public const string ThirdEra = "Terceira era da Revolução Industrial";

    public sealed class Entry
    {
        public string Id, Title, Era, Text;
        public string[] Objects;
    }

    public static readonly Entry[] All =
    {
        // ------------------------------------------------------------------ revoltas
        new Entry
        {
            Id = "marreta_enoch", Title = "Marreta de Enoch", Era = Riots,
            Objects = new[] { "Vishhhh:Primeiro_atooooooo:Mace01", "Revolução:Vishhhh:Primeiro_atooooooo:Mace01" },
            Text = "Usada na época do Ludismo para quebrar as máquinas. As máquinas estavam tirando empregos e diminuindo " +
                   "salários, e os trabalhadores tiveram a ideia de quebrar todas elas para resolver o problema."
        },
        new Entry
        {
            Id = "baioneta", Title = "Baioneta", Era = Riots, Objects = new string[0],
            Text = "Criada em 1610, foi usada na época do Ludismo a longa e a curta distância contra os trabalhadores. " +
                   "Na maioria das vezes, servia apenas para ameaçar e intimidar."
        },
        new Entry
        {
            Id = "cartas_ludd", Title = "Cartas do General Ludd", Era = Riots,
            Objects = new[] { "Segundo_ato:paper" },
            Text = "Para falar dessas cartas, precisamos falar de Ned Ludd, um jovem que teria quebrado teares de meia por " +
                   "volta de 1779, num ataque de raiva. Não há provas de que isso realmente aconteceu, mas, em 1811, o nome " +
                   "virou uma assinatura coletiva: mesmo quem não era Ned Ludd assinava assim.\n\n" +
                   "As cartas eram avisos mandados aos donos das fábricas: tirem as máquinas, ou elas serão destruídas."
        },
        new Entry
        {
            Id = "tochas", Title = "Tochas", Era = Riots,
            Objects = new[] { "Segundo_ato:Cylinder.001" },
            Text = "Eram usadas nas manifestações noturnas, chamadas de “reuniões à luz acesa”, e para intimidar."
        },
        // ------------------------------------------------------------------ primeira era
        new Entry
        {
            Id = "trem", Title = "Trem", Era = FirstEra,
            // Ato 1: a locomotiva e, em outro totem, os trilhos.
            Objects = new[] { "JESUS_DO_CEU:*", "MEU_DEUS_DO_CEU:TrainTrack*" },
            Text = "O trem não teve apenas um criador, mas três. James Watt aperfeiçoou a máquina a vapor e a tornou " +
                   "eficiente: ela é a base de tudo. Richard Trevithick construiu, em 1804, a primeira locomotiva a vapor a " +
                   "circular sobre trilhos, no País de Gales. George Stephenson construiu a Locomotion No. 1 e a Rocket, " +
                   "que consolidaram a ferrovia.\n\n" +
                   "Servia para transportar cargas pesadas, como carvão, ferro, algodão e mercadorias, e passageiros por " +
                   "longas distâncias, ligando minas, fábricas, portos e cidades e acelerando o comércio. Circulava sobre " +
                   "trilhos entre cidades e regiões industriais, e ficava em estações, pátios e oficinas de manutenção."
        },
        new Entry
        {
            Id = "vagao_carga", Title = "Vagão de carga", Era = FirstEra,
            Objects = new[] { "MEU_DEUS_DO_CEU:MineCart*" },
            Text = "Como os trens, os vagões também não tiveram um único inventor. Eles evoluíram dos vagonetes de minas, " +
                   "puxados por cavalos desde o século XVII na Inglaterra e na Alemanha. Com a ferrovia a vapor, engenheiros " +
                   "como George Stephenson e Richard Trevithick adaptaram esses vagões para serem rebocados por locomotivas.\n\n" +
                   "Como o nome já diz, servia para carregar matéria-prima. Ficava nas ferrovias, formando composições atrás " +
                   "da locomotiva, e em minas de carvão e pedreiras, nos pontos de carregamento."
        },
        new Entry
        {
            Id = "vagao_passageiros", Title = "Vagão de passageiros", Era = FirstEra, Objects = new string[0],
            Text = "Como o trem e o vagão de carga, também não teve um único criador. As primeiras carruagens ferroviárias " +
                   "derivaram das diligências (carruagens puxadas por cavalos) e foram construídas pelas oficinas das " +
                   "próprias companhias ferroviárias e por fabricantes de carruagens. Servia para transportar pessoas e " +
                   "ficava nas ferrovias."
        },
        new Entry
        {
            Id = "lampada_mineiro", Title = "Lâmpada de segurança de mineiro", Era = FirstEra,
            Objects = new[] { "PRIMEIRA_PARTE_AAAAAA:Primeiro_atooooooo:Sweep NURBS*", "PRIMEIRA_PARTE_AAAAAA:Primeiro_atooooooo:Lathe NURBS*", "PRIMEIRA_PARTE_AAAAAA:Primeiro_atooooooo:Rura", "PRIMEIRA_PARTE_AAAAAA:Primeiro_atooooooo:Walec", "PRIMEIRA_PARTE_AAAAAA:Primeiro_atooooooo:Torus" },
            Text = "Humphry Davy criou a lâmpada em 1815, a pedido da Society for Preventing Accidents in Coal Mines, " +
                   "criada após um grave acidente na mina de Felling, em 1812.\n\n" +
                   "Servia para iluminar o interior das minas com menos risco de explosão e para detectar gases perigosos " +
                   "pela mudança na chama."
        },
        new Entry
        {
            Id = "pintura_revolucao", Title = "Pintura sobre a revolução", Era = FirstEra,
            Objects = new[] { "Revolução:Vishhhh:Primeiro_atooooooo:pasted__pCube2" },
            Text = "A pintura simboliza a raiva dos trabalhadores diante da tecnologia das máquinas, que trazia muito " +
                   "desemprego e desigualdade, e mostra o momento em que eles vão atacar uma fábrica."
        },
        new Entry
        {
            Id = "engrenagens", Title = "Engrenagens", Era = FirstEra,
            // Ato 1: duas engrenagens, cada uma no seu totem (viram duas peças com a mesma descrição).
            Objects = new[] { "PRIMEIRA_PARTE_AAAAAA:Primeiro_atooooooo:Solid_Gear_*" },
            Text = "As engrenagens existem há muito tempo, mas foi na primeira era da Revolução Industrial que passaram a " +
                   "ser produzidas em ferro fundido. Dois nomes se destacam pela forma como as usaram: James Watt, que usou " +
                   "engrenagens em suas máquinas a vapor, como o sistema “sol e planeta”, para converter o " +
                   "movimento de vaivém em rotação; e Henry Maudslay, que aperfeiçoou o torno mecânico por volta de 1800, " +
                   "permitindo fabricar peças metálicas, como engrenagens, com muito mais precisão.\n\n" +
                   "Servem para transmitir movimento e força entre eixos, de uma parte da máquina para outra, e para alterar " +
                   "a velocidade: engrenagens de tamanhos diferentes a aumentam ou reduzem."
        },
        new Entry
        {
            Id = "descarocador", Title = "Descaroçador de algodão", Era = FirstEra, Objects = new string[0],
            Text = "Uma máquina para separar as sementes das fibras de algodão. Foi construída por Eli Whitney em 1793 para " +
                   "acelerar o processamento do algodão, alimentando a indústria têxtil. Ficava em fazendas e usinas de " +
                   "beneficiamento no sul dos EUA."
        },
        // ------------------------------------------------------------------ segunda era
        new Entry
        {
            Id = "telegrafo", Title = "Telégrafo", Era = SecondEra,
            Objects = new[] { "Segundo_ato:Telegraph" },
            Text = "O telégrafo foi criado em 1830, na primeira era da revolução, mas só se popularizou por volta de 1870, " +
                   "na segunda. Enviava telegramas em código Morse a longa distância, com notícias, preços de mercado e " +
                   "ordens militares, que eram decodificados por um telegrafista e repassados aos jornais."
        },
        new Entry
        {
            Id = "telefone", Title = "Telefone", Era = SecondEra,
            Objects = new[] { "Segundo_ato:telephone", "Segundo_ato:Base", "Segundo_ato:Buttons", "Segundo_ato:Trim" },
            Text = "Criado em 1876 por Alexander Graham Bell, era usado sobretudo no comércio, pois no começo o aparelho e a " +
                   "assinatura eram caros. Quem mais lucrava com a rapidez eram as empresas, que fechavam pedidos e " +
                   "acertavam entregas sem esperar carta ou mensageiro."
        },
        new Entry
        {
            Id = "roupa_trabalhadora", Title = "Roupa de uma trabalhadora", Era = SecondEra,
            Objects = new[] { "Segundo_ato:VictorianDressSvetlana", "Segundo_ato:Hongsaek_Ut_chima_Mesh1",
                              "Segundo_ato:sala_da_segunda_revolução:ManequimFeminino" },
            Text = "Roupas usadas pelas trabalhadoras da indústria têxtil."
        },
        new Entry
        {
            Id = "roupa_infantil", Title = "Roupa de um trabalhador infantil", Era = SecondEra,
            Objects = new[] { "Segundo_ato:maya_base_clhid_novo:LongPants_Business:pants", "Segundo_ato:maya_base_clhid_novo:SportsJacket1:SportsJacket",
                              "Segundo_ato:maya_base_clhid_novo:obj9", "Segundo_ato:maya_base_clhid_novo:polySurface3" },
            Text = "Naquela época, o trabalho infantil era muito comum e obrigatório para a sobrevivência das famílias."
        },
        new Entry
        {
            Id = "roupa_guardas", Title = "Roupa dos guardas", Era = SecondEra,
            Objects = new[] { "Segundo_ato:guarda:polySurface34" },
            Text = "Este era o uniforme dos guardas."
        },
        new Entry
        {
            Id = "maquina_escrever", Title = "Máquina de escrever", Era = SecondEra,
            Objects = new[] { "Segundo_ato:typewriter" },
            Text = "Em 1868, Christopher Latham Sholes, Carlos Glidden e Samuel Soule criaram a primeira máquina de escrever " +
                   "prática. Ela servia para escrever textos de forma mecânica, com letras uniformes, legíveis e rápidas, " +
                   "substituindo a escrita à mão. Era muito usada em escritórios, jornais e bancos."
        },
        new Entry
        {
            Id = "martelo_vapor", Title = "Martelo a vapor", Era = SecondEra,
            Objects = new[] { "Segundo_ato:nasmythSteamHammer" },
            Text = "Em 1842, James Nasmyth fabricava esta máquina em sua empresa, a Nasmyth, Gaskell and Company. O martelo " +
                   "a vapor servia para forjar peças enormes de ferro e aço, que os martelos movidos por força humana não " +
                   "conseguiam fazer: peças de locomotiva, chapas de blindagem, componentes de máquinas pesadas e pontes.\n\n" +
                   "Ficava em grandes fábricas e oficinas de forja. Foi criado na primeira revolução, mas só se popularizou " +
                   "na segunda, com a expansão do aço."
        },
        new Entry
        {
            Id = "tear_manual", Title = "Tear manual de madeira", Era = SecondEra,
            Objects = new[] { "WEAVING MACHINE" },
            Text = "Esta máquina não tem um único ano de construção: os primeiros teares surgiram por volta de 5000 a.C. " +
                   "O que vemos aqui é o de 1804.\n\n" +
                   "Serve para tecer, entrelaçando fios longos com fios transversais para formar tecidos como algodão, lã, " +
                   "linho e seda."
        },
        // ------------------------------------------------------------------ terceira era
        new Entry
        {
            Id = "fita_cassete", Title = "Fita cassete", Era = ThirdEra,
            Objects = new[] { "Segundo_ato:Object001", "Segundo_ato:Object002", "Segundo_ato:Object003" },
            Text = "A fita cassete foi criada pela empresa holandesa Philips, sob a liderança do engenheiro Lou Ottens, e " +
                   "apresentada em 1963. Serve para gravar e reproduzir som.\n\n" +
                   "Era tocada em toca-fitas domésticos e aparelhos de som; em walkmans (a partir de 1979), para ouvir música " +
                   "na rua; e em escritórios e redações, nos gravadores de voz."
        },
        new Entry
        {
            Id = "celular", Title = "Primeiro celular e o mais famoso", Era = ThirdEra, Objects = new string[0],
            Text = "O primeiro celular portátil foi desenvolvido pela empresa americana Motorola, sob a liderança do " +
                   "engenheiro Martin Cooper. Servia para fazer e receber ligações de voz sem fio, em qualquer lugar com " +
                   "cobertura, e era usado por executivos, empresários e profissionais de alto poder aquisitivo, que " +
                   "precisavam estar sempre acessíveis.\n\n" +
                   "O outro objeto é o Nokia 3310, lançado em 2000. Tornou-se um dos celulares mais vendidos da história e " +
                   "ficou conhecido pela resistência. As funções são as mesmas do primeiro."
        },
        new Entry
        {
            Id = "computador", Title = "Primeiro computador", Era = ThirdEra,
            Objects = new[] { "Segundo_ato:Cube.027" },
            Text = "Foi criado pela Apple, fundada em 1976 por Steve Jobs e Steve Wozniak, nos Estados Unidos. O Apple II, " +
                   "lançado em 1977, foi um dos primeiros computadores vendidos.\n\n" +
                   "Servia para escrever textos, como cartas e relatórios; fazer planilhas e cálculos; rodar jogos e " +
                   "programas educativos; e programar na linguagem BASIC."
        },
    };
}
