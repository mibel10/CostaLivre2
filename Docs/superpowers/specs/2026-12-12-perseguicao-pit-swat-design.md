# Design: Perseguição policial arcade (PIT + SWAT) com Game Juice

Projeto 1 de 3 (ordem acordada: #1 Perseguição policial → #4 Eventos dinâmicos → #6 Assalto cooperativo). Game Juice aplicado junto de cada feature.

## Intenção
Tornar a fuga da polícia o momento mais emocionante do mundo aberto e dar peso às batidas. Estilo **arcade cinematográfico** (GTA / NFS Hot Pursuit).

## Estado atual (recon)
- `CostaPoliceSystem` já tem procurado 1–5 (solo) / 6 (sala), fases Aviso/Contato/Busca/Refúgio, prisão (`ArrestProgress`), 2 `PatrolCar`, 2 bloqueios, helicóptero e `Officer` com flag `Elite` (4 elites além dos postos).
- `PatrolCar` é cinemático (Transform + `BoxCast`), até 10,5 m/s, e só vai a pontos de apoio perto do jogador: **não persegue nem encosta**.
- `CostaVehicle` também é cinemático (sem Rigidbody): move por `SimulatedTravel`, registra `Impact*` e `RegisterDamage`.
- **A IA policial é desligada online** (`SetActiveForOnline(true)` desativa a raiz). Online, polícia = jogadores com papel `police`; o host controla `wantedLevel`/`Rastro`.
- O host valida o trajeto dos carros dos clientes (`ValidTravelYaw`, `ValidNetworkTravel`): giro brusco ou deslocamento lateral são rejeitados e corrigidos (`CorrectPose`). Precedente de afrouxamento: regra de caos `BouncyCars`.
- Juice existente: `HarborRun.CameraKick(float)`, `menu.CameraShake` (0–1), `reduzirMovimentoMenu`, `CostaTvSettings.ReduzirClaroes`, `haptics.Colisao(...)`. Câmera lenta existe em `CostaDeathScreen` (só solo; online `timeScale` é sempre 1).

## Goals
1. Viaturas perseguem ativamente e se alinham ao lado do jogador.
2. PIT/abalroamento roda o carro do jogador por um instante.
3. SWAT com blindado nos níveis 5–6.
4. Juice cinematográfico com toggles de acessibilidade e versão reduzida no Android.
5. Multiplayer: IA policial online (host-autoritativo + snapshot para réplicas) e policial jogador podendo dar PIT em criminoso humano, validado pelo host.
6. Compilação de referência (`Assembly-CSharp.csproj`) sincronizada com `0 Erro(s)`.

## Non-goals
Spike strips, barreiras adaptativas, atiradores no helicóptero, viaturas com física real (opção B).

## Anti-goals
Queda de FPS no Android; desincronização host/cliente; PIT injusto (stun-lock, perda de controle > 0,8 s).

## Approaches
| | Descrição | Trade-off |
|---|---|---|
| A | Encostar scriptado, sem perseguição real | Barato, sensação fraca |
| B | Viaturas com Rigidbody e IA de direção | Fiel, caro, arriscado em Android/rede |
| **C (escolhida)** | Viaturas cinemáticas que perseguem + PIT scriptado usando dados reais do `CostaVehicle` | Sensação de física sem arriscar estabilidade |

## Decisões
- Estilo: arcade cinematográfico.
- Táticas: PIT/abalroamento + SWAT/blindado.
- Multiplayer: host decide todo PIT; clientes só aplicam e tocam efeitos. Policiais jogadores podem dar PIT em criminosos humanos com validação no host. **Atualização:** IA policial online (viaturas + SWAT no host com réplica por snapshot nos clientes) incluída no escopo desta fase.

## Valores iniciais (propostas, calibrar em Play Mode)
- Viaturas por nível 1–6: `0,1,2,4,5,6`; teto Android: 4.
- Velocidade de perseguição: `max(10,5, alvo × 1,05)` limitada por teto por nível `10,5 / 14 / 20 / 26 / 32 / 36` m/s.
- Janela de PIT: lateral ≤ 2,6 m; nariz da viatura entre −2,2 m e +0,6 m da traseira do alvo; ângulo ≤ 35°; alvo ≥ 8 m/s.
- PIT: perda de controle ≤ 0,8 s; cooldown 6 s por viatura e 4 s de imunidade do alvo; blindado ×1,6.
- SWAT: nível ≥ 5 e ≥ 20 s em Busca.
- Câmera lenta: 0,2 s a 0,35× só no primeiro PIT da perseguição, só solo, desligada com Reduzir movimento.

## Deixado ao implementador
Ajuste fino de curvas de easing, cores/intensidade das luzes, mixagem exata de áudio dentro dos limites acima.
