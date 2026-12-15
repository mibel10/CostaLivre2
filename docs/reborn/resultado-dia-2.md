# Reborn 2.0 · Dia 2 — modelagem e gráficos

Base: `353eb9d954b9ebf14a6bf518423ae7b98cef08bb`, com as correções do Dia 1. Integração na `reborn-update`, sem alteração do fluxo de builds, sem Actions, Codex ou release. Dez auxiliares GPT-6.3 Astra em esforço `high`, em ondas.

**Como ler o status:** cada linha registra integração no código/assets e a verificação disponível. As adaptações preservam os corpos, rigs e animações dos personagens; a remodelagem do elenco é de figurino e silhueta, não de rosto ou anatomia. A geometria e a arte Blender não são capturas do jogo. Importação Unity, renderização no Player e desempenho em dispositivo continuam pendentes.

| # | Objetivo | Entrega no projeto | Evidência disponível |
|---:|---|---|---|
| 01 | Direção de arte | [Linha de maré](direcao-arte.md), com assinatura comum no Farol, no Astrolábio e nas Velas. | Geradores C#, provas Blender e comparação dos sólidos preservados. |
| 02 | Protagonista | Jaqueta articulada Maré Alta, com gola, lapelas, emblema e malha menor no Android. | Blender: vinculação nos três FBX e 207 quadros junto ao restante do figurino; 1.250 / 778 triângulos. |
| 03 | Secundários | Figurinos próprios para dez contatos recorrentes, em 15 nomes/aliases da cena. | Teste .NET com a entrada de personagem e leitor reais, dublês para Unity; vínculo e malhas verificados em Blender. |
| 04 | Pedestres | Seis trajes de ofício e região para os 64 perfis; reaproveitamento dos suportes ao reciclar pedestres. | CLM2 nos cinco perfis C#, rotinas e prova de movimentos do Walker. |
| 05 | Policiais | Uniformes e acessórios diferenciados de patrulha e elite; roupa mantém vínculo na reciclagem. | Catálogos base/leve, validação de anexos nos clipes e análise dos caminhos solo/réplica. |
| 06 | Elenco de missão | Seis arquétipos de trajes e acessórios selecionados em missões, testemunhas, escoltas e outros papéis. | Testes de campanha, carteira de missões e leitores; Blender fora da Unity. |
| 07 | Carros populares | Seis carrocerias de rua e dois veículos de cena com frentes, recortes e laterais próprios. | Malhas CLV1/CLM2 geradas, pivôs e render A/B. |
| 08 | Esportivos | Super, Track e Voluta com perfis, entradas de ar e aerofólio por família. | Doze carrocerias da frota vistas em dois níveis, com curso e pivôs preservados. |
| 09 | Supercarros | Arraia, Vértice e Vento com silhuetas, dutos e superfícies novas. | Validação antes/depois da frota: versão leve 51.888→50.824 tris; detalhada 153.716→155.360. |
| 10 | Emergência | Patrulha, Forte, ambulância e Gaivota com detalhes próprios e kit SocorroLeve. | Leitor C# da Marina, limites geométricos, ancoragens e render Blender. |
| 11 | Motocicletas | StreetBike e Cruiser com nova silhueta, rodas e componentes; versões leves simplificadas. | StreetBikeLeve 2.436→2.076; CruiserLeve 2.660→2.484 tris. |
| 12 | Equipamentos fictícios | Maca, estojo, rádio e maleta de evidências nos kits originais de uso. | Regeneração, pivôs, materiais e leitura dos kits; sem simulação de colisões. |
| 13 | Edifícios | Seis moldes renovados e quatro kits de fachada, cobogós, brises e platibandas; fora dos telhados de parkour. | Leitura CLM2, verificação de encaixes, 1.154 verificações urbanas e estúdio Blender. |
| 14 | Móveis | 26 malhas de móveis refeitas, 41 seletores e um novo molde de armário com apoio incorporado, sem renderer adicional. | Regeneração dos kits, leitor CLM2 e prévia Blender; rodízios corrigidos de geometria alongada para cerca de 127 × 127 mm. |
| 15 | Vegetação | Copas e troncos dos ipês, palmeiras, amendoeiras e restinga com novas silhuetas. | Litoral, validação dos catálogos e prévia isolada. |
| 16 | Texturas de rua | Asfalto original com UV métrica contínua, pintura independente, normais e resposta à chuva. | Regeneração determinística; os dois JPGs do asfalto ocupam 14.652.292→6.229.688 bytes em disco. |
| 17 | Materiais PBR | Respostas de metal, oclusão e suavidade no URP/Lit para pisos, madeira, concreto e aço; limites separados no Android. | 18 mapas e importadores conferidos, 10 regenerados; bancada seca/molhada no Blender. |
| 18 | Iluminação global | Ambiente tricolor com rebote analítico do piso, fachadas, céu e nuvens. | Testes de regras de iluminação. Não é GI traçada nem bake. |
| 19 | Reflexos | Duas sondas de rua alternadas no perfil compatível, sem publicar cubo incompleto; fallback estático leve. | Testes de orçamento e seleção de sondas, hashes dos cubos e correção de divisor nulo. |
| 20 | Vidros | Vidros de veículos e fachadas respondem à luz costeira e à umidade; caminho opaco distante. | DXC DXIL/SPIR-V com URP 17.3.0; sem Play Mode. |
| 21 | Sombras | Cascatas e viés calibrados por alcance/texel, lua restrita ao Ultra compatível. | Testes C# de regras, sem medir estabilidade visual em aparelho. |
| 22 | Céu e nuvens | Cúpula costeira com horizonte, sol, lua, estrelas e duas camadas de nuvens. | Compilação HLSL, amostras do ciclo em .NET e prévia ilustrativa fora da Unity. |
| 23 | Clima | Vento compartilhado pela chuva e vegetação, ondulações locais de poça e controle de tempo do clarão. | Compilação dos shaders e testes de vento, chuva, orçamento e ciclo; sem benchmark de GPU. |
| 24 | Pós e grade | Variação costeira por hora, umidade e névoa na LUT da URP; bloom limitado por perfil e opção de clarões. | Testes de graduações, exposição, câmera e fallback do perfil Extremo. |
| 25 | LOD móvel | Catálogo de 15 modelos móveis e níveis próximos/distantes derivados das copas atuais com pivô e vento comuns. | Leitor CLM2 e comparação de silhueta em 442 direções por transição; ipê móvel de perto: 1.048→380 tris. |

