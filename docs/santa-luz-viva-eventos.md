# Santa Luz Viva · eventos da rua

Entre pelo **Modo Livre solo**. As placas aparecem só no horário correspondente e o
marcador de convite aparece apenas perto da entrada. Não é necessário aceitar nada;
nenhum evento altera a campanha, o GPS manual ou o protocolo da sala.

| Horário do jogo | Local | Como jogar |
|---|---|---|
| 08h a 14h | Feira da Orla, final do passeio dos quiosques (61, 68) | A pé, **Usar** na feira. Recolha as encomendas com **Usar** nas três bancas e volte à feira para entregar em até 120 s. |
| 15h30 a 20h | Volta de Santa Luz, travessa entre as avenidas centrais (0, 121) | Pare um carro na largada e **Usar**. Cruze cinco portões no sentido indicado em até 55 s. A prova pede o mesmo carro até o fim. |
| 20h a 01h30 | Vigília no passeio perto do abrigo da Linha 02 (32, 37) | A pé, **Usar** na placa. Pare dentro de cada um dos três círculos para acender as lanternas em até 90 s. |

- Os horários referem-se ao relógio comprimido já usado pelo jogo. A abertura por
  padrão é às 08h. A chuva suspende os eventos conforme a intensidade; a Volta
  para antes das caminhadas. Pausa, menu e mapa não gastam o cronômetro.
- O HUD só mostra etapas depois de aceitar. Volte à largada e use a placa para
  desistir; perder, trocar de modo ou sair do bairro não muda a campanha. Voltar
  ao ponto de entrega da Feira após passar nas três bancas é conclusão, não desistência.
- O livro de contas grava a recompensa antes de informar sucesso. Uma falha
  temporária é retentada sem recreditar; a mesma atividade não paga novamente até
  o próximo amanhecer da sessão naquele perfil. Não há arquivos novos de save.
- Barracas, pintura e lanternas não adicionam colisores, luzes dinâmicas ou NPCs.
  O cenário usa grupos pré-carregados em três fatias, ativa no máximo um grupo
  por vez nas redondezas e compartilha o único marcador da atividade.
- A simulação local da frota pode obter um desvio de curta área para a Feira
  aberta e a Volta em andamento; a Vigília não mexe no tráfego.

## Verificação

```sh
dotnet run -c Release --project Tools/SantaLuzEventosTests
```

O teste executa as regras C# usadas pelo jogo: agenda e chuva, entrada voluntária,
ordem e sentido dos portões, pausa, permanência a pé, abandono, janela de
recompensa e falha/retentativa de gravação simulada. Não é medição de FPS nem
playtest de física, visibilidade ou controles do Unity. Verifique manualmente
as três rotas numa build nova antes de declarar validação de gameplay.
