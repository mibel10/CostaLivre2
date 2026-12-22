# POLIMENTO AAA — 20 MELHORIAS (Costa Livre 2)

Plano estruturado em **4 lotes de 5 itens** (20 melhorias no total), equilibrado entre **Game Feel & Física**, **Visual, Clima & Cidade**, **Áudio, HUD & UX** e **IA, Campanha & Multiplayer**.

> **Alinhamento definido:**
> - Foco equilibrado no jogo inteiro.
> - Permitido ajustar física de veículos (recalibrando predição/`ChassiSmokeTests` se necessário), preservando saves e protocolo multiplayer.
> - Execução em **4 lotes** com validação em bancadas .NET/Python, commit + push por lote para `origin/main` e disparo de builds **Windows + Android** no GitHub Actions ao final.

---

## Lote 1 — Game Feel, Física Veicular & Combate (Itens 1 a 5)

### 1. Assistência de contra-esterço progressiva na derrapagem
- **Arquivos:** `Assets/HarborPrototype/CostaVehicle.Dinamica.cs`, `Tools/ChassiSmokeTests/ChassiSmokeTests.csproj`
- **Melhoria:** Aplicar assistência suave de contra-esterço quando o carro entra em sobre-esterço (`slip` lateral alto + ângulo de deriva), tornando curvas rápidas e drift no teclado/controle/toque mais controláveis sem tirar o peso do carro. Recalibrar a tolerância de predição se necessário e validar em `ChassiSmokeTests` e `VehicleSmokeTests`.

### 2. Freio de mão e transferência de massa mais nítidos
- **Arquivos:** `Assets/HarborPrototype/CostaVehicle.Dinamica.cs`, `Assets/HarborPrototype/CostaVehicle.Acabamentos.cs`
- **Melhoria:** Diferenciar melhor a perda de aderência traseira ao puxar o freio de mão (`Espaço`) em velocidade, combinada com mergulho/inclinação visual sutil da carroceria na frenagem e aceleração.

### 3. Transição de câmera ao entrar/sair de veículos e em marcha à ré
- **Arquivos:** `Assets/HarborPrototype/CostaCameraViaria.cs`, `Assets/HarborPrototype/CostaEntradasDaCamera.cs`
- **Melhoria:** Suavizar o alinhamento automático da câmera ao engatar ré e ao concluir a animação de embarque/desembarque (`CostaVehicleMotion`), evitando trancos de ângulo quando o jogador não está mexendo no mouse/analógico.

### 4. Resposta de corrida → parada → inversão a pé e parkour em obstáculos baixos
- **Arquivos:** `Assets/HarborPrototype/HarborRun.cs`, `Tools/LocomocaoSmokeTests/LocomocaoSmokeTests.csproj`
- **Melhoria:** Refinar a curva de desaceleração ao soltar corrida e melhorar a leitura de obstáculos baixos para transposição/salto sem travar em quinas de calçada.

### 5. Feedback de impacto em combate (cadência, recuo e troca de arma)
- **Arquivos:** `Assets/HarborPrototype/HarborRun.cs`, `Assets/HarborPrototype/CostaEffects.cs`
- **Melhoria:** Ajustar recuperação de recuo entre disparos, feedback tátil/sonoro na troca de arma (`1`/`2`/`3`) e consistência do tremor direcional em tiros e explosões próximas.

---

## Lote 2 — Visual, Clima, Carros & Cidade Viva (Itens 6 a 10)

### 6. Fumaça progressiva de pneu em derrapagem e arrancada
- **Arquivos:** `Assets/HarborPrototype/CostaEffects.cs`, `Assets/HarborPrototype/CostaTireTracks.cs`
- **Melhoria:** Emitir fumaça de pneu proporcional ao escorregamento (`Slip`) e velocidade, respeitando o orçamento de partículas no Android para não derrubar FPS.

### 7. Reflexos de lataria, vidro e poças sob chuva e noite
- **Arquivos:** `Assets/HarborPrototype/CostaVehicleChuva.cs`, `Assets/HarborPrototype/CostaVehicle.Cabine.cs`
- **Melhoria:** Melhorar o brilho molhado na lataria e a leitura do para-brisa na visão interna durante chuva forte e à noite, mantendo o custo leve em GPU móvel.

### 8. Contraste de iluminação urbana (crepúsculo, noite e faróis)
- **Arquivos:** `Assets/HarborPrototype/HarborDaylight.cs`, `Assets/HarborPrototype/HarborStreetLights.cs`
- **Melhoria:** Ajustar a curva de transição do pôr do sol para a noite para evitar momentos "cinza lavado" e destacar postes, vitrines e faróis sem estourar o bloom.

### 9. Variação visual e presença de trânsito/pedestres na orla
- **Arquivos:** `Assets/HarborPrototype/CostaTraffic.cs`, `Assets/HarborPrototype/CostaWildlife.cs`
- **Melhoria:** Evitar combos repetidos de carros iguais em sequência no trânsito e melhorar a naturalidade de reação dos pedestres próximos a freadas bruscas e sirenes.

### 10. Acabamento visual da oficina e prévia 3D de veículos
- **Arquivos:** `Assets/HarborPrototype/HarborRunWorkshop.cs`, `Assets/HarborPrototype/CostaDealership.cs`
- **Melhoria:** Melhorar o enquadramento de câmera na oficina/concessionária ao trocar pintura, rodas, neon e envelopamento, garantindo leitura clara das mudanças.

---

## Lote 3 — Áudio, HUD, GPS & Experiência nos Primeiros 10 Minutos (Itens 11 a 15)

