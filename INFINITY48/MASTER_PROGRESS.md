# Infinity Swarm 48h

Início: 16/12/2026 às 00h51 (Brasília). Encerramento previsto da janela: 18/12/2026 às 00h51. As 48h são uma janela com retomadas; não representam tempo de computação contínuo.

- Base: `68fcd416e92e9c3eaf3e7388ee6319f0bd2f8502`.
- Primeira onda: 01–06, seis auxiliares GPT-6.3 Astra, esforço Persistente solicitado e aceito.
- Entregas desta operação validadas no início: zero. As três builds em andamento foram disparadas antes da operação.

## Primeiro lote aprovado

- Veículos: correção de capotamento no pouso solo em `7a9dd6b38da2011d71e5c815cee6344821c9fc64`, reproduzida em bancada nos dois lados. As seis frentes seguem abertas; este é o primeiro lote, não o encerramento da frente 05.

- Lote 05.2: capotamento sem piloto continua até a recuperação (`61becb14bd9bb2dde97a2f6019f3fbe8962043a9`).
- Lote 06.1: neblina e miragem se dissolvem nas bordas da área ativa (`59b714f22a744725e8ca05c753922b369ced013f`), sem novos passes. Três commits de código publicados nesta onda até aqui.

## 01h00 · novos lotes integrados

- 02: fechar entradas no quadro em que o personagem morre (`c41cf2cbe4a4088ccec2b94a3dc23faf7dc8fa23`).
- 04: acumular bloqueios de pedestre por trecho de rota, independente da taxa de quadros (`f1a168af261873ed067091a7502ab843962e9012`).
- 03: usar a cadência efetiva do Android para calcular pressão de NPCs e trânsito (`1c9eaa28796fb1cf41e817da25e60da4b7f7cd53`).
- Sete agentes únicos iniciados; 06 finalizou a primeira revisão e cedeu a vaga a 07, destruição ambiental. Seis concorrentes após a substituição. Seis commits de código na main nesta operação até aqui.

## Próximo lote integrado

- 05.3 `85bda316fbc2cec4313e0423ff8422224fa64326`: encerra incêndio de veículo tomado no trânsito em solo.
- 02.2 `20e8273d76980ade9c33050886e8c228c3e59633`: dano fatal fora de contrato agora entra no fluxo de morte/hospital, sem alterar autoridade online.
- 03.2 `410a6e40681e14049c0b56f166b8f9384f241b19`: reaproveita memória das janelas em sequência na coleta do Android. Nove commits de código integrados até aqui. O patch de save não está na main.

## 01h10 · seis novos lotes

- 07: concreto restaura cor/alpha e bloco visual (`c397c4d4d1fc5c0e22e722ffbad9bcd0576f89ab`).
- 04: mais duplas de pedestres têm vez e diálogos pausam em emergências (`262596c5735e3071b3bcd353a31dcb837ce986a8`).
- 03: laudo Android rejeita medições incompatíveis (`efe10aadc7a7a1d95305c47b29067293664ef32a`) e adaptativo reconhece lentidão contínua (`ae3050db1c98fae23fd5e12e5dfa13b47195d2de`).
- 08: chat/troca de banco não conflitam com o remapeamento (`70be2d3fe3dc9e2644dc80f5dc044de271569cd4`).
- 18: validador reconhece nome URI no APPX (`f70019d97132687f6d68012322a86c657aead8dc`). Nova Xbox #64, run 49715667464 explicitamente autorizada pelo pedido anterior; artefato novo pendente. Total: 15 commits de código e 12 auxiliares únicos até aqui.

## 01h13 · tela dividida, controles e passadas

- Quatro commits a mais na main: retorno de postes/árvores não interrompe a visão do P2 (`7f790539924cbfd0cbaef43c4f60cfe14ea7d331`), recuperação de colisor de poste sem Rigidbody (`6853a196b5eb8e7670c841084135ea22bbab5126`), conflito de teclas legado não contamina outra ação (`339a8be01ecad01f820b85817e0f84fbda3a2aa1`) e caminhada/corrida preservam fase dos pés (`c410fc4d1abbb02d6ae470c2cddd5228ce8754dc`). Total: 19 commits de código.
- 11 iniciou multiplayer, elevando a 13 auxiliares únicos (seis concorrentes). Builds: Windows #61 passou no commit de otimização anterior à Infinity48; Android #62 e Xbox #64 ainda em execução.

