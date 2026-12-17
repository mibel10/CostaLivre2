# Astra 05 · Física veicular

- Estado no início: em execução, GPT-6.3 Astra / Persistente.
- Em execução: Isolar problema veicular e testar correção.
- Concluído: nada verificado.
- Pendente: Física veicular e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: confirmar ambiente e evitar sobreposição de arquivos.
- Próxima ação: Isolar problema veicular e testar correção.

## Primeiro checkpoint

- Concluído: corrigido o sentido do capotamento ao pousar derrapando, somente fluxo solo.
- Commit publicado: `7a9dd6b38da2011d71e5c815cee6344821c9fc64`.
- Arquivos: `Assets/HarborPrototype/CostaVehicle.cs`, `Tools/QA/Conducao/Bancada.cs`, `Tools/QA/Conducao/validar.py`.
- Testes: bancada de condução, 91/91 na integração; sem PhysX.
- Estado: em execução, procurando segunda regressão sem tocar multiplayer.

Lote 2 publicado em `61becb14bd9bb2dde97a2f6019f3fbe8962043a9`. Modificados: `Assets/HarborPrototype/CostaVehicle.cs`, `Assets/HarborPrototype/HarborRun.cs`, `Tools/QA/Conducao/Bancada.cs`, `Tools/QA/Conducao/validar.py`. 112/112 em bancada. Próximo: tratar carros do trânsito em chamas no modo solo, em commit separado.

Lote 3 `85bda316fbc2cec4313e0423ff8422224fa64326`: `Assets/HarborPrototype/HarborRun.cs`, `Tools/QA/Conducao/Bancada.cs`, `Tools/QA/Conducao/Frota.cs`, `Tools/QA/Conducao/validar.py`. 157/157. Encerrou a rodada e deixou saída forçada junto a paredes para outra frente.

Lote 4 `f62fd009aaf3b7cffc416306b4d707674a80e04f`: egressão solo checa portas, frente/trás e retorno válido; se zona inteira estiver impraticável, última tentativa usa o ponto oficial sem prender controle. 733/733 com duplês. Não mudou host, ainda a verificar.

05.05 `5cbb352ddea3b75778a914b59a066a60da274f34`: sentido do integrador mantido na sonda fallback após velocidade zerar. Regressão reproduzida em 48/1.213, corrigida. Sem mudança de tuning ou teste físico.
53b7bdd178d7869180683359a5b21080560c22ca: quando CorrigirEncaixe altera a pose, o chamador recebe o sinal correto; preserva a referência para sondas e rodas. 1.661/1.661 em dublês, sem medição de PhysX.

22h11 BRT: faróis da oficina deixam de mostrar uma cor na lente e outra na pista/chuva. Cores da lente e facho calibradas com a luminância anterior; material, facho, alcance e regras do perfil fraco mantidos. A/B de dublês 81.655/91.313→91.313/91.313; prévia sem mudar hora 2/6→6/6. Sem User Player. Próximo: lanternas de freio respeitando redução de movimento, e bancada de condução.

### 22h55 BRT — lanternas
As lentes existentes respondem ao freio e à inversão de marcha do motorista local, também de dia e sem projetor adicional. Redução de clarões e avarias se aplicam. Limpa o sinal em pausa, perda de foco e troca de veículo. A/B de bancada: 4.363/6.076 → 6.076/6.076; coordenador repetiu 33.682 verificações de luz. Cinco perfis C#, 10/10 rede, sem alteração de protocolo. A resposta do pedal não é replicada remotamente; falta teste visual no Unity. Próximo: comparar reflexo e intensidade à noite em Player quando houver ambiente.

