# Multiplayer 2.0: quem manda na partida

| Camada | Responsabilidade |
| --- | --- |
| Anfitrião Unity (`CostaSession`) | Autentica o participante, confirma movimentos/ações permitidos, decide ocupação de veículos, vida e consequências de combate, executa os NPCs da sala, grava transações no livro da sala e publica o mundo por relevância. |
| Clientes, incluindo o jogador no computador do host | Enviam pedidos pelo mesmo caminho, predizem o movimento local e exibem o estado confirmado. Uma previsão não paga recompensa nem decide a posse. |
| Relay Node, transporte UDP/TCP e descoberta de salas | Levam dados/encontram a sala. O relay não executa cenas, física, IA ou regras econômicas. |

## Quadro do anfitrião

1. Retirar conexões encerradas e admitir novos canais com os limites da sala.
2. Capturar os pares ativos sem mudar o protocolo. Ler cada canal uma vez por quadro, com o limite já existente de até 12 mensagens e orçamento por janela. Rodar quem começa a cada quadro. Remover uma conexão não desloca os índices, e a fila não retém referências após ser lida.
3. Aplicar pedidos na ordem do canal: só substituir poses enquanto elas forem consecutivas; aplicar a pose pendente antes do próximo comando discreto.
4. Atualizar as regras da sala. Publicar a posição, a ocupação, os estados e as confirmações a partir do host na cadência de rede, não do FPS de um cliente.

## Limites da entrega

É **servidor autoritativo hospedado por um jogador**, não um serviço dedicado da OpenAI ou do relay. A simulação, o relógio da sala e a física ainda rodam no Unity do anfitrião. Não há binário headless independente novo, migração nova, alteração de protocolo, deploy ou mudança de API do relay. As bancadas exercitam o mesmo código da sessão com TCP local e KCP simulado, sem física, renderização ou Internet real.