## 01h14 · segunda rodada em andamento

- Agachamento corrige apoio indevido do pé em fase aérea (`b3bd5f284c0abcb50d7037405eebfee7a17d6983`).
- QA conserta teste da fala do cais sem depender de comentário (`700ae699a683ce6fea1e35b19ab5f52dcb5a0771`).
- Pacotes evitam material privado/links indevidos (`891cd133ffa3ae39788d46116ebfbe4fd8e2311e`); wrappers Bash respeitam editor relativo escolhido pelo usuário (`d654dfedb7caf026f35e25c821919f06309bc744`).
- Carregadores CLM2/CLV1 usam vista temporária do TextAsset quando disponível (`6ac811cca0e54b576d53cf9548307c139d2526ad`). Conteúdo intacto na comparação de bancada.
- 24 commits de código integrados (incluindo QA/CI). 16 auxiliares únicos iniciados; 15 áudio e 17 integração ainda faltam iniciar, sem ultrapassar seis ativos.

- Multiplayer 11.1 em `2b75a4c61123858b96bc9d9d4236dfd5acb0017b`: esquadrão sobrevive quando integrante volta primeiro ou líder remanescente cai. Total: 25 commits de código/teste/CI. Android #62 falhou ao resolver AGP após IL2CPP, 03 retomou investigação. Sem APK novo.

- Multiplayer 11.2 `ec2906641c1ee9f7828a3bd0da73c631a72c28a3` limpa encontro privado só ao dissolver o esquadrão; 11.3 `18c2ec57e0c0451a2648befc85c9e27ab061d3f3` limpa marcador antigo após troca confirmada. Hardware 10.2 `20cd36616e87ff761417da68a187a496dad72651` escreve o mip inicial do pneu diretamente, comparado sem mudar pixels. Total: 28 commits de código/testes/CI.

## Checkpoint de 30 minutos

As 18 especialidades foram mobilizadas em ondas de até seis GPT-6.3 Astra / Persistente. 30 commits de código, testes e pipeline na main, sem misturar os commits de checkpoint. Lotes novos: GPS no toque (`c438481310441a4fe6e0159c695fd48aaee5b97f`) e prazo correto para táxi/entrega (`751e2071ff535b24841b1dc31507a04ac43e9849`). É tempo de janela decorrido, não soma de computação.

## Após a primeira meia hora

- Novo: analógico/gestos herdados do mapa (`a4eb0e2ca1f8d97092fecbbb883d65da4ca56993`), dica correta de serviços ao dirigir (`c55c88376c1d9abd2e1a59fc122feb8f37122711`), tolerância a falhas no clique/rádio e em passos (`8b3ecd387ca564ce8c13695cb2c047e0e92f0bd2`, `63180b52148e7350b9b3fe094df62f0c1db418a5`).
- Android pré-resolve AGP oficial antes da Unity (`b2f5e54c977bdb8676885086b5815ce8e5bce19e`); Android #65 run 49717749726 já disparada por autorização anterior. Ainda sem APK nesta revisão.
- Contêineres do cais com corrugação e trancas assentes (`751399d6dd60172569a9a276f173100d9daa3a3e`); fallback leve de névoa cobre objetos antes do far clip (`e31c16a7a32d8ede1fc4614789720d7ad757ccb6`).
- Total: 37 commits de código, testes e CI excluindo checkpoints. Windows #61: ZIP da base anterior. Xbox #64 e Android #65 em andamento. Save ainda retido para rever host/migração.

- 40 commits de código/testes/CI. Save e migração publicados juntos em `1a9aa5b593984c9f8b4d8e2e137b02ceca9e2d76` após duas revisões independentes da recuperação; 11/11 de migração, 71/71 sessão. Banco de efeitos preserva vozes se síntese falhar (`6ea61b14905fde582afd68da878376ddc5201ab4`), alertas mudos não abaixam trilha (`0adafff25eb04620c6e9da28f138693bf7312ca6`).

