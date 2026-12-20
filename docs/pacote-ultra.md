# Costa Livre 2 · Pacote Ultra opcional

A expansão é para uma **build compatível do jogo no Windows ou Linux**. Vem na própria build desktop e não altera os saves ou o protocolo de rede. A build #111 não tem suporte.

## Conteúdo

- **Morro da Maré:** 30 fachadas e telhados detalhados e Mercearia da Maré explorável.
- **Antutu:** novos topos e fachadas de três torres; Galeria Pública, Garagem do Eixo
  e Pátio coberto. Os três interiores físicos são para solo/tela dividida. No online,
  a decoração das casas e torres não acrescenta colisores.
- **Costa Motors:** [showroom visitável](showroom-ultra.md) atrás do quiosque original.
  Gire pelos dez modelos, suba/desça a plataforma de demonstração e alterne original
  e tuning para ver os detalhes. A compra continua no quiosque. Os dez carros são
  modelos existentes com novos detalhes; não são novas vagas na garagem.
- **Superfícies:** quatro conjuntos originais, cada um com albedo, normal e máscara
  em **4096 × 4096**. Asfalto, azulejo, couro e placas. O lettering continua texto do jogo.

## Pacote

A build normal nova já inclui a pasta `CL2-ULTRA`. Não extraia outro ZIP. Em **Opções → Gráficos → Ajustes avançados →
Pacote HD → Pacote Ultra**, selecione **Ligar Pacote Ultra** com o perfil Ultra e
texturas no Alto. Espere o status **Ativo · 4K nativo** no menu. São exigidos 8 GB
de RAM, 2 GB de memória gráfica e suporte a texturas 4K com BC3; se a placa não
carregar os 12 mapas, o jogo mantém o visual base. O ZIP de origem da arte, usado pelo CI, tem **277.782.797 bytes**, SHA-256
`d78d3ac255ef801853bb1857057a70ce6dcb12d6da20393d76cfd67ab7ec6a00`.
O HD mantém opção própria, mas vem no mesmo download do jogo. As builds Android e Xbox não recebem os pacotes. A geometria é montada pelo jogo e não ocupa centenas de
megabytes no download. Não há preenchimento artificial.

## Aceitação no jogo

1. Confira que Super Batata não lê o ZIP ou os PNGs. Teste instalação parcial,
   textura inválida, retorno ao menu e restauração do visual base após desligar.
2. Compare o asfalto, azulejo da mercearia, revestimento do console e as placas
   com a mesma câmera/iluminação. Teste as duas câmeras na tela dividida.
3. No Morro, parta do portal (x -96, z 4) e siga a oeste à **Mercearia da Maré**
   (x -122, z -14; porta norte). Em Antutu, passe pela Galeria (x -4, z 444),
   Pátio (x 12, z 442) e Garagem (x 32, z 444).
4. Teste os três pedestais da Costa Motors, as portas do expositor, troca de
   modelo com o elevador erguido e os controles do P2. Confira que o carro
   de exibição não vira um veículo do inventário e que a compra normal ainda funciona.
5. Repita no perfil básico e no Ultra no mesmo hardware. Registre FPS, uso de
   memória e picos do tempo por quadro. A bancada não substitui o Unity Player.
