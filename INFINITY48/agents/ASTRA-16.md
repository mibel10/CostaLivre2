# Astra 16 · QA sênior

- Estado no início: na fila; ainda não iniciado.
- Em execução: nenhuma tarefa atribuída nesta onda
- Concluído: nada verificado.
- Pendente: QA sênior e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: aguardar vaga e consultar fila de integração.
- Próxima ação: selecionar escopo verificável ao assumir a frente

Iniciado: QA independente da revisão integrada, começando por controles, morte, colisão e destructibles. Nenhum teste concluído ainda nesta frente.

Lote 1 `700ae699a683ce6fea1e35b19ab5f52dcb5a0771`: `Tools/CampaignSmokeTests/testar_recados.py`. 6.013 verificações da fala e WAVs reais. QA anterior: 61/61 sessão e matriz KCP 15/15; revisa save agora.

Aprovou exatamente a correção que entrou em `1a9aa5b593984c9f8b4d8e2e137b02ceca9e2d76`; revisou lógica de host, reabrir/selecionar e casos de discos temporários, sem P0/P1 novo. Matriz 15/15 fases e 71/71 sessões na revisão independente.

Conferiu byte por byte 19 blobs da publicação de saves idênticos à revisão independente. Nenhum P0/P1 novo. Rodada fechada e medições Unity/dispositivos pendentes.

Onda 3: 21/21 arquivos conferidos por hash remoto e 13/13 grupos de bancada passaram; sem P0/P1 novo. Revalidar fases posteriores, sem contar isso como teste nativo.

Verificação de áudio 05–08, Diário 12.4 e confirmação sem bloqueadores na unidade testada. Bancada não substitui Player.
Save diagnóstico 4a7b7fe347b482d78ea6e4c9a2bc1b8d94d92234 aprovado sem bloqueadores; 18+9+6 provas e 11/11 migração. UI e áudio conferidos blob a blob na main; nenhuma validação Player.
05.05/12.05 independentes sem bloqueadores: A/B e 9 casos de entrada; safe area mascarada por Draw era anterior ao patch.
`3606fac`: captura PTT vinculada à touchscreen original; 22+51, 6 perfis, nenhuma abertura de microfone. UI recorte 136.352 +9. UX de pagamento revisada e abreviada.
Rodada 9: verificou Trilha (38 casos extras), destruição e controles (40 casos extras). Ressalva de sirene no menu reproduzida e verificada em correção posterior.
d222b4467122e48f71b691b5cd73555434856c76 / a9a8dc4a3306ccffef33c51b9590bb2a9303b2d0: canário independente de carro ocioso confirma posição sincronizada e ausência de dano quando só desencaixa; varredura legítima funciona. Próximo caso: benchmark CLI e avanço atrasado após stall.
ec24378e9fa0ddbf23fd6c5cc2bfb43be35090ed: laudo mantém frametime quando o avanço do carro é atrasado por travamento observado; A/B inconclusivo. Confirmações: 25 testes, três ocorrências extras e 12 negativos; QA de carro verificou seis perfis e os blobs da main.
20h55 BRT: revisão da Última Balsa e do Último Depósito sobre a main corrigiu avanço de troca de protagonista, carteira e eventos da rua nas posições temporárias. A/B .NET com save sintético: antes, K gravava perfil/posição do cenário e 3000→2250, depois evento +750; corrigido, ambos seguem 3000 com perfil e posição originais; mundo comum segue igual. Entrada no banco também espera finalizar troca de protagonista. No tutorial, o HUD e a confirmação agora usam o mesmo alcance/velocidade para falar com Duda. Entre 775 posições, os 104 avisos fora do alcance anterior foram eliminados. Não houve build nem teste de Player.


22h10 BRT: vitrine usa a vaga real do anfitrião e o provador reaplica a roupa que aparece na partida. Protocolo 51 mantido. Pressão 20/20 por versão com até 16 perfis e 112 carros, quadro com lojas ganhou 27 B (pico 32.706/32.768 B no teste); 80/80 remontagens KCP por versão, 30–250 ms e 0–10% de perda. A/B 8/8. Rechecagem do coordenador: 7/8 em lote; vagasvisuais apresentou instabilidade no handshake em rajada já observada na base e passou no reteste isolado com 16 jogadores e uma retomada. Sem Player. Cabine em duas câmeras continua diagnóstico separado.
