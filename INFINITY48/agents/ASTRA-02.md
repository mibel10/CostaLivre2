# Astra 02 · Correção massiva de bugs

- Estado no início: em execução, GPT-6.3 Astra / Persistente.
- Em execução: Reproduzir e corrigir falha/retry solo e cursor.
- Concluído: nada verificado.
- Pendente: Correção massiva de bugs e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: confirmar ambiente e evitar sobreposição de arquivos.
- Próxima ação: Reproduzir e corrigir falha/retry solo e cursor.

## Triagem inicial

Fluxo territorial foi identificado continuando o Update após a morte e aceitando entradas no mesmo quadro. Próxima ação: reproduzir e testar guardas cirúrgicas em `HarborRun.cs`.

Lote 1 publicado em `c41cf2cbe4a4088ccec2b94a3dc23faf7dc8fa23`: `Assets/HarborPrototype/HarborRun.cs`, `Tools/QA/FalhaMissao/Bancada.cs`, `Tools/QA/FalhaMissao/validar.py`. 84/84 em bancada que extrai métodos reais, sem Unity. Próximo: fluxo de morte por dano fora de contrato, em lote separado.

Lote 2 `20e8273d76980ade9c33050886e8c228c3e59633`: `Assets/HarborPrototype/HarborRun.cs`, `Tools/QA/FalhaMissao/Bancada.cs`, `Tools/QA/FalhaMissao/Dano.cs`, `Tools/QA/FalhaMissao/validar.py`. 602/602. Revisão cruzada reteve patch de save devido a falha de recuperação quando caía no backup.

Onda 2 integrada `d76570b74fe9e7320010caf35e3ee364282937f7`. Corrige acerto virtual colado em alvo da campanha solo, sem alterar cadência/dano/online. 44/44 casos e suite combate. Falta reproduzir no Unity o relato original dos capangas.

34d7e040f78099603862b91e8b8ac070d7c16016: fechar gameplay no mesmo quadro que causa falha por aliado, preservando rotina online. 614/614, cinco perfis; ícone não reproduzido e intocado.