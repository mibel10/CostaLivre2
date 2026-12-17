# Fila de integração

Sem patches aprovados na abertura. 02: falha/cursor. 03: benchmark e perfis Android. 04: IA. 05: veículo. 06: atmosfera/clima. 01 só audita na primeira onda. Arquivo misto requer coordenação. Integrar commits pequenos, sem force push; proteger a main e separar commits de checkpoint.

## Integrado

- 05 lote 1, `7a9dd6b38da2011d71e5c815cee6344821c9fc64`; arquivos: `Assets/HarborPrototype/CostaVehicle.cs`, `Tools/QA/Conducao/Bancada.cs`, `Tools/QA/Conducao/validar.py`. Próximo: investigar segundo problema veicular e validar sem alterar redes.

- 05.2 e 06.1 integrados (`61becb14bd9bb2dde97a2f6019f3fbe8962043a9`, `59b714f22a744725e8ca05c753922b369ced013f`). Em preparação: 01 save, 02 falha/cursor, 03 cadência, 04 IA. Aguardam validação independente e integração.

- 02.1, 04.1 e 03.1 integrados em `c41cf2cbe4a4088ccec2b94a3dc23faf7dc8fa23`, `f1a168af261873ed067091a7502ab843962e9012`, `1c9eaa28796fb1cf41e817da25e60da4b7f7cd53`. 01 apresentou patch de save; aguarda checagem de recuperação concorrente. 07 em diagnóstico, sem patch publicado.

- 05.3, 02.2 e 03.2 integrados; save 01 retido, revisão cruzada reproduziu sessão que lê backup mas não recupera a capacidade de gravar após erro transitório. Não publicar até resolução do fluxo de recuperação.

- 07.1, 04.2, 03.3, 03.4, 08.1 e 18.1 integrados. Fila seguinte: 07.2 visibilidade em tela dividida, 08.2 remapeamento legado, 09 mixer. Save continua retido até revisão do fluxo de reabertura.

- 07.2/07.3, 08.2, 09.1 integrados. Save continua retido; 01 implementa recuperação integral com reabertura segura antes de entrar em sessão. 09 examina agachamento e 10 leituras de malhas; 16 revisa a revisão integrada.

- 09.2, 16.1, 18.2, 18.3 e 10.1 integrados. Save 01 dois patches em revisão P1 independente; publicar juntos somente após checagem. 11 prepara reconexão de esquadrão; 12–14 triagem.

- 11.2, 11.3 e 10.2 validados e integrados. 16 guardou prova da migração: 6/11 no candidato retido; voltar a testar com correção, preservar backups e não publicar apenas um dos patches.

- 12.1 e 13.1 integrados. 12.2 controle e 15.1 áudio aguardam nova rodada. 14 faz prova visual; 17 pegou o P1 de save, mantenha o patch fora da main até revisão 16 e regressão 11/11. Android: 03 trata o preflight, sem nova tentativa ainda.

- 12.2, 13.2, 15.1, 15.2, 03 CI, 14.1 e 06.2 integrados. 15.3 aguarda validação. 17 e 16 revisam migração de saves, 11/11 no canário corrigido mas pendente revisão final integrada e host. Não publique em partes.

- Save `1a9aa5b593984c9f8b4d8e2e137b02ceca9e2d76` integrado em uma unidade, aprovado pela 16 e pelo coordenador. Não aplicar os patches parciais anteriores. Próximo: checklist real de Unity/Player com saves de teste e P2 de aviso de seleção incerta. Áudio 15.3/15.4 integrados.

- 12.3 e 05.4 integrados. 05 host com egressão simultânea/assentos é tarefa separada, não mexer sem teste de autoridade. P2 17: uma sessão com conflito real de outro escritor evita sobrescrever e pode terminar com recompensa ainda não confirmada em RAM; planejar UX de resolução sem pagar duas vezes.

- Acerto virtual, UV, parada curta, migração/aviso e evacuação host estão integrados. 07 avalia lifecycle de materiais, 08 atalhos fixos remapeados, 10 planos de corte, 13 estacionamento e 16 revisão. Evitar tocar áreas alheias até entregar o lote.

- Corte 10.3 aprovado por 16 e integrado. Prova de estacionamento 13.3 entregue; aguardando validação cruzada de vagas, estado online e recompensa antes de publicar.