- 42 commits de código/testes/CI. Saldo solo utiliza R$ e idioma do jogo, com margem segura (`6c40ad2394f00730d234f7f62c93e81d46a61004`), saída de emergência offline procura espaço junto ao veículo, depois entrada oficial do mapa (`f62fd009aaf3b7cffc416306b4d707674a80e04f`).

- IA 04.3 publicada em `a7ead27b3e544ab2e142b60251b545ffd1965ea9`: pedestre não some quando o sistema não encontra retorno local seguro. Total: 43 commits de código/teste/CI. Android #65 falhou cedo com 429 do Maven Central; 03 investiga filtragem de dependências para o repositório oficial sem novas tentativas idênticas.

- 50 commits de código/testes/CI integrados: contêiner UV (`f705f795c552feeadc3ac6ac5d452bdd824eb04b`), hitbox da campanha solo (`d76570b74fe9e7320010caf35e3ee364282937f7`), pausa curta no mixer (`dd483ef076212d03a6403f7836c456d615306cb6`), fixture migratória (`46493e45991f4719c18ae513f1534dfd5ff1def8`), aviso de slot provisório (`d907158863755506e1e0b81ef75e7faa3a8f732c`), evacuação host (`10c2c81defed89268bb3ba307bff2252b88d0794`) e política Gradle (`c8352fbf9eaa264c34cb416092133edd6fcb820e`). Android #66 run 49719299830 na última revisão indicada, sem artefato ainda.

- 51 commits de código/testes/CI. Atalhos de teclado G/J/0 remapeados não disparam mais ações duplicadas (`858f0fbe3cade3584a9c8c8329f1099170ea23c4`).

- 52 commits de código/teste/CI. Destruição reaproveita blocos de material (`cd75a1d7789c5c0e7ab77f8949d88cd5b332ada7`). Xbox #64 passou empacotamento e validação, artefato 16963860480 já entregue (fonte f70019d, não main atual); Android #66 continua em verificação.

- 53 commits de código/testes/CI. O lote de corte apenas reutiliza planos quando câmera e matriz são idênticas (`8d3da6dd6fcdc66e535d43debcaba5f0de5888c4`). Android #66 passou a resolução oficial e começou a compilar; sem APK confirmado.

## Nova atividade solo

- `9522626821f1f691d15ef949625c22ee74f32802`: estacionamento de precisão no Calado, Antutu e Vice. Entrada no corredor de garagem pelo Diário, duas vagas existentes, 50 s, carro inteiro dentro das faixas e 1,25 s parado em cada. `d970b2d87c272d03e0f7b4a44ac1ca41e36ba093`: recompensa informada em R$ conforme idioma. Total: 55 commits de código/testes/CI; 18 auxiliares únicos em ondas.

## Rodada 01h45–01h53 BRT

- 62 commits de código/testes/CI, sem contar checkpoints. 61d726d9ffe8e328909955e52cf7cb81a302f876 e 7a181ab60e9fb8d1f3e8ec74c6b15a0f5717d762 silenciam a ambiência urbana em transições e suspensão; 652b9953b951fbe2e3c9291bd5b3b8afac65d45a / 45acf62230add181f72cd21c2962f32210e1d948 controlam o vento da Vila sem quadros de áudio incorreto na abertura ou retomada. e66e6fed8285790e96bcd3840db98910001698bd retoma rotina de pedestres após o caminho do abrigo permanecer bloqueado. fba884adae463da49339aa2df21c428e019313f1 melhora botão Voltar e foco no Diário. Casco da missão de Dona Luzia remodelado e verificado visualmente em Blender: 0ff82285e0b5cb263a19ab56570e53da3e1b7c1a. Android #66 ainda em compilação neste check, sem artefato.
## Rodada 01h54–02h00 BRT

