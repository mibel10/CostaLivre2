# QA Extreme Audit Report (Draft)

- **Projeto:** Costa Livre 2 (Unity 6000.3.29f1)
- **Data:** 2026-12-01
- **Gerado por:** Subagente 98/100 (Onda 10 - QA Final)
- **Local de origem dos relatórios analisados:** `.tmp_audit_reports/` (wave1..wave9 + mp_01..mp_10)

## 1) Escopo
Este relatório consolida achados de auditorias estáticas distribuídas por ondas (wave1–wave9) e análises específicas de multiplayer/campanha (mp_01–mp_10). O foco inclui:
- Código C# de gameplay/mundo/multiplayer/UI (`Assets/HarborPrototype`), editor/build scripts (`Assets/Editor`), assets/meta relevantes, e infraestrutura de rede/relay citada nos relatórios.
- Revisão de robustez, bugs, riscos de segurança/jogo (especialmente multiplayer), desempenho/GC, integração de áudio/recursos, e qualidade de assets/configurações.
- **Não** inclui execução de build completo da Unity nem testes automatizados executados neste processo; apenas leitura/análise dos relatórios e síntese.

## 2) Metodologia
- **Entrada:** arquivos `wave*_sub*.md`, `wave*_sub*_consolidation.md`, `mp_*.md` em `.tmp_audit_reports/`.
- **Abordagem:** inspeção estática linha-a-linha e análises direcionadas por subagentes, com ênfase em:
  - NRE/validação de entradas, estado compartilhado, autoridade do host, sincronização cliente/host.
  - Riscos de exploração econômica/rede, vazamentos de estado, custo de GC/hot paths, configurações de import/URP/ProjectSettings.
  - Consistência de metas (.meta), materiais, cenas/prefabs e scripts de Editor.
- **Formato de achados (nos relatórios-fonte):** itens com severidade (Alta/Média/Baixa/Crítica/Informativa), localização e correção sugerida; alguns incluem patches de referência (não aplicados neste relatório).
- **Verificação prática:** recomendada em Editor (Play) e sessão host+cliente para itens de multiplayer/campanha (conforme AGENTS.md).

## 3) Ondas executadas (resumo)
- **Wave 1** (sub01–sub10): varredura ampla (scripts, metas, materiais, cenas/prefabs, editor). Destacam-se riscos de API URP/shader, metas incompletos, colisões/validações em editor, e alguns problemas de UX/GUI e assets.
- **Wave 2** (sub11–sub20): foco em módulos adicionais do projeto (conforme arquivos presentes). Conteúdo sintetizado nos relatórios-fonte; pontos recorrentes incluem hardening e ajustes de qualidade/robustez.
- **Wave 3** (sub21–sub30): continuidade da varredura; integração com achados de waves anteriores (detalhes nos arquivos de origem).
- **Wave 4** (sub31–sub40): achados relevantes em campanha/vida urbana/hud/side jobs e assets (ex.: `CostaCampaignRunner`, `CostaLivingWorld`, `CostaSideJobs`, `HarborHud`, colisores de cenas, configs). Inclui riscos de estado multiplayer em side jobs e vazamentos/eventos em mundo vivo.
- **Wave 5** (sub41–sub50): inspeções adicionais (detalhes nos relatórios-fonte).
- **Wave 6** (sub51–sub60): inspeções adicionais (detalhes nos relatórios-fonte).
- **Wave 7** (sub61–sub70): **otimização extrema** (GC/CPU/GPU), edição cirúrgica em escopos definidos; foco em caches, redução de alocações em hot paths, ajustes de ProjectSettings/URP, correções pontuais em editor/build. Relatórios indicam validação estática e recomendações de smoke tests.
- **Wave 8** (sub71–sub80, incluindo `sub80_consolidation.md`): otimização de materiais e consolidações (instancing em materiais, revisões de settings conforme relatórios).
- **Wave 9** (sub81–sub85): análises finais de fechamento/QA (conforme arquivos presentes).

