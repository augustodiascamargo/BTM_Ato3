# Comparação dos Atos 1, 2 e 3: UI, HUD e mecânicas

Este relatório compara os três atos no estado atual da branch `projeto-completo`.

A documentação do time (Documentações_do_Time_5.docx) é um briefing do cliente:
- público de 18 a 80 anos;
- escopo médio, 6 meses;
- tema "mudança pessoal";
- referências Cyberpunk 2077 e Civilization.

Ela não define regras de UI nem de mecânica. Por isso, a regra usada aqui foi: **o que está melhor em um ato vira o padrão dos outros**. Os pontos marcados com **DECIDIR** precisam da escolha de vocês.

## 1. O que já está igual nos três atos

| Elemento | Padrão comum | Onde fica |
|---|---|---|
| Tela de derrota / morte | Folha do inventário do Ato 1, com "Tentar novamente" e "Menu inicial" | `BTMComum/.../BTMDefeatScreen.cs` |
| Menu de pausa (Esc) | Mesma folha, nos três atos | `BTMComum/.../BTMPauseMenu.cs` |
| Tela de carregamento entre atos | Uma só | `BTMComum/.../BTMLoadingScreen.cs` |
| Selo de interação ("E · Pegar") | Selo do Ato 3 sobre o objeto, nos três atos | `Act3InteractMarker` |
| Objetivo | TAB mostra ou esconde o objetivo, nos três atos | — |
| Fúria | Enche com golpes e é ativada com R (Atos 1 e 3) | — |
| Trava de mira | Botão do meio do mouse (Atos 1 e 3). No Ato 3, o Q (esquiva) não mexe mais na trava | — |
| Apresentação de combate | Câmera passando pelos guardas e pelo herói, depois "LUTE!" (Atos 1 e 3) | `Act3CombatIntro` |
| Cartão de comandos de combate | Novo cartão comum. Ato 1: antes da luta. Ato 3: na primeira onda | `BTMCombatControls` |
| Campo de visão das câmeras | Cone vermelho em gradiente (Atos 1 e 2) | `BTMVisionCone` |
| Sons | Passos (concreto no museu, metal na fábrica), murmúrio no museu e ambiente de máquinas. Antes só o Ato 1 tinha som | `GameAudio` + `BTMActAudio` |
| Leitura de cartas e listas | Folha do inventário com "E · VOLTAR" | `PickupToastUI` |
| Telas de fim de ato | Folha comum. O fim do Ato 2 foi refeito neste estilo, com a arte do espelho da HUD | — |
| Museu | O Ato 2 usa a mesma atmosfera do Ato 1 (cor, névoa, luz ambiente) e os mesmos seguranças (`Guarda` / `Guarda2`) | `SceneVisualPolish` |

## 2. Diferenças que ainda existem

### 2.1 HUD (vida, personagem, câmera) — **DECIDIR**

- **Ato 1** usa a arte `OfficialHUD`:
  - moldura com o rosto do Ethan / da Elisa;
  - barra de vida;
  - ícone de câmera.
- **Ato 2** mistura as duas artes:
  - moldura e vida `OfficialHUD` (`Act2OfficialHUD`);
  - painéis, fonte e caixas de madeira do Ato 3 (`Act2UiStyle`).

  É por isso que o print da fábrica do Ato 2 parece outro jogo.
- **Ato 3** usa a arte `HUD/`, desenhada depois:
  - orbe de vida;
  - caixa de madeira;
  - espelho indicador.

As duas artes são do time e as duas funcionam. Para ter um visual só, escolham uma:

- **Opção A, tudo na arte do Ato 3 (`HUD/`).** É a mais nova e combina com a fúria e o espelho. O Ato 1 e o Ato 2 precisam de um HUD novo, e o validador do Ato 1 precisa ser ajustado.
- **Opção B, tudo na arte do Ato 1 (`OfficialHUD`).** É a que aparece na maior parte do jogo (dois atos). O Ato 3 perde a arte nova.

Minha sugestão é a **A**, porque a arte do Ato 3 é a mais completa. Não mudei nada ainda porque a troca é grande e afeta o validador do Ato 1.

### 2.2 Caixas de diálogo

