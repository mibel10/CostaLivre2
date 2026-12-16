# Astra 01 · Auditoria extrema

- Estado no início: em execução, GPT-6.3 Astra / Persistente.
- Em execução: Auditar saves, campanha inicial, falhas e progressão em modo leitura.
- Concluído: nada verificado.
- Pendente: Auditoria extrema e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: confirmar ambiente e evitar sobreposição de arquivos.
- Próxima ação: Auditar saves, campanha inicial, falhas e progressão em modo leitura.

Reproduzidos em bancada .NET dois cenários de risco ao save sob falhas injetadas. Assumiu exclusivamente `CostaArquivoTransacional.cs` e testes de save para a primeira correção. Sem ocorrência observada em aparelho real.

Trabalho da 01 incluído na correção integrada `1a9aa5b593984c9f8b4d8e2e137b02ceca9e2d76`, junto com integração e regressões da 16/17. Prova de versão, concorrência e falhas preservada; Unity pendente.

Onda 3: fixture `46493e45991f4719c18ae513f1534dfd5ff1def8` e aviso de leitura provisória/reabrir `d907158863755506e1e0b81ef75e7faa3a8f732c`. Não troca seleção persistida nem mistura progresso. 69 verificações de seleção; UI real pendente.

4a7b7fe347b482d78ea6e4c9a2bc1b8d94d92234: diagnóstico por tentativa, com testes de disco multiprocesso, sem E/S nova, alteração de recibos pagos ou formato. Compatibilidade bidirecional validada em bancada. Encaminhado ao aviso 17.
33/33 em disco temporário/subprocessos: direito persistido + quitação e saldo na mesma imagem permitem recuperação; RAM anterior não é resgatável. Schema novo e binários antigos ainda exigem proteção contra cair/regravar backup. Nenhuma mudança de produção.