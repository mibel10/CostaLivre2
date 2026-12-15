# Costa Livre 2 Reborn · Resultado do Dia 6

Base A: `a2b7ee25e60e86b655ba626abfe9757ec5f6da55` (Dia 5).
Validação local em Linux na nuvem, sem Codex, Unity Editor, dispositivo Android ou GitHub Actions.
Dez Astra 6.3 com raciocínio xhigh em duas ondas; integração e revisão independentes pelo viber.

O modelo continua **sessão autoritativa do anfitrião**. O anfitrião acumula as decisões de posição/ações, economia e estado das entidades; TCP local, KCP/Noray e serviços de descoberta transportam dados. O relay WebSocket não é o servidor da simulação. O código de relay incluído neste ramo não é um deploy em produção. A validação local separa conexão, decisão no anfitrião e aplicação da réplica; não certifica antitrapaça, crossplay ou serviço online operando.

## Entrega por objetivo

A adoção em código e os testes descritos não equivalem a testes do jogo empacotado. O checklist de lançamento se mantém aberto onde falta evidência prática.

| # | Frente | Alteração e uso no jogo | Evidência e limite |
|--:|---|---|---|
| 1 | Auditoria multiplayer | Conferência do caminho sessão → validação no host → relevância/snapshot → transporte/cliente, livro persistente e descoberta. | Código e ensaios locais; sem servidor público. |
| 2 | Autoridade | Movimento e autorização de travessia com estado consistente no host; preserva o mesmo anfitrião na retomada. | Cenários TCP e KCP sintéticos; geometria real pendente. |
| 3 | Movimentação | Correção e orçamento do deslocamento e das transições, sem alterar os controles offline. | Locomoção/autoridade em integração .NET; sem CharacterController real. |
| 4 | Economia e inventário | Vendas, coleta e transferência derivadas do livro do host, com saldos/recibos consistentes. | Reabertura, retomada, rollback de gravação e capacidade; sem save de jogador real. |
| 5 | Jogadores | Trilha temporal comum para posição, pose, ação e som de réplicas. | Réplicas TCP/KCP; sem captura do jogador no Unity. |
| 6 | Veículos | Curva remota e janela limpa para reentrada e troca de ocupante. | Embarque/saída em snapshots e regressão de carona; sem físicas reais. |
| 7 | Interpolação | Amostragem conjunta e correção limitada nas rajadas. | Bancada C#: 10 mil amostras, 0 B gerenciados após aquecimento, não mede FPS. |
| 8 | Matchmaking | Busca compatível e cancelável, revalidação da sala e anúncios do relay com metadados opcionais. | TCP local e relay WebSocket em loopback; sem UGS/relay em produção. |
| 9 | Reconexão | Até quatro tentativas e cancelamento, preservando o mesmo anfitrião e a mesma instância; retorno seguro de cutscene/menu. | Interrupção, retomada, expiração e sala substituída por TCP/KCP; UI real pendente. |
| 10 | Persistência | Livro autoritativo, migração de slots antigos e gravação atômica de balanço/inventário/recibos. | Testes de rollback, livros antigos construídos e reabertura; sem migração de host. |
| 11 | Proteções | Validação defensiva das entradas, limites do estado aéreo e do movimento, ações confirmadas pelo host. | Testes de guardas, envelope e sessão; não é certificação antitrapaça. |
| 12 | Mensagens | DTOs menores para comandos frequentes, preservando transações e campos obrigatórios. | 9 mensagens de fixture: 19.233 → 790 B de JSON, sem framing; não é banda total. |
| 13 | Relevância | Histerese de distância e corte de opcionais distantes para caber no quadro sem esconder ocupantes/referências importantes. | Cenário sintético de estresse 49.138 → 32.738 B no quadro comparado; não é capacidade real. |
| 14 | Streaming | Cache e buffer duplo de planos exteriores; previsão de interiores individual para P1/P2. | 1.000 consultas estáveis do planejador C#: 1.000 → 0 agendamentos; 128.136 → 0 B na thread chamadora; sem medir RAM do jogo. |
| 15 | Instancing | Instancing por célula dos postes em pé com materiais e malhas compartilhados e retorno aos renderers individuais na queda/incompatibilidade. | 22 ensaios de comandos/fallback .NET; patches não medem renderização. |
| 16 | Draw calls | Combina as 32 escoras do aro/raios do Mirante em duas malhas, mantendo oito gôndolas independentes. | 192 comparações de transformações e cores em bancada; não são 30 draw calls de GPU medidas. |
| 17 | LOD | Limiares por tamanho e perfil, com transição para detalhes finos e decals. | Regras nativas de LOD e testes de limiar; transições visuais no Unity ainda pendentes. |
| 18 | Culling | Filtragem por setor/quadra, histerese, duas câmeras e retorno a culling nativo em sondas/espelhos/casos incertos. | 173.179 checagens de geometria em .NET; não altera colisores nem grupos que lançam sombras. |
| 19 | Texturas e mipmaps | 4 → 9 mapas com streaming, prioridade conforme importância e limites que recuperam gradualmente sob pressão. | 18 importadores verificados e 92 checagens da política; não é VRAM observada. |
| 20 | Shaders | Mar evita cálculos fora de alcance; poças pulam sondas quando não contribuem. | 600/600 variantes DXC sob URP 17.3; GPU e aparência final pendentes. |
| 21 | Alocações e GC | Retém buffers de streaming e reservas; evita refazer planos idênticos. | A/B local de alocações acima e zero no pool isolado; pausas GC do jogo não medidas. |
| 22 | Pooling | Reutiliza mobiliário e luminárias dos interiores; limites mobile/desktop e liberação sob pressão. | 48 mil operações da estrutura em bancada; teste de ciclo no Unity incluído, não executado na nuvem. |
| 23 | Física e animação distantes | Distribui primeiros passos pesados da frota solo entre quadros e usa a cadência visual existente na equipe de rua, considerando as duas câmeras. | Bancada C# de 16 carros a 60 Hz: pico 2/16 no mesmo quadro; não é medição de PhysX ou de FPS. |
| 24 | Resolução dinâmica | Histerese por janelas; GPU comprovadamente saturada reduz a escala e carga de CPU não força a mesma resposta. | Cinco alvos e 576 combinações de escala em bancada; não mede frame time do jogo. |
| 25 | HUD de diagnóstico | HUD opcional em Opções → Gráficos → Diagnóstico, com dados de quadro, memória e rede quando disponíveis. | Testes de texto/cache e perfis Roslyn; layout/counters dependem do Player. |