> Observação: este documento é um **rascunho** consolidado a partir dos arquivos de relatório disponíveis. Para detalhes linha a linha e patches sugeridos, consultar os arquivos em `.tmp_audit_reports/`.

## 4) Bugs encontrados, corrigidos e pendentes (por severidade)

### 4.1 Críticos / Altos (destaques)
**Encontrados (exemplos extraídos dos relatórios):**
- **Multiplayer (mp_01, núcleo `CostaSession`) — P0**: migração de host quebrada no cliente (eleição usando estado de host vazio no cliente pode promover múltiplos hosts / split-brain); **DoS por conexões não autenticadas** preenchendo slots antes de `Ready`; **exploit econômico `cash_pickup`** creditando valor direto sem validação autoritativa suficiente.
- **Multiplayer (mp_02, economia)**: `cash_pickup` creditando fora do ledger (crítico) e guards ausentes (`peer.Account/Pose`) em handlers econômicos (alto), risco de NRE/DoS e inconsistência de persistência.
- **Multiplayer (mp_03, atividades/caos)**: NRE em cleanup de caos ao desconectar (`LeaveChaosRound` sem null-check de `hostChaos`), estado de caos por peer não resetado em `ResetChaos`, e validação incompleta de driver em `chaos_drive` (riscos de estado/crash/fairness).
- **Multiplayer (mp_04, minigames)**: falhas de autoridade/validação em alguns caminhos (ex.: checks de distância/estado, inputs de chaos/futebol/parkour conforme relatório), com potencial de abuso ou dessincronia (detalhes em `mp_04_session_minigames.md`).
- **Assets/Build/Config (wave1/wave4)**: shader `CostaBeacon.shader` indicado como API obsoleta no contexto URP Unity 6 (alto) em wave1; colisão crítica em cena (`Road` com Plane escalado mas BoxCollider pequeno) em wave4 (`ID207_CarroEmChamas`); normal map em JPEG (`SteelNormal.jpg`) como problema de qualidade de asset (alto) em wave4; meta de textura incompleto (`look-12.jpg.meta`) em wave1 (alto).
- **Side jobs / mundo vivo (wave4_sub31)**: `CostaSideJobs.Present(View)` atribuindo referência remota mutável (risco de corrupção de estado/sessão em fluxo com `session.SideJob`) marcado como **Alta**; `CostaLivingWorld.Release()` não destruía `eventProp/root` (vazamento) marcado como **Média/impacto relevante**.

**Corrigidos (no código/relatórios indicam “aplicado” em otimizações/ajustes pontuais):**
- **Wave 7 (otimizações):** múltiplas correções/ajustes aplicados (ex.: caches de estilo/GUI, remoção de `FindObjectsByType` periódico em aim assist, validações em editor/build mais diagnósticas, remoção de closures/delegates em hot paths de sessão conforme `wave7_sub62.md`, ajustes em `CostaEncounter.cs` para erros de compilação/lógica morta conforme `wave7_sub64.md`, correção de leak em `CostaImpactParticles.SpawnBlood`, ajustes de colisão/overlap não alocante em `CostaBreakableGlass`, etc.). Os relatórios descrevem mudanças aplicadas; confirmar via diff/commit no repositório.
- **Wave 8:** habilitação de instancing em materiais selecionados (onde aplicável) conforme `wave8_sub71.md` e consolidações associadas.

