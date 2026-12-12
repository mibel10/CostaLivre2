# Perseguição Policial (PIT + SWAT + Juice) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fazer as viaturas perseguirem e aplicarem PIT no carro do jogador, trazer SWAT com blindado nos níveis 5–6, dar sensação arcade cinematográfica e permitir que policiais jogadores deem PIT em criminosos humanos com validação do host.

**Architecture:** As regras ficam em código C# puro (`CostaPerseguicao.cs`, só `System`), testadas por `Tools/PursuitSmokeTests` como os outros `*SmokeTests`. O lado Unity consome essas regras: `CostaVehicle` ganha um estado de PIT temporário dentro de `Drive`; `CostaPoliceSystem` vira `partial` e ganha um arquivo de perseguição; o multiplayer ganha um parcial `CostaSessionPit.cs` no padrão de `CostaSessionBanda.cs`. Tudo segue cinemático (opção C do design).

**Tech Stack:** Unity `6000.3.29f1`, C# (Assembly-CSharp), .NET 8 para smoke tests, rede JSON `Frame` do `CostaSession`.

**Spec:** `docs/superpowers/specs/2026-12-12-perseguicao-pit-swat-design.md`

## Global Constraints
- Namespace `CostaLivre`; código novo em `Assets/HarborPrototype/`. Nomes em português, como os arquivos recentes (`CostaProcurado.cs`).
- Arquivos de regras puras: apenas `using System;` (nada de `UnityEngine`), para linkar nos smoke tests.
- Host autoritativo: o cliente nunca decide PIT nem dano; o cliente só pede, e o host valida e transmite.
- IA policial online: o host simula viaturas/SWAT e envia snapshots (`CostaPoliceFrame`) aos clientes; clientes interpolam a réplica.
- Câmera lenta: só solo (online `Time.timeScale` fica 1).
- Perda de controle por PIT ≤ `0.8` s; imunidade do alvo `4` s; cooldown por viatura `6` s.
- Viaturas por nível 1–6: `0,1,2,4,5,6`; no máximo `4` em `Application.isMobilePlatform`.
- Respeitar `menu.CameraShake` (0 desliga o tremor), `reduzirMovimentoMenu` (desliga câmera lenta) e `CostaTvSettings.ReduzirClaroes` (sem piscar luzes na tela).
- Pisca de luz na tela ≤ `2` Hz e alfa ≤ `0.08`.
- Um commit por tarefa, só com os caminhos dela. **Sem push.** Não tocar em `.utmp/` nem `CostaLivre2-main.slnx`.

## Review Focus
1. **Jogador sai do carro durante o PIT:** o estado de PIT precisa zerar e o personagem não pode sair girando. O teste fica na Tarefa 2 (`Reset` zera `EmPit`) e na checklist da Tarefa 3.
2. **Pausa ou menu durante a câmera lenta:** a pausa não pode ser sobrescrita com `timeScale = 1`, nem a câmera lenta pode ficar presa. O teste `CamaraLentaPermitida` fica na Tarefa 1 e a restauração condicional na Tarefa 5.
3. **Host recebe trajetória girando do cliente que levou PIT:** sem folga, o host chama `CorrectPose` e o carro "teleporta". O teste `FolgaDeGiroRede` fica na Tarefa 1 e a janela no host na Tarefa 6.
4. **PIT em sequência por várias viaturas (stun-lock):** a imunidade do alvo vale para todas as viaturas, e não só por viatura. Teste `CooldownAlvoCompartilhado` na Tarefa 1.
5. **Nível cai para menos de 5 com a SWAT a caminho:** o relógio da SWAT zera e o blindado recua. Teste `SwatZeraAbaixoDe5` na Tarefa 1.

---

### Task 0: Branch e baseline de compilação

**Files:** nenhum código.

- [ ] **Step 1:** `cd "d:\Costa2Antigravity\CostaLivre2"; git switch -c feature/perseguicao-pit-swat`
- [ ] **Step 2:** Abrir o projeto na Unity `6000.3.29f1` e usar *Assets → Open C# Project* para regenerar `Assembly-CSharp.csproj`. O csproj atual está desatualizado depois do pull: hoje dá 183 erros, como `PerfilProcurado` não encontrado.
- [ ] **Step 3:** `dotnet build "Assembly-CSharp.csproj" -nologo -v q`. Esperado: `0 Erro(s)`. Se não der 0, parar e reportar, porque não existe baseline.
- [ ] **Step 4:** `dotnet run --project "Tools/RollSmokeTests"`. Esperado: termina sem exceção (confirma o toolchain dos smoke tests).