23h: no para-brisa CLV1, a chuva usa a normal externa, inclusive olhando de dentro, e reduz o véu em ângulo rasante. Nos 24 modelos ensaiados a visão de fora e a seco ficou igual. Prévia sintética do Sedã: contraste da marca 0,610→0,624 no leve e 0,393→0,437 com sonda forte. DXC: +6 instruções intermediárias SPIR-V e +7 DXIL no fragmento; sem amostra, passe ou material novo. Não é medida de tempo de GPU. Vidro comum, lanchas, filete e versão opaca distante não recebem a alteração.

23h46 BRT: painel compacto desvia do volante em seis esportivos. Raster de bancada: 574/864 → 864/864 poses com indicador visível e folga de pelo menos 9 mm no vidro nas malhas ensaiadas. 53.304 checagens de condução repetidas, sem PhysX/Player. Nenhum objeto ou material novo.

### 17/12, 00h41 BRT — sedã do trânsito
- A distância, o aro do Sedã Lite virava uma tampa prateada. O LOD agora reaproveita os cinco raios frontais do CLV1 e fecha o fundo no passe da borracha. Não altera a malha próxima, oficina, prévia, viatura, física ou protocolo. Se a geometria não couber no perfil, mantém o LOD original.
- Arquivos: CostaAroDistante, CostaContornoDePneu, CostaOrlaModels e CostaVehicle em Assets/HarborPrototype; Tools/VehicleSmokeTests/Program.cs. Patch para integração sobre 3baa4b8; o hash publicado pertence à fila do coordenador.
- Bancada: 57.343 verificações de veículos (24 catálogos) e cinco perfis Roslyn. Dublês de montagem: 12.192 verificações, 192 combinações e 2.000 sedãs após aquecimento sem duplicar malhas. Mesma contagem distante por carro (8 renderers, 640 triângulos), 4 malhas compartilhadas adicionais por catálogo lite de sedã, estimativa de 17.952 bytes de vértices e índices antes dos metadados. Liberação dupla e catálogo truncado exercitados.
- Raster isolado: 252 vistas sem vãos internos no novo LOD. Erro absoluto médio por pixel frente à roda próxima diminuiu nos 528 pares controlados de dia, chuva e noite. Em outro ensaio com borracha escurecida e redução para 8–24 px, 6/2.112 comparações pioraram até 0,000015 em luminância linear (noite com chuva a 70°). O miolo distante continua mais escuro que o disco próximo.
- Próximo: verificar cintilação em movimento e mistura dos LODs no Player, inclusive em tela dividida e Android. Sem medição real de FPS, GPU ou agrupamento de chamadas.

### 17/12, 01h10 BRT — console dos esportivos
- O LCD central era um cubo sem grafismo suspenso 2,9 mm acima de outro bloco e fora da câmera de condução. Um túnel moldado a partir do piso apoia o LCD fosco com grafismo estático, mipmaps e emissão discreta. Mantém câmera, luzes da oficina, tráfego, colisores, vidro, velocímetro e lógica de jogo.
- Arquivos: `CostaConsoleDeBordo.cs` e meta, `CostaVehicle.Cabine.cs`, ciclo de vida em `HarborBlockout.cs`. Patch na base `3aa2c64`; não publicado nesta frente. A mesma variante URP Lit já usada nas luzes; 2 renderers → 2 e 24 → 22 triângulos, sem passe, Light ou atualização por quadro nova. Duas malhas, uma textura RGBA32 e um material compartilhados por cenário. Estimativa de 12.464 B em dados de textura/malhas (com mipmaps, sem metadados ou alinhamento do motor). Nenhuma duplicação em 2.000 montagens nos dublês (2.044 verificações).
- A/B independente da URP: seis esportivos × CLV1 integral/Lite, recortes de PC, Android, oficina e dupla. A 81°, enquadramento central, tela visível 0% → 100% nos recortes comuns, e 0% → 97,3% na dupla lado a lado em 4:3. Com aproximação apontada ao LCD, 1.728/1.728 comparações melhoraram, inclusive 55°/65° simulados. Nenhuma nova obstrução em 8.856 raios de corredor frontal e 1.920 de instrumentos. A amostragem de 22 posições do limpador não cruzou o LCD. Contraste linear estimado de noite com chuva 1,00 → 3,40 na imagem inteira, 1,56 em 8×4 px. Sem comparação de tempo de GPU.
- 57.343 verificações de condução, 71.746 de câmera e cinco perfis C# sem erros. Testes são de bancada; ainda falta visual em Unity Player, sobretudo cena molhada à noite, transição da porta, ajuste da luz de cabine na oficina e Android no preset leve.

