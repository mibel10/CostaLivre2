# Polimento da madrugada

Escopo de validação: Unity 6000.3.29f1, Xbox via UWP, Android e iOS. Trabalho direto na branch `main`. A tabela é um roteiro de verificação. Um teste descrito como pendente ainda precisa de execução.

## Correções publicadas

| Commit | Correção | Evidência e reprodução |
| --- | --- | --- |
| `4bae3d5` | Detecção contínua em postes e árvores enquanto caem. A simulação volta ao modo discreto ao estabilizar, e o encerramento da queda tolera um collider já destruído. | Compilação C# aprovada. Em uma cena isolada da Unity, um objeto rápido parou diante de uma barreira de 8 cm. Em solo, repita com poste e árvore atingidos por um veículo, incluindo o reaparecimento. Cena completa e dispositivos pendentes. |
| `2959892` | Validação de câmera, luz, shader e mapa de ações antes de iniciar `HarborRun`. O componente deixa de iniciar com configuração inválida e emite um erro de configuração. | Compilação aprovada. Em teste isolado na Unity, um componente sem referências registrou o erro e foi desativado. Para reproduzir, remova uma referência em uma cópia da cena. Inicialização completa com a cena válida ainda pendente nesta auditoria. |
| `2a820ef` | Barras, bússola, minimapa, avisos e resultado do HUD passam a usar a área segura do dispositivo. A mira mantém o centro real da câmera. | Compilação aprovada. Um teste na Unity confirmou os anchors e o centro da mira com recorte simulado assimétrico e área vazia transitória. Use Device Simulator e alterne orientação para verificar o layout renderizado. Dispositivos pendentes. |
| `7e1b57b` | Polimento 7. Desconectar o controle que estava em uso ou colocar o jogo mobile em segundo plano abre a pausa na exploração solo. Sessões multiplayer, modo foto e atividades com interface própria conservam seus fluxos. | Compilação aprovada. Remover um gamepad virtual abriu a pausa em teste isolado na Unity. Uma conexão multiplayer pendente impediu a pausa no mesmo teste. Teste controle físico, retorno do segundo plano em Android/iOS e continuidade de sessão online em dispositivo. |
| `9aaf663` | Polimento 9. O FOV ganha até 8 graus em quedas rápidas e volta com a interpolação da câmera ao pousar. O ganho de sprint continua disponível. | A Unity confirmou os valores-alvo em repouso, sprint, subida, queda e aterrissagem. Faça um sprint seguido de salto de um telhado para verificar visualmente a transição. |
| `0d25015` | A resolução adaptativa padrão do mobile trabalha entre 75% e 100%. O orçamento de FPS também reduz distância e viés de LOD sob carga. Travamento manual e modo extremo conservam seus próprios limites. | A Unity confirmou os limites e degraus do cálculo, incluindo os caminhos de desktop e modo extremo. Em Android/iOS, observe a resolução real, distância, sombras e FPS parado e em região pesada. Medições térmicas e de estabilidade em aparelho pendentes. |
| `43e44f4` | Chuva, poeira, fragmentos e faíscas passam a obedecer ao orçamento de partículas do mobile. O nível de carga alto desativa colisões da poeira e reduz a chuva visual. | A Unity confirmou redução e restauração dos limites de impacto e da colisão da poeira. Valide chuva e impactos simultâneos no aparelho com o modo adaptativo ligado. |
| `a02ae20` | Ferramenta de importação Android/iOS para os assets de Harbor. Configura ASTC por tipo de textura, desativa a leitura da malha Walker revisada sem collider importado e configura Streaming em áudio a partir de 18 segundos. | No Editor, use **Costa Livre → Otimização → Aplicar importação mobile**. Confira as abas Android/iOS no Inspector e execute novamente para verificar que os mesmos arquivos não mudam. Os rótulos `CostaKeepReadable` e `CostaKeepAudioResident` preservam exceções. Em uma cópia isolada na Unity 6000.3, os três assets de teste receberam os ajustes esperados. A segunda execução registrou zero alterações. Nenhum importador do projeto principal foi regravado neste teste. |
| `8fd8db0` | A câmera do controle usa uma única deadzone radial, curva suave de resposta e a sensibilidade do menu. O mouse e o toque continuam em seus caminhos de entrada. | A Unity verificou zona morta, igualdade de resposta em eixo e diagonal e saturação em curso máximo. Teste drift e ajustes de sensibilidade com um controle Xbox físico. Magnetismo de mira ainda pendente. |
| `9d47c5b` | Polimento 6. O botão rejeita a repetição da mesma ação dentro de 180 ms, incluindo os botões de saída e revanche no futebol. | A Unity confirmou a rejeição no mesmo quadro e dentro da janela, além de aceitar outro botão e o mesmo botão depois da janela. Teste duplo toque e confirmação repetida nos fluxos de compra e abertura de menu. |
| `c91b7ee` | Polimento 8. A vida abaixo de 20% produz vinheta pulsante e abafa vento e tráfego distantes com filtros passa-baixas. A intensidade cresce com o risco. | A Unity confirmou o limiar e a ativação e recuperação dos filtros. A aparência da vinheta e a mixagem audível ainda precisam de teste na cena completa e em dispositivo. |
| `f5a26f8` | Polimento 18. A câmera começa a recolher ao detectar obstáculos na margem à frente do limite de colisão. A retração usa amortecimento e respeita o limite físico quando o obstáculo já está no trajeto. | A Unity confirmou a aproximação antecipada, o limite imediato, o retorno gradual e o posicionamento instantâneo em transições. Reproduza andando e dirigindo junto a paredes e árvores na cena completa. |
| `1ce0823` | O menu gráfico UWP oferece Desempenho (meta de 60 FPS, orçamento adaptativo e preset Médio) e Qualidade (meta de 30 FPS e preset Ultra nativo). A troca atualiza a configuração gráfica e o alvo de quadros juntos. | Compilação C# com `UNITY_WSA` aprovada. Um teste isolado na Unity verificou os dois perfis, os alvos de FPS e as preferências gravadas. Em Xbox, alterne em Opções → Gráficos, reinicie e meça FPS e tempo de quadro nas regiões pesadas. Desempenho real e compatibilidade gráfica no aparelho ainda pendentes. |
| `29cd064` | Polimento 1. Passos, impactos, pousos, explosões e cliques aceitos nos menus variam discretamente em pitch e volume. Os cliques usam três vozes reutilizáveis. | Um teste na Unity verificou 256 amostras dentro das faixas e o uso das vozes de UI. Repita passos, impactos e cliques em sequências para avaliar a mixagem na cena completa. |
| `aed8291` | Polimento 16. O HUD exibe um arco que acompanha o rumo da origem do dano fora do quadro. A intensidade diminui após o impacto. | A Unity verificou os ângulos de impactos à esquerda, à direita e atrás com a câmera inclinada, além da supressão do arco para fontes em quadro ou sem posição útil. A aparência do arco e a reprodução em partida completa seguem pendentes. |
| `532297b` | Polimento 3. Explosões de veículos e arrombamentos produzem tremor que cai com a distância. Dano em contrato solo e pousos usam a força do impacto. O ajuste de intensidade continua no menu. | A Unity verificou o pico em explosão próxima, a queda a 18 m, a ausência de impulso a 33 m e o descarte de impulsos ao reiniciar o combate. Compare as ocorrências na cena completa com intensidade em 0% e 100%. |
| `f9b73a1` | Correção no polimento 6. O debounce mantém a janela individual de cada botão ao alternar entre ações. | A Unity confirmou que, ao pressionar A, B e A dentro de 180 ms, o segundo A é bloqueado e B continua disponível. Após a janela, A pode ser aceito de novo. Repita em opções com ações próximas na tela. |
| `1fe6ff9` | Polimento 11. A entrada da faixa de combate reduz gradualmente as camadas de exploração, tensão e perseguição, além do vento e do tráfego distantes. O fim do combate restaura a mixagem. | A Unity verificou a progressão até os dois extremos, a inversão no meio da transição e o limite de variação após um quadro longo. A escuta das transições em partida completa e em dispositivo segue pendente. |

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

Os polimentos 1, 3, 6, 7, 8, 9, 11, 16 e 18 têm alterações nesta rodada e passaram por testes isolados. Os outros itens do roteiro ainda requerem auditoria de implementação e validação. A revisão individual dos scripts, a navegação por foco, o magnetismo de mira e a validação nas versões de Xbox, Android e iOS continuam pendentes.
