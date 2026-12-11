# Beyond The Mirror — contexto para o Claude Code

Jogo 3D em Unity feito em equipe. **Este projeto cuida só do Ato 3.** Responda e comente código em português.

## Ambiente
- Unity **6000.5.6f1**, **URP 17.5**, Windows.
- Pacotes relevantes: `com.unity.timeline` (instalado), `com.unity.pipeline` 1.0.1 (CLI/MCP da Unity), Input System + `Input` antigo (os scripts usam `Input.GetKey`), TextMeshPro (via uGUI).
- Cinemachine **não** está instalado.
- O Editor normalmente fica aberto. Para comandar a Unity, use o CLI `unity` (ex.: `unity status`, `unity command ...`) ou o servidor MCP da Unity, se estiver registrado nesta sessão (`unity mcp --help`). Depois de mudar scripts, espere a recompilação e confira o Console antes de seguir.

## Estrutura
- `Assets/Scripts/` — scripts do **time** (Ato 2 / base): `PlayerController`, `PlayerPickup`, `PlayerHealth`, `CameraController`, `EnemyAI`, `JournalUI`... **Só altere se for necessário e de forma mínima**, sem quebrar o Ato 2.
- `Assets/BTMAct3/` — tudo do Ato 3:
  - `Scripts/Missions/Act3Mission.cs`: roteiro jogável da metalurgia (intro → sabotagem de 4 martelos → alarme/troca para Ethan → 2 ondas → escolta → espelho → carrega o museu).
  - `Scripts/Missions/Act3Ending.cs`: toca a cutscene 3D do museu (campo `cutscene`) e depois "BEYOND THE MIRROR — Fim."; sem cutscene, cai no modo antigo de cartelas. As falas estão em `museumLines` e `finalLines` (o construtor da cutscene lê daqui).
  - `Scripts/Player/`: `Act3Character` (troca Elisa/Ethan no mesmo corpo), `Act3Combat` (combo + pose de defesa por ossos humanoides em `LateUpdate`), `Act3Defense`, `Act3Dodge`, `Act3Fury`, `Act3LockOn`, `Act3AimFacing`.
  - `Scripts/AI/FactoryGuardAI.cs`, `Scripts/Interaction/` (`BreakableMachine`, `EscortWorker`, `Act3MirrorPoint`), `Scripts/Core/` (`Act3Juice`, `Act3Noise`, `Act3CharacterFit`, `Act3ParticleLook`), `Scripts/UI/` (`Act3Hud`, `Act3Cards`, `Act3Waypoint`).
  - `Editor/Act3Builder.cs`: menu **Beyond The Mirror/Ato 3/** — "1. Criar cena da metalurgia", "2. Criar cena do museu (cutscene)", "3. Validar Ato 3". `Act3AnimationBuilder` (menu "4. Criar animações de combate") gera `Act3_Jogador.controller` e `Act3_Guarda.controller`. `Act3MapLayout` e `Act3MapMaterials` montam o mapa `Modelos/Metalurgia/Metalurgia.fbx`.
  - Cenas: `Scenes/Act3_Fabrica_Metalurgia.unity` e `Scenes/Act3_Museu_Cutscene.unity`. O museu é **gerado por código** (`Editor/Cutscene/Act3MuseumCutsceneBuilder.cs`, menu "2.") no mesmo mapa do Ato 2 (`BTMAct2/.../SegundoAtoReformulado.fbx`), com os materiais copiados da cena Primeira Parte (`Museu_Ato2Novo1`), com Ethan, os 3 guardas e a Funcionária, colar `Modelos/Museu/Colar/Colar.fbx` (convertido do `colar.mb`), Timeline `Cutscenes/Museu_Cutscene.playable` (~100 s) e câmeras Cinemachine. Mudanças permanentes vão no construtor.
  - HUD: arte do time em `Resources/HUD/` (importada como sprite por `Editor/Act3HudImporter.cs`; caixas de madeira com 9-slice). `Act3Hud` monta orbe (furtividade azul/escondida verde com Elisa, fúria com Ethan), barra de vida, câmera (acende quando um guarda vê), espelho com a silhueta e objetivo na caixa; esconde a moldura de vida do `PlayerHealth`. `Act3DialogBox` é a caixa de fala (aba com o nome) usada por `Act3Cards` e `CutsceneUI`.
  - Interação: `Act3InteractMarker.Request(ponto, "Ação", segurar)` mostra a cada quadro um selo "E" discreto em cima do objeto (anel enche ao segurar; some fora da tela). Usado por `BreakableMachine`, `Act3MirrorPoint` e pelo pegar objeto (`Act3Character` desliga `PlayerPickup.showCenterPrompt`). Não use texto 3D nem aviso no centro da tela.
  - Combate: no começo de cada onda, `Act3CombatIntro` (chamado por `Act3Mission.Present`) para o tempo e apresenta os guardas e o herói em estilo sóbrio (fonte IM Fell de `ProjectFonts.Title`, fio de bronze, barras finas). A fúria (`Act3Fury`) carrega com socos e furtividade, não enche sozinha e é acionada pelo jogador (R) quando cheia. O Ato 3 não tem pulo (`PlayerController.canJump = false` no `Act3Character`). Guardas usam o material `Act3_Guarda` (farda azul-marinho) para o aviso de golpe aparecer.
  - Cutscene: o construtor preenche a trilha de animação de cada ator com Walk (durante "Mover") e Idle (`FillBodyAnimation`). `CutsceneActor` segura objetos pelas bordas (duas mãos) ou pelo cabo (espelho), fecha os dedos girando os ossos (não use `HumanPoseHandler.SetHumanPose`: desloca o corpo) e pode erguer de novo um objeto que já está na mão.
  - Cutscene: `Scripts/Cutscene/` — `CutsceneActor` (olhar, boca falando com a forma "Falar" + `Boca_Abertura` do `Act3MouthBuilder`, pegar objeto, lugar fixado no `LateUpdate` porque a trilha de Animation prende a raiz), trilhas Mover/Olhar/Pegar objeto/Legendas (campo "Quem fala" mexe a boca)/Fade. Coordenadas do mapa estão comentadas no construtor.
- `Assets/BTMAct2/` — Ato 2 do colega de equipe (cenas "Primeira Parte" = museu com Ethan e "Segunda Parte" = fábrica têxtil com Elisa). O menu começa na Primeira Parte e o fim do Ato 2 (`Act2ElisaAfterLetters`) carrega o Ato 3.
  - Segunda Parte: mapa atual do time `Areas/Area02_SetorIndustrial/Models/FabricaTextil.fbx` (só térreo), montado por **Beyond The Mirror/Ato 2/Montar mapa da fábrica** em `Resources/Act2/FabricaTextil.prefab` (escala ×10, colisões, luzes). `Act2FactoryGameplay` guarda as coordenadas (entrada/escada ao sul, sala das linhas a oeste, sala das máquinas ao centro, bater ponto a leste, portão de carga ao norte = área dos guardas no lugar do antigo mezanino). Valide com "Beyond The Mirror/Ato 2/Validar segunda parte" (com a cena aberta).
  - `Act2TeamCharacters` troca em jogo os bonecos HumanM/HumanF do Ato 2 pelos prefabs do time (`TeamCharacterLibrary` em `BTMAct3/Resources`, atualizada pelo menu "5b."), via `TeamModelSwap` (modelo filho com Animator próprio + `Act2EthanAnimatorBridge`).
  - O Ethan do museu também é trocado (`SwapEthan`), a faxineira vira o prefab do time (`ReplaceCleaner`) e, na Segunda Parte, as destinatárias usam `TrabalhadoraTextil`/`TrabalhadoraFabrica`.
  - `Act2UiStyle` deixa a interface do Ato 2 com a cara do Ato 3 em jogo (fonte `Act3Fonts.Body` e caixa `HUD/Caixa_Grande` nos painéis escuros), sem mexer nos scripts do time.
  - Museu `SegundoAtoReformulado.fbx`: `standardSurface4` (caixa da vitrine do tear) é remapeado para `Vidro_Vitrine_Museu` (vidro transparente).
- `Assets/Kevin Iglesias/Human Animations/` — animações **humanoides** (Idle, Walk, Turn, Talk01, Combat...). `HumanM_Dummy` / `HumanF_Dummy` são os bonecos usados hoje pelo jogador, pelos guardas e pelos trabalhadores.
- `ModelosParaRig/` (fora de `Assets`): modelos novos do time que **ainda não têm esqueleto**. Veja `TAREFA_Modelos_e_Cutscene_Museu.md`.

## Regras do projeto
- A cena da fábrica é **gerada por código** (`Act3Builder.BuildFactory`). Mudanças permanentes vão no builder ou nos scripts, não só na cena. Se reconstruir a cena, apague-a antes (`AssetDatabase.DeleteAsset`) para evitar diálogo.
- Personagens: o jogador tem 5 de vida e soco de 1; os guardas têm 3 de vida. A personagem jogável da fábrica é **a Elisa** (o Ethan "entra" no corpo dela depois do alarme; o modelo continua sendo o da Elisa). O museu é **só cutscene**.
- Use `Act3CharacterFit` para acertar altura e pés no chão de qualquer personagem novo.
- Materiais: URP Lit. Texturas embutidas em FBX devem ser extraídas (`ModelImporter.ExtractTextures`) e ligadas por remap (`AddRemap`), como em `Act3MapMaterials`.
- Partículas: use `Act3ParticleLook.Make` (material transparente redondo). Sem isso o URP desenha quadrados opacos.
- Não deixe erros no Console. Avisos de API obsoleta nos scripts do time são conhecidos.
- Ao terminar uma etapa, valide: "Beyond The Mirror/Ato 3/3. Validar Ato 3" (log `ACT3_VALIDATION_OK`) e, quando der, entre em Play e capture a tela para conferir.
