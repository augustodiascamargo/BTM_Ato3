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
  - `Scripts/Missions/Act3Ending.cs`: cutscene atual do museu e final. Hoje é **só texto** (cartelas `Act3Cards`) com uma câmera girando. As falas estão em `museumLines` e `finalLines`.
  - `Scripts/Player/`: `Act3Character` (troca Elisa/Ethan no mesmo corpo), `Act3Combat` (combo + pose de defesa por ossos humanoides em `LateUpdate`), `Act3Defense`, `Act3Dodge`, `Act3Fury`, `Act3LockOn`, `Act3AimFacing`.
  - `Scripts/AI/FactoryGuardAI.cs`, `Scripts/Interaction/` (`BreakableMachine`, `EscortWorker`, `Act3MirrorPoint`), `Scripts/Core/` (`Act3Juice`, `Act3Noise`, `Act3CharacterFit`, `Act3ParticleLook`), `Scripts/UI/` (`Act3Hud`, `Act3Cards`, `Act3Waypoint`).
  - `Editor/Act3Builder.cs`: menu **Beyond The Mirror/Ato 3/** — "1. Criar cena da metalurgia", "2. Criar cena do museu (cutscene)", "3. Validar Ato 3". `Act3AnimationBuilder` (menu "4. Criar animações de combate") gera `Act3_Jogador.controller` e `Act3_Guarda.controller`. `Act3MapLayout` e `Act3MapMaterials` montam o mapa `Modelos/Metalurgia/Metalurgia.fbx`.
  - `Scripts/Cutscene/`: ferramenta de cutscene 3D na Timeline (sem Cinemachine). Trilhas próprias: `Act3ShotTrack` (planos de câmera entre marcadores, olhando para um alvo), `Act3ActorTrack` (ator anda de A até B, vira, olha com a cabeça e toca uma animação: Loop, Once, Reverse, HoldLastFrame), `Act3SubtitleTrack` (legenda personagem + fala) e `Act3FadeTrack`. `Act3Actor` anima o personagem (parado/andar da Kevin Iglesias + animação extra) e `Act3CutsceneUI` desenha barras de cinema, legenda, fade e "segure Espaço/Esc para pular". Entre clips, o último clip "segura" a pose.
  - `Editor/Act3MuseumCutsceneBuilder.cs`: menu **"6. Criar cutscene 3D do museu"**. Acha espelho/colar, corredor, sala dos fundos e biblioteca por física e nomes, coloca Ethan, 3 guardas e a faxineira, cria `Cutscene/Act3_Museu.playable` e liga no `Act3Ending` (que cai nas cartelas se não houver Timeline). Tudo fica em `Act3_Cutscene3D` na cena (marcadores de atores e de câmera para mover à mão). Rodar de novo refaz tudo e descarta ajustes manuais.
  - Para mudar falas: edite os clips da trilha "Legendas" (ou `museumLines`/`finalLines` do `Act3Ending` e rode o menu 6 de novo). Tempos: arraste os clips na janela Timeline. Câmeras: mova os objetos em `Act3_Cutscene3D/Cameras` ou troque os campos De/Até/Olhar para do clip.
  - Cenas: `Scenes/Act3_Fabrica_Metalurgia.unity` e `Scenes/Act3_Museu_Cutscene.unity`. Esta última reaproveita o mapa do museu do Ato 2 (já tem o espelho `espelho:Espelho`, o colar `colar:*` e guardas do Ato 2).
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