- 67 commits de código/teste/CI (fora checkpoints). 9230a5c2590ced0e44988942eb22cccc31b907d8 restaura exposição quando a superfície do fotômetro se perde, sem mudar o caminho normal. 3bf6018433bf4c8fb0730ac4f93a77f250ddb3f2 evita reler malhas e seus limites durante cada lote; 43387d7f5533334c0a5bae38ab248b59f1c4f8db registra teste A/B reproduzível. 8da1d2d8c3214e913e3db001d79a0c60fbf0f10c retoma convite de equipe válido sem renovar prazo ou aceitar um vínculo invalidado. 4a7b7fe347b482d78ea6e4c9a2bc1b8d94d92234 dá diagnóstico preciso da tentativa de salvar, sem mudar pagamentos nem estrutura do save. Android #66 continua na Unity no último check; Windows e Xbox já entregues nas respectivas revisões anteriores.
- Check 01h59 BRT: 69 commits de código/testes/CI. `5cbb352ddea3b75778a914b59a066a60da274f34`: freio em ré preserva o último deslocamento ao contornar parede. `554abecf4f2c054a1744e79580bebbfb2cba22d6`: joystick/câmera mantêm posse do gesto por dispositivo. O checkpoint rotulado 01h54–02h00 foi gravado às 01h56; o título de rodada não é tempo de execução.
- Rodada 02h00–02h05 BRT: 74 commits de código/testes/CI. PTT por toque mantém o dispositivo que iniciou (`3606fac`); recorte da tela libera gesto mesmo se já redesenhou (`5fffbab`). 913b9e55e15c9b648ccc98edb82e19e48ff39684: motivo do serviço pendente aparece sem supor que nunca foi pago. cee6fdb2cdfada46e5a6922d3529dbda1e80bf85: passada acompanha a aproximação à porta. 34d7e040f78099603862b91e8b8ac070d7c16016: falha solo por atingir aliado trava ações no mesmo quadro.
## Rodada 02h06–02h13 BRT

- 80 commits de implementação, testes e CI, além dos checkpoints. `14d910a` protege a restauração do cenário se uma peça já foi descarregada. `5398850` libera a Trilha da Maré solo pelo passeio de Calado, após eliminar o bloqueio da rota antiga. `9a418cb` mantém o controle original no remapeamento. 976b9c42437cad2ccc2c13b261409803db061b53 / 1111c710577ff9b3a0b23f5c3b4fd54fbeb33926 impedem retomada de sirenes antigas em foco/pausa/menu. d53268033e8f614b5a3c5ffdf2fefc6783be36c9 dá contraste à placa da Corrida Noturna em Antutu.
## Checkpoint 02h15 BRT

- 83 commits de código, testes e CI. 53b7bdd178d7869180683359a5b21080560c22ca: se um carro sai de um encaixe sem avançar, a mudança da posição do colisor não passa despercebida. dfe8e7859de7dd7398136e0d909a41ce295ce425 / 0cd24983b4a6806cdb54e876e0668a818463284a: o benchmark distingue travamento medido de dado ausente e não certifica ganho se a qualidade observada piorou. Nenhum ganho de FPS foi atribuído a estes testes.
## Rodada 02h18–02h22 BRT

- 88 commits de código, testes e CI. d222b4467122e48f71b691b5cd73555434856c76 preserva sincronismo do colisor sem varredura em mero desencaixe; a9a8dc4a3306ccffef33c51b9590bb2a9303b2d0 versiona o canário. 345cf47d2cf7c98cdca6152cb4877b29b13afcca verifica terminação e CRC do pacote TAR Linux antes de publicar. d41cd6b199eb02280fe54979555cd6092890e393 preserva o último líder público quando reconecta dentro da reserva do host. 23995727ec5ad376293d5d123dc382fa1a0a2faa documenta e reproduz assimetria gráfica P1/P2 sem mudar produção.
- 89 commits de código/testes/CI. ec24378e9fa0ddbf23fd6c5cc2bfb43be35090ed preserva P95/P99 e pico quando um quadro longo documentado atrasa o carro; o par ainda é inelegível para certificar A/B.
- 91 commits de código/testes/CI. 16040e9050e095b91a025e7a8cec5218f82735ae preserva o endereço da agenda nas tentativas de navegação e tenta alternativa no mesmo conjunto; 611ded8eae6b3ea66d79b9a3dedfc9dbc246c277 guarda a prova A/B reproduzível.
## Rodada 02h26–02h29 BRT

