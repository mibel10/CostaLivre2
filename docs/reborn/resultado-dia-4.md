# Reborn Update 2.0 · Dia 4

Gameplay, veículos e NPCs. Base de comparação: commit `f2ffa41` do Dia 3. Os 25 itens abaixo são avaliados no código e nas bancadas disponíveis; o checklist original só deve ser marcado depois de teste no motor conforme a coluna de pendências.

| # | Objetivo | O que foi ligado à gameplay | Evidência / validação ainda necessária |
|---:|---|---|---|
| 01 | Controlador do jogador | P1 e P2 usam o integrador de deslocamento e velocidade em seus ciclos existentes. Mantém corrida, deslizamento, impulso e limites de movimento da sala. | Locomocao + SessionIntegration; conferir sensação ao jogar. |
| 02 | Resposta de comandos | Pulso curto do teclado, prioridade do toque, histerese de corrida e janela de salto. Preserva os mapeamentos existentes. | Locomocao; testar analógico, teclado e toque físicos. |
| 03 | Câmera em terceira pessoa | Câmera a pé com preferência manual de ombro, amortecimento em degrau, limite de parede e redução de movimento; P2 tem estado de câmera separado. | Locomocao + Camera; revisar cenas apertadas e split-screen no Unity. |
| 04 | Colisões do personagem | Deslocamento de cápsula em passos, teto cancela velocidade vertical e saída da postura baixa verifica espaço. | Locomocao; contatos dos ensaios são injetados, não PhysX. |
| 05 | Parkour | Separa subida em borda de corrida pela parede e bloqueia entradas fora da janela de apoio. | Traversal + AcaoReborn; ensaio geométrico não valida contato e pose no motor. |
| 06 | Cobertura fictícia | Estabiliza a postura junto à geometria e a troca de lado; indica abertura indisponível. | AcaoReborn; testar colunas e transições apertadas no Unity. |
| 07 | Combate fictício | Arbitra entrada de ações incompatíveis e descarta toque enfileirado ao trocar de estado. Não muda tabelas de dano nem autoridade. | AcaoReborn + Combat; validar sequência de inputs e feedback em jogo. |
| 08 | Feedback visual | Retículo distingue respostas de ação e respeita a opção de reduzir movimento. Feedback independente do P2 e correção da pausa duplicada. | AcaoReborn + HUD; falta conferir composição e legibilidade em dispositivos reais. |
| 09 | Física veicular | Chassi integra subpassos numéricos no caminho de condução local e no modo Chaos do host, sem multiplicar casts por subpasso. | Chassi + Vehicle; colisões dinâmicas reais não executadas. |
| 10 | Suspensão | Integra curso e amortecimento, barra por eixo e resposta apropriada para motos. | Chassi + Combat; validar rampas, degraus e ondulação em cena. |
| 11 | Aderência | Usa contatos por eixo e diferenças do piso, incluindo assimetria da superfície e transição de aderência. | Chassi; testar chuva e interações com terreno no motor. |
| 12 | Curvas e frenagem | Integra frenagem em curva, recuperação de derrapagem e distância calculada pela trajetória, com limites da sessão. | Chassi; comparação por frequência é numérica, não benchmark de gameplay. |
| 13 | Danos visuais | Frisos de para-choque com vincos reutilizados por catálogo e luzes que reagem ao lado/gravidade; volta ao normal quando reparado. | Avaria; lado é efeito local e o jogo mantém os dois valores frente/traseira da rede. |
| 14 | Colisões veiculares | Resolve contato dominante em quinas, trata a segunda parede e verifica atores apenas no trecho realmente percorrido. | Avaria + Vehicle; testar cast físico, rampas, impactos e tráfego real. |
| 15 | Câmera veicular | Histerese da ré, retorno estável do olhar, resposta direcional a impactos e FOV compatível com redução de movimento. | Camera; falta testar acessibilidade, ângulos e obstruções na tela. |
| 16 | Características de cada veículo | 14 perfis de balanço; tração dianteira, traseira e integral; oficina com efeito no arranque e Vento preservado como o mais rápido. | Chassi; equilíbrio entre modelos ainda precisa de teste jogável. |
| 17 | IA de pedestres | Antecipação para encontros no passeio e desvio do jogador, mantendo rede regional e orçamento de navegação. | Citizen + Regioes + Orla; validar NavMesh e rotas reais. |
| 18 | Rotinas diárias | Paradas com permanência, folgas, plantões e locais associados ao bairro. | Citizen + verificações de planta; conferir passagem do dia e NPCs de missão. |
| 19 | Reações ambientais | Saída lateral diante de veículo em frente/ré; abrigo com histerese e recuperação; reação contextual localizada no multiplayer. | Citizen + Regioes; sem sessão Unity para confirmar a apresentação. |
| 20 | Trânsito | Distância de fila varia com velocidade/chuva, sondagem fica no trecho da curva e entrada verifica a saída. | Trafego + Orla; a prova de rede usa um substituto do tráfego físico. |
| 21 | Semáforos | Regra comum de retenção antes da linha, libera quem já entrou, orienta lentes dos dois eixos e inclui fase pedestre. | Trafego; validar as filas e a leitura das luzes no mapa real. |
| 22 | Polícia fictícia | Encadeia a vistoria de bairro, retorna o NPC ao serviço e distribui as consultas de rota com orçamento menor em mobile. | Pursuit; falta validar NavMesh e visibilidade em jogo. |
| 23 | Perseguições fictícias | Busca respeita a última marca, viatura recupera rota e o host usa o estado da sala, não a representação visual interpolada. | Pursuit + SessionIntegration; sem colisores e jogadores reais. |
| 24 | Emergência | Fila de triagem de até quatro ocorrências para uma equipe reaproveitada, recuperação de rota e entrega hospitalar; corrige referência nula dos chamados. | Dispatch e ensaio separado de 890 rotas com grafo do jogo e piso simulado. Ambulância roda no trânsito local; interdição permanente pode adiar/expirar o chamado. |
| 25 | Eventos urbanos aleatórios | Sorteio com cinco tipos. Os dois novos são Correio do Clube (a pé) e Ritmo da Linha (de carro); cada um tem marcadores, percurso e etapas validadas. | CityEvents + Network + SessionIntegration; 3.493 verificações de regras. Testados formatos antigos por fixture, reconexão e repetição sem prêmio duplicado. Falta validar o percurso no Unity. |

