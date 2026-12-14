# Integração local da sessão

Em uma cópia limpa do projeto, aponte para a pasta `Managed` de um Player Mono compatível
(as DLLs locais da Unity e dos pacotes do jogo, sem distribuí-las com o teste):

```sh
dotnet run --project "Tools/SessionIntegrationTests" "-p:UnityManagedDir=/caminho/absoluto/Managed"
```

Usa .NET 8. Cada cenário tem um anfitrião e 1–3 convidados em um único processo.
O anfitrião se conecta como jogador, como no jogo. Cada perfil usa uma identidade
temporária, `CostaSession.Start/Tick`, os comandos de jogo, snapshots e o `CostaWire`
do projeto. O TCP escuta apenas em 127.0.0.1, em porta efêmera, sem anunciar salas.
A pasta de dados é temporária. A persistência usa o ledger do jogo e dois slots
do `CostaArquivoTransacional`. O teste induz falhas somente nessas gravações temporárias.

A execução **não abre o Unity Player**. Há substitutos na montagem de teste para
relógio, preferências, JSON (System.Text.Json, campos públicos), chamadas nativas,
geometria e veículos. As condições espaciais são injetadas, mas as decisões de
admissão, retomada, ocupação, objetivo e crédito pertencem ao código da sessão.
Isto não testa a física, cenas, entrada do usuário, renderização, o formato exato
de JsonUtility, migração de host nem os serviços públicos do jogo.

## Cenários

- `protocolo`: a pose completa e a compacta usam o mesmo receptor e a mesma
  versão. A comparação de bytes vale para o JSON desta suíte, não para a Unity.
- `carona`: motorista e três passageiros, quedas, troca de banco e saída.
- `entrega`: dupla, carga e escolta recuperadas no checkpoint, falha de escrita,
  nova tentativa e releitura das duas cotas.
- `equipe` e `recibos`: retomada antes do líder, extração de quatro integrantes,
  saldo cheio, falhas de escrita, conciliação e plano antigo sem recibo de apoio.
- `sprint`, `circuito` e `tempo`: portões, desistência, reconexão depois da
  linha, pódio e próxima rodada. As posições dos carros são controladas.
- `kcp30`: carona em 30 ms/1%; `kcp100` e `kcp250`: entrega em 100 ms/5% e
  250 ms/10%; `grupo` e `grupo250`: esquadrão, poses e 12 mensagens ordenadas
  em 100 ms/0% e 250 ms/10%.

Para filtrar, acrescente `-- carona entrega` ao comando. Para a matriz estendida,
use `-- matriz` (15 execuções: grupo nas três latências sem perdas e em três
perfis com perdas, mais três entregas na condição mais severa). Os cenários da
matriz **se sobrepõem** aos padrão. Saída 0 só quando todos os executados passam.
Há verificações independentes das referências Unity em `Tools/NetworkSmokeTests`.

## Alcance da simulação

Na rota KCP, o convidado e o anfitrião usam o código KCP do jogo e um CostaWire
por extremidade. O serviço de descoberta e a rede UDP são substituídos por uma fila
em memória. A configuração e o limite de envio vêm de `CostaNorayRoom`; os laços
de transporte são reproduzidos no teste, sem abrir conexão com esse serviço.
O RTT informado é nominal, com variação de ±10% desse RTT em cada direção.
A perda é aplicada por datagrama, inclusive ACKs e retransmissões. O teste
informa o descarte efetivo, bytes KCP emitidos (sem IP/UDP) e quadros remontados.

O relógio de teste avança em passos de 50 ms nos cenários KCP e a fila é
processada a cada 12 ms virtuais. A espera de chat vai do envio até a leitura
nas três sessões. Os prazos, a ordem e as regras do jogo não são relaxados.
O TCP local ainda depende do agendamento real, e o tamanho do JSON pode variar.
Os resultados não medem ping, banda, taxa de atualização nem FPS de jogadores.
