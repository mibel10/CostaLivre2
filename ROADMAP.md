# ROADMAP — Costa Livre 2

## Plano ativo de lançamento (22/12/2026 a 10/02/2027)

- **Beta v0.9 (10/01/2027 · Windows + Android):** Ondas 1–5 fechadas em código e bancadas em 22/12/2026 (Game Feel/mira no toque/PIT/SWAT/dano, streaming/oclusores/zero-GC no HUD, acabamento/lavagem/HUD/layout Android, relay/MPS/campanha/recados de voz da Duda, migração `DefaultCompany` → `Costa Livre`, verificador Dia 22 e novas builds Windows/Android no CI). Restam apenas a síntese externa dos WAVs com `piper` e o playtest real nos aparelhos físicos em `PENDENCIAS.md`.
- Lançamento em **10/02/2027** para Windows, Linux, Android e Xbox, com distribuição direta e sem custo (sem Play Store e sem Steam), executado por desenvolvedor solo com apoio de agentes de IA.
- [x] Limpeza cirúrgica de marcas antigas em código concluída ("Vice City", "Antutu", "Leonida", "KATSEYE" limpos em `Assets/HarborPrototype/*.cs` e comentários de `Tools/`, mantendo apenas 3 aliases de fallback de save/campanha); congelar novas funcionalidades após 24/12 e validar tudo em build real.
- [x] Polimento Real & Fechamento de Integrações (`main` URP · **Protocolo 61** · commits `dbb610c8`, `8a60cdf0`, `48e8c134`, `aeea9400`): volumetria URP, adaptação ocular, sujeira/rodas zero-GC, cosméticos veiculares sincronizados no Protocolo 61, inclinação 3D real no minimapa, Roda Radial no controle (`LB` > 0,22 s), separação de `V` (ombro vs Câmera Cinema), Cartão de Missão Concluída, cápsulas de disparo, rolamento de queda, postes elétricos e hidrantes reativos. 15 bancadas `.NET` + validadores `Python` aprovados; validação em Player/hardware pendente.
- [x] Upgrade Gráfico **Arcade / Solar Ultra-Vibrante (Zero Perda de FPS)** (`main` URP · **Protocolo 61** · commits `e5d1c3a8`, `dfffa73e`, `9b71e659`): paleta solar vibrante (blend `0,65`), TAA CAS `0,28`, anisotropia a partir de `TextureQuality >= 1`, `_CostaGodRayWeight`/`_CostaConeDensity` conectados em `CoastalAtmosphere.shader` (0 amostras extras), céu azul-royal, sol/luar e `reflectionIntensity` reforçados, mar turquesa cintilante, letreiros noturnos luminosos, lataria/verniz espelhados e poças refletivas (Bloom mantido desligado no Android/Baixo/Reduzir Clarões). 6 bancadas `.NET` (incluindo `LuzTests`) + `validar_meta_unity.py` aprovados; inspeção visual e FPS em hardware pendentes.
- [x] **Polimento Xbox & PC** (`main` URP · **Protocolo 61** · commits `b935634d`, `679d9145`, `7fcae4fc`, `21759103`): háptica completa (`GearShift`, `CaliberHeavy`, `CobbleRoad`, `GlassCrunch`) + vibração dedicada para P2 em tela dividida, `Inverter Y` + sensibilidade ADS + `FOV base` (`56°–84°`), badges coloridos Xbox/PlayStation no HUD e menus, Roda Radial adaptada para controle e alto contraste na TV, som suave de foco na UI (`CostaUi.FocusMoved`), modos de tela no PC (Janela / Sem bordas / Tela cheia exclusiva) + seletor de resolução + `Alt+Enter` + silenciar em 2º plano, renderer desktop habilitado no Xbox **Qualidade** (volumetria + sombras HD + SSAO/lente de cena, mantendo Desempenho leve) e diagnóstico completo de FPS/P95/P99/memória no Xbox. 7 bancadas `.NET` + `validar_meta_unity.py` (`1.370` GUIDs) aprovados; validação em hardware pendente em `PENDENCIAS.md`.
- [x] **Trilha Dinâmica Interativa, Rádio Policial Vivo & Pacote Console Xbox** (`main` URP · **Protocolo 62** · commits `9db26a82`, `dc9caf48`, `15b4e74b`, `5820aa00`): 5 camadas musicais procedurais fase-alinhadas (`118 BPM`) + 3 stingers (`EscapouLimpo`, `EscalouPesada`, `MissaoConcluida`) convivendo com o Rádio FM (limite de 2 vozes no Android), rádio policial tático com squelch/estática e despacho contextual PT/EN replicado autoritativamente em `CostaPoliceFrame.despacho` (**Protocolo 62**), curva de resposta da câmera (`Linear` / `Precisa` / `Ágil`) + trava suave opcional `LT` exclusiva do solo, pausa/aviso seguro na desconexão do controle, orçamento pleno de áudio espacial no Xbox solo e rodapé TV com ícones coloridos. 10 bancadas `.NET` + `validar_meta_unity.py` (`1.371` GUIDs) aprovados; validação em hardware e sessão host+cliente pendentes em `PENDENCIAS.md`.
- [x] **Varredura 360° de Bugs & Polimento Cirúrgico** (`main` URP · **Protocolo 62** · commits `20b692a8`, `2187e69f`, `f9058bcd`): 13 bugs corrigidos (liberação de `LiberarGameplayGta6()` e `matFitaCenaCrime`, fallback seguro de shader, bolsa 3D no carro/parceiro, isolamento online de bypass/polícia tática/comboio com cooldown `25 s`, bloqueio de atalhos com chat aberto, háptica respeitando sliders/menu, Câmera Cinema/Roda Radial isoladas para P1, cancelamento do Benchmark no controle com `B`, pausa/slow-mo/vazamento de `A` na desconexão, PTT cancelado no menu/suspensão, curva de câmera unificada no P2 e Último Depósito), HUD GTA VI polido com `SafeArea`, cartões contrastados e suporte completo ao controle Xbox (`D-Pad`) e Zero-GC na Roda Radial e Cartão de Missão. 12 bancadas `.NET` + `validar_meta_unity.py` (`1.371` GUIDs) + `node --check relay.mjs` aprovados; validação em hardware pendente em `PENDENCIAS.md`.
- [x] **Mundo Aberto Vivo & Contratos Emergentes** (`main` URP · **Protocolo 63** · commits `ffce3632`, `da236959`, `c9378e25`, + Lote 4): Caça a Recompensas/Fugitivos (8 alvos, captura viva `100% + 20%` vs neutralizado `60%`), Exportação Portuária de Carros Raros (5 veículos rotativos, integridade com bônus Impecável `>= 90%`, piso `35%`, combo até `+50%` e procura `1★–2★`), Encontros de Rua 2.0 (4 cenários 3D leves com pool fixo e escolhas `Ajudar` vs `Saque/Confrontar`), quadro físico no Porto + atalho na Pausa, sincronização autoritativa completa no **Protocolo 63** (`CostaSessionContratos.cs`), persistência retrocompatível `CostaContratosSave` no `CostaLedger`, marcadores dedicados no radar/bússola/mapa, faixa compacta zero-GC no `HarborHud`, `CostaCartaoMissao`, manchetes no rádio, trilha dinâmica e háptica. Validação em Player/hardware e host+cliente pendente em `PENDENCIAS.md`.

