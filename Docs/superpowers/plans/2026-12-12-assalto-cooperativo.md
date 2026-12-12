# Modo Cooperativo de Assalto Implementation Plan

**Goal:** Integrar os papéis reais do assalto cooperativo, escalonamento policial/SWAT na fuga e feedback no HUD com validação host-autoritativa.

**Spec:** `Docs/superpowers/specs/2026-12-12-assalto-cooperativo-design.md`

## Tasks
- [x] **Task 0:** Branch `feature/assalto-cooperativo` + docs de design/plano.
- [ ] **Task 1:** `Assets/HarborPrototype/CostaHeistCoopRegras.cs` + `Tools/CoopHeistSmokeTests` (`0 Erro(s)`).
- [ ] **Task 2:** Integração host-autoritativa em `CostaSessionHeists.cs`, `CostaSessionPit.cs` e `HarborRunHeists.cs`.
- [ ] **Task 3:** Verificação final (todos os 7 smoke tests + `Assembly-CSharp.csproj`), `README.md` e code review.