## Verificação conjunta

- **28/28 suítes .NET**, incluindo **29/29 cenários TCP/KCP simulados**, 19.361 verificações de regiões, 31.873 de regras de luz, 273.996 de desempenho modelado e 40.240 do percurso de campanha. Mais 22 testes Python de cenas e ferramentas de desempenho. Roslyn compilou 328 fontes em cinco perfis de código (Windows, Linux, Android, Xbox UWP e Xbox GameCore), sem erros.
- DXC com URP 17.3.0 nos cinco shaders alterados: **312/312** compilações de estágios/variantes, incluindo macro mobile em DXIL e SPIR-V. 263 avisos distintos incluindo bibliotecas; isso não testa GLES, driver, console nem Player.
- Modelos: checagem estrutural, índices, UVs, normais, pivôs, orçamentos de triângulos e variações leves, incluindo leitores da aplicação com dublês para Unity. Cenas e GUIDs preservados na comparação com a base. Nenhum arquivo FBX ou áudio foi substituído.
- A revisão integrada também corrigiu a limpeza de uma prévia que destruía malhas compartilhadas (como volantes) ainda usadas na garagem e na rua. Um teste com o leitor CLM2 e dublês reproduziu a falha antes e passou 19 verificações após o ajuste.
- Não houve benchmark em aparelho, medição de FPS, build Unity, renderização do Player ou teste físico no motor. Contagens de triângulos, texels fonte e bytes no Git não são draw calls, VRAM medida ou tempos de carga.

### Validação prática recomendada

No Unity da versão do projeto, abra a Orla em dois perfis, com e sem chuva. Compare no mesmo trecho ao meio-dia, no pôr do sol e de noite; dirija pela Rodovia, confira os novos vidros e passe da praia para a cidade. Em seguida, compare protagonista e NPCs durante corrida/rolamento, oficina antes/depois de fechar a prévia, animações das motos, e transições dos LODs em movimento. Teste Low e Ultra, bloom com redução de clarões e as duas câmeras da tela dividida. Para Android, use o mesmo aparelho, rota e escala, e registre P95/P99, GPU, memória e temperatura em sessões sustentadas; 60 FPS continua sendo meta, com orçamento de aproximadamente 16,7 ms.

Árvore de código testada antes deste relatório: **27 commits de implementação e correções**. A comparação encontrou 942 entradas de assets em vez de 920, sem perder ou duplicar GUIDs na verificação local. Os 25 objetivos têm entrega de código/arte; o checklist continua aberto para a validação de jogo e dispositivo que ainda falta.
