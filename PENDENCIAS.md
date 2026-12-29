# PENDENCIAS — Costa Livre 2

## Mundo Aberto Vivo & Contratos Emergentes (27/12 · Protocolo 63)

- **Builds alinhadas ao Protocolo 63**: clientes no Protocolo `62` serão recusados de forma limpa em salas no Protocolo `63` (`[CL2-02]`). Testar em sessão real **host + cliente** que ambos veem o mesmo fugitivo, carro de exportação e encontro de rua 2.0, e confirmar pagamento único (sem duplicar em reconexão/spam).
- **Validar em Player/hardware (PC, Xbox Dev Mode e Android)**:
  - **Quadro físico no Porto** (`14.5, 22.5`) e atalho **Contratos** na Pausa (Modo Livre), conferindo que não aparecem durante campanha/golpe e que apenas 1 contrato ativo (Fugitivo ou Exportação) roda por vez.
  - **Caça a Recompensas**: captura viva (`[E]`/`[X]`, `100% + 20%`) vs neutralizado (`[G]`/`[Y]`, `60%`), timeout, atualização do rádio e `CostaCartaoMissao`.
  - **Exportação Portuária**: coleta do carro no bairro, procura policial (`1★–2★`), entrega na zona iluminada do Cais (`22.5, 12.0`), bônus **Impecável** (`>= 90%`, `+25%`), combo crescente ao entregar em sequência e reset ao cancelar/destruir.
  - **Encontros de Rua 2.0**: renderização 3D leve (pool fixo), escolha `Ajudar` (`[E]`/`[X]`) vs `Saque/Confrontar` (`[G]`/`[Y]`), bloqueio com chat aberto e ausência de regressão de FPS no Android.
  - **HUD, Radar & Áudio**: marcadores no minimapa/bússola/mapa completo (`reduzirMovimento`), faixa compacta com barra de integridade dentro da `SafeArea` (Android e alto contraste TV), manchetes no rádio, escalada na trilha dinâmica e háptica.

## Varredura 360° de Bugs & Polimento Cirúrgico (25/12 · Protocolo 62 preservado)

- **Validar em Player/hardware (PC, Xbox Dev Mode, Android e host+cliente)**:
  - Prompts **GTA VI** em cartão contrastado dentro da `SafeArea` (teclado `[E]/[G]/[B]/[R]` e controle Xbox `[→]/[←]/[↓]/[↑]`), chip `Disfarçado (-60% visão)` sem colidir com estrelas/despacho e bolsa tática 3D visível apenas fora do carro ou com o parceiro.
  - Cancelar o tour do **Benchmark Visual** no controle Xbox com `B`, testar que abrir o **chat** bloqueia `E`/`G`/`B`/`K`/`R`/`V`/`Alt`, e confirmar que no **online** (inclusive como host) bypass solo, polícia tática solo e comboio (`25 s` cooldown) não interferem no saldo/estrelas da sessão.
  - Em **tela dividida**, confirmar que o controle do P2 não fecha a Câmera Cinema nem abre a Roda Radial do P1, e que P2 + *Último Depósito* seguem a mesma curva de câmera (`Linear`/`Precisa`/`Ágil`) e `Inverter Y`.
  - Desconectar o controle com a **Roda Radial** aberta em slow-mo, fazer `Alt+Tab` e retomar com `A` sem ficar preso em câmera lenta nem disparar pulo involuntário; confirmar ausência de clique PTT atrasado ao pausar/suspender.

## Trilha Dinâmica, Rádio Policial Vivo (Protocolo 62) & Pacote Console Xbox (25/12 · commits `9db26a82`, `dc9caf48`, `15b4e74b`, `5820aa00`)

- **Builds alinhadas ao Protocolo 62**: clientes no Protocolo `61` serão recusados em salas do Protocolo `62` (`[CL2-02]`). Testar em sessão real **host + cliente** que ambos recebem o mesmo despacho (`CostaDespachoNet` em `CostaPoliceFrame`) citando bairro real, veículo/a pé/armado, SWAT, helicóptero e `Código 4` na fuga limpa, e confirmar recusa limpa de pacotes de versão antiga.
- **Trilha Sonora Dinâmica & Rádio Policial (PC / Xbox / Android)**:
  - Testar transições suaves entre `Stealth`, `Tensão/Busca`, `Perseguição 1★–2★`, `Ação Pesada 3★+` e `Alta Velocidade/Racha`, além dos 3 stingers (`EscalouPesada`, `EscapouLimpo`, `MissaoConcluida`).
  - Confirmar convivência com o Rádio FM ligado (rádio domina no passeio; em `3★+`/tiroteio/raid a trilha assume e abafa o rádio suavemente para `0,25×`) e conferir o equilíbrio sonoro do squelch de abertura/fechamento PTT.
  - No Android físico, confirmar limite de 2 vozes ativas, ausência de estalos nos loops e zero regressão de FPS/temperatura.
- **Pacote Console Xbox (Dev Mode & Controle)**:
  - Testar alternância de curva da câmera (`Linear` / `Precisa` / `Ágil`) e toggle **Trava LT (Solo)** (confirmar atuação suave em solo e bloqueio total em sessão online).
  - Desconectar o controle físico em **solo** (pausa automática + cartão modal `[A]` exigindo reconexão neutra antes de retomar) e em **online** (aviso no topo sem congelar a sala).
  - Conferir orçamento pleno de áudio espacial no Xbox solo (reduzindo apenas na tela dividida ou pressão de memória) e leitura do rodapé TV (`[A]`/`[B]`/`[LB]`/`[RB]`) na aba Opções.

## Polimento Xbox & PC (24/12 · commits `b935634d`, `679d9145`, `7fcae4fc`, `21759103`)

