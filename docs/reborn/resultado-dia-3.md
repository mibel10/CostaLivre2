# Reborn 2.0 · Dia 3 — animações e movimentação

Base `34d93d3d2195c074ea9bc64fb9917c95799e6a49`, Dia 2. Implementação na `reborn-update`, dez auxiliares GPT-6.3 Astra em `xhigh` em ondas e revisão da integração. Sem Codex, GitHub Actions, release ou mudança na `main`.

**Escopo da validação:** integração no código e assets, testes executáveis em .NET, Roslyn com referências Unity e ensaios geométricos em Blender. Sem importação em um Unity Editor nesta máquina, sem Play Mode, Unity Player, replay de captura de gameplay, execução PhysX na cena ou aparelho Android. As provas em Blender não são capturas do jogo. Cada linha descreve o que foi implementado, não um aceite funcional em todas as plataformas.

| # | Objetivo | Entrega integrada | Evidência local e limite |
|---:|---|---|---|
| 01 | Rig do jogador | Rig de controle reorganizado em runtime sobre a hierarquia de 55 ossos, inclinação distribuída e encaixes de figurinos e cinto. Os FBX e GUIDs foram preservados. | Hierarquias Blender e ligações de produção no teste de rig; runtime visual ainda pendente. |
| 02 | Rigs NPC | Restabelece estado e encaixes entre ocupantes de pools, incl. réplicas. | 17.149 verificações da suíte de rig e trocas de ocupantes com adaptadores .NET; sem primeiro quadro do Player. |
| 03 | Idle | Novo ciclo de repouso com transferência sutil de peso e contato dos dois pés. | Clipe serializado e vínculos analisados em Blender; sem importação Unity. |
| 04 | Caminhada | Caminhada, marcha firme, laterais e recuo com apoios e avanço definidos por deslocamento. | Curvas reais na malha Walker e relógio de apoio testado separadamente. |
| 05 | Corrida | Voo e recuperação específicos, amortecimento e apoio no ponto do ciclo que foi amostrado. | Curvas e transições testadas offline. |
| 06 | Sprint | Clipe distinto de impulsão e contrabalanço, selecionado pela passada direcional. | Curvas e hierarquia do clipe testadas; sem medir velocidade ou aparência em jogo. |
| 07 | Saltos | Pose pela velocidade vertical e fase transportada pelo caminho já existente de rede; segundo jogador em tela dividida reaproveita as curvas. | 363 poses Blender para a frente de travessia, ensaio do salto com anfitrião, emissor e observador no laboratório de sessão e verificações de temporização. Sem mudar o impulso de salto. |
| 08 | Aterrissagem | Absorção e devolução dos joelhos, sola orientada no contato, temporização compartilhada com P2. | Curvas e suavidade verificadas em .NET; sem PhysX. |
| 09 | Agachamento | Descenso visual reversível, transição do deslize e pose baixa no jogador, NPC e réplica. | 11.463 verificações de transição em 10–120 Hz; sem testar tetos/cenário no Player. |
| 10 | Furtividade fictícia | Passo baixo direcional, apoios e passo sonoro unidos à distância real de deslocamento, sem alterar IA ou regra de jogo. | 153.643 verificações de curva, 3.264 cadeias no Blender, sem garantir interpenetração de todas as roupas. |
| 11 | Escalada | Palmas usam a borda existente, pernas alternam apoios e soltam no tempo da trajetória. | Curvas e fases da travessia verificadas; ainda falta interação com obstáculos no Unity. |
| 12 | Parkour | Corrida lateral, impulso e recuperação sincronizados pela parede/fase existente, reaproveitando o raio local. | .NET e Blender; na réplica o alcance lateral é conservador porque o quadro carrega fase e normal. |
| 13 | Entrada em veículo | Apoios alternados em soleira/selim, aproximação, contato da mão e encaixe no banco. | Curvas nos caminhos de veículo local e sessão; sem colisões/sombras em Unity. |
| 14 | Saída de veículo | Passos de saída e soltura da porta com revisões antigas descartadas; corrige a aproximação duplicada na tomada de carro solo. | Verificações de trajetórias e laboratório de sessão; sem teste de porta em jogo. |
| 15 | Direção | Inclinação do piloto e mãos em manoplas/volante, conforme chassi interpolado, direção e pedais. | 40 trajetórias no assembly e 75.504 alvos geométricos em Blender; sem medir clipping dos modelos inteiros. |
| 16 | Animações de combate fictício | Poses visuais de ação, empunhadura, preparação e recuperação para P1/P2 e personagens; não redimensiona dano, controles ou física. | Suítes de gestos, animação, campanha e combate; sem teste de partida. |
| 17 | Equipamentos | Perfis de alcance, coleta, maçaneta e troca com mão livre, alvos de objeto preservados e retorno por amostra de pose. | 113.064 verificações Gestos; 228.096 ensaios geométricos pelos oito clipes. O alvo de coleta sem marcador deixou de exceder a margem de alcance de 1 mm nesses ensaios. |
| 18 | Impactos | Abalo direcional na pose do ator sem virar a cápsula; clarão limpa em lançamento, reset e troca de réplica preservando a cor. | Testes numéricos e testes de ciclo de vida; verificador Unity preparado, não executado. |
| 19 | Quedas | Inclinação amortecida, apoio e retorno visual, velocidade aceita e posição de jogo conservadas pelos caminhos existentes. | Queda e recuperação em .NET e vínculo da rede; sem colisão no cenário. |
| 20 | Ragdoll | Queda articulada procedural visual: seis molas, dez juntas, projeções limitadas de apoio, repouso e representação leve. Não adiciona Rigidbody/PhysX independente por osso. | 11.904 poses com amostras FBX e integrador .NET; sem teste de interpenetração de polígonos ou PhysX. |
| 21 | IK dos pés | Âncora relativa à plataforma móvel, contato da sola, fase livre e limite por amostra para não repetir a IK em duas câmeras. | 205.424 verificações em .NET. Das 7.680 amostras dos clipes, 4.842 foram de pé livre, 2.180 de apoio pleno; em 21 houve extensão limitada (até 3,249 mm). |
| 22 | IK das mãos | Estabiliza o lado da dobra do cotovelo perto do alvo singular, guarda a base por pose, evita acúmulo nos dedos e conserva o contrato de contato da palma. | 970 verificações numéricas de continuidade e alcance e auditoria offline dos FBX; não mede clipping no Player. |
| 23 | Animator Controllers e Blend Trees | `PassadaReborn.controller` com duas árvores e oito clipes, alimentadas pela fase e velocidade reais; guarda de importação e fallback antigo mantido. | 55 ossos nos três rigs, 3.482 chaves e 2.856 amostras de apoio. Sem curvas novas de root motion; não é Mecanim em execução. |
| 24 | Transições e expressões faciais | Quatro canais faciais gerados no import dos três FBX preservados, boca modulada por áudio, reação do ouvinte e saída de diálogo que preserva os dois braços. Fallback de expressão sem morphs. | 198.370 verificações de expressão e 71.524 de triângulos em misturas de máscaras, sem inversões na amostra. O `AssetPostprocessor` e o teste `BakeMesh` ainda precisam do Unity. |
| 25 | Culling de animações | Corte de amostras visualmente dispensáveis conforme observador e distância, com tolerância breve e exceções para transições/contatos. Base manual fresca quando uma pose realmente é pedida. | Ensaio sintético de 64 atores × 3.600 quadros: 57.648→29.072 pedidos. Não é redução de CPU medida ou FPS. |

