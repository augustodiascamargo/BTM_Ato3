# Tarefa: modelos reais da Elisa/Ethan + cutscene 3D do museu

Leia antes o `CLAUDE.md`. Trabalhe **por fases**, na ordem. No fim de cada fase: compile, confira o Console (zero erros), valide e me mostre um resumo curto do que mudou e do que eu devo testar. **Não pule para a fase seguinte se a anterior estiver quebrada.**

## Objetivo
1. Na **fábrica (metalurgia)**, a personagem jogável passa a usar o modelo real da **Elisa**, no lugar do boneco `HumanF_Dummy`.
2. O **museu** deixa de ser só texto em cartelas: vira uma **cutscene 3D de verdade**, com o modelo do **Ethan**, os **3 guardas do museu** e a **faxineira** atuando, câmeras cortando entre planos e legendas embaixo.
3. Ficar fácil para o time mexer depois: mudar falas, tempos e câmeras sem programar.

## Modelos (pasta `ModelosParaRig/`)
| Arquivo | Uso | Situação analisada |
|---|---|---|
| `Elisa.fbx` | jogadora na fábrica | 1 malha, ~17 mil vértices, 8 materiais, pose em T, ~1,75 m (unidade cm) |
| `Ethan.fbx` | protagonista no museu | 9 malhas (corpo, olhos, sobrancelhas, cabelo...), 5 materiais |
| `GuardaMuseu1.fbx`, `GuardaMuseu2.fbx`, `GuardaMuseu3.fbx` | guardas do museu | 31, 10 e 17 malhas. O 3 parece estar em outra escala |
| `Faxineira.fbx` | "Funcionária" que confere o catálogo | 12 malhas, avental |

**Importante:** nenhum dos arquivos originais tem esqueleto (sem ossos, sem skin), então sozinhos não aceitam animação. Por isso existe a Fase 0, feita por mim no Mixamo. Os arquivos rigados vão estar em `ModelosParaRig/Rigados/` com o mesmo nome. Algumas texturas são referências externas (caminhos de outro PC) e podem não vir junto. Liste as que faltarem.

---

## Fase 0 — (eu faço, manual) Rig no Mixamo
Se `ModelosParaRig/Rigados/` estiver vazia, **pare e me lembre** destes passos:
1. Entrar em mixamo.com (conta Adobe gratuita) → **Upload Character** → enviar o FBX.
2. Se o modelo aparecer deitado ou de lado, girar na tela de orientação. Marcar queixo, pulsos, cotovelos, joelhos e virilha. Esqueleto **Standard (65)**.
3. **Download** → Format **FBX for Unity**, **Pose: T-pose**, **With Skin**. Salvar em `ModelosParaRig/Rigados/<MesmoNome>.fbx`.
4. (Opcional, deixa a cutscene melhor) Baixar animações do Mixamo **Without Skin**, FBX for Unity, em `ModelosParaRig/Rigados/Animacoes/`: *Getting Up*, *Looking Around*, *Talking*, *Arguing*, *Pointing*, *Hands Behind Back* (ou *Standing W/ Hands Cuffed*), *Walking*, *Sitting Idle*, *Reading* (sentado) e *Sad Idle*.

## Fase 1 — Importar os personagens
- Copiar os rigados para `Assets/BTMAct3/Modelos/Personagens/<Nome>/`.
- ModelImporter: **Animation Type = Humanoid** (Avatar criado do próprio modelo), sem câmeras e luzes, escala correta. Verificar se o Avatar é válido (todos os ossos obrigatórios mapeados).
- Materiais URP Lit: extrair as texturas embutidas (dos rigados e, se o Mixamo tiver perdido alguma, dos originais em `ModelosParaRig/`) e ligar por remap, no estilo de `Act3MapMaterials`. Corrigir transparência de cabelo, franja e cílios (alpha clip). Fazer isso por um script de Editor reaproveitável, com menu "Beyond The Mirror/Ato 3/5. Importar personagens".
- Criar um prefab por personagem em `Assets/BTMAct3/Prefabs/Personagens/` com Animator + `Act3CharacterFit`.
- Testar cada prefab tocando `HumanM@Idle01` / `HumanF@Idle01` e `Walk01_Forward` do Kevin Iglesias. Capturar uma imagem dos 6 lado a lado para eu ver (proporção, altura, texturas).

## Fase 2 — Elisa na fábrica
- No `Act3Builder` (para valer quando a cena for recriada) e na cena atual: trocar o visual do `Act3_PlayerRig (Elisa)` pelo modelo da Elisa, **mantendo**:
  - o `Act3_Jogador.controller` (combo, defesa, dano);
  - o `Act3Combat` (pose de defesa por ossos humanoides);
  - o `PlayerPickup` (posição de segurar baseada na cabeça) e o `PlayerController`, `Act3Dodge`, `Act3LockOn`, `Act3AimFacing`;
  - colisor e altura, ajustando por `Act3CharacterFit`.