- **Xbox One / Series Dev Mode**:
  - Testar alternância **Desempenho (60 FPS · Leve)** vs **Qualidade (30 FPS · Volumetria + Sombras HD)** com controle físico; conferir uso de RAM/GPU (`AppMemoryUsageLimit`), FPS real e que a tela dividida/pressão de memória volta ao orçamento leve automaticamente.
  - Conferir painel completo de Diagnóstico no Xbox (sem sobreposição de texto) e Roda Radial em modo Alto Contraste na TV (`LB` + analógico direito).
- **PC (Windows / Linux)**:
  - Testar modos **Janela / Sem bordas / Tela cheia exclusiva**, seletor de resolução (`>= 960×540`), atalho `Alt+Enter`, e **Silenciar em 2º plano** no `Alt+Tab` (inclusive voltando para o volume exato do canal `Geral`).
  - Conferir badges coloridos com controle **Xbox** e **PlayStation** (`×/○/□/△`, `L1/R1`) no HUD, Roda Radial e menu de abas, além do som sutil de navegação (`FocusMoved`) e respeito ao volume de `Interface`.
- **Controles & Tela Dividida (P1 + P2)**:
  - Validar `Inverter Y`, `Sensibilidade ao mirar (ADS)` e `FOV base` (`56°–84°`) em solo e tela dividida.
  - Validar vibração dos 4 efeitos corrigidos (`GearShift`, `CaliberHeavy`, `CobbleRoad`, `GlassCrunch`) e vibração dedicada no controle do **P2** (tiro, pouso, motor/derrapagem, colisão e parada ao pausar/perder foco).

## Upgrade Gráfico Arcade / Solar Ultra-Vibrante (24/12 · commits `e5d1c3a8`, `dfffa73e`, `9b71e659`)

- **Inspeção visual e FPS em hardware (PC HD 4400 + GPU dedicada, Android físico e Xbox)**:
  - Conferir céu azul-royal, pôr-do-sol violeta-coral, brilho diurno/noturno, mar turquesa cintilante, poças espelhadas e letreiros noturnos em Santa Luz, Calado, Vértice e Costa Rosa.
  - Conferir raios solares no crepúsculo e cones de poste à noite (`_CostaGodRayWeight`/`_CostaConeDensity`) em PC Médio/Alto/Ultra, nitidez do **TAA CAS (`0,28`)** e filtragem anisotrópica no asfalto em ângulo rasante (`TextureQuality >= 1`).
  - Conferir reflexos na lataria de fábrica (`Finish.Paint`) e nas pinturas metálica/perolizada da oficina (`CostaVernizVeicular`), inclusive em solo e tela dividida.
  - Confirmar que **Bloom permanece desligado** no Android, Preset Baixo (`0–1`), `Extreme` e com `ReduzirClaroes` ativo, e comparar p95/p99 de frametime antes/depois para confirmar zero regressão de FPS.

## Polimento Real & Protocolo 61 (24/12)

- **Builds alinhadas ao Protocolo 61**: clientes no Protocolo 60 serão recusados em salas do Protocolo 61. Validar em sessão real **host + cliente** a sincronização visual de sujeira (`sj`), brilho de disco de freio (`bf`), pulso de backfire (`bk`) e ignição dos faróis (`fi`), além da recusa limpa de versões antigas.
- **Inspeção visual PC/Xbox (sem Unity local nesta rodada)**: conferir volumetria (raios solares no crepúsculo e cones noturnos), Eye Adaptation em interiores/túneis, tour do Benchmark Visual alternando hora/chuva nas 4 cenas e restaurando ao final/Esc, cápsulas/fumaça ao disparar, rolamento de queda média (solo), faíscas elétricas ao derrubar postes e jato de água ao derrubar hidrantes.
- **Controles & HUD**: confirmar `LB` segurado (`> 0,22 s`) abrindo Roda Radial com analógico direito vs toque curto trocando arma anterior (sem disparo duplo), `V` segurado (`> 0,30 s`) alternando Câmera Cinema vs toque curto trocando ombro, inclinação 3D suave do minimapa por velocidade real (zerada com `reduzirMovimento`) e Cartão de Missão Concluída na campanha/corridas/missões criadas.
- **Android**: confirmar que o perfil leve mantém FPS, memória e temperatura sem regressão com o gating `!Application.isMobilePlatform` aplicado aos efeitos pesados.

## Beta v0.9 (Windows + Android)

- **Playtest real pós-build do CI**: baixar as builds **Windows** e **Android** (`versao=0.9.0`, SHA final após Ondas 1–4) em `main` e validar em PC e celular físico (direção, mira no toque, combate/PIT/SWAT, acabamento/lavagem, campanha, FPS/temperatura, salvar/reabrir, migração `DefaultCompany` → `Costa Livre` e multiplayer real).
- **Falas Piper pendentes**: os 7 `CostaVozFrete.Recado` (8 pontos de chamada) já estão ligados ao `VozFrete.Tocar` com fallback seguro para legenda. Em máquina com `piper-tts 1.3.0` e `pt_BR-faber-medium.onnx`, executar `python Tools/CampaignSmokeTests/gerar_falas_piper.py --modelo <onnx>` e revisar `validar_vozes.py`.
- **Bancadas que exigem Player compilado**: `HorizonteTests` (7.955), `InterfaceRebornSmokeTests` (Xbox 43.081 / Android 52.813 / Padrão 42.952), `QuadrasSmokeTests` (880.866; 0 B) e `ContatoPesSmokeTests` (205.424; 0 B) já passam via `-p:UnityManagedDir`. Permanecem pendentes de Player compilado (DLLs InputSystem/UGS/Cinemachine) apenas `Tools/SessionIntegrationTests` e `Tools/LeonidaGta6Tests`.

## Polimento de O Preço da Liberdade