- 94 commits de código/testes/CI. a9c7f4051029dc92513135d0ff837f08ee673ae2 manda o pedestre avaliar outro abrigo só quando perde proteção confirmada em chuva. 7216b34f8cc84b3425cfdf7e4a90375dba3a4a92 guarda 24 casos reproduzíveis de versões de save, sem mudar produção. 4b8563fd027b95bbb43af548f0b2e6535ef77249 reduz folga do último vetor de fontes da navegação sem alterar as fontes.
- 95 commits: 1769ef8c449302ae914fc11a387208b50e752e8c conclui a pose de aterrissagem do P2 antes da passada, sem mudar física, câmera ou entrada. Retorno normal após uma pose terminal; novo salto interrompe na hora.
## Rodada 02h35–02h41 BRT

- 96 commits de código/testes/CI. 411543c65361693b91289343a3d10a9f11891c89 pede confirmação antes de encerrar tela dividida; opção segura é a inicial. Android #66 terminou com sucesso e [APK em ZIP](https://github.com/mibel10/CostaLivre2/actions/runs/49719299830/artifacts/16966042491) entregue às 02h36. Isso encerra só a tarefa separada de builds.
## Retomada após reinício do computador

- 02h52 BRT: a nuvem voltou com /tmp vazio. Main e o painel foram verificados em e4af6a1 (96 commits de código/testes/CI), e o APK Android já entregue não foi afetado. A cópia de integração foi restaurada limpo via Git. Não houve 48h contínuas de computação.
### 03h00 BRT — 101 commits de código/teste/CI integrados
A fila restaurada após o reinício foi publicada na main; nenhum patch dessa fila foi perdido. Áudio de NPC reciclado, restauração de banco após liberação da porta e saída do replay pela pausa revisados pelo QA independente. Também restauramos a bancada de eventos e melhoramos o diagnóstico de pacote Linux truncado. As builds entregues seguem sendo de revisões anteriores; nenhuma nova ação disparada.

### 16h20 BRT — 104 commits da operação integrados
O limite de prévia interrompeu os agentes durante a madrugada; o trabalho foi retomado em ondas no mesmo Astra 6.3 Persistente. GPS e áudio da banda, restaurados e revisados, publicados em conjunto sem sobrescrever alterações do usuário até `fc68993`. GPS retira marcador antigo após falha; áudio não carrega notas antigas e não toca nota 0 na saída no mesmo quadro. Sem novo disparo de build, sem Player.

### 16h44 BRT — 106 commits da Infinity na main
O usuário sinalizou que concluiu as mudanças feitas em paralelo. Após conferência, publicamos o par da revanche da Orla (`7d55683`, `75b9d58`) sobre `9c2457f`: preserva a chegada e reconsidera o voto somente quando os dois voltam aptos antes da expiração. Os cinco arquivos alterados pelo usuário permanecem byte a byte intactos. Nenhuma build disparada.


### 22h03 BRT — maré contínua
A virada da meia-noite não desloca abruptamente a água: no modelo a 60 amostras/s, o salto baixou de 74,9867 mm para 0,0692 mm na altura e de 299,9467 mm para 0,2766 mm na faixa de espuma. A janela diurna não mudou. É matemática de bancada; sem Player, render idêntico de cena ou FPS medido.

### 22h30 BRT — polimento visual e regressões
`19f1eb2`: o tom selecionado na oficina chega aos faróis e à chuva. `ecf23bd`: horizonte com silhuetas variadas em Calado, Antutu e Vice. `da5c61b`: a água reflete a paleta do céu e do clima. `d28d022`: ondas e espuma mudam de velocidade sem reposicionar a crista ao mudar a chuva (0,450012 → 0 ciclos de salto na bancada). 76.744 verificações ópticas e 5 testes Python repetidos pelo coordenador. Sem Unity Player, captura de gameplay ou medição de FPS. As bancadas de rua e veículo receberam reparos isolados de código de teste.