### 11. Mixagem dinâmica de rádio, motor, chuva e diálogos
- **Arquivos:** `Assets/HarborPrototype/CostaEffects.cs`, `Assets/HarborPrototype/CostaVozFrete.cs`
- **Melhoria:** Suavizar o ducking (abaixamento) de rádio, motor e chuva quando há fala da campanha/tutorial ou alerta crítico, com retorno gradual ao volume normal.

### 12. Leitura do GPS, minimapa e próxima curva em alta velocidade
- **Arquivos:** `Assets/HarborPrototype/CostaRadar.cs`, `Assets/HarborPrototype/HarborHud.cs`
- **Melhoria:** Ajustar o zoom dinâmico do radar conforme a velocidade do veículo e deixar o ícone da próxima conversão mais legível em cruzamentos rápidos.

### 13. Clareza de avisos, objetivos e faixas de HUD (sem poluição)
- **Arquivos:** `Assets/HarborPrototype/CostaFaixasHud.cs`, `Assets/HarborPrototype/CostaHudTexto.cs`
- **Melhoria:** Garantir priorização limpa entre objetivo principal, alerta de perseguição/incêndio e dicas contextuais, evitando sobreposição ou truncamento em telas 16:9 e 20:9 (Android).

### 14. Polimento dos controles de toque no Android (pedais, volante e câmera)
- **Arquivos:** `Assets/HarborPrototype/CostaTouch.cs`, `Assets/HarborPrototype/CostaHudLayout.cs`
- **Melhoria:** Refinar zona morta e curva de resposta do volante/analógico de direção no toque, além de evitar toques residuais ao abrir pausa, mapa ou garagem.

### 15. Onboarding dos primeiros 10 minutos (Última Balsa e pós-tutorial)
- **Arquivos:** `Assets/HarborPrototype/HarborRunTutorialDaBalsa.cs`, `Assets/HarborPrototype/HarborMenuInicio.cs`
- **Melhoria:** Tornar as dicas iniciais mais diretas e contextuais ao método de entrada ativo (teclado, controle ou toque), com transição fluida para a primeira missão na orla.

---

## Lote 4 — IA Policial, Campanha, Multiplayer & Estabilidade (Itens 16 a 20)

### 16. Escalonamento, fuga e busca policial mais justos e cinematográficos
- **Arquivos:** `Assets/HarborPrototype/CostaPoliceSystemRitmo.cs`, `Assets/HarborPrototype/CostaPoliceSystemPerseguicao.cs`
- **Melhoria:** Calibrar tempo de perda de linha de visão, transição entre *Contato* e *Busca* e espaçamento de viaturas para evitar spawn injusto na frente do jogador durante a fuga.

### 17. Cobertura, flanqueamento e reação dos guardas na campanha
- **Arquivos:** `Assets/HarborPrototype/CostaCampaignRunner.cs`
- **Melhoria:** Melhorar o tempo de reação de busca de abrigo e flanqueamento dos guardas em tiroteios, mantendo comportamento previsível em sessões solo e cooperativas.

### 18. Polimento de HUD e feedback de espera/prontidão em Golpes Cooperativos
- **Arquivos:** `Assets/HarborPrototype/CostaSession.cs`, `Assets/HarborPrototype/HarborRunHeists.cs`
- **Melhoria:** Deixar mais claro no HUD quem falta confirmar prontidão/saída e qual papel cada jogador ocupa durante a preparação e fuga dos golpes.

### 19. Estabilidade de reconexão e feedback de ping/qualidade de sala
- **Arquivos:** `Assets/HarborPrototype/CostaSession.cs`, `Server/relay/relay.mjs`
- **Melhoria:** Melhorar mensagens de estado durante oscilação de Wi-Fi/rede móvel e garantir limpeza imediata de estado temporário ao retornar para a mesma sala ou ao menu.

### 20. Auditoria final de regressão e atualização de continuidade
- **Arquivos:** `PROGRESS.md`, `PENDENCIAS.md`, `ROADMAP.md`
- **Melhoria:** Rodar bateria completa de bancadas .NET e validadores Python após os 4 lotes, registrar resultados exatos, commitar/pushar e disparar novas builds **Windows + Android** no GitHub Actions.

---

## Plano de Verificação

### Testes Automatizados (por lote e ao final)
- **Lote 1:** `dotnet run -c Release` em `ChassiSmokeTests`, `VehicleSmokeTests`, `LocomocaoSmokeTests`, `CombatSmokeTests`, `AvariaSmokeTests`, `CameraSmokeTests`.
- **Lote 2:** `OpticaSmokeTests`, `PerfisVisuaisSmokeTests`, `OficinaVisualSmokeTests`, `TrafegoSmokeTests`, `PerformanceSmokeTests`.
- **Lote 3:** `HudSmokeTests`, `RadarSmokeTests`, `AudioVeiculosSmokeTests`, `TutorialDaBalsaSmokeTests`, `validar_vozes.py`.
- **Lote 4:** `PursuitSmokeTests`, `CampaignSmokeTests`, `CoopHeistSmokeTests`, `NetworkSmokeTests`, `RelayLocal`, `node --check Server/relay/relay.mjs`.
- **Global:** `python "Tools/QA/Pacotes/validar_meta_unity.py" "Assets"` e `python "Tools/QA/Dia22Esportes/verificar.py"`.

### Verificação Manual (pós-builds no CI)
- Baixar os artefatos **Windows** e **Android** gerados no GitHub Actions e validar em hardware real (direção/contra-esterço, chuva/noite, mixagem de áudio, toque Android, perseguição policial e multiplayer entre 2 aparelhos).
