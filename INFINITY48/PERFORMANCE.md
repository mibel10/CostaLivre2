# Desempenho

Meta: 60 FPS sustentados no Android em aparelho compatível, orçamento de 16,67 ms. Sem medição deste ciclo. Para comparar, use mesma rota, versão de conteúdo, preset e dispositivo, com aquecimento e duração iguais. Separe percentis e consumo de métricas de bancada; sem inferir ganho em jogo.

- Cadência 90 Hz/limite 60: bancada simulando 450 quadros observou pressão indevida de NPCs/tráfego passar de 1 para 0. Sobrecarga verdadeira ainda aciona a pressão. Nenhum FPS ou consumo em Android confirmado.

- 120 janelas alternando 30/60 no benchmark com relógio e APIs simuladas: 16.166.280 → 564.056 bytes alocados acumulados. Não é pico de RAM, ganho de FPS ou medição em celular.

- 82 arquivos de catálogo: bancada A/B relata 1.453 peças, saída de 24.193.692 bytes idêntica, 1.230 entradas corrompidas recusadas (mesma validação). Alocações da passagem simulada 36.073.328 → 25.480.776 B, mediana 51,160 → 38,804 ms. Sem medir TextAsset real em Player, pico de RAM ou FPS.

- Pneu: 262.248 → 131.152 bytes gerenciados por geração simulada (−131.096 B); estrada e barro sem mudança de pixels ou alocação. Mips e cor no Player pendentes.

- 1.000 ciclos simulados com 8 postes e 2 concretos: mesma assinatura de efeito/estado 9204841D, 34.000→0 blocos criados com pool aquecido e 2.800.208→896.208 bytes gerenciados. CPU isolada sem ganho consistente; heap nativo, PhysX e FPS não medidos.

- Corte de quadras, A/B .NET/duplês: 13.601.788 decisões de visibilidade iguais; extrações solo parado 12.000→1, tela dividida em movimento 48.000→24.000, solo em movimento sem ganho. QA independente preservou estados em 29 callbacks e confirmou 40→12 consultas no ensaio menor; efeitos de câmera, split e reflexão no Player pendentes.

- Pedestres, dublês: cenário com um caminho calculável eternamente bloqueado não retomava rotina em 32 s; passou a retomar em 7,00–8,40 s conforme cadência. Não é ganho de FPS nem testado com NavMesh/PhysX. Áudio da Vila encerra em .200–.233 s em bancada, não um benchmark de CPU/GPU.
- Casco de missão: 312→272 triângulos, sem alteração de AABB ou posições de montagem; não é medição de render no Player.
- Registro exterior: rodovia + módulos reais com dublês .NET, 2.472 fontes consultavam Mesh 7.416 vezes e agora consultam 2.472; leituras de cada um dos três metadados: 2.472→1.258. Na repetição do coordenador, 8,788→8,209 ms em 25 passagens; 3.856.600 B iguais. Não é medida de FPS nem de memória do jogo. Prova em Tools/RegistroExteriorAB.
- Novo fundo da Corrida Noturna: +60 triângulos em um lote no mundo e +2.207 B no catálogo CLM2; comparação de visibilidade em Blender, não FPS. Parada e retomada das sirenes mantêm limite de 2 fontes desktop/mobile e as outras camadas.
- Comparativo Android exige telemetria suficiente de escala e contenção de recursos, sem redirecionar se faltar evidência. Isso não comprova equivalência de imagens nem substitui teste em aparelho.
- Em 5.260 caixas artificiais (+64 fontes anteriores), a última capacidade na preparação NavMesh caiu 8.192→5.324; aferição .NET 1.575.128→1.299.800 B (275.328 B a menos). Em 8.373 caixas, 3.150.088→2.390.712 B no ensaio do coordenador. Sem equivalência a pico real de RAM/tempo Unity. Tentativa de recalcular menos distâncias no worker piorou de 6,345 para 6,572 ms/144 planos no ensaio alternado; rejeitada, sem diff.

### Referência após a revisão visual de 17/12 (05h30 BRT)

Base de produção verificada na main: `d8cfa9721e2b35abbd8dcc933a5055f02714f102`.
Árvores para repetir o comparativo: Assets `0e5c30f3d75dbdd02fb1103a56adeea390570ad5`,
Packages `03f045bcb2dee4cd3e877c0a56a9ea7d98264b82` e ProjectSettings
`d28c77885ddbd2defdcafdab16fc2bfede9b1008`.
Sem Unity Player, GPU física ou dispositivo nesta rodada; FPS, CPU/GPU por quadro
e pico de RAM/VRAM continuam sem baseline em jogo. O ensaio existente passa
25 testes Python e 278.836 verificações .NET em Release e Debug após isolar chuva
radial de alagamento costeiro na própria bancada. Nenhuma mudança em produção.

