# Aceite de O Preço da Liberdade

Os comandos abaixo partem da raiz de uma **cópia de teste** do jogo. Não usam GitHub Actions, não exigem contas de produção e não devem apontar para saves de jogadores. Guarde junto de cada evidência o commit (`git rev-parse HEAD`), o dispositivo, a versão da Unity, a plataforma e a data. Conte testes não executados como **pendentes**, não como aprovados.

## Ensaios locais sem o Editor

Use o SDK .NET 8 e Python 3. Os comandos retornam código diferente de zero em falha; não use `dotnet test` nos projetos de console.

```sh
dotnet run --project Tools/MareDeViradaSmokeTests
dotnet run --project Tools/MarePercursoTests
dotnet run --project Tools/LiberdadeSmokeTests
dotnet run --project Tools/SaveSmokeTests
dotnet run --project Tools/HeistSmokeTests
dotnet run --project Tools/CoopHeistSmokeTests
dotnet run --project Tools/VehicleSmokeTests -- Assets/HarborPrototype/Resources/Harbor
dotnet run --project Tools/QA/Varredura
python3 -B Tools/QA/Controles/validar.py
python3 -B Tools/HudSmokeTests/validar_ptt.py
python3 -B Tools/CampaignSmokeTests/validar_vozes.py --exigir-ativas
python3 -B Tools/CampaignSmokeTests/testar_recados.py
python3 -B -m unittest discover -s Tools/PerformanceSmokeTests -p 'test_*.py'
```

- [Percurso solo](../MarePercursoTests/README.md) usa o runner de campanha, checkpoints, ledger e arquivos transacionais, com posições e serviços controlados. Os dois nomes históricos «Mare» não significam que o teste esteja seguindo a campanha antiga.
- **Controles** importa o remapeamento, os trechos que decidem chat, banco, planejador e limite de FPS e a persistência de preferências. Gera teclado e relógio artificiais e usa System.Text.Json, não o serializador da Unity. Para cada limite grava em uma pasta temporária, encerra o processo e exige a restauração em outro processo. Não mede FPS.
- **Varredura** usa as regras reais de deslocamento com interseções em plano no lugar do PhysX. Para repetir com PhysX: em outro clone descartável, copie **apenas** `Tools/QA/Varredura/CostaProvaDeVarredura.cs` para `Assets/HarborPrototype/`. Crie uma cena vazia, anexe o componente a um objeto ativo e, em Play Mode, use o menu de contexto do componente → **Executar varredura de teste**. Espere «Varredura no Play Mode: 730 casos.» sem exceções. Não salve a cena no jogo nem inclua essa cópia no build.
- **Vozes**: o inventário inclui rotas antigas. A opção `--exigir-ativas` distingue lacunas ativas de entradas fora de uso; nenhuma inspeção de WAV substitui a escuta.

### Rede isolada

```sh
npm ci --prefix Server/relay --ignore-scripts --no-audit --no-fund
dotnet run --project Tools/QA/RelayLocal
```

O primeiro comando prepara o pacote `ws` da versão fixada no lockfile; pode exigir internet. O segundo inicia o relay Node.js do projeto em 127.0.0.1 numa porta temporária e encerra o processo ao terminar. Exercita mensagens binárias, convite, visibilidade, retorno e troca de anfitrião no transporte WebSocket, não os avatares ou o serviço público. Repetir com Node.js 24.

Para as [sessões](../SessionIntegrationTests/README.md), defina **MANAGED** como caminho absoluto à pasta Managed de um Player Mono compatível com os pacotes do projeto. Não redistribua DLLs.

```sh
dotnet run --project Tools/SessionIntegrationTests "-p:UnityManagedDir=$MANAGED"
dotnet run --project Tools/SessionIntegrationTests "-p:UnityManagedDir=$MANAGED" -- matriz
```

