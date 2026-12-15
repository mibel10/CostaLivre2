# Reborn 2.0 · Dia 1 — entrega e verificação

Base: `4305e910154bbf9a4ee3203a989644a802492a98`. Implementação na branch `reborn-update`, sem alteração em `main`. Os 25 itens têm alterações integradas no código, assets ou auditoria. **Não é um aceite de gameplay, FPS ou plataforma:** foram executadas verificações de código e simulação, não o Unity Editor ou uma build do jogo.

## 25 objetivos

| Nº | Entrega integrada | Validação executada ou ainda exigida |
|---:|---|---|
| 01 | Auditoria automatizada de cenas, vínculos iniciais e dependências do Unity. | 17 cenas, 5.186 objetos, 53 dependências diretas e sete casos de erro detectados. |
| 02 | Ciclo de cena centralizado em `CostaCicloDeCena`; retomada após desativação. | Estados e erros exercitados no teste .NET `Tools/QA/Cenas`; falta Play Mode. |
| 03 | Validação de cena compartilhada por builds, roteiro e ferramentas do Editor. | Auditoria dos vínculos e teste do adaptador com dublês; builds Unity não executadas. |
| 04 | Retirada de atalho HUD sem uso e de ramo inalcançável no launcher. | Compilação Roslyn e suíte HUD; sem remoção de músicas ou missões. |
| 05 | Recarga pela cena de origem; protege slot, arena temporária e rollback de save. | 6.034 verificações do ciclo, 500 ciclos completos e 11 verificações de slot em disco. |
| 06 | Perfis, renderizadores e volumes URP em três subpastas. | 11 pares asset/.meta idênticos aos originais, sem mudança nos GUIDs ou referências URP. |
| 07 | Construção do porto fatiada; preparação visual por proximidade e retorno durante navegação. | Testes de filas e regiões; falta medir duração e travamentos no Unity. |
| 08 | Índice de regiões, bairros e células dos lotes externos. | Cenários de limites e seleção com câmera dupla no `RegioesSmokeTests`. |
| 09 | Centro cívico de Santa Luz com novos volumes e ligações à malha de pedestres. | Plantas e trajeto simulados; falta conferir a leitura do centro em jogo. |
| 10 | Casario e entradas das três vilas de Santa Luz. | Plantas, áreas reservadas e verificação da integração do gerador. |
| 11 | Galeria e quadras de comércio com conexões às ruas. | Gabaritos e áreas de circulação verificados na suíte urbana. |
| 12 | Acesso terrestre à Praia das Velas, ao destino de campanha e ao areal das Garças. | Amostras de passagem e chegada em coletor geométrico; missão ainda precisa de Play Mode. |
| 13 | Rodovia Costeira baseada nas faixas do trânsito, com cruzamentos e sinalização. | Continuidade e pintura verificadas; direção e tráfego precisam de Play Mode. |
| 14 | Ruas, calçadas e travessias da intervenção em Santa Luz. | 102 trechos de passeio, 18 lajes, 345 pinturas e 13 abrigos em dois perfis simulados. |
| 15 | Três praças ligadas a GPS, bancos, eventos e rotina de moradores. | Vínculos verificados no código e em plantas; NPCs e eventos ainda precisam do Editor. |
| 16 | Bosque da Brisa e Parque das Fitas com trajetos e destinos. | Continuidade e folgas verificadas com o gerador em coletor geométrico. |
| 17 | Três interiores regionais atravessáveis que reaproveitam entrada, saída e streaming. | Plantas e pontos de interação exercitados; falta confirmar entrada/saída no Unity. |
| 18 | Três lojas abertas com acessos e interações existentes preservadas. | Plantas e identificadores de interação verificados no `LugaresSmokeTests`. |
| 19 | Três pátios/garagens, 15 vagas e integração com o cofre autoritativo. | Sessão TCP local simulou host e convidado; falta PhysX e interação real em jogo. |
| 20 | Vegetação do litoral com variação de densidade por perfil. | Mesmos pisos e volumes no perfil leve; contagem de módulos do coletor, não draw calls nem FPS. |
| 21 | Farol do Cobre, Astrolábio do Sal e Velas do Poente, com destinos no GPS. | Acessos e posições verificadas em planta; falta inspeção visual no Editor. |
| 22 | Três esconderijos físicos integrados às relíquias existentes e ao save. | Cenários de recantos verificaram persistência, duplicata e rollback de escrita. |
| 23 | Superfícies finais na navegação; volumes de fontes, cais e pilares corrigidos. | Geometria de sólidos e dos pórticos passou; NavMesh e PhysX ainda precisam do Editor. |
| 24 | Recuperação de caminhos dos cidadãos e desvio limitado a segmentos válidos. | Regras e controlador C# com dublês de API; falta rodar com NavMesh do Unity. |
| 25 | Planejamento assíncrono do streaming visual com fila, orçamento e cancelamento. A criação de objetos Unity fica na thread principal; física e simulação persistem. | 19.169 verificações de regiões/navegação, incluindo 250 janelas de 4.096 lotes, dupla câmera, entradas e saídas lógicas. Não é streaming por cenas aditivas. |

## Testes da árvore combinada

- Roslyn com referências Unity: **325 fontes**, zero erros em Windows, Linux, Android, Xbox GameCore e Xbox UWP. Isso não gera uma build Unity para essas plataformas.
- **26 suítes .NET passaram**, incluindo salvamento, campanha, física modelada sem PhysX, Litoral, Lugares, Regiões e Cenas. O laboratório de rede passou **29/29 cenários** TCP/KCP, com 72 conexões iniciais e 28 retomadas. Isso não valida sessões em um Player Unity.
- Auditoria: **7 testes Python** de cenas, **1.154 verificações de Santa Luz**, **225 verificações de plantas** de interiores/lojas/pátios/recantos; litoral com **9.884 amostras e 160 faces por perfil**. A conferência do worktree não encontrou GUID original perdido nem duplicado novo.
- Testes de campanha em .NET: **40.240 verificações** em 32 rotas, 2.400 etapas e três finais. A gravação de slots e a volta após falha foram exercitadas em disco local.
- Nenhuma build Unity, execução no Editor, sessão multiplayer em dispositivo, publicação de release ou medição de FPS. A meta de 60 FPS em Android continua sem medição. Verificar no Editor visitas à praia e aos recantos, slots e arenas aditivas, tráfego, NavMesh, física dos pórticos e entrada/saída de regiões com duas câmeras, antes de liberar a atualização.
