# Verificação

Nenhum teste desta operação concluído na abertura. A confirmação das builds Windows #61, Android #62 e Xbox #63 pertence ao acompanhamento anterior. Registre nome do teste, revisão, ambiente, resultado observado e lacunas. Diferencie verificação estática, teste .NET, build Unity e teste em dispositivo.

## Primeira verificação

- Baseline code-level: executadas suítes Campaign, Save, Performance, Tráfego e Vehicle. Logs sem falhas; 458 verificações puras de campanha, 274.366 de desempenho, 942.705 de trânsito e 53.304 de condução. Nenhum Unity/PhysX.
- Veículos (primeiro lote): 85/91 antes (seis casos negativos) e 91/91 após na bancada .NET com contatos injetados, repetida na integração. Sem teste de controle físico ou render.

- 05.2: 112/112 na integração, contatos injetados .NET, sem PhysX (100/112 na base do agente).
- 06.1: 8.540 verificações ópticas e 60 mil amostras sem alocação gerenciada na integração; não mede GPU, FPS ou imagem Unity.

- Falha solo, 84 verificações, 0 falhas na integração (15 falhas em 84 antes, na bancada de referência). Pedestres: 176.402 verificações .NET. Cadência Android: 275.310 verificações de desempenho; janela simulada a 90 Hz com limite 60 deixou de marcar pressão indevida.

- Integração desta revisão: condução 157/157 (.NET com contatos injetados), falha/morte 602/602, desempenho 276.680 verificações. Sem Unity ou FPS medido.

- Conversas: 177.311 verificações de moradores. Nos cenários isolados 24/36/52, duplas atendidas 4→12, 4→18, 6→26. Concreto: regressão de cor e reset passou em bancada. Android adaptativo: 276.730 verificações .NET, 21 Python. Controles: lote 1, 1.400 verificações em cinco perfis. Estrutura de APPX: 20 regressões Python e APPX oficial anterior, sem teste em console.

- Integração: destruição em tela dividida, colisor sem corpo e restauração passaram na bancada .NET; controles 1.445 verificações. Mixer: 10.248 quadros de troca de passada com Playables simulados, salto máximo inicial de 0,0000001 ciclo; sem medição de ossos no Unity.

- 19.803 verificações de postura e 153.643 de marcha baixa; 6.013 verificações de recados com WAVs reais e reprodução simulada. Pacotes/wrappers 26 testes e APPX antigo. Catálogo: 5.265.382 verificações com 82 assets reais e dublês Unity.

- Rede 11.1: 63/63 cenários integrados, TCP em loopback/KCP em memória. Não é host-client no Unity ou internet real.

- Após 11.2/11.3: 67/67 cenários de sessão no reaproveitamento integrado, 161 conexões iniciais, 47 retomadas e 15.506 passos de rede. Pneu/estrada/barro: bancada 98.304 texels RGBA idênticos.

- GPS: 17.952 Xbox, 21.677 Android, 17.948 padrão em lógica simulada. Radar 314.893; HUD 628.822 mais 78 checagens diagnóstico. Transporte/serviços na última aceitação: 70/70, 167 conexões iniciais, 47 retomadas, 15.531 passos, sem Unity Player ou rede pública.

- Mapa controle: Xbox 17.966, Android 21.692, padrão 17.962 checagens. Áudio: 18/18 com criação/escrita de clipe simulada; não é áudio real da Unity. Óptica: 24.568; 60 mil amostras sem bytes gerenciados. Contêiner 1.272 vértices e 720 triângulos, uma peça de grupo e AABB/BoxCollider mantidos. Grade Android: 10 testes do pipeline, não valida repositório no runner real.

- Revisão independente do save: 11/11 migração de primeira gravação, 72 reaberturas/1.524 verificações de checkpoint/slots, 8 reaberturas no mesmo processo, host local cobriu legado e leitura transacional, sem usar saves reais. Revisão 17 pós-abertura: 36/36 bloqueios do writer-lock/.0/.1; 594 verificações.
- Integração final local: 71/71 sessões, 167 conexões iniciais, 47 retomadas e 15.833 passos (loopback e KCP simulado). QA independente também relata 15/15 matriz de perda/latência e 6 perfis Roslyn. Sem Unity Player e sem build desta revisão.
- Efeitos: 3 casos de falha de síntese com 600 chamadas cada; 12 decisões de volume de 4 alertas com mudo/retomada. Áudio simulado.