---

### Task 1: Regras puras de perseguição + smoke tests

**Files:**
- Create: `Assets/HarborPrototype/CostaPerseguicao.cs`
- Create: `Tools/PursuitSmokeTests/PursuitSmokeTests.csproj` (copiar `RollSmokeTests.csproj`, linkando `../../Assets/HarborPrototype/CostaPerseguicao.cs`)
- Create: `Tools/PursuitSmokeTests/Program.cs`

**Interfaces — Produces:**
```csharp
internal readonly struct PitImpulso { internal readonly float Lateral, Giro, Duracao, Dano; /* ctor(l,g,d,dano) */ }
internal static class CostaPerseguicaoRegras
{
    internal const float PitDuracaoMax = .8f, CooldownViatura = 6f, ImunidadeAlvo = 4f,
        MultiplicadorBlindado = 1.6f, SwatSegundos = 20f, CamaraLentaEscala = .35f, CamaraLentaDuracao = .2f;
    internal const int MaxViaturas = 6, ViaturasMobileMax = 4;
    internal static int Viaturas(int nivel, bool mobile);
    internal static float VelocidadePerseguicao(int nivel, float velocidadeAlvo);
    internal static bool JanelaDePit(float lateral, float avanco, float anguloGraus, float velocidadeAlvo);
    internal static PitImpulso CalcularPit(float velocidadeAlvo, float velocidadeAgressor, int lado, bool blindado);
    internal static float IntensidadePit(float restante, float duracao);
    internal static bool CamaraLentaPermitida(bool online, bool reduzirMovimento, bool primeiroPit, bool pausado);
    internal static bool PitDeJogadorValido(float distancia, float anguloGraus, float velocidadeAgressor,
        float velocidadeAlvo, bool agressorPolicial, int nivelAlvo);
    internal static float FolgaDeGiroRede(float restantePit, float giroGrausPorSegundo, float elapsed);
}
internal sealed class CostaCooldownPit
{
    internal bool Pode(int agressor, int alvo, float agora);
    internal void Registrar(int agressor, int alvo, float agora);
    internal void Limpar();
}
internal sealed class CostaSwatRelogio
{
    internal bool Chegou { get; }
    internal bool Atualizar(int nivel, bool perseguicaoAtiva, float dt); // true só no frame em que chega
    internal void Reset();
}
```

Regras que os testes não determinam sozinhos:
- `VelocidadePerseguicao`: `min(max(10.5, alvo*1.05), teto[nivel])` com teto `10.5,14,20,26,32,36`. `nivel ≤ 0` resulta em `0`.
- `JanelaDePit`: `|lateral| ≤ 2.6 && avanco ∈ [-2.2, 0.6] && |angulo| ≤ 35 && velocidadeAlvo ≥ 8`.
- `CalcularPit` (com `l = lado` = ±1 e `b = blindado`):
  - `Lateral = l·clamp(3 + .25·|vAgr−vAlvo| + .12·vAlvo, 3, 9)·(b?1.6:1)`
  - `Giro = l·clamp(140 + 6·vAlvo, 140, 320)·(b?1.25:1)`
  - `Duracao = clamp(.45 + .012·vAlvo, .45, .8)`
  - `Dano = clamp(.6·vAlvo, 4, 22)·(b?1.6:1)`
- `IntensidadePit`: ease-out `k = (restante/duracao)²`, limitado a [0,1]. Vale `0` se `duracao ≤ 0`.
- `PitDeJogadorValido`: `agressorPolicial && nivelAlvo ≥ 1 && distancia ≤ 4 && |angulo| ≤ 50 && velocidadeAgressor ≥ 6 && velocidadeAlvo ≥ 6`.
- `FolgaDeGiroRede`: `restantePit > 0 ? |giro|·elapsed + 8 : 0` (graus extras aceitos pelo host).
- `CostaCooldownPit.Pode`: falso se a viatura agiu há menos de 6 s **ou** se o alvo levou PIT de qualquer agressor há menos de 4 s.
- `CostaSwatRelogio`: acumula `dt` só com `nivel ≥ 5 && perseguicaoAtiva`. Zera se `nivel < 5`. Retorna `true` uma única vez ao cruzar 20 s.

