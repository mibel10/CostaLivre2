# Checklist mestre de lançamento — Costa Livre 2

Lista única de bugs e validações para o lançamento de **10/02/2027** (Windows, Linux, Android e Xbox, distribuição direta sem custo). Complementa o [cronograma](plano-lancamento-2027.md) e concentra o que precisa ser fechado ou explicitamente adiado.

Regra: só marcar como concluído o que foi observado **na build real** da plataforma indicada. Bancada .NET, teste estático e Player Linux sem janela entram como evidência parcial, nunca como aprovação final.

## Status da Fase 0 (22/12/2026)

- [x] Renomeação dos textos visíveis: `Antutu` → `Vértice`; `Vice City`/`Vice` → `Costa Rosa` (com `Rosa Nights`, `Rosa Palms Inn`, `Varanda Rosa`); `Leonida` → `Costa`. IDs internos e chaves de save (`antutu`, `vice`, `mare_desvio_antutu`, `dealer_antutu`, `club_vice`) foram preservados.
- [x] Auditoria de KATSEYE: zero ocorrências em `Assets` (código, textos e nomes de arquivos); restavam apenas menções em documentos antigos de plano.
- [ ] Varredura visual final em build: mapa, HUD, placas, cardápios, legendas, loja, fotos e trailer sem marca antiga visível. O código compilado ainda pode conter identificadores internos antigos, que não são exibidos ao jogador.
- [ ] Fechar esta lista como fonte oficial e aposentar a referência operacional de `FALTADOPLANOTOP.MD` (14/12).

## P0 — bloqueadores de lançamento

### Validação real do jogo

- [ ] Congelar novas funcionalidades após 24/12 e gerar **quatro builds do mesmo SHA** (Windows, Linux, Android e Xbox).
- [ ] Confirmar no CI a compilação Linux e Android da revisão posterior à build #108.
- [ ] Jogar a campanha completa de *O Preço da Liberdade*: 16 capítulos, falhas/checkpoints, 3 finais e pós-jogo, com tela, som e controle.
- [ ] Jogar os Grandes Golpes (Grande Golpe, Cassino do Mirante e Operação Mar Negro), Maré Alta (6 capítulos), profissões, corridas, oficina, imóveis e atividades dos Dias 22–24.
- [ ] Testar migração e reabertura de saves antigos (16/17/20/28 vagas), conflito de save, recuperação após falha de leitura e ausência de recompensa duplicada.
- [ ] Fechar os P0/P1 abertos do [BUG_TRACKER](../INFINITY48/BUG_TRACKER.md): recuperação comprometida de save, primeira migração com legado bloqueado, recibo durável após descarte, contador de travamento/conversas de pedestres e fluxo de falha/retomada/cursor.
- [ ] Testar split-screen com dois controles físicos, reconexão, pausa e retorno de foco.
- [ ] Validar multiplayer entre dois aparelhos reais, em LAN e internet: sala privada/pública, senha, convite, reconexão, migração de anfitrião, chat, voz, PTT, denúncia/bloqueio e coop.
- [ ] Confirmar que não há crash recorrente, perda de save, progressão travada ou sessão inutilizável.

### Desempenho e estabilidade