No PowerShell use `$env:MANAGED` se for variável de ambiente. Estes testes de sessão usam TCP local e uma rede KCP controlada em um processo. **Não** comprovam operação entre dois Players, internet móvel, crossplay ou capacidade pública.

## Validação no jogo real

Use o Editor indicado em `ProjectSettings/ProjectVersion.txt` e dois usuários de teste isolados. Guarde captura, log e resultado de cada caso, inclusive o primeiro desvio observado. Não promova uma evidência de Editor para Player ou de PC para celular.

| Frente | Roteiro e critério de aceite |
|---|---|
| Compilação | Abrir o projeto limpo, importar dependências e entrar em Play em `Assets/Scenes/HarborRun.unity`. Abrir menu, iniciar solo, voltar ao menu e entrar novamente. Zero erros de importação, referências ausentes ou exceções. Repetir no Player de cada plataforma disponível. |
| Física | Após a prova de varredura, percorrer a mesma rua e estrada nos dois sentidos, com curvas fechadas, postes e entradas estreitas. Sem atravessar obstáculos. Em superfície plana e reta, registrar velocidade com o mesmo carro, sem nitro, íntegro e com 1–4 pneus furados: tetos de 75%, 45%, 20% da referência e 10 km/h. Conferir frenagem, aderência, vibração, som, faíscas, carroceria e recuperação após o reparo. |
| Veículos | Dois participantes pedem o mesmo carro. Interromper a conexão durante embarque, desembarque e deslocamento. Bloquear o lado do passageiro. Após retorno comparar ocupantes, posse e posição nos dois Players: nada duplicado, sem passagem por obstáculos ou teletransporte. |
| HUD e mundo | Abrir planejador por F6 e pela pausa; no chat F6 não deve abrir outro painel. Com F padrão testar T para chat e H para banco. Trocar F por T e depois por H separadamente: Enter assume só o atalho deslocado quando livre. Testar com chat aberto e após reinício. Conferir relógio HH:mm, título único de Calado City, contraste dos marcadores, serras e limites do mapa. Repetir acesso à pausa por toque e controle físico. |
| Campanha e golpes | Terminar as 16 missões; variar escolhas 3, 7, 9, 12 e 14 até alcançar Liberdade, Império e Queda. Falhar, retomar e reabrir o save antes e depois de cada recompensa. Comparar saldo, inventário e objetivo: cada crédito ocorre uma vez. Testar Cassino do Mirante e Operação Mar Negro por mundo e planejador, em ambas as rotas, solo e em dupla; no porto conferir horário e consequência da destinação da carga. |
| Voz e áudio | Seguir [o roteiro de escuta](../CampaignSmokeTests/VOZES.md), alternar legendas PT/EN, manter rádio, tráfego e perseguição simultâneos e verificar foco, pausa, troca de cena e interrupção de fala. Sem diálogo residual, corte indevido ou perda da legenda. |
| Desempenho | No PC reiniciar em 30/60/90/120 e Ilimitado. Confirmar limite persistido, VSync desligado em Ilimitado e mesma trajetória/tempo com animação e câmera estáveis. Separar alvo de FPS medido. Para Android seguir [os percursos e comparação A/B](../PerformanceSmokeTests/README.md), mesmo aparelho e condições térmicas, preset e FSR idênticos; validar também os limites disponíveis no console. |
| Rede | Duas instâncias com versões iguais: repetir entrada e retomada durante missão, golpe e cutscene. Comparar relógio, objetivos, portas, vidros e danos; conferir que o pulo da cena exige consenso. Em laboratório, uma versão antiga incompatível deve ser recusada sem alterar o estado. |
| Saves | Duplicar um perfil antigo em diretório de teste isolado e preservar um original intocado. Registrar dinheiro, veículos, imóveis, itens, controles e decisões. Abrir a cópia, migrar, fechar e abrir de novo. Conferir que só a narrativa antiga reinicia, referências inválidas são descartadas e recompensas não se repetem. Restaurar o backup em uma segunda cópia e comparar o inventário. |