- [ ] **Step 1: Escrever `Program.cs`** com o mesmo `Check(bool, string)` de `RollSmokeTests`:
```csharp
Check(R.Viaturas(0,false)==0 && R.Viaturas(1,false)==0 && R.Viaturas(2,false)==1 && R.Viaturas(4,false)==4 && R.Viaturas(6,false)==6, "viaturas por nivel");
Check(R.Viaturas(6,true)==4 && R.Viaturas(9,false)==6, "teto mobile e clamp");
Check(R.VelocidadePerseguicao(0,30f)==0f, "sem nivel parado");
Check(R.VelocidadePerseguicao(3,5f)==10.5f && Math.Abs(R.VelocidadePerseguicao(3,15f)-15.75f)<1e-4f && R.VelocidadePerseguicao(3,40f)==20f, "velocidade com teto");
Check(R.JanelaDePit(2f,-1f,20f,12f) && !R.JanelaDePit(3f,-1f,20f,12f) && !R.JanelaDePit(2f,1f,20f,12f) && !R.JanelaDePit(2f,-1f,40f,12f) && !R.JanelaDePit(2f,-1f,20f,7f), "janela de pit");
var p = R.CalcularPit(20f,24f,1,false);
Check(Math.Abs(p.Lateral-6.4f)<1e-4f && Math.Abs(p.Giro-260f)<1e-4f && Math.Abs(p.Duracao-.69f)<1e-4f && Math.Abs(p.Dano-12f)<1e-4f, "pit base");
var b = R.CalcularPit(20f,24f,-1,true);
Check(Math.Abs(b.Lateral+10.24f)<1e-3f && Math.Abs(b.Giro+325f)<1e-3f && Math.Abs(b.Dano-19.2f)<1e-3f, "pit blindado e lado");
Check(R.CalcularPit(60f,60f,1,false).Duracao<=R.PitDuracaoMax, "perda de controle limitada");
Check(R.IntensidadePit(.8f,.8f)==1f && R.IntensidadePit(0f,.8f)==0f && Math.Abs(R.IntensidadePit(.4f,.8f)-.25f)<1e-5f && R.IntensidadePit(1f,0f)==0f, "intensidade");
Check(R.CamaraLentaPermitida(false,false,true,false) && !R.CamaraLentaPermitida(true,false,true,false) && !R.CamaraLentaPermitida(false,true,true,false) && !R.CamaraLentaPermitida(false,false,false,false) && !R.CamaraLentaPermitida(false,false,true,true), "camera lenta");
Check(R.PitDeJogadorValido(3f,30f,15f,12f,true,2) && !R.PitDeJogadorValido(3f,30f,15f,12f,false,2) && !R.PitDeJogadorValido(3f,30f,15f,12f,true,0) && !R.PitDeJogadorValido(5f,30f,15f,12f,true,2), "pit de jogador");
Check(R.FolgaDeGiroRede(0f,260f,.1f)==0f && Math.Abs(R.FolgaDeGiroRede(.3f,-260f,.1f)-34f)<1e-4f, "folga de rede");
var cd = new CostaCooldownPit(); cd.Registrar(1,7,10f);
Check(!cd.Pode(1,8,15f) && cd.Pode(1,8,16f), "cooldown viatura");
Check(!cd.Pode(2,7,13.9f) && cd.Pode(2,7,14f), "CooldownAlvoCompartilhado");
var sw = new CostaSwatRelogio(); bool chegou=false; for(int i=0;i<210;i++) chegou |= sw.Atualizar(5,true,.1f);
Check(chegou && sw.Chegou && !sw.Atualizar(5,true,.1f), "swat chega uma vez");
sw.Atualizar(4,true,.1f); Check(!sw.Chegou, "SwatZeraAbaixoDe5");
var sw2 = new CostaSwatRelogio(); for(int i=0;i<300;i++) sw2.Atualizar(6,false,.1f); Check(!sw2.Chegou, "swat so conta em perseguicao");
Console.WriteLine($"{checks} checks OK");
```
(`using R = CostaLivre.CostaPerseguicaoRegras;` no topo.)
- [ ] **Step 2:** `dotnet run --project "Tools/PursuitSmokeTests"`. Esperado: FALHA de compilação (tipos inexistentes).
- [ ] **Step 3:** Implementar `CostaPerseguicao.cs` conforme as Interfaces e as regras acima.
- [ ] **Step 4:** `dotnet run --project "Tools/PursuitSmokeTests"`. Esperado: `17 checks OK`.
- [ ] **Step 5:** `git add -- "Assets/HarborPrototype/CostaPerseguicao.cs" "Tools/PursuitSmokeTests"; git commit -m "Adiciona regras puras de perseguicao, PIT e SWAT" -- "Assets/HarborPrototype/CostaPerseguicao.cs" "Tools/PursuitSmokeTests"`. O `.meta` é gerado pela Unity: incluir `CostaPerseguicao.cs.meta` no commit da Tarefa 2, depois que a Unity importar.

