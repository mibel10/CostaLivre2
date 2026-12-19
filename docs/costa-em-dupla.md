# Costa em Dupla

A implementação está na branch local `costa-em-dupla`, criada sobre o HEAD remoto de `main` em `190ac3ffdabd788375c647853a2a8b72c693a337`. O projeto usa Unity 6000.3.29f1 e abre pela cena `Assets/Scenes/HarborRun.unity`.

## Entrega por etapa

| Etapa | Implementação | Commits locais | Verificação feita |
| --- | --- | --- | --- |
| Tela dividida | `HarborRunSplitScreen.cs`, `CostaControlesHud.cs`, `CostaUi.cs`, `HarborMenu.cs`, `HarborHud.cs` e guias da cena | `2a9f85f8`, `c3aa19fc`, `1f157c14` | Controles, seleção explícita de P1/P2, reconexão neutra, área segura e isolamento por jogador em bancada. A bancada gráfica montou as duas orientações em 4.096 quadros por par de orientação e preset, com dublês da Unity. |
| Sala privada | `CostaOnlinePanel.cs`, `CostaOnlineVitrine.cs`, `CostaSession.cs` | `38fe28de`, `b03a343c`, `bd241b19` | Relay real em loopback com 14 quadros TCP/WebSocket. Testes de código, versão, reentrada e recibo via `CostaSession` têm casos novos e aguardam as DLLs do Player. |
| Última Balsa | `CostaDupla.cs`, `CostaDuplaMapa.cs`, `HarborRunDupla.cs`, `CostaSessionDupla.cs`, `CostaLedger.Dupla.cs` | `b03a343c`, `c3aa19fc`, `1f157c14`, `bd241b19` | 41 verificações das regras da missão e das duas atividades. `LiberdadeSmokeTests` confirmou a gravação em um único lançamento, a reversão de falha e o prêmio único na reabertura do ledger. |
| Desempenho | `CostaAderecosVivos.cs`, `CostaBenchmark.cs`, `Tools/RegioesSmokeTests/RotaEmDupla.cs`, `Tools/PerformanceSmokeTests/comparar.py` | `8e6dd734` | 39.747 verificações do streaming regional e da navegação, 386.261 de desempenho e 38 testes Python de coleta e comparação. As quatro passagens sintéticas estão abaixo. |

As bancadas de interface passaram com 43.081 verificações Xbox, 52.813 Android e 42.952 no perfil padrão, usando dublês de plataforma. Os 76 projetos executáveis sem referências ao Player passaram, contando os quatro reexecutados com a correção da bancada ou pelo comando próprio. Dez projetos ficaram bloqueados por referências da Unity. A análise de sintaxe C# abrangeu 35 arquivos modificados.

## Fluxos do jogador

- Abra **Modo Livre** em Santa Luz. Um controle livre recebe o convite ao lado do P1. Com teclado e mouse no P1, o primeiro A abre a escolha e o próximo comando deliberado fica entre **X — usar no P1**, **A — entrar como P2** e **B — cancelar**. Com P1 no controle, A no controle livre inclui P2. Na pausa, **Ajustes da tela dividida** concentra orientação, câmera, direção e escala do P2. O P1 usa as opções existentes. Ao retirar um controle, a outra metade continua ativa. O controle que volta precisa soltar os botões e analógicos antes de receber ações.
- Em **Multiplayer → Criar**, a sala de Internet começa privada. Copie o código no painel e use **Jogar enquanto espera**. O convidado cola o convite em **Código / IP**. O painel mostra o ping do convidado e identifica a execução local do anfitrião. A revisão usa o protocolo 57 e exige a mesma versão do jogo. Depois de uma queda, **Voltar pra mesma sala** usa a instância autenticada. O estado reservado pode durar até cinco minutos no anfitrião. Se a reserva expirar e a sala existir, uma nova confirmação permite entrar pelo ponto inicial com o saldo gravado. Cancelar uma tentativa encerra a reconexão. Os modos LAN, Noray, MPS e relay continuam usando seus transportes existentes.
- Em dupla local ou com um convidado na sala de mundo aberto, os dois interagem com o posto **Última Balsa** na marina de Santa Luz. O navegador lê as duas placas e marca os desvios enquanto o motorista conduz um carro de apoio pelos marcos. No cais, a plataforma usa o comando de emergência e a escolta conduz sete passageiros. O posto de troca exige os dois jogadores. Um desvio alternativo preserva os marcos anteriores. Um atraso permite uma tentativa a partir do checkpoint. O anfitrião mantém a etapa em memória durante a ausência e registra a primeira conclusão e o pagamento no save. A duração de 8–12 min é o alvo da missão, ainda sem cronometragem de uma partida.
- O **Revezamento** fica junto à entrada do Parque Mirante e tem uma volta por pessoa com troca do bastão. **Entregas em dupla** fica perto da orla, com uma caixa e um destino por participante. Ambos são opcionais no Modo Livre. Em tela dividida, o saldo pertence ao slot local compartilhado. Em rede, os pagamentos ficam no ledger do anfitrião.

