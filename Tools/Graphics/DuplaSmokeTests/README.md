# Diagnóstico de atmosfera e água na tela dividida

Execute com Python 3 e .NET 8, na raiz do projeto:

```sh
python3 "Tools/Graphics/DuplaSmokeTests/rodar.py"
```

A bancada compila `HarborAtmosphereFeature`, `CostaOpticaTela`,
`CostaEntradasDaCamera` e suas políticas de produção. O script usa as guardas
do código de gameplay, da seleção do preset e da névoa sem duplicá-las.
Câmeras, texturas e RenderGraph são dublês. O EV é uma simulação FP16 da
adaptação, não o valor de uma imagem processada pela GPU.

## Comportamento reproduzido

| Caso | P1 | P2 |
| --- | --- | --- |
| Desktop elegível à volumetria, em dupla | Volume e exposição com histórico de P1 | Volume e exposição com histórico próprio, mesmo com o pós do renderer de P2 desligado |
| Perfil sem volumetria, incluindo configuração do Xbox | Usa névoa linear | Usa a mesma configuração de névoa linear |
| Água em dupla | Água analítica; sem captura por tela | Água analítica; sem captura por tela |
| Volta ao solo, Alto/Ultra elegível junto à água | A captura opaca e de profundidade volta a ser solicitada | Câmeras auxiliares não recebem os buffers de P1 |

A câmera secundária entra pelo registro explícito em `SplitScreenCamera`,
não pela tag de câmera principal. A bancada extrai o registro, a aplicação dos
viewports e a saída da dupla do fluxo do jogo. Exercita 4.096 quadros por
preset (Alto e Ultra) e por orientação (lado a lado e uma vista sobre a outra).
A ordem das câmeras alterna em cada quadro; a exposição de cada uma é comparada
à de seu próprio controle em solo, com entradas distintas, pausa e corte de P2.
A saída da dupla deve liberar os dois alvos de exposição secundários no próximo
processamento de câmera, mesmo com o volume desligado. Esta é uma verificação
de estado C#; não confirma o resultado visual, o uso de memória nem o custo
de GPU do Player.

A água é outro caso: o viewport incompleto e o estado de gameplay em dupla
desligam a captura por tela intencionalmente. O shader base continua usando
maré, espuma, luz, reflexo do céu e névoa quando disponível. Não reativar só
o sinal de água: profundidade e cor copiadas precisam pertencer à câmera
que as lê. A política não muda outras requisições de cor ou profundidade
feitas pelo renderer.

## Verificação pendente no Player

1. Em Windows D3D11 e Linux com API suportada, use o mesmo preset, hora,
   clima e ponto na Orla em solo e dupla. Em Alto/Ultra, use resolução ≥65%
   e pressão gráfica baixa. Capture a rodovia com chuva, um personagem no
   local ensolarado e outro na sombra, e a água perto do cais. Confirme em
   Frame Debugger ou captura GPU qual câmera recebeu cor, profundidade,
   fotômetro, espalhamento e composição.
2. Rode o mesmo trecho em perfil leve e no Xbox, com controles distintos.
   A névoa linear deve cobrir os dois pontos de vista. A água precisa
   continuar visível e não copiar o ponto de vista, câmera de prévia ou
   espelho de outro jogador. Confira chuva, amanhecer, câmera de ré e
   planos de câmera quase coincidentes.
3. Com as mesmas condições, compare entrar e sair da dupla, retomar o
   aplicativo e virar a câmera rapidamente. Registre captura dos dois
   lados, tempo de GPU, tempo de CPU e memória. Separe quadros da primeira
   retomada e confirme que a aparência e o custo do solo não mudaram.
