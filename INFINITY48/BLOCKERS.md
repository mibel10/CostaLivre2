# Bloqueios e limites

- Sem 18 auxiliares simultâneos: seis vagas de execução auxiliares.
- Sem garantia de processos contínuos por 48h: usar checkpoints e retomadas.
- Execução Unity/dispositivos e ganhos de desempenho ainda não comprovados. Não disparar build redundante, nem ultrapassar cota ou gerar custos.

- Save: revisão independente reproduziu recuperação incompleta quando reabrir somente o selo não é suficiente. Patch aguardando nova revisão, não integrado.
- Xbox #63 segunda tentativa: Unity compilou, a conferência de download encontrou executável ausente no pacote. Sem APPX publicado; correção segue no acompanhamento separado.

- Save: após uma correção no fluxo principal, QA achou outro P1 isolado na primeira migração de preferências/legado com leitura bloqueada. Ambos os patches permanecem fora da main até a correção de migração.

- O bloqueio P1 de migração foi resolvido e aprovado em bancada; não há alegação de validação em multiplataforma real. P2 pré-existente do seletor ocupado ainda carece de aviso/releitura no Player.

- Android #65: verificação inicial confirmou HTTP 429 do Maven Central antes da Unity. Não é erro do IL2CPP nem limite de minutos da conta. Não repetir execução idêntica; validar política de dependências oficiais ou aguardar liberação.

- Android #66 usa fonte oficial Google Maven para os marcadores AGP e módulos com.android.tools. Os demais repos mantêm ordem. Se outra dependência legítima receber 429, não insistir/burlar; aguardar disponibilidade. Sem APK novo confirmado ainda.

- Linux: pipeline e imagem existem, mas tentativas #41/#42 atingiram teto antigo durante shaders. Sem Editor/Player Linux local, licença e margem de armazenamento real na CI não confirmadas. Não foi disparada nova build Linux nesta janela até aqui.

- Seguem faltando Unity Player/local, Android físico e teste a quente. Nova falha de save concorrente não é vazamento nem duplicação; recuperação durável após fecho precisa registrar o direito separado e confirmar marca+crédito atomicamente, com testes e revisão. Não publicar rebase de snapshots.
- Android #66 segue compilando, sem APK confirmado no check desta rodada. Telemetria FPS/frametime real, tela branca e Xbox físico seguem pendentes. Recebível durável após descarte/reabertura continua fora deste lote; diagnóstico não recupera pagamento.
- Android #66 ainda sem APK no check desta rodada; acompanhamento separado. Trilha retida por P1 no acesso, sem exposição de feature incompleta à main. O teste de layout de recibo é estimativa FreeType, não inspeção no Player.
- Android #66 já passou dependências, Unity ainda compila no check anterior ao checkpoint. Nenhum novo APK confirmado; Windows/Xbox entregues em revisões anteriores. Validação gameplay/60 FPS, mixagem do aparelho, dois controles físicos e Unity do passeio seguem abertas.
- 02h15 BRT: Android #66 ainda no passo Compilar jogo depois do preflight oficial; falta APK. PhysX após desencaixe, visada e câmera de tela dividida, dispositivo Android e FPS continuam pendentes.
- Unity Player/HW ainda indisponível. Assimetria do split reproduzida em 8.192 quadros com dublês; compartilhar histórico mudou EV do P1 em 301/600, logo não forçar MainCamera/pós sem isolamento e orçamento real. Android #66 no último check ainda compila. Executável antigo pode regravar backup ignorando um schema novo; não houve mudança de formato ou produção na pesquisa de recebíveis.
- SUPERSEDIDO: Android #66 concluído no GitHub e APK entregue; não é bloqueio atual. São três builds de commits anteriores e diferentes; falta coletar julgamento prático em celulares/Xbox/Windows e nenhuma build Linux nova. Não iniciar outra build por este checkpoint, nem alegar 60 FPS.
16h20 BRT: limite temporário de prévia e reinício interromperam janela anterior, sem 48h contínuas. A corrida precisa de bancada executável e revalidação antes de integrar. Sem dispositivo para FPS/Player.
