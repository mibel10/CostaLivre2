# Pendências do plano Costa Livre 2

Este arquivo registra o que ainda precisa ser demonstrado ou comparado com os 22 pedidos. A pedido do usuário, o Unity ficou fechado e nenhuma compilação ou build foi iniciada nesta rodada.

## Verificação em jogo

1. Conferir spawn com pistola, vida cheia exibindo 100 com 75 HP reais, controles, painel da Arraia, visão livre na cabine, cutscenes e ausência do HUD de ruído.
2. Percorrer a rodovia e a orla a 30 FPS. Conferir as junções em z = 168, troca de LOD, neblina, densidade e capacidade dos perfis leves.
3. Testar rampas, impactos, capotamento, grau e ejeção em solo e numa sessão real de anfitrião e cliente. Conferir previsão, correções de rede, ocupantes e danos.
4. Exercitar dash com direção + Q e direção + correr + rolar, proteção breve contra ataques, escalada, salto na parede, mergulho com tiro e gancho com Y ou mira + correr. Conferir o cabo preso a um carro em movimento e a soltura. O gancho online aceita os veículos compartilhados que saíram do tráfego automático.
5. Jogar os 16 capítulos em sequência, com saves novos e antigos. Conferir a extração pelas escadas do escritório, hacking, rota da testemunha do hospital, falhas por dano à testemunha ou abandono do combate e os três despistes.
6. Completar a fuga da prisão no solo e verificar detenção e liberação pelo anfitrião no multiplayer.
7. Executar EditMode e conferir o console quando houver autorização para compilar. Os testes rápidos que passaram anteriormente são de revisões anteriores a esta rodada.

## Diferenças ainda abertas

- O resgate vulnerável implementado é o da testemunha no hospital. A condição genérica de falha para ferir qualquer aliado ou refém de qualquer capítulo ainda precisa ser integrada aos atores das outras missões.
- As rampas e o capotamento usam o controlador arcade com altura simulada e rotação visual da carroceria. A validação em PhysX precisa confirmar contato com o cenário durante tombamentos, pousos e retorno à posição normal.
- A missão do hospital e as demais invasões ainda precisam de um playthrough para verificar os caminhos de NPCs em todos os andares, os elevadores e a coerência de falas gravadas antigas com os novos objetivos.
