# Astra 12 · Interfaces multiplataforma

- Estado no início: na fila; ainda não iniciado.
- Em execução: nenhuma tarefa atribuída nesta onda
- Concluído: nada verificado.
- Pendente: Interfaces multiplataforma e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: aguardar vaga e consultar fila de integração.
- Próxima ação: selecionar escopo verificável ao assumir a frente

Iniciado GPT-6.3 Astra / Persistente: HUD/minimapa/UX específica por plataforma. Sem alteração publicada nesta frente.

Lote 1 `c438481310441a4fe6e0159c695fd48aaee5b97f`: `Assets/HarborPrototype/CostaControlesHud.cs`, `Assets/HarborPrototype/CostaEntradaMapa.cs`, `Assets/HarborPrototype/CostaEntradaMapa.cs.meta`, `Assets/HarborPrototype/CostaMap.cs`, `Assets/HarborPrototype/HarborHud.cs`, `Tools/InterfaceRebornSmokeTests/Bancada.cs`, `Tools/InterfaceRebornSmokeTests/InterfaceRebornSmokeTests.csproj`, `Tools/InterfaceRebornSmokeTests/Program.cs`. Dedo reciclado, toque cancelado, abertura e recorte. Antes/depois validado na lógica; falta touchscreen em dispositivo. Lote 2 de analógico pendente.

Lote 2 `a4eb0e2ca1f8d97092fecbbb883d65da4ca56993`: `Assets/HarborPrototype/CostaEntradaMapa.cs`, `Assets/HarborPrototype/CostaMap.cs`, `Tools/InterfaceRebornSmokeTests/Bancada.cs`, `Tools/InterfaceRebornSmokeTests/Program.cs`. Analógico e foco, retomar moeda/idioma do HUD solo em onda separada agora iniciada. Sem render Unity.

Lote 3 `6c40ad2394f00730d234f7f62c93e81d46a61004`: formatação de saldo e variação PT/EN, margem segura e cache; aba solo igual a mochila/2P. Onda fechada. Sem screenshots Unity.

12.4 integrado fba884adae463da49339aa2df21c428e019313f1: pilha e escopo do Diário; B/Esc/toque preservam replay. Próximo: entrada real em Android/Xbox.
12.05 554abecf4f2c054a1744e79580bebbfb2cba22d6: posse por tela ativa e botões já ocupados não viram câmera. Android 51.967, padrão 42.189, Xbox 42.193 checagens; P2 Draw→Update encaminhado.
`5fffbab`: safe area e retângulo de controles do Update são independentes do Draw. Ao redimensionar o eixo antigo vai a zero; novo gesto normal. Sem Android físico.
411543c65361693b91289343a3d10a9f11891c89: confirma sair da dupla com foco em Continuar em dupla; A que abriu não confirma e B/Esc cancelam. Reconexão com P2 já removido cancela o modal, nunca recria P2. Bancada 136.589 e QA +15.