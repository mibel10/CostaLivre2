# Plano de lançamento — 22/12/2026 a 10/02/2027

Plano ativo para deixar o jogo polido e lançá-lo em **10/02/2027**. Substitui o ritmo de novas fases de features: a partir de 24/12 o trabalho é validação real, correção, performance, polimento e distribuição.

## Decisões fechadas

- **Data-alvo:** 10/02/2027.
- **Plataformas:** Windows, Linux, Android e Xbox.
- **Distribuição:** direta e sem custo. **Sem Play Store e sem Steam.**
- **Equipe:** desenvolvedor solo com apoio de agentes de IA. Sem equipe humana fixa; beta externo é opcional, com voluntários de comunidade/Discord.
- **Marcas:** remover "Vice City", "Antutu", "Leonida" e qualquer resíduo de KATSEYE do texto visível, material público e build (identificadores internos preservados para compatibilidade de saves).
- **Escopo:** congelar novas funcionalidades. O que não estiver validado até 25/01 fica oculto/desligado por flag e vai para o pós-lançamento.

## Regras de ouro

1. Nenhuma feature nova depois de 24/12; só correção, validação, performance, polimento e lançamento.
2. Toda validação é feita em build real, não só em bancada .NET. A bancada serve para regressão depois da correção.
3. Cada bug registrado guarda: SHA da build, plataforma, aparelho, passos, esperado, obtido, print/log.
4. Feature não validada até 25/01 não vai quebrada para o lançamento: é ocultada/desligada e fica para depois.
5. Reservar cerca de 40% do tempo para correções; não planejar o calendário inteiro só com tarefas novas.
6. Atualizar `PROGRESS.md`, `PENDENCIAS.md` e `ROADMAP.md` a cada etapa validada, registrando o que ainda é bancada e o que já foi testado em build real.

## Como usar a IA no ritmo solo

- **Humano (você):** decisões de produto, playtest real com tela/som/controle, sensação de jogo, escolha de corte de escopo e aprovação final.
- **Agentes de IA em paralelo:**
  - varredura de renomeação de marcas em código, textos, assets e documentação;
  - regressão de bancadas .NET/Python depois de cada correção;
  - análise de logs, relatórios de crash e benchmark;
  - atualização de `PROGRESS.md`, `PENDENCIAS.md` e roteiros de QA;
  - scripts de empacotamento e publicação em GitHub Releases;
  - teste de carga do relay e simulações de rede.
- A IA acelera correção e regressão, mas **não substitui você jogando a build real**. Bloqueie tempo diário de playtest mesmo com agentes rodando.

## Distribuição sem custo

| Item | Caminho adotado |
| --- | --- |
| PC Windows/Linux | GitHub Releases no repositório `CostaLivre2-Downloads` + launcher próprio já existente; ZIP/TAR com SHA-256 publicado |
| Android | APK assinado com keystore própria (guardar backup), ARM64/IL2CPP, distribuição direta por GitHub Releases/site/launcher |
| Xbox | APPX assinado para Dev Mode (fluxo já existente). Validar até 10/01 se a distribuição para jogadores finais é viável sem custo; ID@Xbox é candidatura gratuita, mas não travar o lançamento nele. Se não for viável, Xbox sai como pacote comunitário/Dev Mode ou fica para logo após o lançamento, com transparência |
| Página e mídia | GitHub Pages para página, termos, privacidade, FAQ e changelog; trailer no YouTube; opcional itch.io sem custo |
| Crash/telemetria | Sentry free tier ou Unity Cloud Diagnostics + botão local de copiar diagnóstico |
| Relay | Render free com cron do GitHub Actions pingando `/health` para evitar hibernação + relay Node do repositório como alternativa auto-hospedada |
| Assinatura Windows | Adiar por falta de orçamento; publicar SHA-256 e instruções claras sobre o aviso do SmartScreen. Avaliar SignPath Foundation apenas se o projeto for aberto |
| Conformidade | Privacidade, termos, rótulo próprio de conteúdo/faixa etária e moderação de chat/voz (denúncia e bloqueio) seguem necessários; AAB, Data Safety da Play e página de loja não fazem parte deste lançamento |

