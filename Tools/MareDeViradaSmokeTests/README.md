# Maré de Virada

Rode `dotnet run --project Tools/MareDeViradaSmokeTests` para validar o fluxo narrativo: ordem dos 16 capítulos, marcos configurados, escolhas, prova de conclusão, recebimento único e leitura de nós legados. O teste usa o grafo de produção e um ledger simulado. Não valida a geometria dos marcos, JsonUtility, os arquivos de save no disco nem a jogabilidade.

O solo abre Maré de Virada em slots novos. Um slot com a campanha anterior continua do ponto salvo; abra o diário e escolha **Resumo do capítulo → Jogar Maré de Virada** para alternar sem apagar a campanha anterior. Na mesma tela é possível retomar a campanha antiga. Carros, dinheiro e itens continuam no mesmo slot. Multiplayer continua usando a campanha anterior, sem alteração de protocolo.

Para validação prática no Unity: comece num slot vazio, complete o frete na Kombi, feche o resultado do show, teste a evidência fotográfica, as rotas alternativas, o duelo e a restauração de checkpoint no carro. Repita com um save anterior, inclusive alternando campanhas nos dois sentidos. Se um build não incluir os modelos convidados, o jogo informa e libera a história sem conceder pontuação ou vitória de desafio. Não publicar guias prometendo que há áudio ou personagens convidados em um build antes de conferir os recursos desse build.