**Pendentes (recomendados, não comprovadamente aplicados neste repositório pelos relatórios):**
- Patches P0/P1 do `mp_01` (eleição determinística de migração, limites de peers pendentes, remoção do exploit `cash_pickup`, reconexão com backoff, política de overflow do wire, seq de snapshot, cache de mundo, validações econômicas comuns, quota por peer) — descritos como **propostas/referência**, não aplicados.
- Correções de `mp_02` (guards, `NextTransaction()`, ajustes de `cash_pickup` para ledger, cooldown de summon se desejado) — propostos.
- Ajustes de `mp_03` (NRE em `LeaveChaosRound`, reset de peers em `ResetChaos`, validação de driver em `chaos_drive`, etc.) — propostos.
- Itens de waves 1–6/9 marcados como “Correção Exata”/pendentes nos relatórios (ex.: portar `CostaBeacon.shader` para URP corretamente, regenerar metas incompletos, corrigir GUIDs duplicados em materiais, colisores incorretos em cenas, validações de editor, etc.).
- Validação prática pendente: sessão **host+cliente** para multiplayer, testes em dispositivos alvo para áudio/imports e performance após otimizações.

### 4.2 Severidade Média (síntese)
- NREs/guards em caminhos de rede/estado (`CostaRemoteView`, `CostaVehicleCombat`, validações de frames), `CostaGunShop` vazando estado GUI em early return, problemas de meta incompletos (scripts/texture), `ScenarioBuilder` com fallback URP/Standard inadequado e materiais em memória, colisores suspeitos em algumas cenas, gargalos de GC em hot paths (vários arquivos em wave7), configurações de áudio/import e materiais URP com tags/passes a revisar, `TimeManager.MaximumAllowedTimestep` em wave4 sugerido para ajuste.

### 4.3 Severidade Baixa / Informativa
- Normalização de metas, formatação CRLF, observações de serialização URP, ajustes de layout/UI menores, documentações sugeridas, itens já mitigados por cache/pooling em muitos sistemas.

## 5) Otimizações realizadas (destaques)
- **Wave 7:** redução de alocações em OnGUI (estilos cacheados, culling por `sqrMagnitude`, remoção de `FindObjectsByType` periódico em aim assist), otimizações em sessão/rede (remoção de delegates/closures em validações e loops), ajustes em tráfego/polícia/NPCs (caches de IDs, guards, normalizações), editor/build mais robusto e diagnóstico, ProjectSettings/URP (streaming de mipmaps, culling relativo à câmera, stripping de mesh components, bake de collision meshes em cenários indicados), materiais com instancing habilitado em lote (wave8) onde compatível.
- **Wave 4:** apontamentos de gargalos (ex.: cache de status em campanha, carregamento síncrono de texturas em `CostaLook`, vazamentos em `HarborLoadingScreen`) com correções exatas sugeridas.
- Princípio seguido nos relatórios: **edições cirúrgicas**, sem remover conteúdo/qualidade visual pretendida; multiplayer/autoridade do host preservada nas mudanças descritas.

## 6) Multiplayer
- **Estado geral (conforme mp_01–mp_06, mp_09, mp_10):** base com host autoritativo, snapshots/frames customizados, interesse/filtro em partes do sistema, voz Vivox separada (mp_06). Riscos críticos concentram-se em **migração de host no cliente**, **handshake/autenticação e DoS de slots**, **economia (cash_pickup e guards)**, **atividades/caos (estado e validações)**, **minigames** e **robustez de reconexão/snapshot (seq, jitter)**.
- **Rede/infra (mp_07, mp_08):** relay KCP/Node e transporte descritos nos relatórios; pontos de atenção típicos incluem limites, validação e comportamento sob perda/conexões maliciosas (ver arquivos-fonte para detalhes).
- **Campanha em rede (mp_10):** integração campanha+rede analisada; recomenda-se validar em sessão host+cliente fluxos de decisão/escalação e autoridade.
- **Recomendação operacional:** priorizar correções P0 do `mp_01/mp_02/mp_03`, adicionar telemetria/métricas de desconexão e validação, e executar matriz de testes (2+ clientes, queda de host, queda transitória, flood de conexões, exploits econômicos, caos/futebol/parkour).

