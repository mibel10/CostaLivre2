# PROGRESS — Costa Livre 2

## 2026-12-18 (sessão atual)
- Lido roadmap Notion (55 dias, 8 fases) e analisados sistemas existentes de veículos/garagem/oficina/áudio/tráfego.
- Implementados 8 novos veículos jogáveis locais (IDs 20–27, garagem 28):
  - Furia (supercarro V10), Corvo (hipercarro V12), Falcao (cupê esportivo RWD), Lince (hatch GT esportivo FWD),
  - Brasa (hatch popular), Vila (sedã popular), Serra (SUV urbano),
  - Flecha (moto esportiva, novo modelo CLM2).
- Geradores atualizados: `Tools/CostaCarros/coach.py` (7 novas carrocerias CLV1), `marina.py` (Flecha), `validate.py`/`validar_marina.py` ajustados.
- Integração C#: enum/handling/balance (`CostaVehicle.Dinamica.cs`), garagem/loja (`CostaVehicle.Garagem.cs`, `CostaDealership.cs`), construção/cabine/abrigo/build/áudio/desmanche/spawn/câmera.
- Validação medida:
  - `python -B Tools/CostaCarros/validate.py` OK (38 packs, 77666 Lite / 238860 detailed tris).
  - `python -B Tools/CostaCarros/validar_marina.py` OK (kits/encaixes/referências, inclui Flecha).
  - `dotnet run --project Tools/ChassiSmokeTests/ChassiSmokeTests.csproj -c Release` OK (2161805 verificações; saída reporta "14 modelos" em texto hardcoded, mas enum tem 22).
  - `dotnet run --project Tools/AudioVeiculosSmokeTests/AudioVeiculosSmokeTests.csproj -c Release` FALHA em asserção de clima pré-existente/não relacionada a veículos (`clima real, com temporal na região`, linha 122) após passar loop de veículos; correção aplicada no áudio da Flecha para passar o loop.
- Não executado: Unity Editor/Play, build Unity, testes mobile/Xbox reais, benchmark FPS (sem ambiente Unity/target nesta sessão).

## Próximo
- 19/12: ajustes visuais/mecânicos finos por veículo (modelos, câmera, cabine, suspensão/torque por feedback em Play).
- 20/12: corridas de rua, drift, combustível e desgaste.
