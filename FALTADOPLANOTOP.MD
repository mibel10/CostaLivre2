# Costa Livre 2 — Pendências do plano aprovado

Referência em 14/12/2026, após os 19 commits de implementação até `93aa2cd`. A análise de sintaxe passou em 44 arquivos C#. Ainda não há confirmação de compilação nem de funcionamento em partida.

**Não abrir a Unity neste laptop de 4 GB.** Deixar os testes em partida para um ambiente adequado. Não executar builds nem fazer push sem solicitação.

As caixas abertas indicam trabalho a completar ou verificar. Antes de refazer algo, conferir o que já existe no código. Registrar o resultado dos testes separadamente da implementação.

## 1. Física e colisões

Já há varredura de volume nas viaturas e penalidades por pneu furado.

- [ ] Revisar os sólidos de todas as cidades, começando pela orla. Conferir postes, bancos, muros, quiosques, construções, árvores e mobiliário. Manter vegetação pequena e decoração sem bloqueios indevidos.
- [ ] Completar a varredura contínua entre posições para jogador, trânsito e polícia. Corrigir carros presos ou parcialmente dentro de construções, inclusive ao surgir ou reaparecer.
- [ ] Ajustar impactos conforme velocidade e direção. Fazer o anfitrião validar e replicar impactos e correções de posição entre veículos de jogadores, trânsito e viaturas.

## 2. Veículos e passageiros

- [ ] Levar o roubo do trânsito do solo para a rede. O anfitrião deve validar distância, velocidade, ocupação e posse, resolver pedidos simultâneos e impedir a retirada de jogadores.
- [ ] Sincronizar a sequência completa com F, da quebra da janela e abertura interna da porta até a retirada, queda e fuga do motorista, entrada do jogador e transferência de controle. Conferir som, testemunhas e vidro quebrado até o reparo.
- [ ] Tratar interrupção, desconexão e abandono sem duplicar, sumir ou reciclar um carro ocupado.
- [ ] Estender o embarque do táxi a passageiros de missões, acompanhantes e escoltas. Selecionar porta livre, recalcular o caminho diante de obstáculos e cancelar se o carro se afastar.
- [ ] Mostrar aos demais clientes o passageiro caminhando, abrindo e fechando a porta, sentando e desembarcando. Iniciar o cronômetro somente após o embarque.

## 3. Interface

- [ ] Conferir e completar a ficha de cada missão com imagem própria, descrição, recompensa e estado de conclusão. Revisar as cinco seções da pausa e eliminar acessos que ainda mostrem a história antiga.
- [ ] Completar a navegação com mouse, teclado, controle e toque. Conferir a tecla remapeada para sair do veículo.
- [ ] Conferir o marcador dourado com redução aproximada de 60%, distância abaixo, seta fora da tela e transparência por proximidade. Corrigir sobreposição com personagens, veículos e legendas.

## 4. Mundo aberto

- [ ] Inspecionar a lanchonete reposicionada. Completar itens ausentes de fachada, letreiro, toldo, balcão, cardápio, mesas, cadeiras, guarda-sóis, atendente, clientes e luz noturna. Garantir circulação, colisões e compra fora da pista.
- [ ] Confirmar a origem das montanhas ocas nas rodovias e rodoviárias. As bases e extremidades das serras foram fechadas. Procurar faces ausentes, normais invertidas, frestas e transições ruins entre asfalto, vegetação e relevo em todos os níveis gráficos.
- [ ] Estender o horizonte visual sem ampliar a área jogável. Completar camadas de montanhas, bairros, prédios, luzes, oceano e neblina progressiva. Ocultar finais de estrada com curvas, túneis ou relevo e substituir barreiras artificiais visíveis. Usar modelos simples e controle por distância.

## 5. Áudio

- [ ] Revisar limites, distância, duplicações e intervalos de motores, buzinas, pedestres e sirenes. Avaliar como referência quatro motores de trânsito, duas sirenes e até três conversas ambientais simultâneas.
- [ ] Ajustar as prioridades, as transições entre ambientes e músicas e a redução automática de música e ambiente durante falas. Conferir os controles independentes de música, rádio, efeitos, ambiente e vozes.

## 6. Cenas e dublagem

Existem 19 cenas com 38 falas sintéticas. Isso cobre parte da narrativa.

- [ ] Inventariar todas as conversas, inclusive as breves, secundárias e de golpes. Catalogar por cena e personagem, identificar falas sem áudio e produzir as restantes com vozes distintas e consistentes em português brasileiro.
- [ ] Confirmar as condições de distribuição das vozes. Normalizar o volume, incluir áudios offline e sincronizar legendas em português e inglês. Criar verificação de cobertura para novas falas.
- [ ] Completar presença física do NPC, plano inicial, alternância de câmeras, expressões, cabeça, gestos, movimento labial, transições, opção de pular e devolução do controle. Preservar a condução durante deslocamentos e perseguições.
- [ ] Coordenar início e fim de cenas coletivas pelo anfitrião. Exigir consenso para pular e manter locais as conversas individuais sem efeitos compartilhados.

## 7. O Preço da Liberdade

