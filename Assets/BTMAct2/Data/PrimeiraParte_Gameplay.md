# Primeira parte — base jogável

## Percurso

1. Assumir o posto na Sala das Revoltas (mesa próxima da entrada).
2. Após a mudança narrativa para Elisa no corpo de Ethan, ler a lista no posto.
3. Examinar os três expositores da sala, em qualquer ordem. E inicia uma busca de 4 segundos; afastar-se, abrir um painel ou ser visto cancela somente a tentativa atual. Pontos concluídos permanecem registrados durante esta partida.
4. Após o retorno de Ethan, conversar pelo espelho de mão à esquerda da sala.
5. Ouvir a faxineira no Corredor 1.
6. Conversar com cada um dos três guardas: Corredor 3, Sala das Revoltas e guarda da segurança posicionado na segunda sala da R.I. O posicionamento é exclusivo do mapa provisório.
7. Examinar/coletar o objeto pessoal sobre o suporte na segunda R.I. sem ser visto. A recompensa entra no inventário antes de concluir a tarefa e o visual do objeto desaparece.
8. Voltar ao espelho para a conversa final sobre o medo de Ethan, as cartas e os sete dias de preparação.
9. Voltar ao Corredor 3 e interagir com o ponto de saída. Exibe conclusão da primeira parte. R reinicia esta parte.

E interage; T abre tarefas com os pontos e guardas já consultados; I abre inventário; Ctrl alterna agachamento; Shift alterna corrida. Indicadores dourados pequenos identificam os alvos da etapa atual. Os indicadores de busca só aparecem a até 3,5 metros. As legendas de localização continuam independentes.

## Furtividade

Os guardas percorrem rotas pelo NavMesh gerado sobre o mapa provisório, alternando caminhada e repouso, sem agressão ou dano. Paredes bloqueiam a visão; agachar reduz o alcance de percepção. Investigações e coleta são bloqueadas/interrompidas ao serem observadas. Procurar cobertura e aguardar outra janela permite tentar novamente sem perder as tarefas concluídas. O armário do banheiro também oculta o jogador.

## Limites narrativos e técnicos

- Três pontos examináveis são uma configuração provisória de gameplay. Não constituem três pistas canônicas: o conteúdo das descobertas ainda depende do autor.
- O objeto continua genérico; tipo, proprietário específico e motivo da faxineira não foram inventados.
- A troca para Elisa representa o controle narrativo do mesmo corpo de Ethan; não inclui transição para a fábrica nem duração canônica.
- A saída encerra esta parte. Não carrega uma cena da fábrica, que ainda não está implementada no build. Os sete dias não são pulados antes da missão das cartas de Elisa.
- O progresso vive nesta partida, sem salvamento em disco. R reinicia os objetivos e inventário.
- Compilação C# verificada usando o compilador e referências instalados do projeto Unity. Percurso e equilíbrio de furtividade ainda precisam de avaliação no Play Mode.

## Arquivos alterados nesta implementação

- Scripts/Missions/Act2MissionFlow.cs: busca temporizada, tarefas, recompensas e conclusão.
- Scripts/Missions/Act2MissionInteractable.cs: alvos ativos e remoção visual de coletáveis.
- Scripts/Interaction/MuseumGuard.cs: visão reutilizável, oclusão e ronda visual.
- Scripts/Act2StealthMeter.cs: barra visível e suspensão durante painéis.
- Scripts/Act2Inventory.cs: concessão de recompensa sem abrir um segundo painel.
- Scripts/Act2TemporaryMuseumBlockout.cs: pontos de busca, saída, posicionamento dos guardas e vitrines.

Nenhuma cena ou asset do mapa original foi excluído.

## Ajuste de dificuldade e HUD

Guardas enxergam até 10 metros (8,5 agachado), com campo de visão de 110 graus. Mantêm atenção na última posição vista por 2,5 segundos. Correr acumula suspeita mais rápido; a suspeita começa a cair após 1,5 segundo fora de vista e bloqueia buscas acima de 35%. As tentativas interrompidas reiniciam, preservando objetivos concluídos.

O medidor de suspeita fica abaixo da integridade (192 unidades abaixo do topo). O painel de missão também foi deslocado para baixo, deixando o topo central para a legenda do ambiente.

## Patrulhas com pausas

### Conversas pelo espelho de mão

As duas conversas com Elisa mantêm o tempo e as patrulhas ativos. A leitura tem mínimo de cinco segundos antes de fechar com E. Qualquer guarda a até seis metros pode ouvir, inclusive de costas; paredes e esconderijos bloqueiam a detecção. Se ouvir, a conversa é cancelada sem concluir a tarefa e o guarda se aproxima da posição ouvida pelo NavMesh a 3,5 m/s, questiona Ethan e retorna à ronda após uma pausa. Sem combate ou game over; aguarde o afastamento e tente novamente. Aproximação limitada a oito segundos para não travar a missão por obstáculos. A animação reutiliza a caminhada acelerada, ainda sem um clipe específico de corrida. Falas de abordagem são provisórias.

O bônus de suspeita de 75% continua exclusivo do guarda que testemunhou a troca de corpo; ouvir o espelho não concede esse bônus.

### Flagrantes e derrota provisória

A regra de derrota substitui a ausência de game over descrita acima. Três flagrantes no turno encerram a tentativa. Conta como flagrante: encher a barra de suspeita, testemunhar uma troca ou ouvir uma tentativa de conversa pelo espelho. Visão contínua com a barra cheia conta uma vez; outro flagrante visual só é armado após pelo menos três segundos fora de vista e suspeita abaixo de 25%. O contador não é apagado ao mudar de objetivo.

Se o mesmo guarda testemunhar a troca e ouvir o espelho, a derrota ocorre mesmo antes do terceiro flagrante. Guardas diferentes não compartilham essa memória. Sem combate: painel de game over na própria cena, motivo e R para reiniciar toda a fase. A animação de troca termina antes da exibição do painel, quando aplicável.

A taxa de suspeita cresce progressivamente até 3x a 1,5 metro, retornando a 1x no limite da visão. Na etapa do objeto pessoal recebe mais 35%. O bônus individual de 75% do observador da troca continua acumulando com esses fatores. A visão testa tronco e cabeça: uma vitrine baixa não oculta a cabeça exposta, mas paredes completas continuam bloqueando. Valores iniciais ainda precisam de avaliação no Play Mode.

MuseumPassiveGuard reutiliza o sistema de navegação existente. Velocidade inicial: 1,25 m/s; aceleração: 2,2; pausas entre 2,3 e 4,7 segundos, com inícios diferentes por guarda. Ao ver o jogador durante a furtividade, o guarda observa por 2,2 segundos e depois retoma a ronda, com intervalo entre reações. Não persegue nem ataca.

Rotas: circuito no Corredor 3; perímetro da Sala das Revoltas; saída e retorno entre segunda R.I. e Corredor 2. Paredes e móveis são considerados no cálculo de caminho. Diálogos, inventário e troca de corpos suspendem a ronda. O controller Act2_Guard_Idle agora mistura repouso e caminhada pela velocidade real.

Alterados: Scripts/AI/MuseumPassiveGuard.cs; Scripts/Interaction/MuseumGuard.cs; Scripts/Act2TemporaryMuseumBlockout.cs; Animations/Act2_Guard_Idle.controller. Compilação C# passou; navegação, animação e equilíbrio ainda exigem conferência no Play Mode.