---

## Fase 0 — Travas e fundação de lançamento

**22 a 24/12/2026 · Gate A em 24/12**

- **22/12 (hoje):**
  - congelar escopo de features;
  - reconciliar `ROADMAP.md`, `PENDENCIAS.md`, `FALTADOPLANOTOP.MD` e `INFINITY48/BUG_TRACKER.md` em [checklist mestre P0/P1/P2](checklist-mestre-lancamento.md);
  - confirmar que Dia 22 (esportes), Dia 23 (diretor/foto/corridas) e Dia 24 (segredos/achados) já estão implementados (há ferramentas em `Tools/QA/Dia22Esportes`, `Dia23` e `Dia24Segredos`) e tratá-los como **validar no Player**, não como features novas;
  - montar o mapa de renomeação (Vice City, Antutu, Leonida, KATSEYE) apenas de textos/rótulos visíveis, preservando IDs internos e saves.
- **23/12:**
  - configuração de release: `companyName`, versão `1.0.0`, keystore de release, APK assinado ARM64/IL2CPP, versionamento no CI;
  - estender o publicador para subir Windows, Linux, APK e APPX no mesmo release;
  - ativar crash reporting gratuito e página de privacidade/termos no GitHub Pages;
  - cron de keep-alive do relay + monitoramento simples;
  - fechar auditoria de licenças (vozes Piper, músicas, efeitos, fontes, assets).
- **24/12:**
  - disparar as quatro builds do mesmo SHA (Windows, Linux, Android, Xbox);
  - confirmar CI verde, incluindo as correções Linux/Android da build #108;
  - fechar P0/P1 abertos do `INFINITY48/BUG_TRACKER.md` (save concorrente, recuperação durável, diagnóstico de conflito, relato de tela branca);
  - definir flags para ocultar/desligar features que não passarem no playtest.

**Gate A:** quatro builds do mesmo SHA + release configurada + renomeação iniciada + lista mestra de bugs priorizada + marcas de risco em correção.

---

## Fase 1 — Prova de jogo real: solo e mundo aberto

**26/12/2026 a 04/01/2027 (25/12 e 01/01 mais leves) · Gate B em 04/01**

Objetivo: jogar o jogo de verdade em build, com tela, som e controle.

- **26 a 29/12 — Campanha completa no PC (Windows + Linux):**
  - jogar as 16 missões de O Preço da Liberdade em sequência;
  - testar falha, retomada de checkpoint, reabertura de save e recompensas sem duplicação;
  - testar os três finais (Liberdade, Império, Queda) e o pós-jogo;
  - testar Grandes Golpes (Grande Golpe, Cassino do Mirante, Operação Mar Negro);
  - testar migração de save antigo (16/17/20/28 vagas), reabertura e conflito de save;
  - revisar as 8 falas sem WAV: decidir gravar ou aceitar legenda;
  - conferir PT/EN, legendas, câmeras, cutscenes e áudio real.
- **30/12 a 01/01 — Mundo aberto, economia e atividades:**
  - profissões (7), corridas, drift, arrancada, oficina/tuning, imóveis, feira, Circuito do Morro, Santa Luz Viva;
  - Maré Alta (6 capítulos) e atividades de lazer/esportes, diretor/foto/corrida criada, segredos/achados;
  - conferir saldo, mochila, extrato e persistência após sair e reabrir.
- **02 a 04/01 — Dupla local, controles, acessibilidade e performance PC:**
  - split-screen com dois controles físicos, reconexão e pausa;
  - teclado/mouse, controle, toque, remapeamento e conflitos de tecla;
  - conforto visual, tamanho de legenda, contraste, PT/EN;
  - rodar benchmark da build atual em máquina fraca (referência HD 4400) por 15/30/60 min: FPS médio, p95/p99, picos > 50/100 ms, RAM;
  - investigar picos como o de 1.027 ms registrado em build antiga.