## Evidências de integração

- Código testado: [commit de implementação](https://github.com/mibel10/CostaLivre2/commit/eedd129eb2d9bd4db655eb37a8f47d7fd36901b7), árvore Git `bd5ce62a6c2184f4dc9db0c5543bf7a87e2ee0a1`.
- **51 suítes .NET** passaram (inclui o relay local TCP/WebSocket) e **29 testes Python** passaram (coletas/pareamento, cenas e água).
- Integração na versão **47**: **46/46 cenários; 110 conexões iniciais, 33 retomadas confirmadas, 10594 passos de rede.** Usa TCP privado e KCP em memória. A matriz complementar de rede passou **15/15**, com 30/100/250 ms e 0–10% de perda simulada; o chat chegou a **4250 ms** no pior caso da matriz. As duas pontas precisam da versão 47: builds antigas são recusadas na negociação. A busca rápida externa depende de metadados do relay atualizado ou anúncios MPS compatíveis.
- Roslyn: **372 fontes em cinco perfis**, sem erros (111–112 avisos). Isso não produz APK, executável ou APPX.
- DXC externo com URP 17.3: **600/600 compilações** de etapas/variantes, 341 avisos distintos incluindo headers; verificados 18 mapas de textura. Não é importação, build nem renderização do Unity.
- **87 arquivos** de código, importação e testes nos **24 commits** antes deste relatório; **1.005 GUIDs anteriores** preservados, 1011 no total. Sem cenas, áudio original, FBX, configurações de projeto, pacotes ou workflows modificados.
- Revisão cruzada do transporte, recibos e lotes. Corrigida a combinação dos recibos de venda com DTOs menores, a diferenciação entre busca lenta e ausência de salas e a restauração em paralelo do HUD e instancing no OnDisable. No Android, a seleção de luzes por objeto em lotes precisa de inspeção noturna. No PC, o GPU Resident Drawer existente pode reduzir o ganho marginal de envios explícitos.

## Validação prática ainda necessária

- Android: gerar A/B de `Tools/PerformanceSmokeTests/README.md`, mesmo aparelho/perfil, uma volta de smoke e 20 ciclos sustentados. Metas: 60 FPS, −40% de draw calls e −30% de memória Unity por rota, **não medidas nesta entrega**.
- Unity: Play Mode na Orla e em interior, direção sob chuva e cruzamentos, troca de câmera, teleporte, restauração de objetos e duas vistas. Medir CPU, GPU, memória, GC e frame time em player real.
- Duas builds da mesma revisão: matchmaking e reconexão no relay/UGS reais, troca de motorista, latência, perda, dia/noite e reabrir o livro. Repetir em LAN e online. Não implica migração de autoridade.
- Nenhum build Android, Windows, Linux ou Xbox executado nesta etapa. Nenhuma alteração na `main`, releases ou visibilidade.

## Arquivos de implementação e teste

<details>
<summary>Expandir lista</summary>

- `Assets/Editor/CostaMobileImportOptimizer.cs`
- `Assets/HarborPrototype/CostaAdaptiveBudget.cs`
- `Assets/HarborPrototype/CostaBenchmark.cs`
- `Assets/HarborPrototype/CostaCitizenRules.cs`
- `Assets/HarborPrototype/CostaCity.cs`
- `Assets/HarborPrototype/CostaCorteDeQuadras.cs`
- `Assets/HarborPrototype/CostaCorteDeQuadras.cs.meta`
- `Assets/HarborPrototype/CostaCurvaDaFrota.cs`
- `Assets/HarborPrototype/CostaDiagnosticoHud.cs`
- `Assets/HarborPrototype/CostaDiagnosticoHud.cs.meta`
- `Assets/HarborPrototype/CostaExteriorStreaming.cs`
- `Assets/HarborPrototype/CostaHeistValidation.cs`
- `Assets/HarborPrototype/CostaInterest.cs`
- `Assets/HarborPrototype/CostaInteriorStreaming.cs`
- `Assets/HarborPrototype/CostaInteriors.cs`
- `Assets/HarborPrototype/CostaInternetRoom.cs`
- `Assets/HarborPrototype/CostaLedger.cs`
- `Assets/HarborPrototype/CostaLedgerHeists.cs`
- `Assets/HarborPrototype/CostaLotesDePostes.cs`
- `Assets/HarborPrototype/CostaLotesDePostes.cs.meta`
- `Assets/HarborPrototype/CostaMpsRooms.cs`
- `Assets/HarborPrototype/CostaOnlinePanel.cs`
- `Assets/HarborPrototype/CostaOrcamentoExterior.cs`
- `Assets/HarborPrototype/CostaOrcamentoMips.cs`
- `Assets/HarborPrototype/CostaOrcamentoMips.cs.meta`
- `Assets/HarborPrototype/CostaPolishValidation.cs`
- `Assets/HarborPrototype/CostaRegioesExternas.cs`
- `Assets/HarborPrototype/CostaRemoteView.cs`
- `Assets/HarborPrototype/CostaReservaInterior.cs`
- `Assets/HarborPrototype/CostaReservaInterior.cs.meta`
- `Assets/HarborPrototype/CostaRoomBrowser.cs`
- `Assets/HarborPrototype/CostaSession.cs`
- `Assets/HarborPrototype/CostaSessionActivities.cs`
- `Assets/HarborPrototype/CostaSessionEconomy.cs`
- `Assets/HarborPrototype/CostaSessionInterest.cs`
- `Assets/HarborPrototype/CostaSessionParkour.cs`
- `Assets/HarborPrototype/CostaSessionSquads.cs`
- `Assets/HarborPrototype/CostaTraffic.cs`
- `Assets/HarborPrototype/CostaTrilhaRemota.cs`
- `Assets/HarborPrototype/CostaTrilhaRemota.cs.meta`
- `Assets/HarborPrototype/CostaWire.cs`
- `Assets/HarborPrototype/HarborBlockout.cs`
- `Assets/HarborPrototype/HarborGraphics.cs`
- `Assets/HarborPrototype/HarborHud.cs`
- `Assets/HarborPrototype/HarborMenu.cs`
- `Assets/HarborPrototype/HarborRun.cs`
- `Assets/HarborPrototype/HarborStreetLights.cs`
- `Assets/HarborPrototype/Resources/Harbor/AsphaltResponse.png.meta`
- `Assets/HarborPrototype/Resources/Harbor/CoastalPuddle.shader`
- `Assets/HarborPrototype/Resources/Harbor/CoastalWater.shader`
- `Assets/HarborPrototype/Resources/Harbor/ConcreteResponse.png.meta`
- `Assets/HarborPrototype/Resources/Harbor/SteelColor.jpg.meta`
- `Assets/HarborPrototype/Resources/Harbor/SteelNormal.jpg.meta`
- `Assets/HarborPrototype/Resources/Harbor/SteelResponse.png.meta`
- `Server/relay/relay.mjs`
- `Tools/CitizenSmokeTests/Program.cs`
- `Tools/Graphics/test_agua.py`
- `Tools/HudSmokeTests/HudSmokeTests.csproj`
- `Tools/HudSmokeTests/Program.cs`
- `Tools/InstanciasSmokeTests/Bancada.cs`
- `Tools/InstanciasSmokeTests/InstanciasSmokeTests.csproj`
- `Tools/InstanciasSmokeTests/Program.cs`
- `Tools/LiberdadeSmokeTests/Adaptadores.cs`
- `Tools/LiberdadeSmokeTests/LiberdadeSmokeTests.csproj`
- `Tools/MipsSmokeTests/MipsSmokeTests.csproj`
- `Tools/MipsSmokeTests/Program.cs`
- `Tools/PerformanceSmokeTests/README.md`
- `Tools/PerformanceSmokeTests/relatorio_android.py`
- `Tools/PerformanceSmokeTests/test_android.py`
- `Tools/QA/RelayLocal/Program.cs`
- `Tools/QuadrasSmokeTests/Program.cs`
- `Tools/QuadrasSmokeTests/QuadrasSmokeTests.csproj`
- `Tools/RegioesSmokeTests/Program.cs`
- `Tools/RegioesSmokeTests/RegioesSmokeTests.csproj`
- `Tools/RegioesSmokeTests/ReservaDeSalas.cs`
- `Tools/RegioesSmokeTests/StreamingEmRepouso.cs`
- `Tools/SaveSmokeTests/Program.cs`
- `Tools/SessionIntegrationTests/Ambiente.cs`
- `Tools/SessionIntegrationTests/BuscaDeSala.cs`
- `Tools/SessionIntegrationTests/ComandosCurtos.cs`
- `Tools/SessionIntegrationTests/EconomiaPersistente.cs`
- `Tools/SessionIntegrationTests/Locomocao.cs`
- `Tools/SessionIntegrationTests/Program.cs`
- `Tools/SessionIntegrationTests/Relevancia.cs`
- `Tools/SessionIntegrationTests/Replicas.cs`
- `Tools/SessionIntegrationTests/RetomarSala.cs`
- `Tools/Visual/ruas_costeiras.py`

</details>
