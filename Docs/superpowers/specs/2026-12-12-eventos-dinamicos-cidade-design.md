# Design: Eventos Dinâmicos da Cidade (Blitz Policial, Temporal na Orla, Carnaval da Orla)

Projeto 2 de 3 (ordem acordada: **#1 Perseguição policial → #4 Eventos dinâmicos → #6 Assalto cooperativo**).

## Intenção
Dar vida à cidade em ciclos automáticos (a cada ~4–6 min, durando 90 s cada), alterando clima, tráfego, risco policial e recompensas tanto no solo quanto no multiplayer (host-autoritativo).

## Os 3 Eventos
1. **Blitz Policial:** bloqueio temporário em avenida principal com viaturas/cones e giroflex (`<= 2 Hz` ou estático com `CostaTvSettings.ReduzirClaroes`). Passar procurado (`>= 1`) ou acima de `11 m/s` dispara perseguição/procurado; sobreviver/despistar ou concluir fora do raio rende bônus (`250`).
2. **Temporal na Orla:** eleva `temporalDaOrla` para `1.0`, reduz atrito de pista (`0.72x` via `MultiplicadorAtrito`), toca trovão (`Thunder.ogg`, sem clarão branco forte na tela) e recompensa quem atravessa/sobrevive ao temporal (`300`).
3. **Carnaval da Orla:** arco e luzes festivas na orla (orçamento reduzido no mobile) com bônus de créditos (`220`) por participação na área (`RaioCarnaval = 42 m`).

## Arquitetura
- **Regras puras:** `CostaEventosCidade.cs` (`using System;` apenas), testado por `Tools/CityEventsSmokeTests`.
- **Mundo e HUD:** `CostaEventosMundo.cs` reaproveita props sob um único `GameObject` raiz, sem alocações por frame.
- **Multiplayer host-autoritativo:** `CostaSessionEventos.cs` roda `CostaDiretorEventos` no host, replica `CostaEventoCidadeFrame` no snapshot e valida `evento_recompensa` uma única vez por peer/sequência (com checagem de proximidade para Blitz/Carnaval).