**Gate B:** campanha completa jogada em build PC; bugs P0/P1 registrados; baseline real de performance PC; nenhum bloqueio de progressão conhecido em aberto.

---

## Fase 2 — Android, Xbox e multiplayer real

**05 a 14/01/2027 · Gate C em 14/01**

- **05 a 07/01 — Android físico:**
  - instalar o APK assinado em pelo menos dois aparelhos (um fraco, um recomendado);
  - toque: câmera, volante + pedais + câmera, notch, escala, canhoto, teclado virtual do chat;
  - save local, suspensão/retomada, perda de foco, Wi-Fi caindo;
  - performance 15/30/60 min com temperatura e presets.
- **08 a 10/01 — Xbox Dev Mode:**
  - instalar APPX em console físico e testar com dois controles;
  - navegação por D-pad, foco, legibilidade em TV 720p/1080p, alto contraste, split-screen;
  - performance e memória; conferir pacote Ultra no Xbox One;
  - **decisão do canal Xbox sem custo:** Dev Mode comunitário ou aguardar ID@Xbox, sem travar o lançamento.
- **11 a 14/01 — Multiplayer real:**
  - sessão real entre dois aparelhos diferentes: LAN e internet;
  - criar sala pública/privada, senha, convite, código/IP, lista de partidas;
  - migração de anfitrião, reconexão, queda de Wi-Fi, retomada na mesma sala;
  - golpes cooperativos, fuga coop, Maré Alta coop, tela dividida;
  - chat de texto, voz Vivox, PTT, mutar, denunciar/bloquear;
  - teste de carga do relay (limites atuais: 64 salas, 512 conexões totais, 15 convidados) e teste do relay auto-hospedado;
  - confirmar keep-alive do Render free e comportamento após inatividade.

**Gate C:** online validado em dois aparelhos reais (LAN + internet); Android jogável sem crash; decisão final sobre o canal Xbox; relay com keep-alive e plano B documentado.

---

## Fase 3 — Polimento profissional com dados reais

**15 a 25/01/2027 · Gate D em 25/01**

- **15 a 18/01 — Correção de bugs de jogo:**
  - zerar P0 (crash, perda de save, progressão travada, recompensa duplicada, sessão inutilizável);
  - fechar P1 de física/colisão/IA/combate/veículos/áudio/UI encontrados nos testes reais;
  - reproduzir e fechar os casos-limite ainda em investigação no `BUG_TRACKER`.
- **19 a 21/01 — Performance dirigida por profiling:**
  - profiling no Player: CPU/GPU, draw calls, GC, memória, streaming, LOD/oclusão;
  - otimizar somente o que aparecer nos dados; calibrar presets e "Usar recomendado";
  - repetir benchmark A/B na mesma rota e preset;
  - metas a calibrar pelo baseline: 60 FPS sustentado no recomendado, 30 FPS estáveis no mínimo, sem picos recorrentes > 100 ms, memória estável em 60 min.
- **22 a 25/01 — Polimento de experiência:**
  - tutorial/onboarding e primeiros dez minutos;
  - HUD, GPS, notificações, menus, foco e navegação em teclado/controle/toque;
  - mixagem de áudio ouvida em aparelho real (fala, motores, ambiente, chuva, rádio);
  - acessibilidade, textos PT/EN e dublagem/legendas restantes;
  - remover/ocultar ferramentas de QA, atalhos de debug e textos provisórios da build de produção;
  - conferir que não sobrou nenhuma marca antiga em textos, assets ou executável.

**Gate D:** P0 = 0; P1 críticos fechados; performance medida e registrada por plataforma; checklist de UX/áudio/acessibilidade revisado.

---

## Fase 4 — Release Candidate, beta e pacote de distribuição