## Comparação sintética

A bancada percorre o mesmo corredor de 360 m para cada par solo e dupla com 1.920 lotes predefinidos. Ela mede o tempo de parede da consulta de seleção de streaming, incluindo possíveis interrupções do sistema. O pico de seleção soma bytes estimados dos lotes e o RSS é do processo de teste .NET, amostrado periodicamente. A consulta não alocou bytes gerenciados nas quatro passagens. Os resultados não incluem renderização, áudio, streaming efetivo de malhas, física ou FPS.

| Passagem | Amostras | Média ms | P95 ms | P99 ms | Pico ms | Seleção pico MiB | RSS início / pico MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| A pé, solo | 2.456 | 0,00243 | 0,00260 | 0,00370 | 0,07850 | 26,70 | 32,60 / 32,86 |
| A pé, dupla | 2.456 | 0,00532 | 0,00680 | 0,03830 | 0,13420 | 30,84 | 33,21 / 33,46 |
| Carro, solo | 570 | 0,00499 | 0,02490 | 0,04420 | 0,10370 | 28,39 | 33,48 / 33,55 |
| Carro, dupla | 570 | 0,00747 | 0,02570 | 0,05640 | 0,19470 | 32,62 | 33,56 / 33,64 |

```sh
DOTNET_TieredCompilation=0 dotnet run --project "Tools/RegioesSmokeTests" -c Release -- --medir-dupla
dotnet run --project "Tools/CostaDuplaSmokeTests" -c Release
dotnet run --project "Tools/SessionIntegrationTests" -c Release "-p:UnityManagedDir=/caminho/Managed" -- retomada ultimaBalsa
```

## Validação no Player pendente

O ambiente Cloud não tinha o Editor, as DLLs Managed da Unity ou os aparelhos. O download do Player Linux existente do CI retornou HTTP 403 no proxy. A solicitação para liberar o destino da transferência ficou pendente. A validação de `HarborRun` no Player, a suíte de sessão com as referências da Unity e as medições em PC, Android e Xbox One não foram executadas aqui. A rotina Linux optativa agora verifica a separação da entrada e o piso dos postos. O comando e o perfil de teste isolado estão no [roteiro do Dia 07](validacao-dia-07.md).

Para as medições reais, repita a mesma rota em cada aparelho, com a mesma revisão, resolução e preset. Escolha o mesmo ponto de partida e sentido, por exemplo a Av. 67 a partir da marina. Faça um par a pé e outro de carro. Na dupla, conduza dois carros equivalentes e mantenha P2 no mesmo corredor, até 35 m de P1. Arme **Opções → Gráficos → Desempenho → Medição · 30 s**, use o aquecimento de cinco segundos e exporte cada JSON antes de trocar de modo. O comparador exige a mesma build, verifica os pontos de P1 e P2 e informa média, P95, P99, maior quadro, engasgos e memória observada. Passe também por trechos com vistas distantes para conferir culling, NPCs, adereços, efeitos e qualidade, fora do par cronometrado.

```sh
python3 "Tools/PerformanceSmokeTests/comparar.py" --solo-dupla "solo-a-pe.json" "dupla-a-pe.json"
python3 "Tools/PerformanceSmokeTests/comparar.py" --solo-dupla "solo-carro.json" "dupla-carro.json"
```
