# Polimento da madrugada

Escopo de validação: Unity 6000.3.29f1, Xbox via UWP, Android e iOS. Trabalho direto na branch `main`. A tabela é um roteiro de verificação. Um teste descrito como pendente ainda precisa de execução.

## Correções publicadas

| Commit | Correção | Evidência e reprodução |
| --- | --- | --- |
| `4bae3d5` | Detecção contínua em postes e árvores enquanto caem. A simulação volta ao modo discreto ao estabilizar, e o encerramento da queda tolera um collider já destruído. | Compilação C# aprovada. Em solo, bata em um poste ou árvore com um carro em velocidade e observe se o objeto para no piso ou numa barreira fina. Repita após o reaparecimento. Validação física no jogo e em dispositivo pendente. |
| `2959892` | Validação de câmera, luz, shader e mapa de ações antes de iniciar `HarborRun`. O componente deixa de iniciar com configuração inválida e emite um erro de configuração. | Compilação C# aprovada. Em uma cópia da cena, retire uma referência obrigatória ou uma ação do mapa Player e entre em Play Mode. Confira a mensagem única e que a cena válida continua iniciando. Execução em Play Mode pendente. |
| `2a820ef` | Barras, bússola, minimapa, avisos e resultado do HUD passam a usar a área segura do dispositivo. A mira mantém o centro real da câmera. | Compilação C# aprovada. Use Device Simulator com recorte assimétrico, alterne orientação e confira a área segura, a pontaria e os marcadores de destino. Validação visual e em dispositivo pendente. |
| `7e1b57b` | Polimento 7. Desconectar o controle que estava em uso ou colocar o jogo mobile em segundo plano abre a pausa na exploração solo. Sessões multiplayer, modo foto e atividades com interface própria conservam seus fluxos. | Compilação C# aprovada. Em exploração solo, desconecte o controle ativo ou volte à tela inicial do celular. Confira o menu ao retornar e retome manualmente. Em rede, confirme que a sessão continua. Teste em dispositivo pendente. |

## Auditoria inicial

Foram inventariados 119 scripts C# em `Assets/`. A busca inicial localizou o callback do Input System com inscrição e desinscrição e a física de destroços acionada pelas colisões de veículos. A revisão de inicialização, índices, referências Unity destruídas, corrotinas, recursos e alocações seguirá por subsistema. O inventário não equivale à revisão individual de cada script.

## Roteiro dos 20 polimentos

| Nº | Item | Como testar |
| --- | --- | --- |
| 1 | Variação de áudio | Repita passos, impactos e cliques; confira pitch entre 0,93 e 1,07 e variação discreta de volume. |
| 2 | Hitstop | Compare golpe leve e pesado quadro a quadro. Confirme pausa de 40–80 ms nas duas animações e sincronização online. |
| 3 | Tremor contextual | Compare dois pousos, uma explosão próxima e uma distante. Confira intensidade proporcional e opção de intensidade. |
| 4 | Superfície dos passos | Atravesse grama, terra, pedra, madeira e água; confira som e partícula em cada transição. |
| 5 | Botões animados | Passe foco e pressione nos menus principais com mouse, toque e controle. Compare escala, brilho e som. |
| 6 | Debounce | Dê toque duplo e pressione Confirmar repetidamente durante abertura, compra e volta. Execute uma ação por intenção. |
| 7 | Pausa automática | Desconecte o controle e minimize o jogo. Confira menu de pausa no solo e continuidade da partida online. |
| 8 | Vida crítica | Reduza a vida abaixo de 20%, atravesse o limiar nos dois sentidos e confira vinheta e áudio ambiente. |
| 9 | FOV de velocidade | Corra, pare e faça uma queda rápida. Confira resposta gradual e retorno ao FOV normal. |
| 10 | Poeira de movimento | Arranque, freie bruscamente e pouse. Confira intensidade, contato com o chão e limite de emissão no celular. |
| 11 | Crossfade de áudio | Alterne entre exploração e combate repetidamente e atravesse regiões. Confira transições e restauração após pausa. |
| 12 | Desaparecimento gradual | Observe destroços, cápsulas e NPCs derrotados até o descarte. Confira transição visual e liberação do objeto. |
| 13 | Câmera AFK | Aguarde 45 segundos e retome com cada dispositivo. Confira órbita, HUD e recuperação da câmera. |
| 14 | Ícones flutuantes | Aproxime-se de porta e item por dois ângulos. Confira fade, flutuação e ausência atrás de obstáculos. |
| 15 | Magnetismo de loot | Colete itens por várias direções. Confira curva até a mão e que cada item conta uma vez. |
| 16 | Ameaça direcional | Receba impactos fora de quadro de lados opostos. Compare o arco com o rumo do agressor. |
| 17 | Transição e teleporte | Teste respawn, teleporte e troca de cena. Confira fade e bloqueio de ação durante a transferência. |
| 18 | Colisão da câmera | Faça curvas junto a paredes, árvores e corredores estreitos. Confira enquadramento, recuperação e ausência de clipping. |
| 19 | Alinhamento ao terreno | Posicione caixa e NPC em declive e dirija sobre uma rampa; confira contato e inclinação. |
| 20 | Limpeza em pausas | Grave um perfil da Unity durante jogo e pausa. Confira GC e descarregamento nas janelas previstas, com medição do tempo de retorno. |

Validação física, térmica e de desempenho em Xbox, Android e iOS pendente.