### 17/12, 00h30 BRT — acabamento visual
A main já trazia as correções de névoa noturna (`22b7497`), para-brisa na chuva (`7804e67`), canteiros de Santa Luz (`0153f15`), exposição no túnel (`97e730d`), leitura do velocímetro esportivo (`50b7611`) e fachada Áurea (`3baa4b8`). As provas foram de bancada; nenhuma build de Unity ou medição de FPS nesta rodada.
Em `a6c6a89`, sombras locais passaram a escurecer por multiplicação, não por sobreposição de azul. No alvo HDR32, o passe anterior clareava 6.320/21.504 amostras com uma camada; agora zero. Penumbra e alfa do destino preservados na bancada. 26 testes Python, 12 variantes DXC em linear/gama (DXIL/SPIR-V/Mobile), 85.641 verificações ópticas de bancada. Nenhum teste em Unity Player, GPU física ou dispositivo.

### 17/12, 01h BRT — revisão integrada
Arcade Neon (`a800de6`): placa legível sob a marquise na prévia e duas portas preservadas. Sedã do trânsito (`3aa2c64`): cinco raios no LOD distante com a mesma contagem de triângulos; há custo estimado de 17,5 KiB de dados de quatro malhas compartilhadas. Cintilação ainda pendente no Player. Na main, reexecutados 16.384 quadros simulados em dupla, 11.968 verificações Orla–Porto, 173.577 de quadras e 71.746 de câmera; sem Unity/FPS.

### 17/12, 02h BRT — duas rodadas visuais concluídas
Poças `3e4035a`: reflexão suave com limite/pico conservados no shader de bancada. Tunagem `5926903`: fachada sem alterar acesso ou preço. Console `66bf17d`: visor acessível à câmera com os mesmos dois renderizadores. Estrelas `0288b1e`: franja de baixa resolução suavizada sem alterar posição e pico. Placa da Orla `ef961e4`: leitura mais clara com passeio e missão intactos. Retrovisores `ab2a7d5`: recorte ancorado à foto anterior, cadência não mudou. Validação com DXC, C# isolado, Blender ou geometria, não Unity Player. Sem builds, FPS ou custo de GPU medido.

### 17/12, 02h30 BRT — último lote da janela visual e revisão conjunta
Dissolução das camadas do céu `3d3057b`, cobertura da Linha 02 `486aa57` e placa decorativa do Sedã da Orla `f381a24` estão na main. Revisão conjunta em `f381a24`: 102/102 compilações DXC externas (céu, poças, marcas de rua, sombra de contato e retrovisor), 34 testes Python, 16.384 quadros de exposição em dupla com dublês, 85.641 verificações ópticas, 57.343 de condução e 71.746 de câmera. Não houve Player, imagem conjunta da cena, PhysX, dispositivo ou medição de FPS.

### 17/12, 03h30 BRT — revisão dos letreiros e do horizonte
Segundo passe manteve os fundos da Linha 02 (`f0eaa25`) e do Arcade Neon (`6c23940`) junto aos textos residentes quando os lotes da rua saem do streaming. Mantidos os acessos, o toldo e a cobertura; cada fundo acrescenta um renderer isolado, sem custo de GPU conhecido. Restaurado o teste dos marcos (`34f6a68`), sem mudanças de produção. Sete suítes de rotas/geometria/perfis passaram e as novas regressões rejeitaram os estados anteriores. Nesta rodada, 12/12 variantes DXC do shader de placas e cinco máscaras FreeType do fallback empacotado com 32 caracteres distintos conferidos. Horizonte 7.955, Luz 33.682, Fotografia 196.147, Avarias 34.821 + 157.953 checagens de quina, todas de bancada. Fontes efetivas no Unity/Wine, PhysX e FPS seguem pendentes.

### 17/12, 06h BRT — primeira onda de desempenho sem cortes visuais
Seis auxiliares GPT-6.3 Astra Persistente foram usados nesta onda: 03 cadência/óptica/desfoque, 04 moradores, 05 veículos, 06 galeria/clima/sombras, 10 streaming e 16 QA independente. Nenhum perfil gráfico, resolução ou densidade foi reduzido; não houve Unity Player, aparelho, GPU física ou build nesta rodada.

