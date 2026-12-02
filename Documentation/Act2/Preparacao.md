# Beyond The Mirror — Ato 2: preparação

## Estado desta entrega

Preparação executada na sessão aberta do Unity 6000.5.6f1.
Act2_MechanicsLab.unity, três prefabs e três materiais foram criados.
O Console confirmou ACT2_PREPARATION_OK e ACT2_VALIDATION_OK.
A cena entrou em Play sem erros ou avisos no Console; jogador, HUD e objetos apareceram.
A lista de build contém somente o laboratório e o nome do produto foi atualizado.
As cenas antigas, seus arquivos e os scripts de gameplay não foram modificados nesta etapa.
O painel de instruções foi ajustado para se adaptar à largura da janela.
Os testes manuais completos de interação e movimentação abaixo ainda precisam ser realizados.

## Abrir o laboratório já criado

Abra Assets/BTMAct2/Scenes/Act2_MechanicsLab.unity e entre em Play.
Não execute Preparar laboratorio novamente: o comando protege a cena contra sobrescrita.

## Procedimento de geração (já executado)

1. Saia do Play Mode, salve qualquer cena modificada e aguarde a compilação.
2. No menu superior, selecione Beyond The Mirror > Ato 2 > Preparar laboratorio.
3. A ferramenta abre Act2_MechanicsLab, cria três prefabs e três materiais.
4. Confira no Console ACT2_PREPARATION_OK e ACT2_VALIDATION_OK.
5. Entre em Play para verificar visual e controles.

Se o menu não aparecer, verifique os erros do Console antes de continuar.
A ferramenta recusa sobrescrever uma cena do laboratório já existente.
O comando Validar laboratorio reabre a cena salva: salve suas alterações antes de usá-lo.

## Mudanças realizadas pela ferramenta

- Extrai somente Player (incluindo modelo, câmera e HoldPosition), Canvas de leitura
  e EventSystem de SampleScene. Preserva suas referências em Act2_PlayerRig.prefab.
- Retira CollectibleDemoSpawner apenas da instância extraída do jogador.
- Fecha a cena de origem sem salvá-la; não copia terreno, inimigos, museu ou objetivos antigos.
- Cria novo piso, quatro paredes, obstáculo, objeto transportável e documento técnico.
- Cria Act2_TestThrowable.prefab e Act2_TestDocument.prefab.
- Cria Lab_Floor.mat, Lab_Wall.mat e Lab_Interactive.mat.
- Configura EditorBuildSettings.asset com somente Act2_MechanicsLab.
- Atualiza productName em ProjectSettings.asset para Beyond The Mirror — Ato 2.
- Gera Documentation/Act2/SceneDependencies.txt com dependências obtidas pelo Unity.

Não há exclusão física de arquivos. Não há novas missões ou salas narrativas nesta etapa.
O laboratório é temporário e não substitui os mapas da Área 1.

## Verificação manual pendente

- WASD movimenta, Shift alterna a corrida, Ctrl agacha, espaço pula.
- Paredes e piso bloqueiam o jogador.
- Objeto à esquerda: aproximar, E para pegar, transportar, segurar e soltar botão direito.
- Documento à direita: aviso aparece perto e some longe; E abre e fecha a leitura.
- Durante leitura, câmera e jogador não recebem comandos de movimentação.
- Nenhum pátio, bilhete, objetivo ou transição do Ato 1 é criado durante o Play.
- Console não apresenta erros ao entrar e sair do Play.

## Limites e próximas etapas

Os scripts compartilhados continuam em Assets/Scripts para preservar GUIDs e evitar
duplicações. Interactable ainda referencia GameFlowManager, mas o laboratório não
instancia o gerenciador nem configura a travessia antiga. O desacoplamento desses
scripts será uma etapa posterior, antes da limpeza definitiva do Ato 1.
Conteúdo antigo em Resources ainda precisa de revisão antes de uma build de entrega.
Somente retirar as cenas antigas da lista de build não conclui essa limpeza.

Inventário, conversas com NPCs, missões, troca de corpos e combate final não foram
implementados nesta etapa. O roteiro fornecido é a referência; mapas, pistas, objeto
da faxineira e escopo do ataque final permanecem pendentes de definição.
