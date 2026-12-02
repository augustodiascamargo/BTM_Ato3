# Fluxo jogável — Fábrica Aurora

O percurso usa os sistemas já presentes no jogo: leitura com **E**, bilhete coletável, combate, chave derrubada pelo inimigo, portão de duas folhas, câmeras e travessia do espelho. Os objetivos aparecem no cartão **Arquivo Aurora**; eles orientam o jogador, mas não bloqueiam ações fora de ordem.

```mermaid
flowchart TD
    A[Início no pátio] --> B[Leia o registro no posto de controle]
    B --> C[O registro aponta para as caixas de carga]
    C --> D[Encontre e leia o bilhete]
    D --> E[O bilhete revela quem carrega a chave]
    E --> F[Enfrente o vigia e pegue a chave]
    F --> G[Abra as duas folhas do galpão]
    G --> H[Interaja com o espelho antigo]
    H --> I[Cutscene: órbita, aproximação e travessia]
    I --> J[Explore a Sala dos Reflexos]
    J --> K[Leia o catálogo da exposição]
    K --> L[Investigação concluída]

    A -. opcional .-> X[Use furtividade e cobertura]
    X -. câmeras detectam por 5 s .-> Y[Fim de jogo]
    X -. câmera detecta o jogador .-> Z[Guardas convergem para o jogador]
    Z -. combate atual .-> F
```

## Função narrativa dos documentos

- **Registro do turno noturno:** apresenta as câmeras, indica as caixas de carga e antecipa o perigo do vigia e do espelho.
- **Bilhete amassado:** confirma que o vigia carrega a chave e avisa que as câmeras atraem os demais guardas.
- **Catálogo do museu:** revela a origem da peça e conclui a investigação após a cutscene.

O combate, a detecção por câmeras, a porta e o espelho continuam funcionando mesmo quando o jogador não leu alguma pista. A HUD apenas aponta o próximo passo ainda não concluído.