- HUD 42.170 Xbox / 51.944 Android / 42.166 padrão em bancada. Saída de emergência: 733/733 com contatos injetados (589/733 antes). Não avalia colisões PhysX ou posicionamento físico na cena real.

- 04.3: 177.344 checagens de cidadãos e 942.705 de trânsito na integração. A/B com 40 sondagens em dublê de malha/visibilidade: posição não muda se inválida; até 1 candidato/tick e sem desalocar/recriar corpo.

- 44/44 hitbox virtual (.NET), 2.016 sequências de pausa + 10.248 trocas, 205.424 verificações do solver de apoio, 69 verificações de slots com 11/11 migrações, 74/74 sessão (173 conexões, 47 retomadas, 16.267 passos). 21/21 blobs do lote revisado conferem com QA independente; sem regressões P0/P1 observadas na bancada. 13 testes de pré-verificação Gradle, sem prova de disponibilidade do repositório no runner até a #66.

- Controles: 1.860 verificações na integração, casos de carregar perfil e mudanças de FPS. Rede: 96.305 checagens TCP loopback e perda/latência simuladas; sem host Unity real.

- Destruição: testes de duas telas, colisor, retorno de 64 blocos sem renderer e 22 quedas simultâneas passaram. A validação Unity real do Xbox #64 confirmou estrutura do APPX e publicou artefato; falta instalar em Xbox Dev Mode.

- Estacionamento: 3.370 verificações de chamados, 225 de planta regional, 135 de entrada nas três garagens em dublês e 7/7 cenários de serviços na matriz do especialista, com prêmio único após gravação. Integração repetiu Dispatch e serviço. Sem manobra real no Unity/PhysX.