---

### Task 2: Estado de PIT no `CostaVehicle`

**Files:**
- Modify: `Assets/HarborPrototype/CostaVehicle.cs` (campos perto de `speed`/`steeringInput` ~L91; `Drive` ~L961; `Reset` ~L829)

**Interfaces:**
- Consumes: `CostaPerseguicaoRegras.IntensidadePit`, `PitImpulso`.
- Produces:
```csharp
internal bool EmPit { get; }               // pitRestante > 0
internal float PitIntensidade { get; }     // IntensidadePit(pitRestante, pitDuracao)
internal void ReceberPit(Vector3 direcaoLateralMundo, PitImpulso impulso); // ignora se Wrecked
```

- [ ] **Step 1: Implementar `ReceberPit`.** Guarda a direção normalizada no plano XZ, `impulso` e `pitRestante = impulso.Duracao`, e chama `RegisterDamage(false, impulso.Dano)` (lateral não é frente).
- [ ] **Step 2: Consumir no `Drive`**, logo depois de calcular `effectiveGrip`, enquanto `pitRestante > 0`:
  - `k = PitIntensidade`
  - `effectiveGrip *= Mathf.Lerp(1f, .35f, k)`
  - entrada de direção `request *= 1f - .8f * k`
  - somar `impulso.Giro * k * dt` ao yaw aplicado no fim do passo
  - deslocar lateralmente por `SimulatedTravel(Root.position, Root.rotation, dir, |Lateral|·k·dt)`
  - `pitRestante -= dt`

  Não mexer em `ApplyNetwork`: carros remotos recebem a pose pronta.
- [ ] **Step 3: `Reset()`** zera `pitRestante`.
- [ ] **Step 4:** `dotnet build "Assembly-CSharp.csproj" -nologo -v q`. Esperado: `0 Erro(s)`.
- [ ] **Step 5: Teste manual de bancada.** Criar temporariamente em Play Mode (console de depuração ou tecla de teste local, não commitada) uma chamada `car.ReceberPit(car.Root.right, CostaPerseguicaoRegras.CalcularPit(car.Speed, car.Speed+4, 1, false))` a ~70 km/h. Esperado: o carro gira ~90–150°, o controle volta em ≤ 0,8 s e o carro não atravessa paredes. Sair do carro no meio do giro: o personagem sai normal e, ao reentrar, `EmPit == false`.
- [ ] **Step 6:** Commit de `CostaVehicle.cs` + `CostaPerseguicao.cs.meta` (mensagem: `Adiciona estado de PIT ao veiculo`).

---

### Task 3: Viaturas que perseguem e aplicam PIT (solo)

**Files:**
- Modify: `Assets/HarborPrototype/CostaPoliceSystem.cs`: `internal sealed class` → `internal sealed partial class`; `patrolCars = new PatrolCar[2]` → `new PatrolCar[CostaPerseguicaoRegras.MaxViaturas + 1]` (o último índice é o blindado da Tarefa 4); `BuildPatrolCars` constrói todos; `UpdatePatrolCars` delega o movimento das viaturas em perseguição ao novo arquivo; `ResetAll` chama `ResetPerseguicao()`.
- Create: `Assets/HarborPrototype/CostaPoliceSystemPerseguicao.cs`

**Interfaces:**
- Consumes: `CostaPerseguicaoRegras.*`, `CostaCooldownPit`, `CostaVehicle.ReceberPit/EmPit/Speed/Root`.
- Produces:
```csharp
internal enum EstadoViatura { Apoio, Perseguir, Recuperar }
internal readonly struct PitEvento { internal readonly Vector3 Ponto; internal readonly float Intensidade; internal readonly bool Blindado, Primeiro; }
// em CostaPoliceSystem (partial):
internal bool TryConsumirPit(out PitEvento evento);   // HarborRun lê uma vez por frame
private void ResetPerseguicao();
private void AtualizarPerseguicao(PatrolCar carro, int indice, CostaVehicle alvo, int nivel, float dt, bool tick, float agora);
```
Novos campos em `PatrolCar`: `EstadoViatura Estado; int Lado; float RecuperarAte; bool Blindado;`.