### 17/12, 01h40 BRT — retrovisores em movimento
- Um plano em movimento era amostrado com a posição mundial atual, mas a matriz da foto anterior. O quadro deslizava no vidro e podia voltar ao acabamento estático antes da próxima captura. A projeção agora inclui a pose do vidro no mesmo instante do render target e usa UV do quad fixo (inclusive se o renderizador agrupar vértices). Fora da captura, a cor estática continua rigorosamente igual. Não é uma reprodução do estado mais recente do mundo: a paralaxe continua antiga até a próxima captura.
- Base `66bf17d`; `CostaMirrors.cs`, `PlanarMirror.shader`, validação em `CostaPolishValidation.cs`. Uma malha compartilhada de 2 triângulos, ~92 B geométricos antes de metadados; mesmo número de renderers, texturas, câmeras, passes, distâncias, cadências e resoluções. Não adiciona câmera específica do segundo jogador.
- A/B analítico, sem renderizar o jogo: 114.000 amostras de movimento e 760 casos parados idênticos; todas as áreas válidas do recorte capturado permanecem em B, contra 40,7–53,5% médios em A nas matrizes simuladas. 342 trocas de pose/janela parcialmente recortada não esticaram a borda. Pior erro FP32 no domínio testado a até 2.432 m: 0,001572→0,001204 em UV. A imagem esquemática noturna preserva a foto velha, que não precisa ser mais próxima da nova foto quando o carro já passou por um objeto.
- Dublês: 219 checks em A, 228 em B, ambos com 1 câmera de reflexo, 9 capturas e até 3 alvos (lado máx. 512; 1 alvo de 128 no leve/pressão). Troca a orientação da dupla e o veículo, mantém matriz/textura do slot até recapturar, volta ao acabamento estático durante falha e no desligamento. 12 compilações DXC (DXIL/SPIR-V/mobile): fragmento idêntico e +1 instrução intermediária de vértice no DXIL, SPIR-V igual. Cinco perfis C#, 71.746 verificações de câmera e teste de perfis visuais local.
- Pendente: Unity Player com o perfil leve e o alto, feixe de chuva/luz noturna, troca de orientação da dupla e ida/curva. Sem FPS, tempo de GPU ou teste em aparelho.

### 17/12, 02h08 BRT — identificação visual do Sedã da Orla
- A peça decorativa usava uma malha de espelho de 232 triângulos e ficava quase toda embutida: a face mais à vista do molde está em z=-2,2375 m, atrás do suporte CLV1 em z=-2,242 m. A placa de equipe fosca “ORLA” agora se encaixa no mesmo suporte; face a -2,247 m. É decoração, não matrícula nem instrução. A identificação do sistema policial, avarias, salvamento, multiplayer, posição de colisores e porta-malas permanecem iguais.
- Base `ab2a7d5`: `CostaPlacaDaEquipe.cs` e meta, `CostaVehicleEntrega.cs`, descarte em `HarborBlockout.cs`. Um renderer → um; 232 → 12 triângulos (12 → 12 se o fallback não carrega o molde). Sem luz, emissão, passe ou processamento por quadro novos. Malha, material e textura com mipmaps compartilham por cena; estimados 22.692 B de dados de textura e malha, sem metadados. Não contamos redução de RAM do catálogo, que ainda serve outros acessórios.
- A/B com o CLV1 real: 3.024 poses de Full/Lite e 450 raios por pose (seis valores de avaria, três lados, quatro níveis de para-choque e vistas até 58°); área central de leitura de 0% → 100% nas amostras. Friso visual, inclusive deformado e escalado, mantém pelo menos 0,1609 m de folga vertical. Corpo de reserva confirmado em 21 poses na geometria de bancada; moldura entra 4 mm na tampa. Letra estimada entre 7,1 e 16,1 px em câmera a 3 m a 480–1080p; a 12–24 m ela deixa naturalmente de ser texto. Contraste sintetizado no mip 32×8 foi 6,01:1 com luz diurna e 1,65:1 na noite chuvosa ensaiada.
- Cinco perfis C# sem erros, 57.343 verificações de veículos, 16.914 de perfis visuais; 2.036 verificações do ponto de montagem com dublês e 2.000 montagens sem duplicação de recursos, incluindo reabertura/fallback e descarte duplo. Falta inspeção em Unity Player, sobretudo de noite na traseira e em câmera dividida; não é medição real de GPU/FPS.