| Ato | Sistema |
|---|---|
| Ato 1 | `MuseumDialogueUI`: balão com nome, texto letra a letra e som de "blip" |
| Ato 2 | `PickupToastUI.ShowSpeech`: folha de papel, sem som |
| Ato 3 | `Act3Cards`: cartelas de cinema na parte de baixo da tela |

Sugestão:
- conversas com NPCs (Atos 1 e 2) no balão do Ato 1, com som;
- cenas de história (Ato 3 e aberturas) nas cartelas.

Esta mudança ainda não foi feita. **DECIDIR** se querem.

### 2.3 Combate

| Comando | Ato 1 | Ato 3 |
|---|---|---|
| Atacar | Clique esquerdo | Clique esquerdo (com salto e combo) |
| Defender | Clique direito (segurar) | Clique direito (defende e contra-ataca) |
| Esquivar | Q + direção | Q + direção |
| Golpe especial | — | F |
| Fúria | R | R |

O Ato 2 não tem combate. No museu, os socos foram desligados nesta versão. A fábrica já não tinha.

O Ato 3 tem mais golpes porque é o clímax. A diferença é intencional e o cartão de comandos mostra isso.

### 2.4 Furtividade

| Ato | Sistema |
|---|---|
| Ato 1 (infiltração) | Câmeras com cone vermelho. Ser visto recomeça a fase automaticamente |
| Ato 2 | Medidor de suspeita. Ser flagrado abre a tela de derrota com "Tentar novamente" |
| Ato 3 | Guardas com visão. Ser visto dispara o alarme e o combate |

As três regras são diferentes, mas cada uma combina com o seu ato.

Ajuste feito agora no Ato 2:
- os guardas só encaram o jogador quando ele faz algo suspeito (correr, examinar, pegar o pertence);
- eles encaram por no máximo 2,5 s e depois voltam à ronda por 6 s.

Antes, eles travavam o olhar e não deixavam investigar.

## 3. Correções desta rodada

**Ato 3**
- Trava de mira: o Q da cena alternava a trava a cada esquiva. Agora só o botão do meio controla a trava. Sem guarda por perto, aparece um aviso.
- "Cutscene azul": era o Unity compilando shaders na hora (o Editor pinta de ciano). A cutscene e a tela de carregamento agora esperam a compilação terminar.
- Espelho da fuga:
  - antes surgia do nada no meio do caminho da porta;
  - agora fica na parede ao lado da porta desde o início, apagado;
  - ele acende quando os trabalhadores estão salvos.
- Morte: aparece só a tela de derrota comum, sem o aviso repetido "Pressione R".

**Ato 2**
- Guardas: encaram menos (ver 2.4) e usam os modelos do Ato 1.
- Socos desligados no museu.
- O bloco marrom no chão virou o quepe do guarda sobre uma mesinha.
- A mesa do posto sempre existe: o objetivo manda ler a lista "sobre a mesa".
- Fim do Ato 2 no estilo das outras telas.
- Sons.

**Ato 1**
- Máquinas de fiar, cadeiras e pias da fábrica agora têm colisão.
- Novo cartão de comandos antes do primeiro combate, com 5 s para ler.

**Geral**
- Orçamento de sombras: só as luzes mais fortes projetam sombra. Isso resolve o aviso "Reduced additional punctual light shadows resolution…" e alivia PCs fracos. No modo gráfico "Baixa" ficam ainda menos sombras.

## 4. O que ainda depende de vocês

1. **Menu inicial do Ato 1.**
   - A imagem original do menu (foto do espelho, 2020×1238) não está no repositório. O arquivo `Assets/Resources/MenuFrameBackdrop.png` de hoje é a moldura bege do Ato 3.
   - Preciso do `Assets/Resources/MenuFrameBackdrop.png` do zip do Ato 1 que estava no PC antigo. Coloquem no repositório ou mandem aqui que eu ligo de volta.
2. **HUD única:** opção A ou B (seção 2.1).
3. **Diálogos:** unificar ou não (seção 2.2).
4. **"Câmera e mapa do Ato 2 bugados na parte da fábrica":**
   - a validação da Segunda Parte passou (0 falhas);
   - preciso de um print ou da descrição de onde acontece (sala, momento) para corrigir.