- 03: desfoque com 400 mil transições equivalentes e chamadas ao alvo 400.000→59.709; divisor da cadência reutilizado sem suprimir leitura de tela necessária; 350 mil passos independentes com os mesmos estados de óptica. Ganho depende dos outros leitores do quadro.
- 04: 4.147.200 estados de moradores idênticos em bancada. Em dupla de observadores, 227.030→130.119 consultas à distância; caso extremo sem ganho claro. Corrigida separadamente uma referência da bancada de regiões.
- 05: painel seco e parado evita 360 mil escritas de pose na carga simulada; chassi e rodas agrupam escritas (7.326.248→4.301.336, contatos injetados). Sem ganho de FPS demonstrado. Corrigida separadamente a bancada de campanha (modo livre/tutorial), não a campanha.
- 06: máscara conservadora fora da galeria: 300 variantes DXC e 1.990.656 pares RGBA iguais em llvmpipe com entradas sintéticas. Poças/sondas/sombras preservaram estados em QA; custo em GPU física não medido.
- 10: descarte prévio de fachadas preserva LOD/sombras; 2.100.000→904.754 consultas no ensaio da dupla. Fila preserva ordem; 283.240→70.870 leituras de câmera no ensaio QA. Arrays privados reutilizados depois da conclusão do plano; mediana de alocação de 2º plano 16.752→128 B, não consumo total de RAM.
- 16: cinco perfis Roslyn passaram em 433 fontes e 169 referências. Encontrou divergência preexistente na aderência perto do cais quando o núcleo do temporal supera o limiar de alagamento mas a chuva local não; candidato deliberadamente fora deste A/B por mudar a condução. Sem validação em Player.

### 17/12, 06h30 BRT — complementos de visibilidade e condução
Na revisão final da visibilidade, 13.630.368 decisões sem divergência em 69.341 vistas; guarda exata verificada a um passo de float dos 24 m. Em 4.800 atualizações .NET com 432 lotes, dupla 48,99→35,02 ms na réplica e 49,26→34,79 ms na segunda, sem medir Unity ou FPS. +144 B fixos e 0 B por passagem aquecida. Corte por câmera preservado.

Na condução, reaproveitar a pose após a manobra preservou 2.437.808 sondas e poses idênticas em 1.411.200 passos com contatos injetados. Poses acumuladas das três melhorias de veículo conferiram em 2.822.400 passos; leituras do dublê 32.442.008→19.543.760, escritas 33.600.128→19.076.000. Custo de CPU isolado melhorou na mediana, sem garantia de cauda melhor em todos os cenários. Embarque/sessões 11/11. Sem PhysX ou inputs reais.

### 17/12, segunda onda de desempenho — HUD, áudio e modelos
- HUD respeita os mesmos textos PT/EN e entradas. Em 240 mil quadros simulados, teclado 99.960→49.980 leituras de rótulo; a carga estável de texto + nitro (50 mil quadros) 14.000.000→0 B de formatação no dublê. Com destino, as posições de GPS foram idênticas; sem destino não se calcula projeção que ninguém desenha. Em 180 mil repinturas de dica, o acesso à frota caiu 195.778→128.268 e o Linecast 197.886→125.102, sem reutilizar o resultado ao apertar Interagir. Orla 76 ganchos; 1.975 verificações de controles com bancada restaurada.
- Áudio espacial evita consultas de filtro e regravações de pitch quando inalterados. Em 120 mil atualizações sem perseguição, o dublê observou 240.000→0 chamadas redundantes de Stop; no misto, mesmas 3.036 paradas e retomadas efetivas. A chuva estável regravou o filtro 120.000→1; PCM/nível/estados iguais na bancada. Oito testes Python de áudio e oito de sessão antes e depois; sem DSP/Player.
- Modelos mantêm índices compactos até o upload e leem blocos validados. A/B da varredura dos 85 catálogos: 1.702 malhas com parâmetros idênticos; 2.179.016 B a menos em alocações temporárias .NET. Também foram preservados todos os 71.680 pixels de mip base em três texturas (mural, placa e console), poupando 286.848 B por geração conjunta simulada. Não inclui VRAM, mip final pelo driver ou tempo da cena inteira.
- Cinco perfis C# passaram (434 fontes, 169 referências), sem builds, Unity Player ou FPS confirmado. Foco segue desempenho sem cortes visuais; garagem, mapa e builds não antecipados.

