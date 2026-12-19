# Integração local da sessão

Em uma cópia limpa do projeto, aponte para a pasta `Managed` de um Player Mono compatível
(as DLLs locais da Unity e dos pacotes do jogo, sem distribuí-las com o teste):

```sh
dotnet run --project "Tools/SessionIntegrationTests" "-p:UnityManagedDir=/caminho/absoluto/Managed"
```

Usa .NET 8. Nos cenários de sala há um anfitrião e 1–3 convidados em um único processo.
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

- `entradaTcpAguarda`, `entradaTcpSenha`, `entradaTcpCancela`,
  `entradaTcpExpira`, `entradaTcpRetoma` e `entradaTcpExpiramDesafios`:
  oito convidados legítimos demoram a atualizar e ficam no desafio; o
  seguinte aguarda na mesma conexão TCP sem ser recusado antes da hora.
  Conferem senha, cancelamento, relógio do cliente, prazo do desafio e
  retomada da identidade. `entradaTcpCheia`: 16 jogadores de verdade e
  um adicional recusado sem entrar. Sem alterar o limite de admissão,
  a rede do jogo ou as regras do relay.
- `retomada` cobre também retorno manual pelo painel após a reserva expirar e retorno com a mesma vaga após o fim da janela automática.
- `ultimaBalsa` usa sessão TCP com anfitrião, convidado e observador, verifica os papéis, os sete embarques, a queda na escolta e a gravação do prêmio. A posição dos corpos e o carro de apoio são dados espaciais da bancada.

- `vagasvisuais` continua iniciando os 16 perfis juntos, inclusive na suíte padrão.
  `vagasvisuaisLotes` (somente com filtro) repete as mesmas verificações de
  vitrine, identidades, retomada e recibos, mas aguarda cada grupo de quatro
  antes de começar o próximo. Distingue uma recusa por conexões pendentes
  de uma falha após a entrada. Não substitui o teste simultâneo nem altera
  o limite de admissão do jogo.
- `relevancia` e `relevanciaKcp`: bordas de 155 m/168 m, presença na sala
  e visão do anfitrião TCP ou de um convidado KCP; a primeira inclui
  a sobrecarga isolada com 112 carros para pressionar o limite do transporte.
- `fatias`: confere jogadores, veículos e seus índices, além do SHA-256 de
  128 envelopes (16 destinatários, oito posições e 17 carros de rede).
- `custoFatias` (só com filtro): mesma janela de `custoVistas`. No caso
  estável mede o filtro dos 16 pares; no vaivém mede também a alteração das
  posições e a montagem do índice. Ambos excluem serialização e transporte.

- `provaSala` e `provaSalaKcp`: gravação de percurso, convite, largada,
  portão do espectador, troca para a temporada, retomada e saída do criador.
- `custoProvas` (somente com filtro): 16 perfis e mesmas janelas de
  `custoVistas` abaixo. Em cada ciclo, faz a atualização do domínio no host,
  passa uma pose por perfil pelo filtro de comandos de prova e compõe
  as vistas de prova e temporada. A comparação com vistas independentes e
  o SHA-256 dos respectivos JSONs ficam fora da janela medida.
- `saques` e `saquesKcp`: o host autoriza três fontes da cena para dois
  jogadores e mantém um observador. Verifica o conteúdo e a ordem por perfil,
  a coleta, uma desconexão com retomada e a expiração em TCP e KCP.
- `vistas`: 16 destinatários sintéticos, encontro privado, empate na Orla,
  revanche, trocas de fonte com a mesma contagem e encerramento. Registra
  SHA-256 dos envelopes completos do CostaWire, com JSON da bancada.
- `custoVistas` (somente com filtro): mesma cena e hash, mediana de nove lotes
  de 1.024 ciclos após aquecimento. Isola o tick de parkour e a composição das
  vistas de parkour, encontro e saques. O hash inclui a serialização, mas ela
  e o transporte ficam **fora** das janelas de tempo e alocação. Para A/B
  mantenha esta bancada nas duas revisões em Release, `DOTNET_TieredCompilation=0`.
  Não mede o custo de uma partida, o heap residente nem FPS.