- **Onda 1 (Caps. 5, 11, 12 e 16)**: conferir no Player a leitura do desfile, as duas rotas do hotel, as duas escolhas da evacuação, a volta à orla após os finais e a retomada dos checkpoints.
- **Onda 2 (Caps. 1–4, 6–10 e 13–15 · commits `8578382d`, `ef5d66aa`, `633fdb30`)**: validar em solo e em sessão **host + cliente** (`Protocolo 61`):
  - Falas no carro da passageira (Cap. 1) e de Nando (Cap. 3) sem repetir ao recarregar checkpoint ou reconectar; confronto concentrado no cofre (Cap. 1).
  - Conclusão limpa sem estrelas forçadas em Calado (Cap. 4) e Vértice (Cap. 8), e bloqueio quando qualquer jogador da sala estiver procurado.
  - Diferença prática entre `desvio_oeste` (`< 45 km/h`, silenciosa) e `desvio_leste` (rápida com `3★`) no Cap. 8, além da pista sem spoiler de Bento no Cap. 9.
  - Virada do GPS e aviso da van isca para a escolta no Cap. 10.
  - Ritmo da testemunha e ondas reduzidas no hospital (Cap. 13), aliados físicos presentes/ausentes no mirante (Cap. 14) e apoios visíveis/táticos no píer + fuga decisiva (Cap. 15).
- Não houve nova build de distribuição nesta rodada; `Tools/SessionIntegrationTests` continua aguardando DLLs do Player compilado.

## Pacote Ultra no Xbox One

- Confirmar ativação e retorno ao visual base com controle físico, medir memória/FPS em solo e tela dividida, e verificar que a retomada no Baixo não carrega Ultra. [Roteiro](docs/pacote-ultra.md).

## Build conjunta após a #108

- Confirmar na nova execução `Todas` que a compilação Linux passa e que o Android conclui a inspeção da imagem, a compilação e a verificação da assinatura antes do upload.

## Costa em Dupla no Player

- Validar o convite e as duas orientações em teclado/mouse mais controle e em dois controles. Tirar cada controle por vez, inclusive ao dirigir, e conferir o HUD e a retomada por soltura.
- Entrar em uma sala privada na mesma revisão por código, jogar enquanto se espera, testar aviso de versão e ping, derrubar a conexão e repetir o pagamento após voltar. Percorrer a Última Balsa com os dois papéis e repetir os dois postos de Modo Livre.
- Cronometrar a missão e comparar solo e dupla a pé e de carro em PC, Android e Xbox One. [Roteiro e limitações verificadas](docs/costa-em-dupla.md).

## Fechamento da versão (08/02 a 10/02)
- Executar quatro builds separadas do mesmo SHA, validar instalação e partida em hardware, resolver bloqueadores e só então congelar a candidata e gravar o trailer. [Relatório e critérios](docs/pre-lancamento-dia-10.md).

## Multiplayer e tela dividida em aparelhos (07/02)
- Repetir [o roteiro do Dia 07](docs/validacao-dia-07.md) com builds da mesma revisão: sessão privada entre aparelhos, retorno à mesma sala, dois controles físicos, orientação e HUD. A bancada, o relay local e as câmeras no Player Linux sem janela passaram; sem confirmação de crossplay ou FPS.

## Campanha e atividades em aparelhos (06/02)
- O Player Linux headless passou, com a DLL atual testada em recursos da build #99. Retestar a revisão atual empacotada com saída por tela, som e controle físico. Não substituir uma campanha jogada por 16 aberturas carregadas.
- Usar um save de teste: falhar/retomar, concluir três finais, repetir nove entradas de lazer e testar a baliza de corrida criada depois de pausa, retorno por outro dispositivo e quadros longos. Confirmar saldo e progresso, sem duplicação. Usar também as sessões do Dia 07.

## Validação real da auditoria final (05/02)
- A comparação histórica de fontes da navegação ficou sem a revisão `bd105d0`; repetir `Tools/ColisoesNavMeshAB/reproduzir.py` em clone com esse histórico.
- Com o Player atual, reabrir um perfil legado que use Enter, Esc, F6 ou F7. Tentar trocar por tecla ocupada, depois remapear pra tecla livre. Reiniciar e confirmar que o atalho novo persistiu e o outro comando permaneceu intacto.
- Executar as provas de missão, atividades, Física/PhysX, áudio, FPS e multiplayer em hardware, nas fases 06/02 a 08/02. Não usar os resultados simulados como prova de compatibilidade dos pacotes.

## Acessibilidade e controle em aparelho (02/02)
- Em teclado, controle e toque, ativar Conforto visual no menu e na pausa; verificar sem tremor/desfoque e com redução de clarões nas cenas compatíveis. Mudar aba, reiniciar e desativar: valores manuais anteriores devem voltar. Conferir prévia em PT/EN, vários tamanhos e legibilidade da legenda no jogo.
- Testar conflitos consecutivos, confirmar/trocar e cancelar com B/Esc, bem como remapear um perfil de controle legado com botão duplicado. Reconectar segurando A durante tela dividida e conferir que a partida só retoma com controle neutro.

## Mix e áudio no Player (01/02)
- Comparar em áudio do próprio jogo: passar por Santa Luz, Calado, Vértice e Costa Rosa, incluindo chuva, túnel, pausa, retorno e deslocamento rápido. Conferir vento, tráfego e conversa sem degrau de volume.
- Dirigir e ouvir de fora uma moto (incluindo Flecha), caminhão e esportivo; testar entrada, troca de carro e carregamento lento da amostra. Checar falas de missão/Vivox sobre aceleração e efeitos, e alertas sem fala; conferir sliders no zero, fones e alto-falante de celular/TV. A bancada confere parâmetros e PCM, não o som final do aparelho.

## Interface em aparelho e TV (31/01)
- Android: arrastar câmera ao lado do HUD superior em dois recortes e escalas, verificar que minimapa/chat/gesto do sistema não viram câmera e repetir volante + pedal + câmera com layout canhoto/personalizado. Conferir garagem e pausa sem herdar dedos da partida.
- Xbox: testar direcional e analógico direito na capa, pausa, opções e confirmação de saída 2P em 720p/1080p com margens de TV. Conferir texto PT/EN, alto contraste e retorno de foco. Bancada usa entrada e coordenadas simuladas; não substitui controle físico nem TV.