## 7) Campanha
- Achados em `CostaCampaignRunner`, `CostaCampaignDefinition`, `CostaLivingWorld`, `CostaSideJobs` (wave4 e mp_10): validação de assets de campanha, comportamento de eventos, ownership/referências compartilhadas (`Present(View remote)`), limpeza de objetos do mundo vivo, e integrações com wanted/escalação. Recomenda-se corrigir itens de Alta/Média antes de depender de campanha em sessões longas/multiplayer.

## 8) Limitações (importante)
- **Nenhum build da Unity foi executado neste ambiente (4 GB RAM / execução deste agente):** não há confirmação de compilação bem-sucedida, nem testes Play Mode/Build realizados aqui. O CI (GitHub Actions, workflow_dispatch) é o caminho indicado no projeto para builds.
- Análises são majoritariamente **estáticas** (com base nos relatórios gerados). Alguns itens dependem de contexto de runtime (ordem de inicialização, dados de assets, versão exata de URP em uso no Editor aberto).
- O arquivo `QA_EXTREME_AUDIT_REPORT.md` anterior no repositório (sobre cenários/showcase gerados por script) é um artefato diferente; este rascunho substitui o propósito para “QA Extreme Audit” consolidado das waves/mp, conforme solicitado.
- Cenas/prefabs grandes e binários não foram inspecionados byte a byte além do que os relatórios cobriram.

## 9) Próximos passos recomendados (priorizados)
1. **Segurança multiplayer (P0):** aplicar e validar correções de `mp_01` (migração determinística, auth/slots, `cash_pickup`), `mp_02` (ledger + guards), `mp_03` (caos/cleanup/validações). Testar host+cliente e cenários de abuso.
2. **Estabilidade de campanha/side jobs:** corrigir `CostaSideJobs.Present` (cópia de dados), limpeza em `CostaLivingWorld.Release`, e validações de `CostaCampaignDefinition.Compile`.
3. **Assets e pipeline:** corrigir shader `CostaBeacon` para URP, regenerar metas incompletos, resolver GUIDs duplicados, ajustar colisores reportados em cenas, tratar `SteelNormal.jpg` e import settings de áudio/imagens conforme relatórios.
4. **Qualidade e performance:** validar em device/profile as otimizações da wave7/8; revisar `TimeManager`, limites de timestep e configurações de qualidade para alvos (PC/mobile) conforme `QualitySettings`/RP assets.
5. **Validação manual:** roteiros de teste (multiplayer 2–8 jogadores, queda de host, reconexão, economia, caos, corrida/parkour, campanha) e checklist de regressão visual.
6. **Fechamento:** converter este rascunho em relatório final após aplicar correções e executar testes no Editor/CI.

## 10) Referências (arquivos-fonte)
- `.tmp_audit_reports/wave1_sub01.md` … `wave1_sub10.md`
- `.tmp_audit_reports/wave2_sub11.md` … `wave2_sub20.md`
- `.tmp_audit_reports/wave3_sub21.md` … `wave3_sub30.md`
- `.tmp_audit_reports/wave4_sub31.md` … `wave4_sub40.md`
- `.tmp_audit_reports/wave5_sub41.md` … `wave5_sub50.md`
- `.tmp_audit_reports/wave6_sub51.md` … `wave6_sub60.md`
- `.tmp_audit_reports/wave7_sub61.md` … `wave7_sub70.md`
- `.tmp_audit_reports/wave8_sub71.md` … `wave8_sub80_consolidation.md`
- `.tmp_audit_reports/wave9_sub81.md` … `wave9_sub85.md`
- `.tmp_audit_reports/mp_01_session_core.md`, `mp_02_session_economy.md`, `mp_03_session_activities.md`, `mp_04_session_minigames.md`, `mp_05_remote_view.md`, `mp_06_vivox_voice.md`, `mp_07_relay_server.md`, `mp_08_kcp_transport.md`, `mp_09_lobby_room.md`, `mp_10_campaign_net.md`

---
*Rascunho gerado automaticamente a partir dos relatórios de auditoria estática. Não substitui testes em Unity/Play Mode nem validação em builds reais.*