Comportamento:
- Viaturas ativas = `Viaturas(nivel, Application.isMobilePlatform)`.
- Com o jogador **no carro** e em fase `Contato`/`Busca`, a viatura passa a `Perseguir`. O destino é `alvo.pos − alvo.fwd·1.5 + alvo.right·Lado·2.0`, com `Lado = índice par ? +1 : −1`. A velocidade alvo é `VelocidadePerseguicao(nivel, alvo.Speed)`.
- Com o jogador a pé, ou em `Aviso`/`Refugio`, o comportamento atual (`Apoio`) continua intocado.
- A cada `tick`, se `JanelaDePit(lateral, avanco, angulo, alvo.Speed)` e `cooldown.Pode(indice, 0, agora)` (alvo solo = id 0): chamar `alvo.ReceberPit(alvo.Root.right * -Lado, CalcularPit(alvo.Speed, carro.Speed, -Lado, carro.Blindado))`, registrar o cooldown, enfileirar um `PitEvento` (Primeiro = primeiro PIT desde `ResetPerseguicao`/nível 0) e mudar para `Recuperar` por 1,2 s (velocidade alvo × .5).
- Manter o `BoxCast` existente contra obstáculos. O `BoxCast` **ignora o collider do carro do jogador** quando em `Perseguir`, para a viatura poder encostar (usar `alvo.OwnsCollider`).

- [ ] **Step 1:** Fazer as alterações acima.
- [ ] **Step 2:** `dotnet build "Assembly-CSharp.csproj" -nologo -v q`. Esperado: `0 Erro(s)`.
- [ ] **Step 3:** `dotnet run --project "Tools/PursuitSmokeTests"`. Esperado: `17 checks OK`.
- [ ] **Step 4: Play Mode solo** em `Assets/Scenes/HarborRun.unity`. Ganhar nível 3 e fugir de carro. Esperado: até 2 viaturas perseguem, uma delas se alinha atrás de lado e aplica PIT. Nenhuma viatura repete PIT antes de 6 s, e você não leva outro PIT antes de 4 s. Descer do carro faz as viaturas voltarem ao comportamento de apoio. A fuga por Refúgio continua baixando o nível.
- [ ] **Step 5:** Commit (`Viaturas perseguem e aplicam PIT no solo`).

---

### Task 4: SWAT com blindado (níveis 5–6, solo)

**Files:**
- Create: `Assets/HarborPrototype/CostaPoliceSystemSwat.cs`
- Modify: `Assets/HarborPrototype/CostaPoliceSystem.cs`: `BuildPatrolCars` marca o último índice como `Blindado = true`, com visual próprio (caixa mais alta e larga, cor escura `new Color(.16f,.18f,.22f)`); `Update` chama `AtualizarSwat`.

**Interfaces:**
- Consumes: `CostaSwatRelogio`, `PatrolCar.Blindado`, `Officer.Elite`, `BuscarEntrada(...)` existente.
- Produces: `private void AtualizarSwat(int nivel, FaseProcura fase, Vector3 jogador, Camera camera, float dt);` e `internal bool SwatAtiva { get; }`.

Comportamento:
- `relogio.Atualizar(nivel, fase is Contato or Busca, dt)`.
- Quando chega, o blindado surge fora da vista (`BuscarEntrada`/`ForaDaVista` existentes) e entra em `Perseguir` com a regra da Tarefa 3. Seu PIT já sai ×1,6 via `CalcularPit(..., blindado: true)`.
- Com o jogador **a pé**, o blindado para a ~12 m e os 4 `Officer` elite saem dele, usando o mesmo acionamento atual das elites.
- Se o nível cair para menos de 5 ou chegar a 0, o blindado e as elites recuam e somem fora da vista.

