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
| Desktop elegível à volumetria, em dupla | Volume e exposição de P1 continuam funcionando na bancada | Não entra no passe: sem tag principal e com pós desligado. A névoa linear também está desligada nesse perfil |
| Perfil sem volumetria, incluindo configuração do Xbox | Usa névoa linear | Usa a mesma configuração de névoa linear |
| Água em dupla | Água analítica; sem captura por tela | Água analítica; sem captura por tela |
| Volta ao solo, Alto/Ultra elegível junto à água | A captura opaca e de profundidade volta a ser solicitada | Câmeras auxiliares não recebem os buffers de P1 |

A falta de volume no segundo ponto de vista não é só diferença de tag.
Forçar tag e pós-processamento nas duas câmeras, além de puxar passes para
P2, interrompe o histórico compartilhado de P1 quando alternam IDs. No
presente ensaio, 301 de 600 quadros do P1 tiveram EV simulado diferente após
forçar a entrada de P2. O fluxo atual, sem forçar, preservou o EV de P1 em
4.096 quadros por preset (Alto e Ultra).

A água é outro caso: o viewport incompleto e o estado de gameplay em dupla
desligam a captura por tela intencionalmente. O shader base continua usando
maré, espuma, luz, reflexo do céu e névoa quando disponível. Não reativar só
o sinal de água: profundidade e cor copiadas precisam pertencer à câmera
que as lê. A política não muda outras requisições de cor ou profundidade
feitas pelo renderer.

## Antes de alterar o compositor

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

## Desenho para validação por câmera

- Registrar explicitamente as câmeras de gameplay, com papéis primário e
  secundário; não usar só a tag para admitir P2 ou copiar volume de previews.
- Deixar o caminho solo e o perfil escolhido para P1 intactos. Admitir P2
  só em dupla e onde houver folga medida. Priorizar um passe de névoa
  reduzido no próprio viewport de P2, reaproveitando a profundidade do
  próprio renderer somente quando disponível. Sem trocar `RenderSettings`
  global durante o desenho e sem desativar P1 para melhorar os números.
- Cada câmera admitida precisa dos próprios descritores de saída e recursos
  temporários. Se receber adaptação de exposição, manter seu próprio par de
  alvos 1×1 e invalidar pelo seu corte, interrupção, perda de textura e
  troca de viewport ou mundo. Liberar os recursos de P2 no fim da dupla.
- Medir o orçamento de 2P versus o estado atual antes de liberar o recurso.
  Usar transições e limites independentes para P2; preservar a água
  analítica enquanto não houver orçamento comprovado para capturas por
  câmera. Avaliar formatos e APIs por plataforma e testar o retorno ao
  solo sem passagens, alocações ou referências extras.
