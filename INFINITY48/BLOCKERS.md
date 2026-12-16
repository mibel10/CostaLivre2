# Bloqueios e limites

- Sem 18 auxiliares simultâneos: seis vagas de execução auxiliares.
- Sem garantia de processos contínuos por 48h: usar checkpoints e retomadas.
- Execução Unity/dispositivos e ganhos de desempenho ainda não comprovados. Não disparar build redundante, nem ultrapassar cota ou gerar custos.

- Save: revisão independente reproduziu recuperação incompleta quando reabrir somente o selo não é suficiente. Patch aguardando nova revisão, não integrado.
- Xbox #63 segunda tentativa: Unity compilou, a conferência de download encontrou executável ausente no pacote. Sem APPX publicado; correção segue no acompanhamento separado.

- Save: após uma correção no fluxo principal, QA achou outro P1 isolado na primeira migração de preferências/legado com leitura bloqueada. Ambos os patches permanecem fora da main até a correção de migração.
