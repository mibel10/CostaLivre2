# Eventos Dinâmicos da Cidade Implementation Plan

**Goal:** Implementar o diretor de eventos dinâmicos da cidade (Blitz Policial, Temporal na Orla, Carnaval da Orla) com regras puras testadas, props/HUD no mundo e sincronização host-autoritativa no multiplayer.

**Spec:** `Docs/superpowers/specs/2026-12-12-eventos-dinamicos-cidade-design.md`

## Tasks
- [x] **Task 0:** Branch `feature/eventos-dinamicos-cidade` + docs de design/plano.
- [ ] **Task 1:** `Assets/HarborPrototype/CostaEventosCidade.cs` + `Tools/CityEventsSmokeTests` (`0 Erro(s)`).
- [ ] **Task 2:** `Assets/HarborPrototype/CostaEventosMundo.cs` + integração solo em `HarborRun.cs`.
- [ ] **Task 3:** `Assets/HarborPrototype/CostaSessionEventos.cs` + `CostaSession.cs` + `HarborRun.cs` (sync host-autoritativa + anti-cheat de recompensa).
- [ ] **Task 4:** Verificação final (todos os 6 smoke tests + `Assembly-CSharp.csproj`), `README.md` e code review.