- `retratoHistoria` e `retratoHistoriaKcp`: duas execuções privadas de
  `cl2_03`; guardas e retomada sem alterar a cópia que o cliente conservou.
  `projecaoHistoria` compara os JSONs de 16 perfis com cópias independentes,
  inclusive depois de falha, retentativa, troca de etapa e gravação.
- `custoRetrato` (só com filtro): mesma janela de `custoVistas` para a
  composição individual no host com zero e três guardas. Não inclui o tick de
  campanha, a serialização, a gravação nem o transporte.
- `custoHistoria` (somente com filtro): mede a mediana de 9 lotes de 8.192
  atualizações do host, duas execuções pessoais em `cl2_09` após aquecimento.
  Verifica o avanço do tempo nas duas, sem alteração de etapa nem gravação.
  Mede bytes alocados pela thread e tempo do tick de campanha, **não** memória
  residente, renderização, rede inteira ou FPS. Para A/B use Release com
  `DOTNET_TieredCompilation=0` na mesma máquina, mantendo a bancada nas duas revisões.
- `historia`, `historia4` e `aberturas`: adesão no diário, não participantes,
  comandos antigos, votação e saída da sala durante a cena, contatos,
  decisões individuais, queda/retomada, falha, retry, expiração, falha de escrita
  e encerramento de autoridade. A duração vem dos planos YAML de 16 aberturas;
  a suíte não reproduz vídeo/áudio.
- `liberdade`, `imperio` e `queda`: em dupla do capítulo 1 ao 16 por três rotas,
  com papéis no Grande Golpe, tentativa de final indisponível e releitura do
  livro por capítulo. Injeta-se a observação do carro e do comboio, a baixa
  de cada guarda no domínio e o fim da perseguição, não o resultado da missão.
  Seguem reais a máquina de estados, o embarque do passageiro, os comandos
  e o processamento da recompensa. Não há direção nem combate físico na Unity.
- `udpNoray`: executa o laço real de recepção UDP em loopback com dois canais
  KCP, uma origem não anunciada, fragmentos incompletos, grandes, reordenados
  e duplicados. Confere os textos após reutilizar o buffer e fechar a sala.
  Não se conecta ao serviço Noray.
- `custoNoray` (somente com filtro): compara a alocação gerenciada da thread
  entre `UdpClient.Receive` e a leitura do jogo, depois do aquecimento, em
  4.096 datagramas locais de 1.200, 4, 80 e 28 bytes alternados. Não inclui
  o envio nem a remontagem e não mede RAM residente ou FPS.
- `protocolo`: a pose completa e a compacta usam o mesmo receptor e a mesma
  versão. A comparação de bytes vale para o JSON desta suíte, não para a Unity.
- `linklauncher` e `argslauncher`: o painel processa os links de sala colados e os
  argumentos de abertura, inclusive na segunda tentativa com senha. Só o contrato
  local: relógio, argumentos, sincronização externa do nome e função de conexão
  são controlados. Não abrem o launcher, nem usam MPS, contas ou serviços remotos.
- `carona`: motorista e três passageiros, quedas, troca de banco e saída.
- `retomadaporta` / `retomadaportaKcp`: duas quedas e retomadas do mesmo banco,
  com a porta temporariamente ocupada pela saída de outro passageiro.
  `concorrenciaporta` verifica que outro ocupante pode tomar o banco e que um
  pedido manual cancela a tentativa. `limitesretomadabanco` e a variante KCP
  excluem o par sem vínculo e a retomada após o prazo original.
- `ejecao` e `alturaonline`: piloto e garupa com uma lateral obstruída e pouso em
  plataforma elevada. Injeta-se a folga de colisão, não a escolha da saída, o
  impacto de pouso, a decisão de preservar o banco ou a replicação.
- `equipeprivada` e `retomadasocial`: dissolução e recriação de equipes,
  reserva para ausentes e intervalos de chat, sinal e convite após a queda.