- Estacionamento 13.3/13.4 aprovado por 16 e integrado. Durante disco irrecuperável, avaliar aviso de pagamento pendente heredado; não mudar saldo ou criar nova rota de pagamento. Próximas frentes: 04 clima e rotinas, 12 usabilidade touch/Xbox, 15 ciclo de áudio, 17 conflito de escritores em temporários.

- Áudio 05–08 aprovado em duas etapas; Diário 12.4 e abrigo 04.4 integrados. Evitar novo writer em HarborRun sem reservar função. Lotes em revisão: casco 14, streaming de metadados 10, diagnóstico de save 01, reconexão 11 e gráficos 06. Sem conflito entre escritores de código observado nesta rodada. Próxima verificação de Android #66 separada.
- 9230a5c2590ced0e44988942eb22cccc31b907d8, 3bf6018433bf4c8fb0730ac4f93a77f250ddb3f2, 43387d7f5533334c0a5bae38ab248b59f1c4f8db, 8da1d2d8c3214e913e3db001d79a0c60fbf0f10c, 4a7b7fe347b482d78ea6e4c9a2bc1b8d94d92234 aprovados e integrados. UI12/áudio QA16: os 11 blobs publicados conferem com testes, 6×400 fontes Roslyn, 21 pontos externos de navegação; sem IMGUI/Player. Próximos 05 físico, 12 gesto, 13 observação, 17 texto de save. Não misturar alterações de ledger com a UI nem validar pacote mais antigo como main atual.
- 05.05 e 12.05 aprovados e integrados em separado. Em aberto P2 do reset de safe area; próxima prova via Draw antes de Update. Seguem independentes 13 (Trilha da Maré), 17 (UX de recompensa ainda não confirmada), 09 (embarque) e 02 (regressão de missão/mapa).
- Trilha da Maré e8a7acc retida: duas estações inicialmente ficavam atrás do perímetro marítimo de Calado. 13 replaneja estações pelo passeio existente e só separa, para a visada desta atividade, o trecho invisível do colisor exato. Não abrir física/perímetro ou autorizar rede; publicar só com prova de caminho/oclusões.
- Trilha 05+06 aprovada e publicada como um único commit. Ignora apenas a parte invisível do colisor exato para a linha de visão desta atividade; colisão e NavMesh não mudam. Audio 15/09+10 protegidos na main; testa Player real depois. Próximos 03 (instrumentação) e 05 (retorno de física); sem novos builds disparados nesta rodada.
- Correções 05/06 e 03 (travas e qualidade) integradas, QA adicional em curso. Próximos: 01 recibo com direito idempotente em temporários; 04 IA com streaming; 06 segunda câmera; 11 equipe pública; 18 verificador offline. Android #66 permanece em monitoramento separado, na Unity, sem APK. Não disparar repetição.
- P1 da 05/06 corrigido via commit incremental, sem force push. Recursos 04.05 e seu runner em revisão; 16 valida manter falha de frametime sem certificar A/B quando travamento atrasa rota legítima. 17 valida convivência de versões para parecer, 10 escaneia caching sem corte visual.
- 04.05 e o runner A/B integrados. 04.06 continua em avaliação em cobertura perdida com dois eventos, sem mexer no relógio dos pedestres. 10 avalia worker de regiões e 17 investiga compatibilidade de formatos apenas em bancos descartáveis.
- Lotes 04 provisão, 17 bancada entre versões e 10 última reserva integrados após verificação. Não promover o protótipo de save a migração; exige escritor antigo isolado, rollback em outro perfil e validação física. Divulgação Android segue automação separada.
- Guiadas pelo QA, confirmação da tela dividida e desembarque de foco integrados sem reload ou recriar P2. Janela 48h segue com revisão e performance sem travar licença. Automação de builds anterior desativada por conclusão; Infinity48 permanece ativa.
- Reconstrução 11 e 15 após reset de temporários, nenhum dos dois integrado. O estágio inicial não conta como teste final. Verificar novamente A/B e cenários no snapshot atual. Builds anteriores permanecem encerradas; nenhum novo disparo.
Fila anterior concluída: `8dab6a4` áudio, `c7f2978` assentos, `dbe293d` fixture, `cda6cb6` Linux, `d913d8a` replay. Novas frentes retomam a partir da main sem alterações concorrentes no mesmo escopo.