## GPS, avisos e HUD no jogo (30/01)
- No modo livre, trocar rapidamente o marcador, dirigir por esquinas, entrar num prédio e usar elevador. Em tutorial, frete, fuga e atividade criada, abrir o mapa com marcador manual salvo; confirmar que o passo obrigatório é a rota principal e o marcador volta quando terminar a atividade. Conferir P1/P2 nos dois recortes sem cruzar rotas.
- No Android, sobrepor objetivo de duas linhas, relógio urgente, aviso e interação. Repetir em PT/EN, com notch e escala grande. Conferir ícones de toque/teclado/controle; repetir pausas longas, retorno de sessão, foco e falhas seguidas para validar leitura e expiração de avisos. Usar build nova, não os pacotes anteriores do Dia 28.

## Inspeção dos menus no jogo (29/01)
- Abrir Capa → Modo livre e Campanha → Modo livre com partida nova, em andamento e indisponível. Confirmar bairros, treino opcional e retorno à tela de entrada. Conferir Voltar e seleção de partida, sem alterar progresso ao cancelar.
- Na pausa solo, online e 2P, voltar de Opções/Equipamento e conferir foco. Testar A+B, Enter+Esc, edição de slider e usar mouse, teclado, toque e pad alternadamente. Verificar PT/EN em janela pequena, Android e TV com alto contraste/redução de movimento. Verificar que o jogo não congela uma sala ao abrir a pausa.

## Validação em hardware (28/01)
- Comparar antes/depois com o mesmo preset e rota em Windows (HD 4400), Linux nativo, Xbox Dev Mode e Android físico. Repetir janelas nas marcas de 15/30/60 min e separar cada duração no laudo. Não descartar travamentos por tornarem uma rota incomparável; registrar pico e motivo.
- A referência disponível da build Windows #94 (41,4 FPS, p99 109,4 ms e pico 1.027,5 ms) é anterior às otimizações. Sem captura nova comparável, ainda não dá para concluir ganho, ausência de travadas ou 60 FPS sustentados no Android.
- No Android usar também o percurso isolado de 20 ciclos com instrumentação idêntica e verificar estado térmico. Builds comuns são para teste de jogo, não são o APK do piloto de ensaio. Não publicar as capturas brutas.

## Cadência e picos no PC/Xbox (27/01)
- Com os mesmos presets, medir p95/p99, picos ≥50/100 ms e disponibilidade de CPU/GPU antes/depois no Windows D3D11 (incluindo Intel HD 4400), Linux nativo e Xbox Dev Mode. Preferir antes/depois imediato do Dia 27 para isolar a mudança. Comparar a captura do Dia 22 apenas como referência do pacote da fase.
- Testar VSync ligado/desligado onde a opção existir, troca de monitor, Alt+Tab, janela/tela cheia e retomar no Xbox; confirmar que o benchmark não mistura metas. Se o backend não tiver timestamps válidos, confirmar N/D para timings específicos, com frametime e controle adaptativo funcionando.
- Repetir retorno do foco em uma sessão online e em tela dividida para verificar que coleta e carga visual retomam sem desconectar nem alterar controles. Compilação de referência não substitui esses testes.

## FPS e temperatura no Android (26/01)
- Gerar APKs A/B do Dia 25 e do Dia 26, mesmo perfil/aparelho e ordem alternada. Usar o roteiro Android de 20 ciclos; comparar p95/p99, picos, modos efetivos da tela e temperatura ao longo da sessão. Repetir saída rápida, pausa, alternância de modo e retomada em hardware.
- Testar em aparelhos com diferentes taxas de tela. A configuração de cadência não comprova 60 FPS; uma janela com meta efetiva 45 não vale como prova de 60. Se o backend não expuser um relógio válido, comparar usando os tempos de quadro do próprio jogo.

## Memória e coleta no Player (25/01)
- Comparar mesma volta e preset, uso do processo/heap/memória gráfica, P95/P99, travadas e contagens de GC disponíveis. Não somar os três contadores nem tratar estimativa gráfica como VRAM física.
- Conferir pausa rápida, pausa online, retorno à capa, entrar logo depois do início da limpeza, mochila reaberta e retrovisor depois de 3/15 segundos ocioso. Medir o custo da operação no Profiler e repetir em Android e Xbox. A operação agendada não é cancelável depois que a Unity a inicia.

## LOD, oclusão e instanciamento no Player (24/01)
- Comparar a mesma volta e preset do Dia 22 antes/depois: p95/p99 do frametime, picos, draw calls e CPU/GPU. Em Development Build, inspecionar Costa.City.Exterior.Cull e Costa.City.Exterior.Occluders sem confundir submissões de postes com draw calls.
- Conferir esquinas e telhados do porto, corredor de Vértice e blocos comerciais a pé/de carro, aproximação da parede, foto/retrovisor, teleporte e P1/P2 em lados opostos. Conferir luz noturna e queda/retorno de postes, inclusive no Android e Xbox. A bancada testa geometria e os comandos enviados, não o driver da Unity.

## Streaming do mapa no Player (23/01)
- Repetir a volta do Dia 22 no i5/HD 4400 com as mesmas opções; comparar os picos, inclusive primeira passagem e retorno. Em Development Build, separar Costa.City.Exterior.Combine, Costa.City.Exterior.Upload e Costa.City.Interior.Dress. As fatias não interrompem uma chamada nativa lenta no meio.
- Em Android, PC e Xbox, conferir aparição de detalhes ao dirigir, depois de teleporte e em tela dividida com as duas câmeras distantes. Entrar no hospital e no banco em ambos os perfis e verificar decoração, elevador e continuidade. Em uma sala real, repetir transição de bairro e uso de interior com host e convidado. Ainda não medido no Player.