## Verificação do conjunto

- 37/37 suítes .NET e 22 testes Python passaram. Compilação isolada em C# de 346 fontes: zero erros nos perfis Windows, Linux, Android, Xbox UWP e Xbox GameCore. Rede: 29/29 cenários locais, 72 conexões iniciais e 28 retomadas. A auditoria de assets preservou os 942 GUIDs originais nos mesmos caminhos (972 assets no total), sem GUIDs duplicados ou novas referências pendentes. Isso não substitui testes no Unity ou builds por plataforma.
- Blender analisou os FBX originais, clipes serializados e recortes de trajetórias produzidos pelo C#. Em passada isolada, limite observado de variação do apoio: 7,152 mm. Não inclui terreno, velocidade do controle, blend do Mecanim ou câmera real.
- Verificações do rig, âncoras de figurinos, fim de pool, sessão, saves e dia anterior. Nenhum FBX, música, cena salva, workflow ou ProjectSettings alterado. Checagem de GUIDs e vínculos pela árvore do repositório.
- **Sem benchmark do Player.** Bytes gerenciados nos ensaios e contagem de amostras/soluções são resultados das bancadas, não tempo de CPU do jogo. Os 60 FPS no Android continuam sendo meta.

### Próximos testes em jogo

Comparar a mesma rota de caminhada/corrida na câmera do jogador, depois salto em degrau, rampa, escada, pouso, passagem de parede e rolamento→agachamento. Repetir com os dois protagonistas e figurinos do Dia 2, em teclado, controle e toque; conferir pés na borda e mãos no volante, motos e portas. Em tela dividida, comparar P1 e P2 com câmeras distantes; em sala, inspecionar a primeira pose de NPC reaproveitado e a réplica ao perder visibilidade. Importar os clipes novos e conferir os caminhos de fallback. Medir CPU/P95 no aparelho antes de concluir o checklist.
