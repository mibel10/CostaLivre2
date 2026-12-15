# Reborn · Dia 1: correções da auditoria

A auditoria partiu de `cf98730da11b3f689cc766ee83b03332732b8781`. As correções ficam na `reborn-update`, sem mudar a `main`, disparar GitHub Actions ou publicar builds.

| Achado | Correção |
|---|---|
| Cancelar ou falhar na primeira conexão bloqueava os modos solo | O loop de rede processa a restauração do solo mesmo se a sessão nunca chegou ao estado online. |
| Autoridade não recebia a IA policial | A sessão recebe a instância criada depois da navegação e da preparação da cidade. |
| Mensageiro do desfile saía do espaço jogável | O trajeto e o destino seguem o passeio da orla; o mensageiro permanece alcançável até o prazo. |
| Oficina dos pátios não aceitava compras | As vagas cobertas de entrega contam como oficina no cliente e no anfitrião; vagas externas não contam. |
| Movimento do carro era tratado como confirmação da retirada online | O painel aguarda o recibo do pedido e o snapshot que confirma o assento de motorista. |
| Pedestre e motorista de IA podiam esperar um pelo outro | O carro que cedeu e parou não bloqueia mais a faixa virtual à frente, tanto no solo quanto no anfitrião; semáforos e colisão física continuam valendo. |
| Eventos nas fontes de Antutu/Vice | Os pontos foram para calçamento livre, afastados da bacia e dos bancos. |
| Bancos de Antutu/Vice interagiam no centro da fonte | A interação usa a mesma posição dos quatro bancos visíveis. |
| Visitas de três comércios perdiam a marca no mapa | O GPS lê a chave histórica e a do endereço novo, e preserva o ID histórico ao salvar. |
| Detalhes próximos ignoravam o teto de memória do streaming | Em alerta de pouca RAM, a fila não excede o limite estimado de admissão e libera detalhes mais distantes primeiro. Não altera a simulação, física ou navegação. |

## Validação local e próximos testes

- As verificações da guarda do menu e da vinculação da polícia falham no código anterior e passam após as correções.
- A coleta do capítulo 5 aos 54 segundos e a retirada com confirmação do assento têm testes automatizados. Os testes de região exercitam duas câmeras e 600 lotes estimados sob pressão de memória.
- As suítes locais usam .NET, referências do Unity e substitutos para as consultas físicas. Não são testes do Unity Editor nem de build.
- No Play Mode, conferir: cancelar a primeira conexão e abrir Campanha; passar pela praça com pedestres e carros nos dois modos; alcançar o mensageiro no fim do prazo; abrir a oficina num pátio solo e numa sala com dois jogadores; habilitar atenção policial no anfitrião; carregar um save antigo; verificar dois pontos de evento, quatro bancos e um alerta de pouca RAM em dispositivo. Nenhum FPS ou consumo real de RAM foi medido.
