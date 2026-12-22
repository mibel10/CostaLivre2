# Plano Mão na Massa — Costa Livre 2 · Beta v0.9 (10/01/2027)

Plano de execução direta no código para preparar o **Acesso Antecipado / Beta Público `v0.9`** em **10/01/2027** (Windows + Android), mantendo a **v1.0.0** prevista para **10/02/2027** (incluindo Linux e Xbox).

## Alvo definido

- **Data:** **10/01/2027** (19 dias a partir de 22/12/2026) — **Beta v0.9** com foco total em polimento **dentro do jogo**.
- **Plataformas do Beta:** **Windows + Android** (APK de teste/debug aceito no Beta; Linux e Xbox ficam para a v1.0 em 10/02/2027).
- **Ritmo:** ondas grandes direto no código (um sistema por vez, validado e commitado na `main`), para testar tudo consolidado via build do CI.
- **Builds Unity:** executadas exclusivamente no GitHub Actions.

---

## Ordem de ataque (5 ondas em 19 dias)

```mermaid
flowchart LR
    W1["Onda 1 (22-25/12): Game Feel"] --> W2["Onda 2 (26-28/12): FPS & Stuttering"]
    W2 --> W3["Onda 3 (29/12-01/01): Visual, Carros & HUD/10min"]
    W3 --> W4["Onda 4 (02-04/01): Campanha, 8 Falas & MP"]
    W4 --> W5["Onda 5 (05-10/01): Builds Win+Android, Playtest & Hotfixes"]
```

---

## Onda 1 — Game Feel (22–25/12)

Foco em deixar dirigir, caminhar, atirar e fugir da polícia mais responsivo e gostoso:

- **Direção, suspensão, colisões e câmera:**
  - Auditar e refinar `CostaVehicle.Dinamica.cs`, `CostaVehicleMotion.cs`, `CostaCameraViaria.cs`, `CostaCameraAPe.cs` e `CostaEntradasDaCamera.cs`.
  - Melhorar transições de câmera (entrada/saída do carro, ré, colisão, mira, velocidade), peso/transferência de massa em curvas e resposta do freio de mão/drift.
  - Garantir sensação consistente tanto no **teclado/controle (Windows)** quanto no **toque/pedais (Android)**.
- **Combate, movimentação e parkour:**
  - Revisar `CostaVehicleCombat.cs`, `CostaAssistenciaMira.cs`, `HarborRun.cs` (recuo, cadência, troca de arma, hitstop, tremor direcional e cobertura).
  - Suavizar resposta de corrida → parada → inversão e checagem de obstáculos baixos.
- **Polícia e perseguições:**
  - Refinar `CostaPoliceSystem.cs`, `CostaPoliceSystemPerseguicao.cs`, `CostaPoliceSystemRitmo.cs` e `CostaPoliceSystemSwat.cs`.
  - Ajustar ritmo de escalonamento, tempo de fuga/busca, leitura de contato e feedback visual/sonoro da perseguição.

---

## Onda 2 — Performance/FPS & Fim das Travadas (26–28/12)

Foco em **Windows fraco (HD 4400)** e **Android físico**:

- **Streaming e frame spikes:**
  - Revisar `CostaExteriorStreaming.cs`, `CostaInteriorStreaming.cs`, `CostaOrcamentoExterior.cs` e `CostaAdaptiveBudget.cs`.
  - Reduzir trabalho síncrono concentrado no mesmo frame (upload/mesclagem de malhas, instanciação e limpeza de recursos) e evitar quedas bruscas em mudanças de bairro/clima.
- **Memória e GC (zero alocação em hot paths):**
  - Revisar `CostaOrcamentoMips.cs`, `CostaHudTexto.cs`, `CostaHudObjetivoCache.cs` e loops de `Update`/`LateUpdate` críticos para eliminar strings/arrays temporários por frame.
- **Perfil Android:**
  - Conferir `CostaPerfisVisuais.cs` e `CostaOpticaPerfil.cs` para equilibrar qualidade x temperatura x bateria no celular.

---

## Onda 3 — Visual, Carros, Clima & HUD/Primeiros 10 min (29/12–01/01)

Foco em impacto visual imediato ao abrir o jogo:

- **Visual da cidade, clima e carros:**
  - Revisar `CostaVehicle.Acabamentos.cs`, `CostaVehicle.Cabine.cs`, `CostaVehicleChuva.cs`, `CostaOrlaModels.Superficies.cs` e `CostaPerfisVisuais.cs`.
  - Melhorar contraste dia/noite, reflexos de lataria/vidro, chuva/poças e leitura das luzes urbanas (sem estourar orçamento no Android).
- **Menus, HUD, radar/GPS e primeiros 10 minutos:**
  - Revisar `CostaHudLayout.cs`, `CostaHudConducao.cs`, `CostaHudMeters.cs`, `CostaRadar.cs` e `CostaFaixasHud.cs`.
  - Deixar navegação, rota do GPS, dicas contextuais e controles de toque mais limpos, legíveis e sem poluição visual.
  - Garantir que não sobre nenhuma marca antiga visível (`Antutu`/`Vice City`) nem no jogo nem no `README.md`.

---

## Onda 4 — Campanha, 8 Falas (Piper), Cutscenes & Multiplayer (02–04/01)

- **As 8 falas sem WAV (7 do tutorial da balsa + 1 do rádio do Grande Golpe):**
  - Seguir o pipeline de `Tools/CampaignSmokeTests/VOZES.md` (Piper `pt_BR/faber/medium`, perfis Rui/Lia/guia, mono PCM16 22.050 Hz) e validar com `validar_vozes.py`.
  - Caso o `piper` não esteja instalado no ambiente local, deixar script gerador e manifesto `falas_ptbr.json` prontos para execução.
- **Campanha e cutscenes:**
  - Revisar transições de câmera/diálogo, checkpoints e falhas em `CostaCampaignRunner*.cs` e fechar os P0s de save/retomada listados em `INFINITY48/BUG_TRACKER.md`.
- **Multiplayer (Windows + Android):**
  - Revisar reconexão, sincronização e estabilidade de sessão em `CostaSession*.cs` e `Server/relay/relay.mjs`.

---

## Onda 5 — Save Migration + Builds Windows/Android + Playtest Real (05–10/01)

- **Migração automática de save (`DefaultCompany` → `Costa Livre`):**
  - Cópia única e segura na abertura do Windows (sem apagar a pasta antiga e sem sobrescrever save novo).
- **Builds do CI (mesmo SHA):**
  - Disparar **Windows** + **Android (APK debug)** no GitHub Actions.
- **Playtest real + ajustes rápidos (06–09/01):**
  - Testar no PC e no celular Android e corrigir em lotes rápidos direto na `main`.
- **10/01/2027:**
  - Publicação do **Beta v0.9 (Windows + Android)**.

---

## Verificação

- **A cada onda (local):**
  - Validadores Python do projeto (`Tools/QA/Dia22Esportes/verificar.py`, `Tools/CampaignSmokeTests/validar_vozes.py` e validadores de catálogo/áudio/visual aplicáveis).
  - Varredura de sintaxe/C# e regressão de `.meta` e marcas visíveis.
  - Commit específico em português + push para `origin/main`.
- **Consolidação (Onda 5):**
  - Build **Windows** + **Android** no GitHub Actions a partir do mesmo SHA.
  - Playtest real no PC e no celular Android (dirigir, combate, perseguição, campanha, FPS/temperatura, salvar/reabrir e multiplayer).
