# Astra 04 · Inteligência artificial

- Estado no início: em execução, GPT-6.3 Astra / Persistente.
- Em execução: Triar bloqueios e repetições em pedestres/trânsito.
- Concluído: nada verificado.
- Pendente: Inteligência artificial e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: confirmar ambiente e evitar sobreposição de arquivos.
- Próxima ação: Triar bloqueios e repetições em pedestres/trânsito.

Triagem: contador de deslocamento dependente da taxa de quadros e busca de conversa que sempre começa na vaga zero. Próximo: reproduzir e comparar em 30/60/120 Hz, mantendo mesma rede.

Lote 1 publicado em `f1a168af261873ed067091a7502ab843962e9012`: `Assets/HarborPrototype/CostaCitizenRules.cs`, `Assets/HarborPrototype/CostaLivingWorld.cs`, `Tools/CitizenSmokeTests/Program.cs`. 176.402 verificações. Próximo: equilibrar elegibilidade das conversas e verificar interrupções.

Lote 2 `262596c5735e3071b3bcd353a31dcb837ce986a8`: `Assets/HarborPrototype/CostaCitizenRules.cs`, `Assets/HarborPrototype/CostaLivingWorld.cs`, `Tools/CitizenSmokeTests/Program.cs`. Encerrada a onda. Próxima rodada: só aposentar corpo preso depois de validar destino distinto, invisível e acessível.

Lote 3 `a7ead27b3e544ab2e142b60251b545ffd1965ea9` integrado. Preservadas vida, geração e corpo. Falta verificar paredes e NavMesh na cena real. Segunda rodada fechada.

04.4 integrado e66e6fed8285790e96bcd3840db98910001698bd: liberar abrigo bloqueado e reabrir busca após estiagem. Regras + navegação + teste, 177.349/942.705. Próximo: validar com física real.
16040e9050e095b91a025e7a8cec5218f82735ae / 611ded8eae6b3ea66d79b9a3dedfc9dbc246c277: alvo autorado distinto da projeção navegável; menos insistência em ponto bloqueado, 30 A/B. Pendente confirmar navegação e filas em região real.
a9c7f4051029dc92513135d0ff837f08ee673ae2: 105 A/B de dois eventos cobertura→aberto em chuva, mesmos raios periódicos; agenda volta após três fallbacks sem alternativa.