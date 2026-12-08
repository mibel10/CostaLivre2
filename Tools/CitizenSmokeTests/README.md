# Cidadãos — testes isolados

- `CitizenSmokeTests.csproj` compila apenas regras de agenda, vida, validação de DTO e watchdog, sem referência à Unity. Execução futura autorizada: `dotnet run --project "Tools/CitizenSmokeTests/CitizenSmokeTests.csproj"`.
- `python -B "Tools/CitizenSmokeTests/check_sources.py"` apenas lê fontes/metas e verifica invariantes estruturais. Não é teste de compilação, física, cena ou rede.
- Este recorte não executa builds, Unity ou `dotnet run`. A validação central deve compilar as fontes de jogo e testar NavMesh/rotas, pooling visível, morte/respawn e host+cliente em processos separados.
- Casos puros cobrem identidade independente da ordem, turno noturno/almoço, prioridade perigo/chuva, vida única e 100 resets, watchdog com espera legítima, geometria de corredor e DTOs inválidos/limitados.