- [ ] Medir na build atual, com a mesma rota e preset, Windows fraco (referência i5/HD 4400), Linux, Android físico e Xbox Dev Mode em janelas de 15/30/60 minutos.
- [ ] Registrar FPS médio, p95/p99, picos ≥50/100 ms, memória, draw calls e temperatura; comparar com a referência antiga (#94: 41,4 FPS, p99 109,4 ms, pico 1.027,5 ms).
- [ ] Não publicar “60 FPS” nem requisitos definitivos antes de obter a medição real; corrigir primeiro os picos e gargalos apontados pelo profiling.
- [ ] Confirmar estabilidade do relay após inatividade e sob carga (limites atuais: 64 salas, 512 conexões, 15 convidados), com keep-alive e plano B auto-hospedado documentados.

### Pacote, distribuição e operação

- [x] Configurar `companyName` (`Costa Livre`), versão `1.0.0`, versionamento no CI (`versao`/`codigo_android` e `versioning: Custom`) e `AndroidBundleVersionCode` (`10000`). [Detalhes](configuracao-release.md).
- [x] Preparar suporte a keystore de release no `CostaPlatformBuild` e no CI por secrets (`ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_ALIAS_PASSWORD`).
- [ ] Criar e guardar com backup a **keystore de release**, cadastrar os secrets e gerar APK ARM64/IL2CPP assinado (sem Play Store, não é necessário AAB). Passos em [configuracao-release.md](configuracao-release.md).
- [ ] Estender o publicador para entregar Windows, Linux, APK e APPX no mesmo GitHub Release, com SHA-256 e notas.
- [ ] Decidir o canal Xbox sem custo **até 10/01**: Dev Mode comunitário ou adiamento transparente se a distribuição a jogadores finais não for viável.
- [ ] Preparar mitigação do SmartScreen no Windows: SHA-256 publicado, instruções claras e, se o projeto for aberto, avaliar SignPath Foundation.
- [ ] Ativar crash reporting gratuito (Sentry free tier ou Unity Cloud Diagnostics) e canal de suporte.
- [ ] Configurar Unity Player Accounts/Friends/Vivox e confirmar que o `Client ID` pendente em [LauncherFriends](../Docs/LauncherFriends.md) não bloqueia convites/amigos.

### Conformidade, conteúdo e marcas

- [ ] Publicar página no GitHub Pages com política de privacidade (LGPD/GDPR), termos de uso, FAQ, changelog e guia de instalação (SmartScreen, fontes desconhecidas no Android, Xbox).
- [ ] Definir rótulo de conteúdo/faixa etária e fluxo de moderação para chat/voz: denúncia, bloqueio e ignorar jogador, além da expulsão pelo anfitrião.
- [ ] Fechar inventário de licenças: vozes Piper, músicas, efeitos, fontes e demais assets; manter avisos de terceiros.
- [ ] Decidir as 8 falas sem WAV (sete do tutorial da balsa e uma do rádio do Grande Golpe): gravar ou aceitar legenda.
- [ ] Revisar `README.md` e materiais públicos removendo promessas não comprovadas (FPS, iOS sem pipeline) e explicar que saves são locais.

## P1 — polimento e fechamento antes da RC

- [ ] Corrigir os bloqueios P1/P2 encontrados no playtest real em física, colisão, IA, combate, veículos, câmera, áudio, HUD, menus, toque, TV/Xbox e acessibilidade, usando os roteiros de [PENDENCIAS](../PENDENCIAS.md).
- [ ] Corrigir o verificador estático `Tools/QA/Dia22Esportes/verificar.py`, que falha por checagem desatualizada em `HarborRun.cs` (pré-existente; não é falha de compilação).
- [ ] Rodar a regressão de bancadas, validadores Python, `validar_profissoes` no Player Linux e conferência de pacotes/APK/APPX antes da RC1.
- [ ] Tornar o CI um portão em `push`/PR para checagens baratas (referência C#, validadores Python, `.meta`, pacotes) sem disparar builds Unity caras em todo commit.
- [ ] Fechar RC1, beta fechado opcional com comunidade (ou teste interno equivalente em aparelhos limpos), correções P0/P1 e RC2.
- [ ] Gerar trailer, screenshots e textos PT/EN somente com cenas da candidata real.
- [ ] Revisar mixagem de áudio ouvida em aparelho real, legibilidade em TV 720p/1080p e navegação por controle/toque.
- [ ] Remover/ocultar ferramentas de QA, atalhos de depuração e textos provisórios da build de produção.
- [ ] Confirmar na build de produção que não há marca antiga visível nem arquivo/metadado público problemático.

## P2 — pós-lançamento ou somente se sobrar tempo

- [ ] Cloud save entre dispositivos (hoje os saves ficam em `persistentDataPath`).
- [ ] iOS e pipeline correspondente.
- [ ] Refatoração dos arquivos monolíticos (`HarborRun.cs`, `CostaSession.cs`, `HarborMenu.cs`) sem misturar com correções de lançamento.
- [ ] Novos veículos, missões ou sistemas; extras HD/Ultra além do já estável.
- [ ] Assinatura paga de código no Windows e hospedagem paga do relay.
- [ ] Limpeza de identificadores internos antigos e nomes de ferramentas de QA, quando não houver mais risco para saves.

## Critérios de saída por gate

- **Gate A (24/12):** quatro builds do mesmo SHA disparadas; release configurada; marcas visíveis renomeadas; lista mestra priorizada; falhas de CI conhecidas.
- **Gate B (04/01):** campanha completa e mundo aberto jogados no PC; baseline real de desempenho; nenhum bloqueio de progressão conhecido em aberto.
- **Gate C (14/01):** Android físico e Xbox testados; online LAN/internet entre dois aparelhos; canal Xbox decidido; relay monitorado.
- **Gate D (25/01):** P0 = 0; P1 críticos fechados; performance medida por plataforma; UX/áudio/acessibilidade revisados.
- **Gate E (04/02):** RC2 aprovada em beta/teste interno; loja/página, documentos, trailer e pacote de distribuição prontos.
- **Gate final (10/02):** um único SHA candidato, quatro pacotes verificados (ou Xbox declarado fora/postergado), publicação feita e plantão de hotfix ativo.
