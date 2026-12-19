# Dia 05/02 · Auditoria do código

Base: `26ae5b335fa5919ccb2bf2c61c9fccdfb59ae4a0` (main após o polimento da interface). O jogo foi revisado em bancada, sem executar o Editor/Player ou gerar novas builds. A compilação por referências alterna os símbolos de plataforma; não é empacotamento Unity.

## Achados corrigidos

- A troca de atalhos podia propagar Enter, Esc, F6 ou F7 de perfis antigos para outra ação. A reprodução falhou antes da correção. Agora a troca por atalho ocupado é recusada, sem alterar o perfil salvo, e uma tecla livre continua disponível. O reparo não muda o protocolo de rede.
- Bancadas antigas de campanha voltaram a compilar com as dependências reais. Ambas exercitam a confirmação específica do rádio do Grande Golpe, sem confundi-lo com um terminal de alarme. As de rede e apresentação foram atualizadas para testar as 16 cenas, os efeitos de fala sobre o mixer e as famílias atuais de motor.
- Atualizadas as bancadas da garagem, das duas resoluções das carrocerias, da geometria e da abertura durante replay. A mudança nessas bancadas não altera o catálogo, missões, veículos ou mixagem de produção.

## Evidência

| Frente | Resultado |
|---|---|
| C# de jogo | Cinco perfis: Windows, Linux, Android, Xbox/UWP e Xbox/GameCore; 513 fontes e 169 referências em cada perfil, sem erro. |
| Integridade de recursos | 1.187 arquivos `.meta` rastreados e lidos, inclusive fora do checkout esparso; zero GUIDs duplicados ou inválidos. Manifestos de dependências Unity e do relay lidos como JSON. |
| Controles e preferências | 2.070 verificações em 30/60/90/120/ilimitado, com reabertura em outro processo. |
| Campanha e saves | `MarePercursoTests`: 32 rotas, 3.008 etapas, três finais, 51.032 verificações. `LiberdadeSmokeTests`: 188 etapas com retomada e 85 checkpoints antigos. Também passaram as bancadas de save, veículos, garagem e física simulada. |
| Scripts Python | 123 testes aprovados: desempenho (37), pacotes (27), gráficos (46), cenas (13). |
| Render e mundo simulados | Dupla: quatro combinações com 4.096 quadros cada; geometria do mapa: 140 cenários; comparação de registro externo: 6.830 fontes. Não são medições de GPU/Player. |
| Sessão | 177/177 cenários aprovados com TCP local e KCP controlado; 446 conexões iniciais, 116 retomadas e 43.495 passos. |
| Relay | Processo Node local em loopback: 14 quadros TCP/WebSocket, incluindo convite, privacidade, migração e reentrada. |

A varredura cobriu 82 projetos de bancada: 81 aprovados pelos comandos apropriados e um ensaio A/B histórico bloqueado. Nos projetos que reutilizam tipos da Unity, as referências e dublês não equivalem à execução do motor.

## Limites e próximos passos

- A comparação histórica `ColisoesNavMeshAB` exige a revisão `bd105d0`, não disponível no checkout usado. `Varredura` e os testes geométricos atuais passaram, mas não substituem essa comparação nem validam PhysX/NavMesh.
- Sem Player não se comprovaram importação e renderização em Unity, compatibilidade após empacotamento, FPS, comportamento em controles físicos ou partidas entre aparelhos reais.
- Dia 06: testar missões e atividades no jogo, priorizando entrada/retomada, recompensas únicas, rádio, terminais e todos os finais. Dia 07: sessões multiplataforma e tela dividida em hardware real.