## Profiling de CPU/GPU no Player (22/01)
- Em nova build, repetir o mesmo trajeto na HD 4400 com as mesmas opções. Usar o laudo por trecho para selecionar os pontos de investigação. Se os picos persistirem, coletar o Profiler em build de desenvolvimento, sem Deep Profiling, observando os marcadores CL2, o coletor de lixo, o carregamento e as filas CPU/GPU. A execução com o Profiler não é comparável em FPS à build de produção.
- Repetir a coleta em Android físico, Linux e Xbox Dev Mode quando houver builds. Sem nova medição, não declarar melhoria nem 60 FPS.

## Presets, fotografia e fechamento da fase gráfica (21/01)
- Windows: em configuração personalizada, conferir a seleção explícita do recomendado e o retorno dos ajustes após F7/F9, troca de resolução, Alt+Tab e retorno de fotografia. Verificar no HD 4400 o recomendado Super baixa.
- Xbox: verificar Desempenho/Qualidade e controles após instalar o pacote Dev Mode. A validação das duas builds não mede FPS ou aparência.
- Android continua exigindo captura em dispositivo: esta rodada solicitou builds Windows e Xbox, não APK.

## Efeitos no Player (20/01)
- Conferir faíscas esticadas, poeira, fragmentos e marcas no jogo e em duas câmeras. Comparar a luz de uma cena no Alto/Ultra e a volta ao gameplay, inclusive após pausa e com Reduzir Clarões.
- Medir GPU/overdraw no Android e na HD 4400. O shader compilado fora do Unity e a contagem de emissões não medem o custo em frame real.

## Fachadas no Player (19/01)
- Conferir o tijolo de perto e a transição para a fachada distante no Morro, na oficina de Calado e no porto. Verificar juntas nos cantos, direção do relevo, contraste do reboco e leitura de dia/noite.
- Comparar captura e memória das texturas Android com preset reduzido e de PC no Ultra; conferir a importação das três texturas no Unity e o custo real no Android/HD 4400. Geometria e navegação foram verificadas em bancada, não no Player.

## Céu no Player (18/01)
- Rodar a transição amanhecer, temporal, pôr do sol, hora azul, noite e meia-noite na Orla e na rodovia. Conferir céu e mar nos mesmos ângulos; trocar preset sob pressão e observar estabilidade das nuvens, estrelas e Lua.
- Repetir em tela dividida e com anfitrião/convidado usando a mesma hora. Conferir câmera de foto, retorno ao menu e retomada de foco em Android/Xbox/PC. Medir custo de GPU no perfil baixo; compilação isolada não substitui o Player.

## Clima no Player (17/01)
- Atravessar a borda do temporal da Orla a pé e de carro, com um jogador na chuva e outro fora, depois desligar a frente e observar a drenagem. Testar entrada/saída da cabine, pausa, suspensão e retorno ao menu.
- Comparar uso de GPU, FPS e contagem de partículas no perfil leve e alto. Em duas máquinas, confirmar que a apresentação local não altera a aderência ou a sincronização dos veículos. A bancada não exercitou o Player nem aparelhos reais.

## Reflexos no Player (16/01)
- Comparar a mesma lataria fosca, metálica e perolizada na rua, orla e garagem ao meio-dia, à noite e em chuva. Entrar/sair da oficina e da galeria observando cortes entre sondas e o para-brisa de dentro.
- Comparar vitrines próximas e distantes, poças rasas/fundas, perfil leve, captura de rua, pressão gráfica e tela dividida. Medir frametime em Android e PC fraco; confirmar no Xbox Dev Mode sem atribuir ao DXC o suporte real do console.
- Não foi disparada build do dia. O comparativo visual é necessário para validar reflexos e confirmar a meta de desempenho.

## Iluminação no Player (15/01)
- Comparar rua, hotel, hospital, garagem e apartamento ao meio-dia, ocaso, noite e chuva; acionar os dois interruptores, subir/descer de andar e entrar/sair da porta nas duas câmeras.
- Conferir baixo/alto, Android real e multiplayer host+cliente. Medir tempos de CPU/GPU e draw calls na rua e nos andares com lâmpadas apagadas. Bancada não comprova aparência, desempenho nem importação pelo Unity.

## Validação de fechamento da Fase 4 (14/01)
- Builds Windows #91, Android #92 e Xbox #93 passaram na revisão 2e364de. A validação de gameplay em aparelhos reais continua pendente.
- Em dois aparelhos/contas reais, testar retorno à mesma sala MPS após perda de Wi-Fi e após suspensão, com e sem senha. Repetir em LAN e Noray e conferir que sair manualmente ou expirar encerra a tentativa. Verificar equipe, vaga, progresso, chat silenciado e ausência de pagamento duplicado.
- Rodar o restante da matriz da fase nesta build: jogadores, veículos e NPCs sincronizados; amigos e convites; assaltos, fuga e perseguição cooperativas; split-screen Windows/Linux com periféricos físicos. Não marcar a Fase 4 como validada só com a bancada.

## Multiplayer 2.0 no Player (12–13/01)
- Testar fuga cooperativa com host e convidados: desistir antes da abertura, perder a patrulha com os dois, confirmar encontro, refazer a detenção e comparar com a fuga solo.
- Windows e Linux nativos: teclado/mouse + um controle, teclado/mouse + dois controles conectados, e dois controles em uso. Alternar vertical/horizontal, desconectar, reconectar segurando botão/gatilho, perder foco e conferir controle de cada câmera e veículo. Xbox em Dev Mode: conferir dois controles, sem mudanças no caminho de entrada da plataforma.
- Não houve build nova, teste em periférico físico ou medição de FPS nesta etapa.

