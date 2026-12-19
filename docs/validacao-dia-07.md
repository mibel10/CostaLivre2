# 07/02 — Multiplayer e tela dividida

Base de código: `0215115` mais o ensaio deste dia. Sem alteração no protocolo, no matchmaking ou na regra de posse dos controles. A rotina de configuração da orientação agora é compartilhada entre o menu e a prova automatizada.

| Prova | Resultado |
| --- | --- |
| Sessões de rede (TCP local e KCP com atraso/perda simulados) | 177/177; 446 conexões iniciais, 116 retomadas confirmadas e 43.532 passos. Inclui três níveis de carga de rede, salas cheias, retorno à mesma identidade, convites e estados replicados. |
| Relay local | 14 quadros TCP/WebSocket; criação, convite, listagem, privacidade, migração e reentrada. |
| Controles & gráficos em bancada | 2.070 verificações de perfis e controles; 4 × 4.096 quadros simulados em dois presets e duas orientações, com exposição independente. |
| Player Linux sem janela | Câmeras reais do P1/P2 dividem a tela em duas metades sem sobreposição e voltam à tela inteira. Teste com teclado/mouse + controle e dois controles simulados pelo Input System, perda de controle, retomada, botão mantido e limpeza dos vínculos. |
| Compilação de referência | Windows, Linux, Android, Xbox UWP e Xbox GameCore; não são pacotes Unity. |

## Como repetir

- Rodar `Tools/SessionIntegrationTests/SessionIntegrationTests.csproj` e, após `npm ci --ignore-scripts` em `Server/relay`, `Tools/QA/RelayLocal/RelayLocal.csproj` da raiz, em .NET 8.
- Rodar `python3 Tools/QA/Controles/validar.py` e `python3 Tools/Graphics/DuplaSmokeTests/rodar.py`.
- A prova do Player foi executada no Unity 6000.3.29f1, com DLL recompilada a partir deste código em uma cópia local do Player Linux #99. Os recursos e o motor são os da #99. Use um Player Linux com essa rotina, `-batchmode -nographics -costa-validar-dia21`, `COSTA_VALIDAR_DIA21=1` e `COSTA_PERFIL_TESTE_DIA21` apontando para um perfil isolado (ajuste HOME e XDG para a mesma raiz). O log esperado contém `COSTA_DIA07_RUNTIME_OK` e indica se a retomada foi testada com foco. Não é um novo pacote para distribuição.

## Validação de lançamento ainda necessária

1. Em duas instalações da mesma revisão, abrir e entrar em uma sala privada por convite; confirmar a mesma atividade/progresso para anfitrião e convidado, desconectar o convidado, voltar à mesma sala e conferir posição e estado.
2. Repetir pelo serviço de produção e entre aparelhos disponíveis de Windows, Android e Xbox; testar Linux quando houver pacote da mesma revisão. A prova local não verifica esses serviços nem crossplay.
3. No PC, abrir uma dupla com teclado/mouse + controle e depois com dois controles físicos. Alternar horizontal/vertical. Desconectar P1 e P2 separadamente, reconectar com botão ou gatilho pressionado, soltar e confirmar que os papéis e as câmeras continuam certos. Repetir com dois controles físicos no Xbox.
4. Confirmar o aspecto dos dois HUDs, o foco dos menus, a volta à tela inteira e o desempenho em hardware. A prova Linux não renderiza, não mede FPS nem substitui esses testes manuais.
