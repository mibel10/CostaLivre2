# Design: Modo Cooperativo de Assalto (Papéis Reais, Fuga com Polícia/SWAT Online e Feedback Cooperativo)

Projeto 3 de 3 (ordem acordada: **#1 Perseguição policial → #4 Eventos dinâmicos → #6 Assalto cooperativo**).

## Intenção
Dar impacto real aos papéis existentes (`CostaHeistPlan.Papel`: Operador, Vigia, Motorista, Apoio) e conectar a fase de **Fuga** (`Fase.Fuga`) diretamente ao sistema de perseguição policial, PIT e SWAT online construído no Projeto 1.

## Melhorias
1. **Escalonamento policial na Fuga (`NivelDeFuga`):** ao entrar em `Fase.Fuga` com abordagem forçada, eleva o procurado para nível `3` (1–2 jogadores) ou `5` (3–4 jogadores, acionando SWAT + blindado online), ou nível `2` em abordagem furtiva, registrando o rastro policial no host e no solo.
2. **Vantagens reais por papel:**
   - **Motorista:** resistência a PIT (`0.65x` em `Lateral` e `Giro`) durante `Fase.Fuga`, aplicada autoritativamente pelo host em `AplicarPitAutorizadoNoHost`.
   - **Operador:** janela de coordenação estendida (`25000 ms` vs `20000 ms`).
   - **Vigia:** alerta de proximidade policial/SWAT no HUD (`<= 45 m` ou SWAT ativa) em `Execucao` e `Fuga`.
   - **Apoio:** bônus de `+15%` (`BonusEquipeIntacta`) para a equipe se extrair em 2+ jogadores sem baixas, pago uma única vez por `run.id` no host.
3. **Feedback cooperativo sem alocações:** linha de papel/alerta do Vigia em cache no HUD e stinger de transição de fase.
