# Astra 18 · Validação multiplataforma

- Estado no início: na fila; ainda não iniciado.
- Em execução: nenhuma tarefa atribuída nesta onda
- Concluído: nada verificado.
- Pendente: Validação multiplataforma e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: aguardar vaga e consultar fila de integração.
- Próxima ação: selecionar escopo verificável ao assumir a frente

Lote Xbox `f70019d97132687f6d68012322a86c657aead8dc`: `Tools/QA/Pacotes/test_pacotes.py`, `Tools/QA/Pacotes/validar.py`. APPX usa nomes URI; checagem agora reconhece espaços codificados sem mudar assinatura e CRC. 20 testes e APPX público antigo validados. Nova build #64 acionada e ainda sem artefato. Linux atual não validado em execução.

Windows #61 confirmado na base de otimização 68fcd41, artefato 16961785646. Não é validação do Player atual. Android #62 e Xbox #64 em andamento neste checkpoint.

Lotes 2 `891cd133ffa3ae39788d46116ebfbe4fd8e2311e` (`Tools/QA/Pacotes/README.md`, `Tools/QA/Pacotes/test_pacotes.py`, `Tools/QA/Pacotes/validar.py`) e 3 `d654dfedb7caf026f35e25c821919f06309bc744` (`Tools/QA/Pacotes/test_wrappers.py`, `build_common.sh`) aprovados por 26 casos. Encerrou onda. Pipeline atual de Xbox #64 não inclui esses dois últimos commits; nenhum novo disparo por eles.

Xbox #64 passou no commit f70019d, artefato 16963860480 (94.430.749 bytes). Windows #61 permanece validada no pipeline da base. Android #66 em execução. Linux sem Player ou Editor local; verificando se pipeline padrão é exercitável sem custos.

Revalidação Linux no histórico: #41 e #42 atingiram o teto anterior (120 min) após obter a imagem, sem pacote. Nova configuração usa runner padrão público, mas margem de armazenamento/licença Linux não confirmada. Nenhum dispatch Linux.

345cf47d2cf7c98cdca6152cb4877b29b13afcca: validação do final do TAR via leitor gzip único, blocos/padding/CRC. Validado localmente; não é nova build Linux.
Android #66 confirmou passo Unity, verificação e artifact 16966042491 em c8352fb; pacote entregue 02h36. Windows #61 e Xbox #64 em revisões anteriores verificados, sem gameplay/console físico nem Linux.