- Coordenação: seis compilações Roslyn, 400 fontes × 169 referências, sem erros; não são builds Unity. Diário: 42.193 Xbox, 51.966 Android, 42.189 padrão; 15 estados ambientais e vento a 30/60/120 Hz. Rotinas: 177.349 verificações em regras; 942.705 tráfego e comparação A/B local dos especialistas. Save: 18/18 em três slots e dois processos .NET em disco descartável; em falhas induzidas sem duplicação/escrita obsoleta.
- 196.147 checagens de fotografia (inclui 120.000 quadros válidos), 4.096 A/B sem mudança de EV simulado/passes; sem render do Player. Registro exterior: 6.828 fontes, 421 grupos CLM2 reais, matrizes/orçamento/ordem preservados. Rede: coordenação 76/76 TCP/KCP simulado, 185 conexões, 59 retomadas; mais 2/2 convites testados com o diagnóstico combinado. QA16: 18/18 multiprocesso, 9/9 casos extras de falha/espera do banco, 6/6 compatibilidade bidirecional dos três slots, 11/11 migração, 7/7 sessões e seis perfis. Ainda sem gameplay/dispositivo.
- Ré: 1.165/1.213 no A e 1.213/1.213 no B; 48 casos corrigidos com contatos injetados. Chassi: 1.376.206 checagens. Toque: 8 motivos em falha no A, 136.349 checagens UI no B (51.967 Android), mais 9 pontos independentes. Nenhum aparelho/PhysX ou IMGUI testado.
- Toque: 136.352 UI, 9 casos externos; PTT 18/22→22/22 e 51 gerais; sem microfone ou rede. HUD/slot do pagamento 357 em três slots, 18/18 disco, 11/11 migração, 8/8 rede local segundo 17. Embarque: 28.160 poses simuladas, repouso em deslocamento 504→0, 52.761 regressões. Falha no mesmo quadro: 611/614→614/614. Nenhum teste em aparelho/Unity Play nesta rodada.
- Trilha: 5.076 chamados, 225 layouts, 38 cenários independentes de linha de visão/fila, 7 do especialista/3 independentes em sessão, sem Player. Local de solo no passeio x=48,28; 14,55 m sem degrau e 21,19–24,80 s simulados com 14 s de ajuste e 3,2 s de observações (prazo 55 s). 1.945 controles +40 independentes e 51 PTT. Sirene: 8/8 com dublês, 5/5 sessão e 5 perfis pelo agente. Destruição mantém hash 9204841D nos casos normais; teste de desmontagem passa. Placa: 45 catálogos regenerados, testes de encaixe/montagem sem física nova, Blender sem Unity.
- Coordenação: 1.661/1.661 condução com contatos injetados (A 1.629), mesmos números de consultas. Android: 24 Python e 278.834 checagens .NET, travamento de 2 s sintético reprova estabilidade; comparação de trajeto incompleto fica inconclusiva. Qualidade observada de 70%→40% não pode aprovar metas ainda que métricas brutas melhorem.
- Carro: 1.661 condução + 8 fonte real com contatos injetados; rollback ou lateral puro sincronizam sem dano, percurso legítimo e frente/ré preservados. Rede: 79/79 no especialista; 3/3 de reconexão/limites no coordenador, 17 conexões/6 retomadas. Pacotes: 11+26 testes do coordenador; 43 do especialista, incluíram GNU tar/fixtures e pacotes oficiais Windows/Xbox. Save: 33/33 subprocessos/3 slots, direito persistido pode quitar atomicamente; se só estava na memória, não tem como recuperar com segurança. 6 perfis C# × 400 fontes no conjunto local, sem erros; não Unity.
- Instrumentos Android: 25/25 Python. Reproduz atraso longitudinal nas rotas Bairro/ChuvaNoite com pico de 2.000 ms e rejeita desvio lateral, altura, adiantamento, atraso anterior ao pico ou sem evidência. Testes sintéticos, nenhum FPS medido.
- 30 A/B de pedestres a 30/60/120 Hz e cinco cadências de simulação. Em bloqueio induzido, destino derivava 5,25–6,75 m e não concluía em 22 s antes; agora o endereço não deriva e chega em 5,45–7,00 s nos cenários. Trajeto livre idêntico e sem teleporte no modelo. 47 vínculos estáticos e 177.349 regras passaram. Sem NavMesh real.
- 105 A/B de perda de cobertura: duas perdas dão dois replanos, mesmas leituras periódicas; sem NavMesh/teto alternativo, rotina retorna após três falhas. 24/24 de versões de save, CLI usa repositório e temporários. 60.989 fontes da navegação e 2.126 avanços equivalentes, 33.746 de regiões e cinco perfis pelo agente; sem NavMesh/Unity Player real.
- Pouso P2: 180→0 misturas partindo de pose incompleta em 10–144 Hz fixos/oscilantes, até 11,62% de clipe omitido→0 em bancada. 52.761 regressões de animação, cinco perfis pelo agente; Unity Player em tela dividida pendente.
- Confirmação em tela dividida: 136.589 checagens nos 3 perfis + 15 independentes nos ramos de Xbox e PC, 1.945 controles; teste de reabertura focada em Continuar em dupla, reconexão descartando toque A, B/Esc cancelam. Unity/dispositivos pendentes. Android #66 compilou Unity, conferiu arquivos e publicou 136.110.217 B (SHA256 c666ae891c6c62867b31ffa9f27a749d139d3b308552f343e5b42189876a5a1b), código c8352fbf9eaa264c34cb416092133edd6fcb820e.
- Áudio ambiente `8dab6a4`: 21/21 independentes (14 oficiais + 7 extras); a bancada estável de 12 mil passos fez uma busca e zero alocação gerenciada. Sem áudio no Player.
- Assentos `c7f2978`: QA 10/10 (40 conexões, 18 retomadas, 3.754 passos na repetição); 84/84 na suíte do especialista. Bancada de eventos `dbe293d`: 96.450 verificações de rede locais após integrar as duas mudanças. Sem Player/PhysX.
- Linux `cda6cb6`: 45 testes offline do especialista, 13/13 no publicador pela coordenação; sem build Linux nova.
- Replay `d913d8a`: 49/49 em QA independente; 614 checagens de falha/cursor, 50.900 da campanha offline simulada na coordenação. Sem teste no Unity Player.

- `0d2cf3f` GPS: 40 verificações focadas, 9 QA independentes de HUD duplo, 314.893 radar e 614 falha/cursor. Cinco perfis C#. Marca manual/serviço e replay preservados.
- `bc382e3` + `d662c16` áudio: revisados somente em conjunto; 7 grupos de bancada, 100 mil leituras estáveis/0 B no cenário, cinco perfis C#, 3 integrações locais do especialista. Unity Player e áudio físico não testados.

- Orla sobre `9c2457f`: 8/8 cenários focados (24 conexões, 12 retornos), 94/94 sessão (252 conexões, 87 retornos, 25.665 passos), e suíte Leonida aprovada. Nos A/B anteriores, o resultado e a revanche falharam sem cada correção; QA independente 11/11 + 5/5, sem Player. A matriz complementar P50 foi 79/80 com uma hipótese inválida: no caso 250ms/10% o prazo venceu antes do primeiro retorno ao jogo. O protocolo 51 permanece o mesmo; não houve nova build.

