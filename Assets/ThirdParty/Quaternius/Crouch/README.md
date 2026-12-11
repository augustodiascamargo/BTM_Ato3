# Agachamento — Quaternius

- Autor: Quaternius, Universal Animation Library, edição Standard gratuita.
- Origem: https://quaternius.itch.io/universal-animation-library
- Página do autor: https://quaternius.com/packs/universalanimationlibrary.html
- Obtido em: 16/11/2026.
- Licença: CC0 1.0 Universal; texto fornecido pelo autor em `License.txt`.
- Arquivo de origem: `Universal Animation Library[Standard].zip`, `Unity/UAL1_Standard.fbx` (versão sem root motion).

O FBX original foi preservado. A configuração de importação seleciona apenas os dois clipes de agachamento da edição gratuita (parado e caminhada à frente), usa rig Humanoid e animações em loop, com deslocamento controlado pelo CharacterController. A edição gratuita não inclui clipes separados de abaixar/levantar: a transição usa mistura de poses de 0,2 segundo no Animator.

As animações são adaptadas aos avatares HumanM e HumanF já existentes. `IsCrouching` escolhe a postura e `CrouchSpeed` mistura parado/caminhada. O Ctrl esquerdo continua alternando o agachamento. A compressão vertical artificial do modelo foi removida; o collider ainda diminui para permitir passar por locais baixos. A verificação de espaço para levantar ignora a própria cápsula e testa apenas a região adicional acima da cabeça.

Para reconfigurar, use `Beyond The Mirror/Configurar animações de agachamento`. As atribuições já estão salvas no controlador compartilhado. Os testes e as imagens de verificação ficam em `Logs/CrouchReview`.