- Depois do alarme o Ethan controla o corpo da Elisa, então **o modelo continua o da Elisa**. Se ajudar, um efeito leve mostra a troca (um brilho azul rápido, ou um tom no HUD). Ver o que `Act3Character.Apply` faz hoje com a aparência e adaptar.
- Saia longa: conferir se não atravessa as pernas em andar, socar e esquivar. Se atravessar muito, ajustar os pesos ou avisar.
- Testar em Play: andar, agachar, pegar e arremessar, sabotar, socar, defender (braços na frente do rosto) e esquivar. Mandar capturas.

## Fase 3 — Ferramenta de cutscene 3D (reaproveitável)
- Instalar **Cinemachine 3.x** (`com.unity.cinemachine`).
- Criar, em `Assets/BTMAct3/Scripts/Cutscene/`:
  - **Trilha de Legenda** (Timeline custom track/clip): personagem + fala na parte de baixo da tela, no mesmo visual de `Act3Cards`, editável no Inspector de cada clip.
  - **Atores**: um jeito simples de fazer um personagem andar de A até B (com animação de andar e virando para o destino), olhar para alguém (cabeça por LookAt IK) e tocar uma animação (Animation Track).
  - Barras de cinema (letterbox), fade de entrada e saída, e **pular cutscene** segurando Espaço ou Esc (com indicação na tela).
  - Jogabilidade pausada e cursor escondido durante a cutscene.
- Manter o modo antigo (cartelas) como **plano B**: se a Timeline faltar, o `Act3Ending` usa as cartelas.

## Fase 4 — Cutscene do museu (cena `Act3_Museu_Cutscene`)
Usar as falas atuais de `Act3Ending.museumLines` e `finalLines` (o time pode mudar). Roteiro de planos sugerido, ajuste o que ficar melhor:
1. **Despertar** — fade do preto. Close no Ethan caído no chão perto da vitrine do espelho (`espelho:Espelho`), que agora está **partido** (rachadura no vidro ou duas metades). Ethan se levanta (*Getting Up*, se houver) e olha o espelho.
2. **Os guardas chegam** — plano aberto do corredor. Os 3 guardas do museu entram andando rápido. Guarda 1 aponta e fala ("O que você fez, Ethan?!").
3. **Levado para os fundos** — câmera acompanhando: guardas dos lados do Ethan, andando até uma sala dos fundos (escolher uma sala do mapa do Ato 2 que sirva).
4. **Interrogatório** — Ethan parado ou sentado. A **faxineira** (a "Funcionária") confere um catálogo ou prancheta e fala das peças que apareceram no dia do roubo. Plano e contraplano entre quem fala. Mostrar o espelho e o colar (`colar:*`) na vitrine num inserto.
5. **Liberado** — guarda fala "Sem provas...". Ethan sai andando, com o espelho quebrado no bolso.
6. **Final (dias depois)** — corte com fade. Ethan na **biblioteca de documentos** do museu: procurar no mapa do Ato 2 um canto com livros ou estantes. Se não houver, montar um canto pequeno com props. Ethan pega o **diário de Elisa** (um caderno simples) e lê; as frases do diário aparecem como legenda "Elisa (diário)". Último plano: o reflexo no vidro da vitrine, só o Ethan. Fade, tela "BEYOND THE MIRROR — Fim." e volta ao menu (`MenuInicial`, se estiver no Build).
- Remover ou esconder da cena os guardas antigos do Ato 2 que não fazem parte, e a câmera giratória antiga.
- Duração total entre 2 e 3 minutos. Tempo das legendas proporcional ao tamanho da fala (mínimo de 2,5 s).
- Luz: manter o clima noturno do museu. Iluminar bem o rosto do Ethan nos closes (luz de recorte), sem passar de 4 luzes com sombra.

## Fase 5 — Conferência
- Atualizar "3. Validar Ato 3" para checar: prefabs dos personagens com Avatar válido, Timeline do museu presente e ligada, cena do museu no Build.
- Rodar a fase inteira: fábrica → espelho → museu → final. Capturar uma imagem de cada plano da cutscene e me mostrar.
- Atualizar o `CLAUDE.md` com o que foi criado (pastas, menus, como editar falas e câmeras).

## Critérios de pronto
- Zero erros no Console e `ACT3_VALIDATION_OK`.
- Elisa jogável com todas as ações do Ato 3 funcionando como antes.
- Cutscene do museu 3D, com cortes de câmera, personagens se mexendo, legendas e opção de pular, terminando no fim do Ato.
- Nada do Ato 2 (`Act2_Area01_Museu`) quebrado.