## Polimento de O Preço da Liberdade

- [x] **16/16 capítulos polidos em código e bancadas** (`Protocolo 61`, `edicaoEtapas = 3`, sem trocar trama, personagens, IDs ou finais): Onda 1 (Caps. 5, 11, 12 e 16) + Onda 2 (Caps. 1–4, 6–10 e 13–15 — commits `8578382d`, `ef5d66aa`, `633fdb30`). Validação no Player/hardware (solo e host+cliente) pendente em `PENDENCIAS.md`.

Fonte oficial: Notion "Costa Livre 2 - Roadmap de Desenvolvimento 2026-2027" (https://app.notion.com/p/439f9b8ee97c80d595d8e9565e640907). Período: 18/12/2026 a 10/02/2027 (55 dias, 8 fases).

## Pacote Ultra no Xbox Dev Mode

- Integração dos mapas 4K pré-comprimidos no APPX, com opção independente do visual base. [Escopo e roteiro](docs/pacote-ultra.md).

## Correções da build #108

- Linux e Android corrigidos em código e conferidos em bancada. A compilação completa das duas plataformas deve ser confirmada na próxima build conjunta.

## Costa em Dupla

- Código das quatro etapas na branch local `costa-em-dupla`. Validação no Player e em aparelhos pendente. [Escopo, evidências e roteiro](docs/costa-em-dupla.md).

## Fase 1 — Automotive & Infinite Sandbox (18/12 a 24/12/2026)
- [x] 18/12: 8 novos veículos jogáveis (2 supercarros, 2 esportivos, 2 populares, 1 SUV, 1 moto) + interiores/sons/luzes/garagem/oficina/catalogados. Catálogo de 27 civis integrado ao online no protocolo 52. (na main; validação no Player pendente)
- [x] 19/12: Tuning visual e mecânico na oficina: pintura, rodas, suspensão, turbo, escapes, neon e envelopamento. Validação em bancada concluída; Play no Unity pendente.
- [x] 20/12: Corridas clandestinas, arrancada, drift, encontro de carros, combustível, manutenção e desgaste. Implementação e testes em bancada; validação no Player pendente.
- [x] 21/12: Taxista, entregador, motorista particular, caminhoneiro (carga leve), guincho, mecânico e serviços de emergência. Guia no Modo Livre, presença online e pagamentos validados em bancada (protocolo 54); pendente teste no Player.
- [x] 22/12: Esportes (basquete, skate, bike, academia). Código e bancadas localizados (`CostaMinigames`, `HarborRun.Dia22*`, `CostaBoliche22`); validação no Player pendente. `Tools/QA/Dia22Esportes/verificar.py` passa (`14/14` ligações estáticas).
- [x] 23/12: Editor de missões, diretor, foto livre, câmera livre, criador de corridas. Código e bancadas concluídos; validadores estáticos passaram (9/9 e 4/4); validação no Player pendente.
- [x] 24/12: Segredos, veículos raros, colecionáveis, persistência e testes. Código e bancada concluídos (`validar_catalogo.py`: 20/20 IDs estáveis); validação no Player pendente.

## Fase 2 — Revolução da jogabilidade (25–31/12/2026)
- [x] 25/12: Física veicular e suspensão. Código integrado e bancadas aprovadas; Player pendente.
- [x] 26/12: Colisões e danos veiculares. Código integrado e bancadas aprovadas; Player pendente.
- [x] 27/12: Movimentação, animações e parkour. Código integrado e bancadas aprovadas; Player pendente.
- [x] 28/12: Combate, armas, cobertura e ragdoll. Código integrado e bancadas aprovadas; Player pendente.
- [x] 29/12: Polícia, perseguições e níveis de procurado. Código integrado e bancadas aprovadas; Player pendente.
- [x] 30/12: Economia, propriedades e personalização. Código integrado e bancadas aprovadas; Player pendente.
- [x] 31/12: Eventos aleatórios e atividades no Modo Livre. Código integrado e bancadas aprovadas; validação no Player registrada nas pendências.

## Fase 3 — Campanha cinematográfica (01–07/01/2027)
- [x] 01/01: Introdução e tutorial. Código e bancadas concluídos; builds solicitadas separadamente, gameplay pendente.
- [x] 02/01: Protagonistas e antagonistas. Elenco no diário e revelação guiada pela história; teste no Player pendente.
- [x] 03/01: Perseguições cinematográficas. Câmera, transições, GPS e Comboio Fantasma; teste no Player pendente.
- [x] 04/01: Infiltração e furtividade. Rotas discretas do Hotel Atlântico no solo e na sala; teste no Player pendente.
- [x] 05/01: Grandes assaltos em múltiplas etapas. Grande Golpe com painel e rádio jogável; teste no Player pendente.
- [x] 06/01: Ensaio solo do Palco da Orla. Teste no Player pendente.
- [x] 07/01: Cenas e diálogos sincronizados; confirmação de checkpoint, replay do final registrado e epílogo solo em três paradas. Código e bancadas concluídos.

**Validação final da Fase 3:** build no Unity e roteiro de Play registrados em PENDENCIAS.md; ainda não realizados.

## Fase 4 — Multiplayer 2.0 (08–14/01/2027)
- [x] 08/01: Arquitetura de rede e servidor autoritativo. Entrada do anfitrião em rodízio, protocolo preservado e testes de sala concluídos; Player pendente.
- [x] 09/01: Sincronização visual de jogadores, veículos e NPCs. Bancadas concluídas; Player pendente.
- [x] 10/01: Amigos, convites e sessões. Envio e retirada unificados, retomada sem trocar de sala e bancadas concluídas; Friends/Player pendentes.
- [x] 11/01: Assaltos cooperativos. Coordenação de papéis, prazo e saída corrigidos; teste no Player pendente.
- [x] 12/01: Prisão, fugas e perseguições cooperativas. Busca compartilhada e reencontro confirmados em bancada; Player pendente.
- [x] 13/01: Split-screen Windows/Linux. Dispositivos fixos por jogador e retomada com controle neutro; Player pendente.
- [x] 14/01: Segurança defensiva, reconexão e estabilidade. Retomada da mesma instância em LAN/Noray/MPS, testes de bancada e compilação de referência.

**Validação final da Fase 4:** Windows #91, Android #92 e Xbox #93 geraram pacotes; falta jogar a matriz de teste em aparelhos reais.

## Fase 5 — Revolução gráfica AAA (15–21/01/2027)
- [x] 15/01: Luz indireta nas fachadas e entrada difusa nos interiores; código e bancada concluídos, pendentes inspeção visual e FPS no Player.
- [x] 16/01: Reflexos em carros, vidros e superfícies; código e bancada concluídos, pendentes aparência e FPS no Player.
- [x] 17/01: Clima dinâmico, chuva e superfícies molhadas; código, bancada e compilação de shaders concluídos, Player pendente.
- [x] 18/01: Céu, nuvens e ciclo dia/noite; código e bancadas concluídos, Player pendente.
- [x] 19/01: Materiais PBR, texturas e modelos; fachadas, texturas originais e bancadas concluídas, Player pendente.
- [x] 20/01: Partículas, efeitos cinematográficos e pós-processamento; código e bancadas concluídos, Player pendente.
- [x] 21/01: Presets gráficos e modo cinematográfico; código e bancadas concluídos, builds de validação e Player pendentes.

## Fase 6 — Operação FPS extremo (22–28/01/2027)
- [x] 22/01: Profiling CPU/GPU. Linha de base no Windows real, telemetria por trecho, laudo e marcadores de diagnóstico; confirmar os maiores picos no Player com a instrumentação nova.
- [x] 23/01: Streaming assíncrono do mapa. Planejamento em segundo plano e aplicação fracionada; código e bancada concluídos, rotas e FPS ainda precisam de nova build.
- [x] 24/01: LOD, oclusão e instanciamento. Código e bancada concluídos; confirmar visual e custo no Player antes de declarar ganho.
- [x] 25/01: RAM, memória gráfica e coleta de lixo. Código e bancada concluídos; memória e travadas ainda precisam de nova captura no Player.
- [x] 26/01: Android. Cadência de apresentação e adaptação térmica implementadas; validação de APK e FPS sustentado em aparelho pendente.

- [x] 27/01: Windows, Linux e Xbox. Cadência e descarte de timings antigos integrados; confirmar Player, drivers e frametimes nas plataformas.
- [ ] 28/01: Bancada longa, correção do controle adaptativo e laudo A/B implementados. Fechamento depende das builds e da comparação em hardware.

## Fase 7 — Polimento profissional (29/01–04/02/2027)
- [x] 29/01: Menus. Acesso direto a Modo livre, retorno contextual e foco da pausa validados em bancada; falta inspeção no Player.
- [x] 30/01: HUD, notificações, GPS e interfaces. Prioridade de rota e composição do HUD validadas em bancada; inspeção no Player pendente.
- [x] 31/01: Interfaces Android e console. Área de câmera e trilho de foco validados em bancada; toque e TV reais pendentes.
- [x] 01/02: Áudio ambiente, motores e efeitos. Identidade por região e tipo de veículo e mix de fala validados em bancada; audição no Player pendente.
- [x] 02/02: Acessibilidade, controles e configurações. Conforto reversível e remapeamento validados em bancada; teste no Player pendente.

## Fase 8 — Operação Final (05–10/02/2027)
- [x] 05/02: auditoria de código e correções em bancada. [Relatório e limites](docs/auditoria-dia-05.md).
- [x] 06/02: missões e atividades verificadas em bancada e Player Linux headless. [Evidência e limites](docs/validacao-dia-06.md).
- [ ] 07/02: multiplayer validado em rede local e tela dividida em Player Linux sem janela; falta sessão real entre aparelhos e controles físicos. [Evidência e roteiro](docs/validacao-dia-07.md).
- [ ] 08/02: builds finais e compatibilidade.
- [ ] 09/02: verificador de regressões corrigido; congelamento depende do Dia 08. [Pré-lançamento](docs/pre-lancamento-dia-10.md).
- [ ] 10/02: relatório preliminar e roteiro do trailer prontos; candidata e captura pendentes. [Roteiro](docs/trailer-dia-10.md).

Critérios da fase: validar mudanças, registrar testes/bloqueios/pendências, gerar build de validação no fim da fase, preservar estabilidade/performance e trabalho validado na main.

## Expansões pós-roadmap
- [ ] Santa Luz Viva: rotinas, comércio, eventos e trânsito integrados; validação no Player pendente.
- [ ] Maré Alta · Frequência das Garças: seis capítulos, solo e cooperativo integrados; validação no Player e entre aparelhos pendente.

## Extra: Pacote HD opcional v1
- Primeira versão para Windows e Linux: carros, prévia da garagem/concessionária, Oficina Costeira e trecho da orla de Santa Luz. A distribuição base permanece sem os arquivos HD. [Instalação e critérios de aceite](docs/pacote-hd.md).
- Expansão opcional: refinamento de seis carros e Orla Cinematográfica de Santa Luz. Usa o mesmo Pacote HD, sem novo ZIP. [Critérios no Player](docs/pacote-hd-geometria.md).

## Extra: Pacote Ultra opcional
- Requalificação do Morro e de Vértice, showroom Costa Motors e superfícies 4K opcionais. [Manual e roteiro de aceite](docs/pacote-ultra.md).

## Extra: iluminação e reflexos leves
- Luz indireta assada e reflexos locais, sombra de contato, SSAO em meia resolução e SSR opcional de poças. [Roteiro de teste no Player](docs/iluminacao-leve.md).

## Extra: interiores, moradores e clima noturno
- Mobiliário nos cinco tipos de espaço visitável, aparência e gestos locais dos moradores, letreiros/vitrines noturnos e detalhe molhado integrado ao jogo. [Roteiro no Player](docs/polimento-regioes.md).
- Primeiro pacote de conteúdo; nenhuma estimativa de orçamento equivale a tamanho instalado medido.

## Extra: litoral e distribuição desktop
- Mirante e três vistas da rodovia, mosaicos urbanos, mar com espuma e luar e acabamento de veículos.
- Recompressão de mapas HD/Ultra sem perdas, limpeza de resíduos de autoria e medição do tamanho instalado. [Roteiro](docs/litoral-e-tamanho.md).

## Extra: janelas habitadas e expressão do elenco
- Apartamentos com interiores e agendas de iluminação, além de figurino e linguagem facial própria no elenco principal. [Roteiro no Player](docs/rostos-e-janelas-qa.md).