Os 16 capítulos, as escolhas e os finais estão definidos. Conferir cada missão contra os eventos abaixo e substituir objetivos genéricos onde ainda faltarem as mecânicas específicas.

| Missão | Evento que precisa funcionar em partida |
|---|---|
| 01. Última Corrida | Corrida real de táxi seguida de perseguição em Santa Luz. |
| 02. Carga Errada | Recuperação de carga no porto e emboscada. |
| 03. Sem Testemunhas | Resgate do informante a tempo e escolha do destino dele. |
| 04. Dinheiro Sujo | Golpe em equipe e fuga pela rodovia costeira. |
| 05. Bem-vindo a Calado | Chegada cinematográfica e perseguição durante a festa na orla. |
| 06. Vidro Quebrado | Recuperação do veículo especial e despiste dos perseguidores. |
| 07. Maré Vermelha | Resgate na marina com entradas e saídas alternativas. |
| 08. A Noite do Apagão | Apagão que muda a cidade e as rotas de fuga durante o golpe. |
| 09. Amigo ou Inimigo | Investigação e descoberta de quem entrega informações. |
| 10. Comboio Fantasma | Comboio em movimento com objetivos que mudam na rodovia. |
| 11. Hotel Atlântico | Infiltração na festa de luxo e fuga pelos fundos. |
| 12. Tudo Desmorona | Operação fracassada e escolha de qual aliado salvar. |
| 13. Caçado | Perseguição entre cidades com a equipe dividida. |
| 14. Última Aliança | Reconstrução da equipe conforme decisões anteriores. |
| 15. O Grande Golpe | Preparação, divisão de funções, execução e fuga cinematográfica. |
| 16. Costa Livre | Confronto final e consequências para a cidade e os aliados. |

- [ ] Fazer as decisões permanentes de 3, 7, 9, 12 e 14 mudarem os aliados disponíveis e o acesso a Liberdade, Império e Queda. Conferir cenas e consequências próprias de cada final.
- [ ] Completar checkpoints após etapas importantes, reinício após falha, funções solo e cooperativas e sincronização de objetivos pelo anfitrião. Revisar contratos e atividades repetitivas.
- [ ] Confirmar na próxima build que o extra removido não aparece, inclusive ao abrir um save antigo; o ensaio autoral continua disponível. Auditar separadamente referências de KATSEYE.

### Golpes secundários

Os dois alvos já estão integrados ao planejador. Completar e testar os eventos próprios de cada um.

- [ ] **Cassino do Mirante** — encontro com o contratante, equipe, execução discreta ou acelerada, entrada no cassino, recuperação da fortuna, complicação inesperada, fuga pelo Mirante e divisão por desempenho.
- [ ] **Operação Mar Negro** — investigação em Calado, equipe e veículo, recuperação noturna no porto, decisão após recuperar a carga entre entrega e desvio, perseguição na orla e consequências distintas. A noite já foi integrada ao relógio da sessão.
- [ ] Confirmar acesso pelo mundo e pelo menu, independente do progresso da campanha, em solo e cooperativo.

## 8. Testes de aceitação pendentes

- [ ] **Compilação** — confirmar que os scripts compilam e a cena HarborRun carrega em ambiente adequado.
- [ ] **Física** — percorrer trechos urbanos e rodovias em alta velocidade sem atravessamentos. Medir limites de 75%, 45%, 20% e 10 km/h com um a quatro pneus furados. Conferir frenagem, aderência, vibração, deformação, som, faíscas e reparo completo.
- [ ] **Veículos** — testar disputa pelo mesmo carro, desconexão durante entrada e saída, passageiro bloqueado e carro em movimento. Verificar ausência de teletransporte, duplicação ou conflito de posse.
- [ ] **HUD e mundo** — conferir F6 e planejador na pausa, F remapeável, relógio HH:mm, título único de Calado City, legibilidade do marcador, serras e bordas do mapa.
- [ ] **Campanha e golpes** — concluir as 16 missões, retomar checkpoints, alcançar os três finais e terminar os dois golpes pelas duas abordagens em solo e cooperativo. Conferir pagamentos sem duplicação.
- [ ] **Voz e áudio** — ouvir todas as conversas offline com legendas nos dois idiomas. Testar inteligibilidade com rádio, trânsito e perseguição simultâneos.
- [ ] **Desempenho** — reiniciar o jogo em 30, 60, 90, 120 FPS e Ilimitado no PC. Confirmar persistência, VSync desligado no ilimitado e consistência de física, câmera, animação e simulação. Preservar perfis Android e consoles.
- [ ] **Rede** — testar anfitrião e cliente com reconexão. Comparar posse, ocupantes, portas, vidros, danos, relógio, missões, golpes e consenso para pular cenas. Atualizar o protocolo se os dados mudarem e rejeitar versões incompatíveis.
- [ ] **Saves** — migrar uma cópia de save antigo duas vezes. Conferir que apenas a narrativa antiga reinicia, que o backup é recuperável e que dinheiro, veículos, propriedades, inventário e configurações permanecem intactos. Excluir referências inválidas e impedir recompensas repetidas.
