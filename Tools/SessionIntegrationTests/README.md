# Integração local da sessão

Em uma cópia limpa do jogo, aponte para a pasta `Managed` de um Player Mono compatível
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

Para filtrar, acrescente `-- carona entrega`, por exemplo. Saída 0 só se todos
os cenários selecionados passarem. Os testes de rede independentes das referências
Unity continuam em `Tools/NetworkSmokeTests`.
