# Beyond The Mirror — Revisão do Ato 3

Escopo: só o Ato 3 (`Assets/BTMAct3`) e mudanças mínimas nos scripts do time (`Assets/Scripts`).
Base da análise: código atual, o vídeo de gameplay de 08/12 (fábrica inteira + cutscene do museu) e o guia de fontes (IM Fell French Canon SC para títulos, Source Serif 4 para corpo).
Backup: cada etapa é um commit local no git; `git log` mostra o ponto anterior a cada mudança.

## 1. Auditoria

### Estrutura
- `Assets/BTMAct3/Scripts`: Missions (roteiro, final, brigas), Player (personagem, combate, defesa, esquiva, fúria, mira, combo em fluxo), AI (guarda), Interaction (máquina, trabalhador, espelho), Core (impacto, ruído, ajuste de personagem, partículas), UI (HUD, cartelas, apresentação de combate, caixa de diálogo, marcador de objetivo, selo de interação), Cutscene (Timeline própria).
- `Assets/BTMAct3/Editor`: construtores das cenas (fábrica e museu), animações, importação da HUD e validação.
- Cenas e HUD são **gerados por código** — não há prefabs de UI para quebrar; as mudanças vão nos scripts/construtores.

### Sistemas e dependências
| Sistema | Onde | Observação |
|---|---|---|
| Movimento | `PlayerController` (time) + `Act3Character` (velocidades, sem pulo) | ok |
| Câmera | `CameraController` (time): órbita fixa, **sem colisão** | atravessa pilares e máquinas (visto no vídeo) |
| Combate | `PlayerController` (soco) + `Act3Combat` (pose) + `Act3FreeFlow` (combo, contra-ataque, especiais) + `Act3Defense` + `Act3Dodge` + `Act3LockOn` | sólido; hit stop, faíscas e aviso de golpe já existem |
| IA | `FactoryGuardAI` (patrulha, suspeita, ataque com aviso, firmeza) | ok |
| Objetivos | `Act3Mission` → `Act3Hud.SetObjective(texto)` | objetivo e lista de controles no mesmo texto; sem progresso visual |
| Interação | `Act3InteractMarker` (selo "E") | arremesso ainda usa o painel grande do time |
| Diálogos | `Act3Cards` + `Act3DialogBox`, `CutsceneUI` | fonte padrão (sans) em vez das fontes do jogo |
| HUD | `Act3Hud` (arte do time em `Resources/HUD`) | ver problemas abaixo |

### Problemas encontrados
**Interface**
1. Textos usam a fonte padrão do TMP (sem serifa); o guia pede IM Fell (títulos) e Source Serif 4 (corpo).
2. "DEFESA III" fica solto ao lado do ícone de câmera, sem hierarquia.
3. Vida só desliza; não há rastro de dano, aviso de vida crítica nem efeito de cura.
4. Combo aparece duas vezes: na caixa e, ao quebrar, como texto no meio da tela ("Combo ×5").
5. Avisos no centro ("Passou despercebida", "Um guarda te viu!") em texto branco grosso, fora do estilo.
6. Objetivo mistura missão e lista de controles em letra pequena; o progresso (2/4) fica perdido no texto.
7. Escolta: não dá para saber quais trabalhadores estão seguindo nem se ficaram para trás.
8. Painel grande "SEGURE BOTÃO DIREITO 0%" do time aparece sempre que Elisa segura um objeto.

**Câmera e cutscene**
9. Câmera de jogo sem colisão: entra em pilares/máquinas e o primeiro plano fica coberto.
10. Museu: alguns planos têm objetos no primeiro plano (pilar branco em "Ethan abre os olhos" e no detalhe do espelho; corpo de um guarda em "Não está aqui") e o close do guarda em "Sem provas" corta o rosto.

**Código**
11. `PlayerInteraction` (time) dá `NullReferenceException` em `OnEnable/OnDisable` quando a Unity recompila durante o Play (`controls` volta nulo).
12. Alocação de memória a cada quadro: objetivo das ondas recriado todo quadro, texto do combo, nomes de sprite do orbe, rótulo do selo.
13. `Act3Waypoint` procura o jogador por tag todo quadro.

**Não encontrado**
- Não há erros de compilação nem referências quebradas (validação `ACT3_VALIDATION_OK`).
- `BTM_UI_Sprites_Pack.zip` **não foi enviado** (não existe nos Downloads); a revisão usa a arte de HUD do time que já está no projeto.

## 2. Plano
1. **Fontes**: `Act3Fonts` com IM Fell (títulos) e Source Serif 4 (corpo, itálico, seminegrito) em toda a UI do Ato 3.
2. **HUD**: vida com rastro, tremor e pulso crítico; defesa como 3 escudos sob a vida; fúria com animação ao ativar; combo com marcos (5, 10) e sem duplicata; avisos discretos no estilo do jogo; indicador de direção do golpe recebido.
3. **Objetivos**: título + texto + contador com marcas de progresso, aviso discreto ao avançar, "concluído"; dicas de controle separadas e temporárias; escolta com marca em cada trabalhador (seguindo / longe).
4. **Interação**: arremesso com barra compacta no estilo do selo (painel do time desligado só no Ato 3).
5. **Combate**: indicador de direção do dano e marca no guarda que vai atacar; sem mudar dano/balanceamento.
6. **Câmera**: colisão com afastamento suave para a câmera de jogo; correção dos planos do museu no construtor.
7. **Testes**: compilação, validação, fase inteira em Play, capturas em 16:9, 21:9 e 4:3.

## 3. Resultado
(preenchido ao final)