- [ ] **Step 1:** Implementar.
- [ ] **Step 2:** `dotnet build "Assembly-CSharp.csproj" -nologo -v q`. Esperado: `0 Erro(s)`.
- [ ] **Step 3: Play Mode solo.** Chegar ao nível 5 e manter perseguição por 20 s. Esperado: o blindado chega uma única vez e o PIT dele gira mais forte. A pé, as elites desembarcam. Ao baixar para o nível 4, a SWAT vai embora.
- [ ] **Step 4:** Commit (`Adiciona SWAT com blindado nos niveis 5 e 6`).

---

### Task 5: Juice da perseguição

**REQUIRED SUB-SKILL:** rodar `juice-scan` focado na perseguição antes de codar e usar `juice-apply` para implementar. Cada efeito fica atrás de constantes e toggles.

**Files:**
- Create: `Assets/HarborPrototype/CostaJuicePerseguicao.cs`
- Modify: `Assets/HarborPrototype/HarborRun.cs` (perto da chamada `policeSystem.Update(...)`: consumir `TryConsumirPit` e chamar o juice)
- Modify: `Assets/HarborPrototype/CostaPoliceSystem.cs` (sirene espacial por viatura ativa)

**Interfaces:**
- Consumes: `PitEvento`, `CameraKick(float)`, `haptics.Colisao(...)`, `menu.CameraShake`, `reduzirMovimentoMenu` (expor `internal bool ReduzirMovimento` no `HarborMenu` se ainda não houver), `CostaTvSettings.ReduzirClaroes`, `CostaPerseguicaoRegras.CamaraLentaPermitida`, `CostaSpatialAudio.LoopVoice` + `UsarCurvaDaSirene()`.
- Produces: `internal sealed class CostaJuicePerseguicao { internal void AoPit(PitEvento e, bool online, bool pausado); internal void Atualizar(int nivel, bool perseguindo); internal void Reset(); }`

Efeitos:
- **Tremor:** `CameraKick(Mathf.Lerp(.35f, .75f, e.Intensidade))`. O `CameraKick` já respeita `menu.CameraShake`.
- **Vibração:** `haptics.Colisao` com a intensidade do PIT.
- **Câmera lenta:** se `CamaraLentaPermitida(online, reduzirMovimento, e.Primeiro, pausado)`, `Time.timeScale = .35f` por `.2f` s em `unscaledTime`. Ao fim, **só restaura para 1 se `Time.timeScale` ainda for `.35f`**, para não sobrescrever a pausa.
- **Sirenes:** um loop espacial por viatura ativa, com no máximo 3 vozes audíveis (as mais próximas). Reaproveitar o clipe "Siren" que o `CostaUrbanAudio` já carrega.
- **Luz na tela:** overlay vermelho/azul alternando a 2 Hz, com alfa `.02·nivel` limitado a `.08`, só com viatura a menos de 25 m. Com `ReduzirClaroes`, vira uma tinta fixa de alfa `.03`, sem piscar.
- **Stinger:** um one-shot quando `wantedLevel` sobe, com um clipe de `Resources/Harbor/Sfx2026` (escolha do implementador).
- **Android:** `Application.isMobilePlatform` desliga o overlay e limita as sirenes a 2 vozes.

- [ ] **Step 1:** Rodar `juice-scan` (escopo: perseguição, PIT, SWAT) e guardar o relatório em `docs/superpowers/plans/2026-12-12-juice-perseguicao-scan.md`.
- [ ] **Step 2:** Implementar via `juice-apply`, conforme a lista acima.
- [ ] **Step 3:** `dotnet build "Assembly-CSharp.csproj" -nologo -v q`. Esperado: `0 Erro(s)`.
- [ ] **Step 4: Play Mode.**
  - O primeiro PIT tem câmera lenta curta e os seguintes não.
  - Com tremor em 0%, a câmera não treme.
  - Com "Reduzir animações", não há câmera lenta.
  - Com "Reduzir clarões", nada pisca.
  - Pausar durante a câmera lenta e despausar deixa o jogo em velocidade normal.
- [ ] **Step 5:** Commit (`Adiciona juice da perseguicao policial`).

---

### Task 6: PIT de policial jogador no multiplayer

