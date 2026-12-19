# Dia 06/02 · Missões e atividades

Referência inicial: `7dd8977`, auditoria do Dia 05. A correção de gameplay está em `4bb6bb9`.

## Correção reproduzida

Se a primeira amostra da corrida criada aparecia já dentro de uma baliza, a posição parada era tratada como uma travessia. Isso podia iniciar a corrida sem passar pela largada ou creditar um ponto no primeiro quadro após pausa. Reproduzido em bancada antes da correção. Agora, ao começar, voltar da pausa ou perder um quadro longo, o carro precisa sair da baliza e entrar de novo. O relógio continua quando a partida retoma, sem crédito pela saída. As regras de teleporte, limite de altura, tempo e sequência de voltas foram preservadas.

## Resultados

- Linux/Unity 6000.3.29f1 com PhysX: rodou em processo real, sem janela nem GPU, com perfil descartável. O artefato Linux #99 (Dia 28) passou no ensaio original. Em uma cópia desse artefato, as cenas e dependências foram preservadas e a DLL C# de jogo foi recompilada com o código do Dia 06. Esse candidato local também saiu com código 0; não é uma build de distribuição.
- No candidato, o motor carregou as **16 aberturas**, confirmou o tempo das falas e legendas PT/EN, passou pelas nove entradas/saídas de lazer, verificou o Modo Livre, sete pontos de profissão, três carros de serviço, uma entrega paga, desmontagem da segunda câmera, os 20 achados e crédito único em uma volta do Circuito do Morro. O novo teste confirmou que voltar dentro da baliza não pontua. Marcadores: `COSTA_DIA06_RUNTIME_OK`, `COSTA_DIA22_RUNTIME_OK`, `COSTA_DIA24_RUNTIME_OK`, `COSTA_DIA31_RUNTIME_OK` e `COSTA_DIA21_RUNTIME_OK`.
- Campanha em bancada: 32 percursos, 3.008 etapas, três finais e 51.032 verificações, incluindo retomada, rádio de Duda e reabertura de saves.
- Bancadas de atividades: 21 projetos direcionados aprovados. Projetos do Editor de Missões, Criador de Corridas e Diretor estão versionados; passaram respectivamente 71, 39 e 28 verificações.
- Rede isolada: 23/23 cenários de campanha, profissões, fuga e corridas, com 20 retomadas, 58 conexões e 6.355 passos TCP/KCP. Não é teste entre dois aparelhos físicos.
- Falha de missão: 614 verificações; saída de replay: 63; apresentação e retenção de pagamento pendente em três espaços de save: 357. Também passaram os 13 contratos estáticos do Estúdio, incluindo prioridade do objetivo sobre o GPS manual.
- Cinco compilações C# de referência: Windows, Linux, Android, Xbox/UWP e Xbox/GameCore. Nenhuma GitHub Action nova.

## O que ainda falta

Os ensaios não são uma campanha jogada manualmente de ponta a ponta, nem validação de gráficos, áudio ouvido, toque, desempenho ou controle físico. O candidato usa os recursos do pacote anterior e não substitui um Player empacotado da revisão atual. Repetir em Windows, Linux gráfico, Android e Xbox após as builds da fase. Usar save descartável: começar campanha, falhar/retomar em cada tipo de missão, jogar os três finais, repetir as corridas com câmera/pausa e verificar saldo, progresso e ausência de prêmio duplicado.

Referência do pacote usado: [Linux #99](https://github.com/mibel10/CostaLivre2/actions/runs/50497608714), código `37658b6`. A checagem interna existente é isolada e só roda em Player Linux batch com `-costa-validar-dia21` e as variáveis de opt-in/perfil explicitadas no código. Nunca aponte esse ensaio para saves reais.
