# Compatibilidade de trajetos e replay

Na raiz, com .NET 8: `dotnet run --project Tools/MareDeViradaSmokeTests`.

O nome do projeto foi preservado para os scripts que o chamam. A campanha jogável é **O Preço da Liberdade**. A suíte percorre as 32 combinações das cinco decisões, confere a disponibilidade de cada opção final e testa gravação recusada, repetição de pedidos e isolamento de replays em todas as 16 missões. Usa o grafo real, comprovantes construídos pelo teste e livro em memória. Não é uma jogada na Unity.

Também exercita as regras preservadas de passagem entre quadros, enquadramento e câmera. O trecho cronometrado legado usa dois portões de teste; isso não indica que o conteúdo antigo esteja acessível no jogo. Para gravação em disco use também `Tools/LiberdadeSmokeTests`.