### 17/12, terceira onda — tela dividida, animações, rede e atividades
- Tela dividida e Último Depósito: 150 mil eventos, 1.178.804 comandos equivalentes em quatro culturas; posição e altura reutilizadas dentro do desenho. Referência .NET de cofre parado: 2.840→1.480→0 B por desenho aquecido das duas metades. Dicas de interação preservaram 180 mil desenhos e as consultas reais após movimento; sem mudança na ação ou no posicionamento.
- Animações: braços/pernas/olhar/dedos 24.576 casos e gesto de moradores 32.768 iguais. Na mistura, 120 mil quadros com fases e tempos idênticos, 104.374→57.933 escritas de peso. As poses necessárias continuam sendo calculadas; sem alterar cadência. Oito suítes do autor e cinco perfis Roslyn.
- Rede: cinco melhorias em preparação de vistas pessoais, fatias de interesse e retrato de campanha. Protocolo 51 e conteúdo verificado permanecem iguais; 224 envelopes sintéticos de 5.181.955 B e três séries privadas com os mesmos hashes. Na emissão completa da bancada (JSON do dublê + CostaWire), 416 B a menos por envelope em 44 processos; não houve redução consistente de tempo total. Os resultados de 0 B só se aplicam às projeções isoladas, não à rede. O teste vagasvisuais oscilou quando 16 perfis iniciaram juntos (limite prévio de conexões pendentes); o autor reproduziu na base e no candidato (5/6 em ambos), coordenação 8/8 em ambos no reteste isolado. Admissão não foi modificada.
- Serviços, comparsas, portas/elevadores e lojas: estados e prazos preservados. Baliza/passageira evitam até 1 milhão de escritas de ativação por 500 mil apresentações estáveis simuladas. Com 48 NPCs foram 200 mil→3.322 buscas de alvo no último lote e as mesmas 3.322 ações. Interiores: 20.290 consultas e 12.000 quadros em 11 prédios equivalentes; 176→4 distâncias em 16 posições da bancada. Lojas reutilizam relógio local apenas, sem mexer no UTC. Maré 50.904 verificações, Liberdade 180 estados/188 etapas, Vice passou.
- Compilação estática final: 435 fontes/169 referências, cinco perfis sem erros. Sem Player, FPS, build ou prova de tráfego real em aparelho.

### 17/12, 08h — marcas, partículas e controles de toque
O vencimento das marcas passou a dispensar varredura do pool até o próximo prazo; os parâmetros comuns a uma rajada são preparados uma vez. Repetição do coordenador e QA: 96.000 quadros, 893.788 partículas idênticas em ordem, marca, pose e duração (12/24 vagas preservadas); activeSelf 1.366.316→3.789 no ensaio das 24 vagas. Os controles touch reaproveitam só geometria exatamente igual e não refazem a varredura sem contato. Comparação de 150.000 passos preservou os eixos, as posses e 1.121.057 comandos de desenho do dublê, inclusive notch e mudança de altura no mesmo quadro. Interface 52.728 Android, 42.930 Xbox, 42.924 padrão; cinco perfis estáticos. Três alternativas de câmera foram descartadas por regressão em conforto ou terreno irregular. Sem execução Unity/FPS.

Preparação da decoração: uma só leitura da pose local por peça e mesma janela de 4 ms. Em bancada de 12.324 objetos, 7.901 lotes idênticos por relógio (quatro cadências, incluindo itens inválidos e transparentes); consultas 78.061→19.601, mediana .NET 11,175→9,257 ms em 32 passagens. QA independente checou quaternion de referência, escalas zero/negativas e progresso bit a bit. Não é tempo de inicialização do Player.
