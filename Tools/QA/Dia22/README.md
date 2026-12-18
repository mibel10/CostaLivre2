# Dia 22 · esportes e lazer no Modo Livre

Esta revisão é candidata a teste, sobre a branch `world-overhaul`. O modo de rede não recebeu novos pedidos ou valores; a branch continua no protocolo 56 do mapa. Novas atividades foram implementadas primeiro no modo livre solo. Não é uma build nem uma validação jogada no Unity.

| Atividade | Como testar no jogo após gerar um Player | Escopo e limite |
|---|---|---|
| Paraquedismo | Marque Salto de paraquedas perto do cais. Interaja com o totem, abra com o botão de pular e dirija o pouso. Cancele com Interagir. | Partida voluntária, queda e paraquedas modelados no jogo, retorno escolhido com busca de chão livre. Sem prêmio ou online. |
| Jet ski | Chegue pelo ponto Jet ski da Marina, embarque, passe os 4 marcadores em ordem, atraque e desembarque. Repita e verifique o prazo. | Jet e lancha separados. Marcadores de percurso, não boias físicas. Circuito solo sem premiação. |
| Pesca | Use Pesca no Cais. Teste fisgada, erro, cancelar, voltar à exploração e reentrar. | Reutiliza o minijogo e a recompensa anteriores; não é um sistema novo. |
| Boliche | Vá ao Boliche da Costa. Defina mira e força, derrube pinos, conclua cinco rodadas e repita. Cancele no meio da bola, com B/Esc ou o botão de sair. | Bola e pinos 3D na pista; animação sincronizada ao resultado determinístico, sem simulação de colisões. Jogável com mouse, toque, teclado ou controle por código. Sem apostas; pontuação simples de pinos, não regra oficial. |
| Futebol | Interaja na Praia das Velas. Jogue a partida, saia e verifique a volta à posição de entrada. | Reutiliza a arena e fluxo solo existentes. Caminho multijogador original não foi substituído. |
| Basquete | Na Quadra da Maré, inicie o desafio de lances livres. Compare com o ponto antigo do Mirante. | Bola 3D com trajetória visível e enquadramento da cesta nas duas quadras. A barra determina o resultado, sem física de colisões. |
| Academia | Use o ponto Academia Ferro & Mar. Jogue, conclua, cancele e reentre. | Reaproveita atividade existente e seu progresso. |
| Sinuca | No Boteco da Orla, selecione Treinar sinuca. Jogue contra a CPU, saia e recomece. | Mesmo simulador de tacadas e regras existente, sem dinheiro no treino, sem mudar a validação online. |
| Acrobacias | Marque Rampa de acrobacias. Dirija, decole e pouse; depois teste uma queda com impacto. | Registra início, pouso e resultado sem pagamento automático; usa rampas e física existentes. Somente solo. |

## Bancadas reproduzíveis

```sh
python3 Tools/QA/Dia22/verificar-guardas.py .
python3 Tools/QA/Dia22Esportes/verificar.py
dotnet run --project Tools/Boliche22Tests
dotnet run --project Tools/JetSkiSmokeTests
dotnet run --project Tools/Ceu22SmokeTests
dotnet run --project Tools/SinucaSolo22
```

Além dos testes de física e controles, tente suspender e reabrir o jogo com boliche, sinuca e paraquedas em andamento; tente entrar em dupla nesses estados, teste cancelamento com tecla/controle/toque e confirme que a campanha nunca abre automaticamente por essas atividades. Confirme compatibilidade do save e a ausência de custo/recompensa indevida. Use um Android real para medir tempo de quadro.

## Player Linux (sem interface gráfica)

No workflow **Build Costa Livre 2** selecione esta branch, **Linux** e a opção de validar o Player. O script de profissões usa um perfil temporário e exige também `COSTA_DIA22_RUNTIME_OK`. Ele verifica entradas e saídas no mundo real do Player, portões do jet, transição do paraquedas e presença física da rampa. Nenhuma bancada substitui esse teste; nem o Player headless comprova apresentação visual, FPS ou controles em hardware real.
