# Regressões puras de campanha

**Preparadas, não executadas pelo agente.** O executor central decide quando compilar/rodar, respeitando seu limite de memória.

```powershell
dotnet run --project "Tools/CampaignSmokeTests/CampaignSmokeTests.csproj" --no-launch-profile
```

Compila as fontes reais de CostaCampaign/Definition/Execution/Consequences. Os stubs só fornecem vetores/matemática, marcos e um **sink fake** para SaveCampaign com falha injetável. Isto NÃO testa atomicidade de disco, o Ledger real, concorrência, NavMesh, colisores, input ou a validação de Peer da sessão. Não transformar resultado positivo desta suíte em prova host+cliente.

Casos: C01 sem prova; C03 combate/vidas host e fuga sem timeout permissivo; snapshot sem referências compartilhadas; revisão antiga; C04 âncora final; C05 ID/velocidade/integridade; C14 Ready no reload; falha de save/retry e recibo idempotente; abandono sem prêmio; consequências reais derivadas de histórico antigo; prazo não renovado no reload.

## Aceite runtime pendente, após hooks centrais

1. Host + cliente em processos distintos: iniciar Maré Baixa, acertar guardas no cliente, comparar run/revisão/HP/etapa e dano no Avatar host. Enviar Choice antes dos objetivos, origem/guardId falsos e revisão antiga: sem dinheiro.
2. Guardas atrás de paredes e peer à frente: um projétil resolve só a entidade mais próxima; testar múltiplos pellets sem prêmio/baixa duplicados. Late join/reconnect recebe estado atual sem reexecutar decisões.
3. Fuga exige alerta real. Morte PvP/queda fatal/prisão deve falhar a execução via hook; Retry mantém etapa, troca runId, não repaga; Abandon persiste. Reinício da sala deve reexigir perseguição quando estava em fuga.
4. Falhar escrita antes de Ready e na escolha: `savePending`, sem avanço econômico; liberar escrita e repetir. Reiniciar antes/depois do commit: um pagamento/recibo. Ledger real e falha de disco precisam da suíte central própria.
5. Concluir m2: só #2 parado na oficina; confirmar que outro carro/porto não conclui. Verificar #13/#4/#9 nas demais entregas, destruição do alvo e disputa da frota entre jogadores.
6. Solo: checkpoint concluído (inclusive Maré Baixa) conserva Ready antes da escolha; checkpoint legado `atObjective` e Porto com segunda frente restauram ator/etapa certos. Replay não altera campanha/saldo.
7. Vilas não compradas: gazua/chute abre porta/collider/obstacle real, não propriedades. Entrar online fecha acesso temporário; reset da casa fecha novamente.
8. Errar gazua do cofre repetidamente e permanecer: morador continua patrulhando e percebe ruído; sair de alcance/trocar casa cancela e não paga nem marca a casa vizinha.
9. Matar refém por tiro/execução/atropelamento: uma morte. Aguardar respawn fora da distância próxima: HP, collider, pose e reação saudáveis após pelo menos 100 ciclos. Confirmar com a API Died/ResetForSpawn da fatia de pedestres.
10. Cada escolha nova com efeito: comparar guardas/estrelas/cura/relações e recarregar; mesmo efeito, sem acumular aplicação/recompensa. Conferir layout do diário com 1–4 opções em resoluções/fontes suportadas.