- `liderpublico`, `liderpublicoKcp` e `limitesliderpublico`: recuperação do último
  líder de um grupo aberto sem política explícita. Saída voluntária, reserva
  expirada, nova política privada e o limite de quatro membros não são revertidos.
- `retomadaconvite` e `retomadaconviteKcp`: duas reconexões do destinatário
  preservam o convite sem renovar o prazo. Expiração, transferência de liderança
  e recriação da equipe não reapresentam o convite anterior.
- `retomadaKcp`: retenção de datagramas por 5,25 s após a admissão; confirma
  que o canal ativo não é descartado antes da primeira réplica.
- `entrega`: dupla, carga e escolta recuperadas no checkpoint, falha de escrita,
  nova tentativa e releitura das duas cotas.
- `entregalan` e `entregakcp`: queda da dupla enquanto o anfitrião segue na
  sala, retomada de internet aos 21 s e liberação após abandono em ambas as redes.
- `equipe`, `equipeKcp` e `recibos`: retomada antes do líder, identidade
  substituída por apelido por plano, extração de quatro integrantes, saldo
  cheio, falhas de escrita, conciliação e plano antigo sem recibo de apoio.
- `vistasPlano`: quatro equipes com mudança de revisão, comparação com a
  vista avulsa, destinatários e intervalo de PIT, inscrição em encontro.
  SHA-256 dos JSONs das vistas e dos pacotes do impulso e efeito.
- `custoPlano` (só com filtro): mesma janela de `custoVistas`, mede em
  separado o filtro de PIT por pose, o de encontro na troca de roupa e a
  observação e composição das vistas das quatro equipes. Não inclui
  serialização, transporte ou gravações em disco no trecho cronometrado.
- `sprint`, `circuito` e `tempo`: portões, desistência, reconexão depois da
  linha, pódio e próxima rodada. As posições dos carros são controladas.
- `resultadoorla` e a variante `resultadoorlaKcp`: reconexão preserva chegada
  oficial durante a corrida e no pódio; ambos podem votar em revanche.
  `limitesresultadoorla` e a variante KCP mantêm abandonos e placares expirados fora.
- `revanchependente` / `revanchependenteKcp`: o segundo voto chega durante
  a queda; o consenso só abre a revanche quando ambos estão aptos no jogo.
  `revancheexpirada` e sua variante KCP não iniciam após vencer no lobby.
- `kcp30`: carona em 30 ms/1%; `kcp100` e `kcp250`: entrega em 100 ms/5% e
  250 ms/10%; `grupo` e `grupo250`: esquadrão, poses e 12 mensagens ordenadas
  em 100 ms/0% e 250 ms/10%.

Para filtrar, acrescente `-- carona entrega` ao comando. Para a matriz estendida,
use `-- matriz` (15 execuções: grupo nas três latências sem perdas e em três
perfis com perdas, mais três entregas na condição mais severa). Os cenários da
matriz **se sobrepõem** aos padrão. Saída 0 só quando todos os executados passam.
Há verificações independentes das referências Unity em `Tools/NetworkSmokeTests`.

## Alcance da simulação

Na rota KCP simulada, o convidado e o anfitrião usam o código KCP do jogo e um CostaWire
por extremidade. O serviço de descoberta e a rede UDP são substituídos por uma fila
em memória. A configuração e o limite de envio vêm de `CostaNorayRoom`; os laços
de transporte são reproduzidos no teste, sem abrir conexão com esse serviço.
O RTT informado é nominal, com variação de ±10% desse RTT em cada direção.
A perda é aplicada por datagrama, inclusive ACKs e retransmissões. O teste
informa o descarte efetivo, bytes KCP emitidos (sem IP/UDP) e quadros remontados.

O relógio de teste avança normalmente em passos de 50 ms nos cenários KCP
(250 ms durante a ausência da dupla em `entregakcp`). A fila é processada
a cada 12 ms virtuais. A espera de chat vai do envio até a leitura
nas três sessões. Os prazos, a ordem e as regras do jogo não são relaxados.
O TCP local ainda depende do agendamento real, e o tamanho do JSON pode variar.
Os resultados não medem ping, banda, taxa de atualização nem FPS de jogadores.
