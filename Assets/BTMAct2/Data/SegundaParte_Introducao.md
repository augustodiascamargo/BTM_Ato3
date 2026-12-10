# Introdução de Elisa

Cena: Assets/BTMAct2/Scenes/Segunda Parte.unity.

Pode ser aberta diretamente e executada com Play. A conclusão de encerrar_dia no museu carrega esta cena pelo caminho completo. Não depende de inventário ou objetos da cena anterior.

A cutscene é uma composição animada de mesa, cartas, mão estilizada e diário, ainda sem personagem 3D ou voz. Espaço avança cada trecho e entra na gameplay ao terminar. F5 permite ir diretamente à gameplay durante a introdução. Textos das páginas são redação provisória baseada nos temas fornecidos: mudança, planos, desejos e esperança de resultados.

Ordem canônica: escrever cartas e iniciar diário; entregar cartas aos trabalhadores; furtividade no mezanino para alcançar os responsáveis por levá-las a outras fábricas; salto de sete dias; conversa pelo espelho de mão sobre ataque, colar e posto de Ethan; ataque na noite seguinte. Ser pega no mezanino será game over.

## Base jogável das cartas

O prefab Act2_PlayerRig fornece movimentação, câmera, agachar, corrida por alternância e interação. Elisa usa provisoriamente o humanoide existente com cor verde; trabalhadores usam amarelo e o guarda vermelho, com o controller de repouso/caminhada já existente. Não são os modelos finais dos personagens.

Fábrica temporária com área de bater ponto, máquinas, linhas e mezanino elevado ligado por rampa. A planta definitiva da fábrica não foi fornecida: esta disposição é apenas uma base de desenvolvimento. Há três destinatários provisórios: dois no piso inferior e um no mezanino, responsável por levar cartas a outras fábricas. Não foram definidos nomes, biografias ou conteúdo final das cartas. Os dois primeiros podem receber as cartas em qualquer ordem; depois fica disponível o terceiro.

E entrega uma carta por destinatário, remove a carta do inventário e atualiza o objetivo. I consulta as cartas restantes e o diário. Três entregas concluem esta missão. Na área elevada, um guarda patrulha entre pausas; linha de visão sem cobertura causa game over imediatamente, conforme roteiro. Caixas bloqueiam a visão, Ctrl agacha. R no game over ou após as entregas reinicia diretamente a gameplay, sem repetir a introdução. Progresso apenas por tentativa, sem salvamento em disco.

## Encerramento após as entregas

Ao entregar a terceira carta e fechar a resposta com E, a fábrica fica com os controles e patrulhas parados. Uma transição mostra a conclusão das cartas, depois "Sete dias depois" e a conversa pelo espelho de mão. Espaço avança uma cartela ou fala por toque. Elisa pede que Ethan mantenha o colar por perto; ele informa o turno noturno e pede que ela permaneça no posto dele caso troquem de corpo. Ela concorda. A sequência termina indicando o ataque na noite seguinte. R permite rejogar a missão das cartas.

F6 durante a introdução abre apenas a prévia desse encerramento, sem simular entregas ou alterar o inventário. F5 continua abrindo a gameplay. O espelho é uma representação gráfica com cabo, sem espelho de parede. Não há voz ou animação facial nesta versão.

Os detalhes operacionais do ataque ainda não foram definidos pelo autor: por isso a conversa implementa somente os acordos conhecidos, sem inventar alvos, funções ou estratégia. O combate/ataque ainda não é jogável. Compilação C# verificada; apresentação, circulação, animações e equilíbrio ainda precisam de teste no Play Mode.