### 02h30 BRT · revisão cruzada — cabine de veículo leve do tráfego
- **Base:** `f381a2499983fff05035b1d9521b8baa6d5b07e3`. Carros do fluxo usam `traffic:true`/sem volante detalhado tanto no trânsito solo como na frota compartilhada. O P1 podia assumir um desses veículos e ativar a primeira pessoa: `OlhoDaCabine` lia o pivô inexistente durante entrada, troca de vista na marcha ou enquadramento. Corrigido: volante e lente compartilham o ponto autorado por tipo; um pivô real, se presente, continua prevalecendo.
- **Escopo:** só `CostaVehicle.cs` além deste registro. Sem novo renderizador, material, pivô em cena, mudança de modelo ou de entrada/saída, rede, dano, ajuste gráfico ou regra para P2. O P2 continua a pé; recortes de dupla são verificação geométrica da lente, não volante para P2.
- **Prova:** A/B .NET com os métodos efetivos extraídos e dublês: 696 ocorrências em A (660 referências realmente ausentes no dublê e 36 referências destruídas simuladas), zero em B; 15.948 verificações, 12.672 amostras entrada/saída, 47 guardas negativos. Doze estilos, câmera já em movimento, pirueta do veículo após saída, motorista solo/online e passageiros sem cabine. Lente do modelo detalhado idêntica.
- **Geometria:** 27.300 raios em 24 malhas Full/Lite e no Sedan de reserva sem CLV1; centrais 300/300 livres até o vidro, limite de recorte 0,07/0,18 m, seis proporções (solo/dupla). 5/5 perfis de compilação C# (433 fontes e 169 referências, Windows/Linux/Android/UWP/GameCore). Sem Unity Player, PhysX, sessão real ou benchmark de FPS.
- **Em seguida:** validar na build com P1 dirigindo um carro da rua: entrar com opção ligada, alternar durante a marcha, sair e repetir online como motorista. Conferir enquadramento em um Sedã e uma Kombi sem atribuir condução ao P2.

### 17/12 06h BRT · painel dos veículos próximos
- Na referência de produção `ed55708`, mesmo com sol, o limpador parado e o velocímetro imóvel, a cabine recebia três escritas de Transform por atualização. Em `CostaVehicle.AtualizarPainel` cada veículo conserva a última fração do velocímetro (um float adicional); palheta e ponteiro só enviam a pose inicial e mudanças exatas. Mesmo alcance, mesma leitura no tempo e nas transições chuva/vidro quebrado/reparo, sem alterar freios, rede ou física.
- `python3 Tools/QA/Conducao/validar.py` (Bancada.cs e Painel.cs) em dublês: 2.503 poses idênticas, 7.509 → 1.999 escritas. Mais 1.663 casos e 8 verificações de condução ociosa. Comparação adicional após aquecimento, quatro cargas de 120.000 amostras, 32 pares alternados por carga: parado seco 360.000 → 0, em marcha a seco 360.000 → 119.697, com temporal 360.000 → 347.897, misto 360.000 → 154.095 escritas. Zero B alocados em ambas no laço .NET. Sem estimar custo do Transform nativo ou FPS.
- 57.343 verificações de veículo, 71.746 de câmera, 1.401.358 de chassi. Cinco perfis C# sem erros; sem Unity, GPU, sessão real ou aparelho. Próxima etapa: medir trabalho repetido de chassi e rodas, preservando pose a cada subpasso; no Player validar painel em primeira pessoa, dupla e após troca de veículo.