## Multiplayer 2.0 no Player (10–11/01)
- Em duas contas reais vinculadas ao Unity Friends, enviar e retirar convite no jogo e no launcher; testar sala com senha, convite expirado na digitação, sala cheia e troca de conta. O botão Retirar não invalida códigos já copiados.
- Em uma build com host e convidados, conferir prazo do operador, prontidão e atualização de saída no HUD. Sair e voltar antes da última confirmação, cair e retomar no meio do golpe e comparar recibo/saldo de cada participante. Nenhuma sessão pública ou build foi executada aqui.

## Multiplayer 2.0 no Player (08–09/01)
- Na build da fase, usar host e convidados em aparelhos diferentes. Conferir duas pessoas tentando tomar o mesmo banco e a entrada após uma saída, sem mudar de motorista no cliente antes da confirmação.
- Testar transição a pé/carro, troca de motorista, retorno à área e perda de pacotes. Conferir jogador sem passada residual, carro sem retroceder e NPC sem deslizar entre pontos distantes. A bancada usa loopback e KCP simulado; não mede animações, física nem FPS em aparelhos reais.
- Nenhum servidor dedicado separado foi criado: a sala continua rodando no Unity do anfitrião; o relay existente só transporta dados.

## Validação da Fase 3 no Player (07/01)
- Gerar uma build da revisão final quando solicitado. Em três perfis, chegar a Liberdade, Império e Queda, rever cada cena no diário e concluir cais, praça e mirante. Reabrir o jogo entre as paradas e conferir o final, preços e saldo.
- Recarregar um checkpoint com mouse, toque e controle: cancelar, confirmar em segurança e tentar com a posição obstruída. Conferir que não há progresso perdido ao cancelar ou rejeitar o marco. Testar cenas com Alt+Tab, perda de foco no celular, pulo e reconexão em host + cliente.
- O inventário confirma os seis WAVs dos finais e PT/EN. Há oito pontos de recado anteriores sem dublagem vinculada (sete no tutorial da balsa, um no rádio do Grande Golpe). Os novos contatos do epílogo têm texto PT/EN; não foram adicionados WAVs. Não foi possível verificar a mixagem ou renderização em Unity.

## Validação no Player (06/01)
- Abrir o Ensaio do Palco da Orla em uma build. Conferir áudio, três instrumentos, recorde e controles de teclado, toque e gamepad; fechar no meio e conferir a volta ao diário.
- Conferir a malha Calado na campanha e no modo livre, incluindo troca de figurino. As bancadas não renderizam nem tocam o áudio da Unity.

## Validação no Player (05/01)
- No Grande Golpe, acertar e errar o rádio no solo e em grupo. Validar teclado, controle e toque no menu, sair e reabrir, observar os símbolos no Android e confirmar que o checkpoint retoma no estágio certo.
- Jogar até a entrega do livro-caixa e a fuga, com duas pessoas na mesma build. Desconectar quem ficou com o rádio antes de concluir e verificar a retomada. As bancadas não substituem a interface e movimentação no Unity Player.

## Validação no Player (04/01)
- Em build nova, atravessar o Hotel Atlântico a pé por combate e pela rota discreta. Conferir o patamar do 2º e do 6º andar no mapa, presença e visibilidade dos guardas, resposta ao agachar, tentativa vista e retomada de checkpoint. Validar a circulação física pelas escadas e pelo elevador.
- Repetir em host e cliente com a mesma versão, testando avanço compartilhado e reconexão. As bancadas usam posições/oclusão simuladas; elas não confirmam piso, colisões ou câmera renderizada.

## Validação no Player (03/01)
- Testar Fuga de Táxi, Apagão, Comboio Fantasma, divisa e transporte das provas ao volante em builds reais. Conferir as duas rotas liberadas, eventual parada da escolta longe do marcador original, saída do carro para coletar o manifesto e retomada no checkpoint.
- No mesmo trecho, alternar cabine/externa, virar a câmera manualmente, reduzir movimento, pausar e reconectar em sessão host + cliente. Confirmar faixa sem cobrir ação nem margem de toque e sinais sonoros abaixo do diálogo. Nenhuma build de validação foi disparada para este dia.

## Validação no Player (02/01)
- Conferir Diário → Contatos → Elenco com controle, teclado e toque, textos PT/EN e retorno ao diário. Reabrir um save anterior à conversa com Lia; conferir antes/depois da revelação no solo e numa sessão host + cliente, inclusive após reconectar.
- Visitar os desvios opcionais e as duas rotas de resgate para conferir as fichas, sem mudar a escolha gravada. Bancadas do grafo e de sessão passam, mas ainda não houve teste de renderização ou nova build para este dia.

## Validação no Player (garagem e HUD de toque)
- Em Android real, verificar rótulos/contraste, arrastar o catálogo sem selecionar uma linha, comprar/confirmar com saldo, entrar em Meus carros, retirar com vaga livre/ocupada e voltar ao jogo sem toque residual. Repetir a compra e a retirada em uma sala com dois aparelhos.
- Testar movimento mais câmera a pé, três dedos ao dirigir, passageiros, telas com recorte/notch, escala do HUD, perfil canhoto e personalização herdada. A bancada .NET não renderiza o jogo nem substitui esse teste.

## Validação no Player (01/01)
- Em slot novo, iniciar a campanha, conferir primeira câmera, legendas, instrução do táxi e controles pt/en. Repetir pulando a cena, sem perder foco ou o objetivo.
- Completar a Última Balsa em teclado/controle/toque; parar de verdade, tentar sair em local bloqueado, repor o carro e voltar ao trajeto. Testar o treino avulso e o skip no menu de pausa. Usar saves existentes para conferir se não foram reiniciados.
- Conferir os três workflows separados. Um artefato compilado não implica teste jogado nem medição de FPS no aparelho.

