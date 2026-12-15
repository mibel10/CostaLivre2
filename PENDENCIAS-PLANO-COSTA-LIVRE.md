# Pendências do plano Costa Livre 2

Este arquivo acompanha o aceite dos 22 pedidos. Ensaios locais de C# e rede isolada não substituem Editor, PhysX, Player, aparelho ou uma partida real com dois jogadores. Esta rodada não abriu Unity, não gerou build e não disparou GitHub Actions.

## Corrigido no código após o merge

- Aliados, reféns e passageiros vinculados ao objetivo podem causar falha de missão se forem atingidos. O anfitrião valida o acerto e atualiza a equipe; NPCs decorativos não entram nessa regra.
- Escalada, dash, mergulho e gancho são aceitos pelo filtro inicial da sessão; o anfitrião continua validando a execução. O cabo acompanha o ponto interpolado e some ao sair da ação ou mudar a réplica.
- A fechadura não fica bloqueando a passagem quando a porta da cela abre. O clique nos minigames não recaptura o cursor e um resultado antigo não avança uma tentativa nova.
- A testemunha pode descer pelos patamares quando o NavMesh não oferece uma rota completa. A alternativa exige piso e passagem livre; não teleporta a testemunha.
- O impulso da rampa usa o deslocamento entre amostras do piloto. Grau e desvirada aceitam toque; piloto e garupa não são ejetados no mesmo ponto.
- O menu respeita desligar o desfoque automático de 30 FPS. A suíte de Polimento inclui 51 sondas de piso na junção da rodovia para executar no Unity.

## Verificação em jogo

1. Conferir spawn com pistola, vida cheia exibindo 100 com 75 HP reais, controles, painel da Arraia, visão livre na cabine, cutscenes e ausência do HUD de ruído.
2. Percorrer a rodovia e a orla a 30 FPS. Conferir as junções em z = 168, troca de LOD, neblina, densidade e capacidade dos perfis leves.
3. Testar rampas, impactos, capotamento, grau e ejeção em solo e numa sessão real de anfitrião e cliente. Conferir previsão, correções de rede, ocupantes e danos.
4. Exercitar dash com direção + Q e direção + correr + rolar, proteção breve contra ataques, escalada, salto na parede, mergulho com tiro e gancho com Y ou mira + correr. Conferir o cabo preso a um carro em movimento e a soltura. O gancho online aceita os veículos compartilhados que saíram do tráfego automático.
5. Jogar os 16 capítulos em sequência, com saves novos e antigos. Conferir a extração pelas escadas do escritório, hacking, rota da testemunha do hospital, falhas por dano à testemunha ou abandono do combate e os três despistes.
6. Completar a fuga da prisão no solo e verificar detenção e liberação pelo anfitrião no multiplayer.
7. Executar EditMode e conferir o console quando houver autorização para compilar. Não tratar os ensaios .NET como EditMode.

## Diferenças ainda abertas

- As rampas e o capotamento usam o controlador arcade com altura simulada e rotação visual da carroceria. A validação em PhysX precisa confirmar contato com o cenário durante tombamentos, pousos e retorno à posição normal.
- A missão do hospital e as demais invasões ainda precisam de um playthrough para verificar os caminhos de NPCs em todos os andares, os elevadores e a coerência de falas gravadas antigas com os novos objetivos.

## Roteiro de bancada no Unity

Use a Unity indicada em ProjectVersion.txt (6000.3.29f1), um clone descartável e um perfil separado dos saves reais. A suíte **Costa Livre → Validação → Polimento**, com o perfil de validação isolado, agora sonda o piso real da cabeceira em 51 pontos. Ela não é um teste de FPS.

| Caso | Como comprovar no jogo |
|---|---|
| Spawn, HUD e cabine | Inicie num slot novo. Confira pistola, vida de 75 HP com 100% no HUD, ausência do HUD de ruído e painel da Arraia em primeira pessoa. Teste visão livre, ré e as cutscenes em teclado/controle. |
| Rodovia e orla | Em 30 FPS, passe pela junção z=168 nos dois sentidos, em baixa e alta velocidade. Repita no preset leve, de dia e à noite. Registre o frame time, desfoque automático/desligado, troca de LOD, neblina e colisões. |
| Física e travessia | Faça a mesma rampa, colisão lateral, grau e ejeção em solo e em duas instâncias com o mesmo build. Compare estado e ocupantes nos dois lados. Teste dash, muro, mergulho com disparo e gancho num carro em movimento, incluindo soltura, nova tentativa, pausa e troca de veículo. |
| Hospital e campanha | Teste no slot novo e em cópias de saves de cada edição. Passe por elevador/escadas e confira testemunha em todos os andares. Erre e acerte o hacking; ferir ator protegido deve falhar apenas a etapa prevista. Reabra o save e veja se a recompensa continua única. Termine os 16 capítulos, os três finais e confira falas/legendas PT/EN. |
| Prisão | Termine a fuga no solo, incluindo erro de fechadura e repetição. Em multiplayer, confira detenção por 7 s e liberação decidida pelo anfitrião, sem exigir a fuga solo. |