### 17/12 06h15 BRT · chassi e rodas por subpasso
- Em `CostaVehicle.cs` e `CostaVehicle.Suspensao.cs`, o esterço mudou para a passagem que já atualiza a altura de cada roda: envia-se uma única pose por roda e outra pela carroceria. A posição de consulta do piso continua sendo a âncora no chassi, nunca o giro visual. Mantidas as operações isoladas de reparo, embarque, entrega de moto e veículo destruído. Sem limitar frequência, alterar física, alcance, câmera ou rede.
- A/B .NET de 336 séries, 705.600 passos (14 estilos, com e sem volante detalhado, flag de celular, 15–120 Hz). Métodos de apresentação, roda, suspensão e réplica reais, com deslocamentos, contatos e Transforms simulados. Poses idênticas bit a bit incluindo avaria, salto, retorno e lente. Mesmas 556.072 consultas; chamadas de leitura de Transform de 7.318.560 para 5.413.912 e de escrita de 7.326.248 para 4.301.336. QA independente: 180.000 passos, 540.000 poses, duas mutações detectadas.
- Bancada Linux .NET 8, 64 pares alternados por carga, 16.000 passos após aquecimento, zero B gerenciados em ambos. Tempo de CPU mediano no misto: sedã 10,709 → 10,283 ms/lote e moto 7,297 → 6,994 ms/lote. O P95 da moto não melhorou consistentemente (misto 8,585 → 8,645; marcha 7,853 → 8,198). Não são tempos de frame, ganho de FPS ou garantia sobre o custo nativo.
- Regressão em `Tools/QA/Conducao` com duas funções matemáticas adicionadas ao dublê em `Tools/MarePercursoTests/MotorSimulado.cs`: 2.880 poses de roda, 2.503 de painel, 1.663 casos de condução e 8 de sincronização ociosa. Veículo 57.343, câmera 71.746, chassi 1.401.358; cabine 15.948 verificações, 12.672 amostras de entrada/saída e 47 guardas, incluindo dupla sem cabine para P2. Cinco perfis C# sem erros. A suíte separada Maré apresentou duas referências ausentes no dublê, reproduzidas também na base sem o patch.
- Próxima verificação no Player: direção solo com troca de carro, P1 em dupla com P2 a pé, réplica após transferência de motorista e moto em rampa. Faltam PhysX, renderização e tempos em hardware.

### 17/12 06h17 BRT · recuperação da suíte de percurso
- A suíte `Tools/MarePercursoTests` também falhava antes das mudanças das rodas (dois CS0103: campanha pausada e tutorial da balsa). Em `MundoSimulado.cs` e `RetomadaReborn.cs`, restaurados os estados ausentes e adicionados controles positivos e negativos para o destino do frete no modo livre e a tentativa de autosave ao interromper o tutorial. Sem alterar a campanha de produção.
- Nas duas bases, com e sem os patches de veículo, o ajuste da suíte passou nas 50.904 verificações: 32 rotas, 3.008 etapas, três finais, 98 escoltas. Remover cada uma das duas guardas de produção, em cópias isoladas, fez falhar a asserção correspondente. Ainda é uma simulação .NET, não uma sessão no Player.
