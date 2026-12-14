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