**Files:**
- Create: `Assets/HarborPrototype/CostaSessionPit.cs` (`internal sealed partial class CostaSession`, padrão `CostaSessionBanda.cs`)
- Modify: `Assets/HarborPrototype/CostaSession.cs`:
  - no despacho de mensagens do host, chamar `ComandoDePit(peer, msg, now)` como os outros `Comando*`
  - na validação de pose de veículo (~L2563), somar `FolgaDeGiroRede(peer.PitRestante, peer.PitGiro, elapsed)` ao limite de `ValidTravelYaw`
  - enquanto `peer.PitRestante > 0`, pular a checagem de alinhamento de `ValidNetworkTravel`, mantendo a checagem de colisão (`CheckBox`)
  - novos campos em `Peer`: `float PitRestante, PitGiro`
- Modify: `Assets/HarborPrototype/HarborRun.cs`: o policial jogador dirigindo envia o pedido. O cliente que recebe `pit` chama `car.ReceberPit` e o juice.

**Interfaces:**
- Consumes: `PitDeJogadorValido`, `CalcularPit`, `CostaCooldownPit`, `FolgaDeGiroRede`, `CostaVehicle.ReceberPit`, `CostaJuicePerseguicao.AoPit`.
- Produces:
```csharp
internal void PedirPit(int alvoId);                         // cliente → host: Frame{type="pit_pedido", id=alvoId}
private bool ComandoDePit(Peer peer, Frame msg, float agora); // host
internal bool TryConsumirPitRecebido(out Vector3 direcao, out PitImpulso impulso, out Vector3 ponto); // cliente alvo
// host → alvo: Frame{type="pit", direction=lateral, amount=(int)(Giro*10), index=(int)(Duracao*1000), id=agressorId, point=ponto}
// host → peers a < 62 m (inclui o agressor): Frame{type="pit_fx", point=ponto, amount=intensidade*100}
```

Comportamento:
- O cliente policial dirigindo envia `pit_pedido` quando o carro dele toca o carro de um criminoso procurado (`DriveObstacle` pertence a `cars[avatar.vehicle]` de um avatar com `wantedLevel ≥ 1`). Limite local: 1 pedido por 0,5 s.
- O host valida com o estado autoritativo dele:
  - papel `police` do agressor
  - `wantedLevel` do alvo
  - distância e ângulo entre `hostCars`
  - velocidades
  - `PitDeJogadorValido` e `cooldown.Pode(agressorId, alvoId, agora)`

  Se aprovar, calcula `CalcularPit`, grava `alvo.PitRestante/PitGiro`, envia `pit` ao alvo e `pit_fx` aos próximos.
- O alvo aplica `ReceberPit` localmente, e o host passa a aceitar o giro extra durante a janela.
- Câmera lenta nunca acontece online (a regra já bloqueia).

- [ ] **Step 1:** Implementar.
- [ ] **Step 2:** `dotnet build "Assembly-CSharp.csproj" -nologo -v q`. Esperado: `0 Erro(s)`.
- [ ] **Step 3:** `dotnet run --project "Tools/PursuitSmokeTests"`. Esperado: `17 checks OK`. Rodar também `dotnet run --project "Tools/NetworkSmokeTests"`, que deve terminar sem exceção.
- [ ] **Step 4: Sessão host + cliente** (duas instâncias, LAN).
  - Policial bate de lado no criminoso procurado: o criminoso gira **sem teleporte ou correção de pose** e os dois veem faíscas e tremor.
  - Policial bate num criminoso com nível 0: nada acontece.
  - Criminoso tenta mandar `pit_pedido`: o host ignora.
  - Dois PITs em menos de 4 s no mesmo alvo: o segundo é recusado.
  - Testar com o host como policial e com o cliente como policial.
- [ ] **Step 5:** Commit (`Permite PIT de policial jogador validado pelo host`).

---

### Task 7: Verificação final

- [ ] **Step 1:** `dotnet run --project "Tools/PursuitSmokeTests"` → `17 checks OK`. Rodar `RollSmokeTests`, `CombatSmokeTests`, `NetworkSmokeTests` e `SaveSmokeTests`: todos sem exceção.
- [ ] **Step 2:** `dotnet build "Assembly-CSharp.csproj" -nologo -v q` → `0 Erro(s)`.
- [ ] **Step 3:** Build Android (`build_android.bat`) e medir frame time com Profiler numa perseguição de nível 4 com e sem o juice. Registrar os números em `OVERNIGHT.md`, sem prometer FPS.
- [ ] **Step 4:** Atualizar `README.md` (seção de polícia: PIT e SWAT) e commitar.
- [ ] **Step 5:** Pedir revisão final da branch (`requesting-code-review`). **Sem push** até o usuário pedir.
