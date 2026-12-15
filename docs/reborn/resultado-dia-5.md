# Costa Livre 2 Reborn · Dia 5

Campanha, interfaces e áudio. Base: Dia 4, commit `125ec53`. Os itens abaixo indicam o que entrou no código, não equivalem a validação no Unity ou em aparelho. Os 16 capítulos existentes e o catálogo de áudio foram preservados; as duas missões anteriormente removidas não foram restauradas.

| # | Tema | Implementação e validação disponível |
|---:|---|---|
| 01 | Missão inicial | **Última Corrida** liga o táxi, o desembarque e duas saídas da praça à chegada no beco. Os alertas variam por saída; preservados os IDs e os índices do capítulo. |
| 02 | Introdução | Seis planos, movimento e duração autorados, crachá visível e sedã cênico quando há espaço. Validação dos dados e da máquina de estados; sem renderização. |
| 03 | Personagens | Duda como olheira, Rafa na corrida e encontro com Rui no beco; apresentação integrada aos contatos, legendas e figurinos reutilizados. |
| 04 | História inédita de investigação | **Maré de Tinta**, desvio depois de Carga Errada: seis etapas, Íris e Nélio, indícios, lacres, falha recuperável e dois desfechos. Volta a Sem Testemunhas. Solo e dupla exercitados em bancada. |
| 05 | História inédita de direção | **Onda Curta**, desvio solo depois de Vidro Quebrado: Tomé e Gaspar, carro marcado, duas vias, leitura em movimento e entrega. Retorna a Maré Vermelha. Duas cenas legendadas PT/EN sem gravação nova. |
| 06 | Revisar missões | Catálogo, progresso do diário e repetição coerentes com o executor real; mantém as rotas e finais anteriores. |
| 07 | Missões ausentes | Os dois desvios novos aparecem no diário com modo indicado; saves que passaram pelo ponto de escolha podem rejogar sem duplicar prêmios. As missões removidas continuam fora. |
| 08 | Checkpoints | Recuperação distingue posição de entrada, etapa em movimento e progresso salvo. Sem novo crédito no reinício. |
| 09 | Falha | Consumir o toque que abriu a falha, recuperar input/cursor no fluxo correto e impedir que o mesmo comando abra outra interação. |
| 10 | Diálogos | Legendas em cartões PT/EN, identificação de quem fala, fallback explícito para novas cenas sem voz. Nenhuma música ou gravação foi trocada. |
| 11 | Cutscenes | Máquina de apresentação reaproveitada com montagem por falante e estados de entrada/retorno consistentes, sem tirar autoridade da sala. |
| 12 | Enquadramentos | Plano/contraplano, ombro, lente adaptada à tela e à oclusão, foco no ator em quadro. |
| 13 | Transições | Passagem entre cena, pulo de cena e gameplay faz a devolução da câmera e do foco com estado verificável. |
| 14 | Menu principal | Capa, bilhete do save e troca direta de slot, sem remover opções existentes. |
| 15 | HUD | Composição de objetivo, tempo, medidores e avisos de toque; trilhos de informações separados em tela dividida. |
| 16 | Minimapa | Lentes por viewport, dois destinos simultâneos sem apagar o objetivo, recálculo da rota após ficar disponível o NavMesh e mapa no modo contextual a pé. |
| 17 | Indicador | Seta sólida orientada pelo personagem/veículo, chevron de câmera e bússola no mesmo referencial do mapa. |
| 18 | Pausa | Pausa contextual ao estado de gameplay e campanha, com ações acessíveis e apresentação de objetivo coerente. |
| 19 | Configurações | Grade responsiva, ajuste de FPS e correção da sobreposição de PTT com o botão de restaurar atalhos. |
| 20 | Android | Editor de HUD por modo com quatro presets, margem segura, arrasto, cancelamento multitoque e confirmação só pelo toque que iniciou a ação. |
| 21 | Xbox | Foco reforçado, opção de alto contraste, zonas de tela de TV e percurso vertical pelo analógico direito. |
| 22 | PC | Tab e Shift+Tab para foco, Home/End, ajuste por roda e Shift para passo fino; molduras próprias no diário, lojas e serviços. |
| 23 | Ambiente | Arrebentação, chafarizes, grilos, boias e goteiras com mistura por localização e clima, sem alterar áudio existente. |
| 24 | Veículos e interações | Timbre por perfil, marcha/ré, carga, dano, cabine/vidro, piso das rodas, chuva; efeitos de uso e pagamento depois da confirmação. |
| 25 | Áudio espacial | Duas vozes ambientais reutilizadas em 3D, tratamento de lados de portas/garagens e fade entre regiões e durante falas. |

## Verificações

- **47/47 suítes locais .NET, 26 testes Python**, verificação do catálogo de áudio e auditoria por árvores Git completas passaram. 993 GUIDs existentes preservados nos mesmos caminhos; 1.005 assets catalogados, sem GUID perdido, duplicado ou nova referência quebrada.
- **366 fontes C#, cinco perfis sem erros:** Android, Windows, Linux, Xbox UWP e Xbox GameCore. Avisos: 109–110. Essa compilação isolada usa referências gerenciadas disponíveis; não gera um jogo para execução.
- **35/35 cenários de sessão local/simulada**, 85 conexões, 30 retomadas; inclui a nova investigação em dupla. Foram 41.639 verificações de percurso solo em .NET, com 744 retomadas e 402 reinícios nessa bancada. Não é teste de sessão Unity.
- **Áudio:** 81 WAV já existentes vinculados no catálogo; oito falas novas identificadas como somente legendadas, nenhuma lacuna nas rotas que preveem dublagem. O ensaio do ambiente gerou 174 mil amostras PCM em .NET: não é sessão de escuta ou medição de FPS.
- Sem alterar `main`, áudio existente, cenas persistidas ou workflows; nenhum GitHub Actions disparado.

A Unity não estava disponível nesta máquina. Faltam Play Mode/Player, revisão visual, áudio em reprodução, controles físicos e medição de FPS no Android. A build Windows #59 dizia respeito ao **Dia 4**, não a estes commits.

**Multiplayer:** a versão do protocolo foi de 45 para 46 para não misturar clientes que interpretariam capítulos e regras diferentes. Atualize host e clientes juntos. Nenhum ajuste em contas de produção, nenhuma mudança nos saves antigos necessária para iniciar; sessão local automatizada não substitui uma sala real.

## Regressões tratadas

- A cena pendente da história podia tocar durante o replay de outro capítulo e desaparecer da campanha. O fluxo preserva a cena original para a volta, sem bloquear cenas do próprio replay.
- O GPS escolhido podia esconder o objetivo e fazer o minimapa apontar para o rumo da câmera. Rumo, destino manual e objetivo ficaram separados.
- Opções de voz PTT podiam sobrepor o botão de restaurar controles. Efeitos de motor podiam ficar presos após entrada na pausa/falha; a fonte agora acompanha o estado real.

## Próximo teste prático

- Começar um save novo e reabrir outro anterior ao Dia 5. Jogar a introdução e pular a cena nos dois caminhos. Falhar, reiniciar e abandonar em cada missão nova; repetir após o fim sem pagar duas vezes.
- Testar diário, pausa, mapa e botões com mouse/teclado, toque e controle Xbox; trocar orientação ou resolução quando aplicável; verificar P2 e acessibilidade.
- Ouvir carro, chuva, orla, interior e fontes a diferentes distâncias, no mesmo roteiro em um Android e no Windows. Medir FPS e CPU/GPU no Android sem estimar valores a partir de testes .NET.
