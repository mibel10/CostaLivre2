# O Último Depósito

## Como jogar
No Modo Livre offline, entre em dupla e leve os dois personagens à frente do Banco das Marés, em Calado (marcador existente do banco no mapa). Pare junto à entrada do evento e use a interação do P1. O P2 confirma interações com X; os painéis de ressonância usam esquerda/direita no direcional, ou setas no teclado para o P1. O P2 pode andar furtivamente segurando LB; o P1 pode usar o comando de agachar.

1. Leiam a nota do saguão e o quadro de entregas. Cada jogador só vê sua parte no próprio HUD. Comparem os selos e indiquem A ou B nos marcadores.
2. Cada jogador usa seu próprio painel. O vidro mostra o estado e o alvo do anel **do parceiro**. Qualquer giro cancela a confirmação anterior. Confirmem nos dois painéis depois de alinhar os símbolos.
3. Cada jogador consegue carregar um item: malote ou livro-caixa, ou pode largá-lo na sua estação. Andar com carga é mais lento. As paredes e os móveis cortam a visada dos vigias; a suspeita é separada por jogador e setor.
4. Se o saguão fechar ou o alarme disparar, a saída de serviço continua aberta. Quem sai garante apenas o que carregou; o outro ainda pode terminar. A dupla pode tentar de novo na entrada se abandonar a missão ou não recuperar nada.
5. Os prêmios são por primeiro resultado de cada tipo no save do P1. Obter o livro-caixa libera uma entrega curta de evidência logo do lado de fora. Repetir a missão não duplica o prêmio; superar um resultado anterior continua possível.

A missão usa a mesma dupla e o mesmo save offline do jogo. Não é missão em lobby online. Não há chefe do Varela nem novo capítulo da campanha neste lote.

## Visuais
O P2 local usa um conjunto próprio com jaqueta volumosa, calça larga, cachos e bolsa. No online, a vaga visual é escolhida no servidor da sala, permanece na retomada enquanto reservada e define uma combinação de geometria para o visual padrão. Uniformes e roupas escolhidas pelo jogador não são sobrescritos; os identificadores #01–#16 distinguem também esses casos. São 16 combinações de cabelo e roupa do acervo do jogo, não 16 esqueletos novos.

## Testes
- `dotnet run --project Tools/UltimoDepositoSmokeTests`: sementes de missão, votos/rota/fuga parcial/revanche e vagas.
- `python3 Tools/UltimoDepositoSmokeTests/testar_planta.py`: folga da planta nas duas posições iniciais, cofre aberto/fechado e marcadores.
- `dotnet run --project Tools/SessionIntegrationTests -p:UnityManagedDir=... -- vagasvisuais`: 16 conexões, retomada e recibos no save de teste.
- Renderização, controles físicos, iluminação, IA visual e efeito da câmera em tela dividida ainda precisam ser conferidos num Unity Player.