**26/01 a 04/02/2027 · Gate E em 04/02**

- **26 a 27/01 — RC1:**
  - gerar RC1 nas quatro plataformas do mesmo SHA;
  - rodar regressão completa: bancadas, testes Python, `validar_profissoes` no Player Linux, verificação de pacotes/APK/APPX;
  - rodar roteiros de `docs/validacao-dia-06.md` e `docs/validacao-dia-07.md`.
- **28/01 a 01/02 — Beta fechado (opcional com comunidade):**
  - convidar voluntários (Discord/comunidade) para baixar por GitHub Releases/launcher/APK direto;
  - instalação limpa, primeira sessão, campanha inicial, save/recarga, online, crash/feedback;
  - monitorar crash reporting, relay e logs;
  - congelar conteúdo ao fim do beta.
  - Se não houver testadores externos, cumprir o mesmo roteiro sozinho em aparelhos limpos e registrar como teste interno.
- **02 a 04/02 — RC2 e pacote de distribuição:**
  - corrigir apenas P0/P1 do beta/teste interno;
  - gerar RC2 e repetir regressão focada;
  - fechar página GitHub Pages, textos PT/EN, trailer com cenas da candidata real, changelog, FAQ, guia de instalação (SmartScreen, fontes desconhecidas no Android, Xbox), hashes SHA-256 e canal de suporte;
  - subir relay definitivo com monitoramento e alertas.

**Gate E:** RC2 aprovada no beta/teste interno, sem perda de save, duplicação ou crash bloqueante; pacote de distribuição e materiais prontos; relay monitorado.

---

## Fase 5 — Congelamento e lançamento

**05 a 10/02/2027 · Gate final em 10/02**

- **05/02:** feature freeze total; só hotfix P0.
- **06 a 07/02:** builds finais de cada plataforma do mesmo SHA; release com os quatro pacotes; conferir assinatura, checksum, instalação limpa e upgrade de save da versão anterior; salvar SHA, ID da execução, hashes e resultados.
- **08/02:** smoke final curto em cada plataforma: abrir, jogar 15 min, salvar/recarregar, entrar em sala, sair, reabrir; confirmar crash reporting e relay ativos.
- **09/02:** tag `v1.0.0`; publicar release e página; trailer; liberar primeiro para beta testers/comunidade nas primeiras 24 h.
- **10/02:** lançamento público; plantão de hotfix; monitorar crashes, relay e feedback; nada de feature nova.

**Gate final:** um único SHA candidato, quatro plataformas verificadas (ou Xbox declarado como Dev Mode/comunitário ou pós-lançamento), distribuição publicada, plantão ativo.

---

## Metas de aceite

- P0 = 0: nenhum crash recorrente, perda de save, bloqueio de progressão ou recompensa duplicada.
- Campanha completa, três finais, golpes e Maré Alta jogados em build real.
- Multiplayer host + cliente em dois aparelhos reais, LAN e internet, com reconexão e migração.
- Migração de saves antigos das versões 16/17/20/28 sem perda.
- Performance medida e registrada por plataforma; sem picos recorrentes > 100 ms e memória estável em 60 min.
- Pelo menos 99% de sessões sem crash no beta/teste interno.
- Conformidade essencial: privacidade, termos, rótulo de conteúdo, denúncia/bloqueio em chat/voz, licenças de assets e keystore com backup seguro.
- Nenhum resquício de Vice City, Antutu, Leonida ou KATSEYE em texto visível, arte, executável, trailer ou página; identificadores internos preservados em código não são exibidos ao jogador.

## Fora do lançamento (pós-lançamento)

- iOS.
- Play Store, Steam, AAB e processos de loja.
- Novos veículos, missões ou sistemas; refatorações grandes de `HarborRun.cs` e `CostaSession.cs`.
- Cloud save entre dispositivos.
- Extras visuais HD/Ultra além do que já estiver estável na build PC.
- Assinatura paga de código no Windows e hospedagem paga do relay.