A partir de 06h: aceitar primeiro mudanças com mesma saída e carga comparável.
Usar estado de gameplay, visibilidade, pixels quando disponíveis e orçamento
visual fixos; não reduzir resolução, distância, densidade, texturas, sombras ou
efeitos. Rodar antes/depois e depois/antes aquecidos, separar alocações dos tempos
e publicar apenas a métrica realmente observada. Para os ensaios em aparelho,
começar pelas rotas de bairro, chuva e hospital de Tools/PerformanceSmokeTests.
Pendências visuais: halos do Mirante, letreiros em movimento, fontes no Wine,
câmeras em dupla e exibição conjunta dos efeitos no Player.

- Postes/halos, 17/12 08h30: 244.002 atualizações com luz, posição, cor, intensidade, sombra e peso equivalentes em dois mundos simulados. No percurso misto, posições 90.983→6.194 uploads, cores 90.983→4.174, peso 90.983→52.292. Dezesseis pares ABBA de 160 mil chamadas: medianas .NET 54,00→45,19 ms no estável e 40,51→35,80 ms no misto, 0 B aquecido em ambos. Incluiu troca de mundo, dia/noite, perfis e rejeição quando se remove a identidade do dono. Luz 33.727; não altera a troca de prioridade do halo do Mirante, não mede Unity/GPU/FPS.

- 17/12 09h — estabelecimentos: 36 mil quadros em seis locais e 53.720 raios/esferas equivalentes. Solo perto do terminal: 240→0 escritas de giro e 168→0 de luz e de ativação em 120 quadros estáveis. Mediana .NET da coordenação 56,85→48,36 ms/200 mil passos; longe/réplica sem ganho material. Impulsos: 480 mil passos equivalentes, limites de 1,5/30 m mantidos; projeções 480.000→320.000 no percurso livre e 465.588→320.000 em colisões/sessão. Rastro/cabo alternativos rejeitados por custo no cenário intenso. Auditoria de 114 criações explícitas de mesh/material/textura não justificou compartilhar as poucas duplicatas confirmadas (~51 KiB brutos); customizações e espelhos continuam independentes. Não é medida de VRAM, PhysX ou FPS.

- 17/12 09h30 — tráfego e montagem de caixas: 658 mil estados de tráfego e todas as sondagens simuladas iguais (vazio/livre, fila Android, tela dividida, host 16). Consultas de pedestres em dupla 306.752→211.757; mediana .NET 57,304→48,512 ms por 2.800 ciclos, não por quadro. O acabamento reaproveita componentes já encontrados na mesma chamada; no caminho canônico, 22.579→13.453 consultas por 5.232 caixas e nenhuma diferença em 8 matrizes de casos, incluindo fallback de colisor, acústica, dano e registro NavMesh. Memória e tempo frio não demonstraram ganho material. QA independente aprovado, cinco perfis Roslyn; sem Unity/PhysX ou FPS.

- 17/12 10h — preparo dos passos: PCM bit a bit idêntico nos cenários com/sem arquivos gravados e falhas recuperáveis. Em 20 pares de quatro preparos .NET: padrão 465.029→123.193 B por preparo e mediana de 11,086→10,590 ms no lote; sem recursos 702.615→212.410 B e 17,162→16,470 ms. Buffer temporário local, sem retenção após preparar. Nenhum som/folga/mixagem removido. Filtro de piso descartado por regressão/ganho imaterial.
- Vegetação: mesma fase espacial fixa, 50.700.000 poses bit a bit iguais em 4.225 pivôs e quatro percursos. Bancada .NET em frente estável 85,93→58,23 ms por 9 mil chamadas, móvel 65,39→48,94 ms e longe 0,1704→0,1689 ms; 0 B em regime e 48 B por entrada iguais. Adereços móveis mantêm posição viva. Janelas/interiores e busca de rotas foram descartados: pior caso ou benefício insuficiente. Sem medição de FPS, renderização da vegetação ou reprodução DSP em Unity.

- 17/12 10h30 — instrumentação, não otimização: o benchmark agora registra a memória do processo reportada pelo SO (contador Unity System Used Memory) só durante a captura, nos pontos existentes de ~500 ms. Primeira/última/máxima observada e cobertura; ausência e dados legados resultam em N/D. Não medir como VRAM, memória total do sistema ou pico contínuo. Validado com 297.215 checagens .NET e 27 Python, cinco perfis Roslyn e variante de ensaio Android. Em 120 janelas com dublês, 6.960 campos anteriores iguais salvo o carimbo UTC, 120/120 handles liberados. Nenhum Player rodado.
- Auditorias de 10h30 sem alteração de runtime: desmontagem de interiores não reteve itens fora dos catálogos/pools previstos; limpeza ao abrir menu pede perfil CPU Timeline e snapshots em Player após repetir ciclos. SaveSmoke passou, arquivo de 256 KiB no fixture: 263.848 B na leitura e 7.168 B na gravação na thread. Não mexer na serialização, nos pagamentos ou na cadência de GC com base apenas nesses dados. Captura de Player necessária para comparar.
