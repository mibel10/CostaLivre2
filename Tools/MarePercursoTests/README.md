# Maré de Virada · percurso simulado

No diretório do repositório, execute `dotnet run --project Tools/MarePercursoTests` com o SDK .NET 8. Não exige pacotes externos ou dados do jogador.

Este ensaio executa diretamente `CostaCampaignRunner.Step`, os nós, as escolhas, os callbacks de `HarborRunMareDeVirada`, o frete, o relógio dos desafios, o checkpoint, a seleção de retomada, o ledger e o arquivo de duas gerações. Não forja a prova de conclusão. Cada rota usa seu próprio arquivo temporário. As falhas de gravação são injetadas pelo construtor de teste do ledger e as gravações de sucesso vão ao disco.

**Limites:** é uma fixture de lógica, não uma partida. `MotorSimulado.cs` e `MundoSimulado.cs` substituem dependências da Unity, usam piso plano, projeção e oclusões injetadas, posições fornecidas ao runner, atores e veículos simplificados, botões sintéticos e System.Text.Json no lugar de JsonUtility. Não validam a geometria, a condução, a imagem, os controles físicos, a mixagem de áudio, o tempo de quadro, a sessão em rede ou a serialização nativa.

## Ato 1

1. Duas rotas do frete, estacionamento, falhas de disco, guindaste, perda de foco e pulo/fim natural no cais.
2. Luz de emergência, tentativa concorrente, carregamento, saída precoce, resultado sem pontuação, ausência dos convidados e conversa posterior.
3. Enquadramento da caixa, oclusão após o corpo do jogador, prova salva e retorno ao estaleiro.
4. Circuito com passagem entre atualizações, cronômetro, falha/repetição em ambos os trechos e as duas escolhas da oficina.

Em Play Mode, confirmar se a caixa laranja é visível pelo portão do píer e se o diário aparece antes da oficina/palco. Repetir com teclado, controle e toque, incluindo reinício com o carro estacionado.

## Ato 2

5. Leitura da régua de enchente em local separado, pausa, cancelamento ao sair e rejeição de outro andar.
6. Exposição ao fiscal, falha e recomeço, espera da ronda ou oclusão injetada e bloqueio com alerta.
7. Saída sem vitória, nova tentativa, três respostas no relógio real do desafio, perda do DSP e distribuição sem convidados.
8. Embarque/desembarque parado, restrição de moto, troca de carro, perda do transporte, novo embarque e recuperação do veículo do checkpoint.

No Editor, validar o espaço dos personagens, o giro do fiscal, a linha de visão e o acesso de carro ao abrigo. O relógio do desafio roda no teste, não o áudio ou os modelos.

## Ato 3

9. Documento físico, câmera fora do enquadramento, oclusão e recusa de interação dentro do carro.
10. Rotas da expressa e do bairro nos dois portões, passagem lenta e rápida, veículo errado, perda do Vento e nova tentativa. A frota simulada faz a reposição após o runner apontar qual carro recuperar.
11. Cancelas independentes, interrupção do levantamento, gravação e restauração do corredor.
12. Rui ou Lia conforme a escolha do laudo. Sinal fraco, perda da janela de transmissão e entrada no ar com confirmação do jogador.

Em Play Mode, testar a parede sul da oficina, a sinalização dupla em Vice e Antutu, o retorno do carro ao repetir e a legibilidade do estado da mesa em cada nível de gráfico.

## Ato 4

13. Portão 4: o piloto ajudado mantém a passagem; sem ajuda é preciso esperar a ronda. Gerador interrompido e retomado.
14. Três relés, ordem correta, nova tentativa e saída pelo acesso baixo. O checkpoint cobre a sequência inteira, não cada poste isoladamente.
15. Largada principal ou atalho conquistado, cronômetro de 55 s e acompanhamento de um compacto. A via de teste fica bloqueada, reabre e o carro muda de volta conforme a aproximação. Chegar direto, aguardar parado, trocar de veículo ou perder contato visual não confirma a placa. O ensaio desloca um seguidor sintético e usa a decisão de rota do próprio jogo.
16. Volta à primeira vaga, troca de veículo, parada e reação conforme o abrigo e o depoimento. Luzes no cais, conclusão e saída do cenário ao entrar online.

No jogo, o compacto é uma instância leve de `CostaVehicle` fora da frota. Acompanha o trânsito com `SimulatedTravel`, mas não tem colisão física com o jogador. Em Play Mode, validar as duas voltas e a saída da ponte, inclusive com tráfego bloqueado e um veículo lento. O ensaio não substitui esses testes: o deslocamento disponível no teste é injetado. Validar também a passagem do cais, a posição dos três comandos e a leitura das luzes na chuva e no escuro.

## Regressões de gravação

Cada uma das 16 combinações das quatro bifurcações passa pelas 52 etapas. A cada decisão, o ensaio injeta uma falha de I/O, tenta de novo, tenta cobrar pela segunda vez e reabre o arquivo. Depois abre os 16 replays, repete o trecho cronometrado do 15 e conclui o 16 sem gravar o slot. Um arquivo separado alterna pelo diário entre a campanha antiga e Maré, inclusive com falhas nas duas direções. São 16 combinações no mesmo nó terminal, não 16 cenas finais distintas.

Nos oito portões de direção dos capítulos 4, 10, 14 e 15, o carro continua em movimento depois de cruzar. A gravação ocorre mais tarde e verifica se a vaga do próprio cruzamento ainda é segura. As verificações cobrem vaga bloqueada, posição vizinha, retorno com o carro parado, rumo original e cronômetro integral. A tolerância não vale para capturas manuais nem para o modo livre.