GPS `0d2cf3f` e áudio `bc382e3` + `d662c16` integrados. Corrida/revanche ainda não integrada: recuperação do diff e canários descritos; falta execução C#/TCP/KCP com cliente legítimo na base nova e segunda revisão.

Orla 09+10 integrados juntos (`7d55683`, `75b9d58`) sobre as alterações concluídas pelo usuário em `9c2457f`. Encerrar pendência de reconexão da revanche.


22h03 BRT: maré contínua aprovada. Paleta de reflexo, horizonte e faróis aguardam patch. Vitrine aguarda envelopes de rede com o catálogo de lojas atual; não aceitar um quadro próximo ao teto sem prova.

22h30 BRT: horizonte, faróis, reflexos e fase da água integrados. Coletores da condução e da cidade tratados separadamente de alterações de produção. Travessias, lanternas e continuidade de névoa aguardam evidência comparativa e revisão; não disparar builds.

22h55 BRT: lentes de freio prontas, reutilizando malhas e luzes preexistentes. Travessias e névoa baixa ainda em provas. Build Linux #74 compilou, mas a pasta Builds não permitiu gravar o pacote; acompanhamento separado encerrado, sem retry.

17/12, 00h30 BRT: sombra aprovada e integrada em `a6c6a89`. A primeira versão da fachada Arcade não entra: a marquise ainda esconde parte do letreiro à noite, quando vista perto da porta. Revisar rodada corrigida e exigir testes de circulação e iluminação. Rodas LOD ainda sem aprovação; não alterar oficina, física ou perfil de qualidade para esconder o salto.

17/12 01h BRT: aprovado Arcade v3 (`a800de6`), cujo letreiro não fica atrás da marquise, e rodas LOD (`3aa2c64`) exclusivas do sedã de trânsito. Não há patches aprovados pendentes. Nova rodada em diagnóstico/prova, sem builds.

17/12 02h BRT: poças, Tunagem, console, estrelas, placa da Orla e retrovisores integrados; hashes e limitações no progresso e nas notas individuais 05/06/14. Não há patch validado pendente. Manter plano de teste em Player para chuva, baixa resolução, dupla e visadas reais.

17/12 02h30 BRT: novos commits visuais da rodada anterior verificados na main; nenhum patch aguardando integração. Validação futura no Player: mesmo percurso Orla → túnel → cidade sob chuva, em Econômico e Alto, com câmera externa, interna e dupla nas duas divisões, comparando exposição/névoa, poças/sombra e encaixe do reflexo. Halos e quadra seguem como questões distintas, não corrigidas por este lote.

17/12 03h30 BRT: nenhum patch de produção aprovado esperando integração. Pendências de Player incluem leitura de placas por trás, fontes reais de Wine, halos de postes e eventual fresta dos canteiros (hipótese; não tratar como bug confirmado). A sobreposição da calçada da quadra continua para World Overhaul.

04h30 BRT — halo do Mirante, reproduzido com lógica original e 93 difusores de geometria transposta; sem patch. No PC Ultra/volumetria refinada, 05h do relógio do jogo, 1920×1080 a 100%, FOV 66°, yaw 180°, pitch 5°, câmera a pé em (38,25; 2,057; 115,84 → 116,16) entre duas atualizações de 0,16 s. Luzes físicas L97 e L135 mantidas, mas trocam a segunda vaga volumétrica; amostra CPU linear pré-composição cai de 0,12979 para 0. O candidato de correção só desloca a queda (0,13297 no outro ponto), por isso foi rejeitado. Repetir no Unity Player olhando academia/hospital ida e volta antes de mexer no shader.

17/12 06h30 BRT — visibilidade de quadras e pose de condução aprovadas pelo QA independente; o teste extra protege a comparação exata em borda de 24 m. Continue cenário A/B no jogo com giro rápido em dupla e entrada/saída de carro quando houver Player. Aderência do cais não pertence a este lote, pois altera a condução. HUD, modelos e áudio em investigação, ainda sem candidatos aprovados.

17/12 07h30 BRT — não misturar mudanças de admissão ao lote de desempenho: cenário de 16 conexões simultâneas por vezes esbarra no limite preexistente de pendentes. Guardar o ensaio adversarial e validar o caso de 16 já autenticados separadamente. Bug de grip em revisão isolada; aguardar contraprova da trajetória offline, chuva global, duas câmeras e preservação do modo online antes de publicar.