## Validação no Player (Dia 31 e Fase 2)
- No workflow Build Costa Livre 2, Linux com validar_profissoes ativa a validação automática no Player, incluindo cobertura do Dia 28 e o piso/recibo do Circuito do Morro. Não equivale a uma sessão jogada nem mede FPS.
- Em gameplay, seguir toda a rota a pé, conferir apresentação do HUD e GPS dos eventos, prazo de expiração no mapa, prêmio só após participação e ausência de objetivos obrigatórios. Repetir eventos em uma sala com anfitrião e cliente; testar input em teclado, toque e controle.
- A build de validação não é uma publicação oficial. Conferir o status do workflow e testar o mesmo artefato antes de dar a fase como 100% validada.

## Validação no Player (Dia 30)
- Comprar as três vilas com host e cliente reais: conferir os pontos de interação, a ida ao armário externo e a aparência da casa e da garagem. Portas compartilhadas das vilas permanecem fechadas nas salas.
- Testar venda falha e bem-sucedida no vendedor, conferir saldo/mochila/extrato e recarregar o perfil. No guarda-roupa solo, comparar três looks em dois perfis e conferir tamanho e foco com teclado, controle, toque e tela de TV.
- Nenhuma build ou inspeção visual em Unity foi executada neste lote.
- As bancadas antigas Liberdade e Maré Percurso continuam com simuladores desatualizados de veículo/checkpoint, também no commit anterior. As verificações do Dia 30 rodaram na suíte de integração de sessão.

## Validação no Player (Dia 29)
- Conferir o painel da busca no solo, no P1 da dupla e na sala. Revisar legibilidade nos perfis Android/Xbox e mudança entre aviso, contato e busca, inclusive com menus/notificações de missão.
- Em gameplay, confirmar fim da fuga antes de uma nova leitura de placa, perda de contato com NPC incapacitado, escalada da patrulha e prisão após recuperar a gravação. Repetir a troca de alvo com host e cliente reais. Bancadas não substituem a cena Unity, IA/NavMesh e apresentação em jogo.

## Validação no Player (Dia 28)
- Obter `COSTA_DIA28_COBERTURA_RUNTIME_OK` no smoke Linux com perfil isolado. Testar na build espiada pelos lados e por cima, retorno à cobertura e bloqueio com passagem ocupada; repetir com host e cliente.
- Em gameplay, confirmar clarão e rastro ao soltar a mira no carro, abrir pausa e trocar de contexto, recarga do P2 e quedas seguidas de novos impactos. Conferir o detalhe das juntas com a câmera alternando distâncias. Sem Player, build ou medição de FPS neste lote.

## Validação no Player (Dia 27)
- Obter `COSTA_DIA27_RUNTIME_OK` na bancada Linux com perfil isolado. Na build com interface, comparar corrida→caminhada, paradas e inversões com teclado e controle, mira/agachamento, salto e aterrissagem com P1/P2, bancos estreitos, teto baixo e tentativa com host + cliente.
- O ajuste da travessia em banco é local; a dupla conserva a movimentação e o salto já existentes no P2, sem ganho de escalada/gancho. Não houve avaliação visual, controle real ou medição de FPS neste lote.

## Validação no Player (Dia 26)
- Rodar o smoke Linux com perfil isolado e obter `COSTA_DIA26_RUNTIME_OK`. Testar jogando raspões, quinas, batidas de frente e de ré, colisões entre carros a velocidades diferentes, blindagem, incêndio e reparo.
- Conferir os mesmos contatos com P1/P2 e em uma sala real com host e cliente; comparar avarias, posição, câmera, áudio e vibração. Bancadas não substituem gameplay em Unity nem medição de FPS.

## Bloqueios/limites desta sessão
- Sem Unity Editor/Player disponível para validação visual/jogável (Play, câmera, cabine, colisão, física, LOD, iluminação em cena). Mudanças de veículos foram validadas por geradores/validadores Python e smoke tests .NET, não por runtime Unity.
- Sem build Unity (regra do projeto/ambiente). Nenhum benchmark de FPS/VRAM medido.
- A falha anterior no teste de clima de `AudioVeiculosSmokeTests` não se reproduziu na revisão: 169.458 verificações passaram. Reprodução do áudio no Unity continua pendente.
- (resolvido) `ChassiSmokeTests` tinha texto hardcoded "14 modelos"; ajustado para `{frota.Length}`.

## Pendências técnicas (18/12) — fora do escopo sem Unity
- Validar no Unity (quando houver): spawn/garagem/loja/oficina/câmera/interior/portas/luzes/som de Furia, Corvo, Falcao, Lince, Brasa, Vila, Serra, Flecha.
- Ajustar posição de mãos/câmera/painel por modelo após teste visual.
- Migração de 16/17/20 para 28 validada em bancada com livro em disco, saldo, posse, carro ativo, tunagem e extras. Repetir com saves reais no Player.
- Na próxima build compatível com a main, testar compra, retirada e tuning dos 27 modelos civis em host + cliente no Unity; validar o trânsito separado (IDs 28–37). Builds no protocolo 51 ou 52 não entram nas salas do protocolo 53.
- Refinar geometria/material dos novos CLV1/CLM2 após inspeção in-game (meta qualidade visual AAA).

## Validação no Player (19/12)
- Na garagem, abrir oficina com um sedã, um supercarro e as duas motos. Aplicar e remover cada vinil, roda e neon; conferir em movimento, à noite, com chuva, portas abertas e transições de detalhe. Incluir Vulkan Android, DX11 no Windows e os renderizadores efetivamente usados em Linux e Xbox.
- Conferir foco/legibilidade na interface real com toque, teclado e controle; comparar condução e ouvir escape/turbo no jogo, inclusive após trocar de carro. Repetir compra e reconexão com host + cliente no Player, além da bancada.
- Validar com uma build da fase. Nenhum resultado de FPS, áudio reproduzido ou compatibilidade de Player foi medido.