- 20h45 BRT: `DanoDoMundo` passou 1.000 ciclos de superfície transitória preservando as 320 peças persistentes, além dos canários de dano/efeitos e 1.000 consultas de retorno em câmera dupla. Compilação de referência em Windows/Linux/Android/Xbox UWP e GameCore passou. Na revisão da base, Última Balsa 560 verificações e Último Depósito 512 sementes/36 verificações de rota. Não equivale a Player, PhysX ou FPS.

- QA16 20h55: 6/6 cenários de isolamento de saves sintéticos, 18 verificações estruturais, banco 5/5 casos da transição de protagonista, tutorial 2.888 checks em bancada, interface 42.274 (Xbox) / 52.069 (Android) / 42.268 (padrão). Sem UI renderizada, sem dispositivos.


22h03 BRT: OpticaSmokeTests 40.730 e 18 Python; cinco perfis (428 fontes, 0 erros). Comparação da descontinuidade da maré e espuma na meia-noite em modelo, preservando 06–18. Sem execução do Unity Player ou build.


22h10 BRT: vitrine e provador alinhados aos trajes da partida. 16 variações de figurino e alternância roupa/polícia/campanha exercitadas em bancada; testes de relevância, lojas e retomada em 51. Medição de tamanho C# não comprova resultado de Unity/IO ao vivo.

22h11 BRT: faróis personalizados em 32.707 verificações de LuzTests (rechecagem do coordenador), 53.304 de condução, 36 DXC, 5 perfis; alcance/intensidade/abertura iguais em 13.608 condições. Sem Unity Player, sem FPS.

22h13 BRT: HorizonteTests 7.955 e suíte da água 4/4 na integração. Auxiliares: 20 Python, 40.730 C# de óptica, 3.990 de cor, 36 DXC, cinco perfis C#. Blender externo é estudo de geometria; render de água externo se aproxima dos shaders, mas não valida Unity Player.

17/12, revisão cruzada 02h30 BRT: oito composições de tela dividida em DXC/EGL/llvmpipe (duas orientações, quatro formatos) ficaram idênticas ao inverter P1/P2; alfa igual e a sombra não clareou canais. 47.525 asserções, 7.680 combinações e 180 trocas rápidas em callbacks C# com dublês. A captura dos espelhos e sondas é pedida fora dos callbacks; a ordem interna do Unity não foi executada. A injeção deliberada de globais antigos no shader de reflexo não representa o fluxo de produção. Correção `9329fd4`: cabine nos carros simplificados, 696 falhas em A → 0 em B, 15.948 verificações, 27.300 raios e cinco perfis C#; solo/online com guardas simuladas. Repetir no Player em movimento com carro assumido do trânsito. Nenhum FPS, hardware gráfico ou partida real foi validado.

04h BRT — cenas: inventário das duas cenas de Assets/Scenes (uma habilitada na build), referências internas + 53 dependências diretas/79 travadas. Teste estrutural agora exige preservar a fila de cenas no modo livre e no replay (`eb233b5`); 13 Python, quatro mutações rejeitadas, 6.034 verificações C# (500 ciclos completos). Não cobre todos os cenários de Assets/_Project nem roda Unity.

04h30 BRT — DXC revisou 36 variantes da água, 216 do vidro e 30 da atmosfera (282/282, sem falhas finais). O pacote local de cabeçalhos estava incompleto para atmosfera; a repetição usa Blit.hlsl oficial do Core 17.3.0 e confirmou Common.hlsl idêntico ao da bancada. A falha inicial de include não é bug do jogo. Compilação externa não valida passes do Unity, driver, desempenho ou imagem na cena.

Revisão de noite/chuva das placas: 6.912 combinações sintéticas por letreiro, fonte CostaCompat/FreeType, materiais e textos equivalentes com os fundos carregados. Sem regressão atribuível aos dois patches, sem ajuste de luz. Conferir subtítulo de Calado na carga fria e Linha 02 em resolução interna baixa, com as fontes legada e compatível.

Verificação da coordenação no conjunto montado: 124/125 na execução completa (só vagasvisuais simultâneo falhou); oito repetições isoladas passaram em cada lado do comparativo. O cenário opcional vagasvisuaisLotes é teste, não solução da admissão. O limite existente não mudou.