## Verificação
- 42/42 suítes locais .NET e 22 testes Python passaram na árvore final de código. 357 fontes C# foram compiladas com zero erros nos perfis Android, Windows, Linux, Xbox UWP e Xbox GameCore (109–110 avisos).
- 34/34 cenários de integração local, 83 conexões iniciais e 29 retomadas. TCP local e KCP com atraso/perda simulados; não são jogadores reais nem prova de crossplay.
- Auditoria por árvores Git completas: 982 GUIDs originais nos mesmos caminhos, 993 assets catalogados, sem duplicatas, GUIDs perdidos ou novas referências quebradas. Cinco scripts de polícia já não tinham .meta na base e não tiveram referências novas introduzidas.

- Ambiente sem Unity Editor, Player do jogo e Android conectado. A matriz C# usa referências Unity disponíveis e não é exportação de build.
- Não foram medidos FPS, bateria nem frame time. A meta de 60 FPS no Android permanece. A experiência de controles físicos, colisões, rotas e compatibilidade com missões ainda exige Play Mode e dispositivo.
- Nenhum workflow disparado. Nenhuma alteração na main, nos workflows, nas configurações de projeto, nas cenas persistidas, nos FBX ou no áudio.

## Regressões corrigidas durante o trabalho

- Chamados: com o modelo de cupê do catálogo disponível, a preparação pulava a criação do morador e o fluxo podia acessar uma referência nula. Os visuais agora são preparados por tipo de chamado. A falha da base foi reproduzida com o código de produção em uma bancada de .NET.
- Trânsito: o sinal podia reter veículos que já tinham entrado na interseção. A regra passou a distinguir a aproximação, o cruzamento e a saída.
- Rede: em cálculo isolado a 60 Hz, havia correções indevidas na previsão de derrapagem com janelas de 200–250 ms. A adaptação na previsão preservou as regras autoritativas, a deriva offline e o freio normal; não se estende a uma garantia de conectividade aos 500 ms.

## Validação prática que continua aberta

1. No mesmo save, testar P1/P2 em degrau, salto, aterrissagem, borda, parede, esquina e espaço baixo. Alternar teclado, controle e toque; abrir pausa durante cada ação.
2. Percorrer Orla–Porto a 30, 60 e 120 FPS, comparando compacto, moto e Vento em piso seco e molhado. Bater numa quina em ângulo, testar oficinas, carros online e câmera com movimento reduzido.
3. Presenciar troca de sinal, pedestres cruzando, fila numa via bloqueada e liberação da saída. Acompanhar um dia de rotinas, clima, perseguição, atendimento e os eventos novos.
4. Repetir em missão, tela dividida e sala, inclusive desconexão na transição. Capturar CPU e GPU P95 e GC no Android de referência em percurso igual antes/depois.