## Validação no Player (20/12)
- No Modo Livre, testar corrida noturna em Vértice/Costa Rosa, a reação ao verde na arrancada e o combo de drift em Calado. Conferir direção, faixa, colisões, rotas do GPS, relógio e recompensa depois da recarga.
- Testar as duas vagas de serviço em cada região em chão real, condução de emergência e reabertura de save; testar o Pátio a pé e ao volante, com teclado, toque e controle.
- Em duas máquinas com protocolo 53, conferir pilotagem com desgaste, eventos do Pátio, início e término de prova, reconexão e recusa rápida de versões antigas. Provas na sala têm tempo/pontuação individual; não são uma competição simultânea administrada pelo anfitrião. Não há prova independente para o P2 da tela dividida.
- Nenhuma build, Play no Unity ou medição de FPS foi feita neste lote.

## Validação da garagem no Player
- Testar tela e foco com teclado, toque e controle. Em Calado, Vértice e Costa Rosa, retirar cada categoria em R1/R2, testar ambas ocupadas, e repetir com host + cliente e com a dupla local próxima. A oficina permanece nas vagas cobertas e o abastecimento na primeira vaga externa.

## Validação no Player (21/12)
- Abrir Pausa → Profissões com teclado, controle e toque e testar os sete ciclos no Modo Livre, inclusive recusa fora do local e abandono do turno.
- Testar o embarque de táxi/particular e a encomenda a pé e de moto. Conferir vãos, acostamentos e alinhamento em frete e guincho com Duna e Serra; confirmar que a apresentação do carro rebocado não afeta veículos remotos.
- Validar entrada, percurso e desgaste no plantão mecânico; conferir paciente, embarque e entrega no hospital com um carro civil. Repetir em sala normal com dois clientes de protocolo 54, incluindo reconexão durante e depois do pagamento. A versão inicial era exclusiva de P1; a rodada final abaixo estende os turnos a P2.
- Nenhuma build foi disparada. Windows #75 e Xbox #76 são protocolo 53 e não incluem o Dia 21.

## Rodada final de validação das profissões
- Usar dois clientes de protocolo 55. Negar engate sem autorização, engatar com consentimento do proprietário a pé e testar bloqueio de assentos e de retirada pela garagem, obstáculos, soltura e desconexão. O reboque livre local não roda durante tela dividida.
- Testar caminhão/guincho na Rodovia Costeira e ambulância perto do hospital. Em tela dividida, dois jogadores fazem turnos separados no mesmo save: P2 com X para entrar/sair/interagir, RT/LT para direção dos pedais, LB para frear; direcional ↑ abre o guia. Manter dois veículos distintos, testar saída da dupla e voltar ao Modo Livre.
- Conferir aparência, colisão e fluxo com controles reais no Windows/Xbox. A validação opcional Linux não substitui um teste jogado em console.

## Seguir roadmap
- 22/12: esportes e lazer.

## Validação no Player: Santa Luz Viva e Maré Alta
- Renderização, colisões, tráfego e legibilidade em tela dividida não foram medidos em Unity. A bancada TCP/KCP usa posições controladas e não usa console, celular, controles físicos ou relay público.
- Conferir clima, lojas, os três eventos sem obrigação no Modo Livre e travadas no mesmo preset. Rodar os seis capítulos no solo, tela dividida e entre aparelhos antes de tratar como versão validada. [Lista de testes](docs/santa-luz-mare-alta-qa.md).

## Pacote HD opcional v1: teste no Player
- Gerar novas builds desktop com suporte ao pacote. Rodar comparação visual, memória, travadas e FPS no mesmo trajeto e preset, testar materiais da prévia e restaurar no Super Batata. A #111 não suporta o pacote. [Procedimento](docs/pacote-hd.md).

## Player: expansão de geometria HD
- Confirmar alinhamento e leitura em primeira pessoa, garagem e concessionária nos seis carros. Na orla, conferir fachadas e luzes à noite, alternância de preset e duas câmeras. Bancada não substitui a medição visual, os testes de FPS ou uma build jogável. [Roteiro](docs/pacote-hd-geometria.md).

## Player: Pacote Ultra
- Testar carregamento BC3 no Windows e Linux com máquina compatível, imagens reais, entrada dos interiores físicos, pressão de memória e duas câmeras; medir FPS com o mesmo trajeto e iluminação. Não marcar essa etapa como verificada por compilação de referência.

## Player: iluminação e reflexos leves
- Comparar SS(A)O/SSR, luz indireta e a transição de reflexos em Costa Motors com o mesmo preset, resolução e rota. Validar ShaderLab, drivers, desempenho e saída/entrada de tela dividida num Player. Não há ganho numérico comprovado.

## Player: otimização de CPU e FPS
- Repetir no HD 4400 e em outra GPU. Comparar p95/p99 do tempo de quadro com mesmo preset e trajeto; conferir visibilidade, trânsito e interações de interior no solo e em dupla. Nenhuma meta de FPS foi comprovada por esta bancada.

## Player: interiores, moradores e clima noturno
- Validar janelas e manobras nos cinco tipos de local, posição das mãos e alcance da rotina no NavMesh, letreiros em horário noturno e chuva nos dois lados do vidro.
- Repetir em Super Batata, tela dividida e anfitrião + cliente. Medir FPS/RAM e tamanho instalado da build nova; a #113 é referência, não contém este lote. [Roteiro](docs/polimento-regioes.md).

## Player: paisagem e tamanho da distribuição
- Conferir vistas da rodovia, mirante, mosaicos, dois litorais e pintura/cabine dos veículos em Player real e em tela dividida.
- Comparar os inventários de Windows/Linux com a #113. Economia já medida nos PNGs isolados; redução líquida da instalação/download e aparência no Player ainda não verificadas. [Roteiro](docs/litoral-e-tamanho.md).

## Player: janelas e elenco principal
- Conferir as janelas após escurecer em solo, tela dividida e horário sincronizado online; verificar importação dos rostos, mistura de expressões, dublagem, opção Reduzir movimento e saída de cena. [Roteiro](docs/rostos-e-janelas-qa.md).
