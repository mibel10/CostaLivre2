# Astra 06 · Gráficos

- Estado no início: em execução, GPT-6.3 Astra / Persistente.
- Em execução: Avaliar melhoria de atmosfera/clima com custo limitado.
- Concluído: nada verificado.
- Pendente: Gráficos e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: confirmar ambiente e evitar sobreposição de arquivos.
- Próxima ação: Avaliar melhoria de atmosfera/clima com custo limitado.

## Triagem inicial

Identificados cortes de neblina entre regiões e no efeito de calor. Próxima ação: ponderar por distância sem acrescentar passes ou luzes; validar perfil e custo.

Lote 1 publicado em `59b714f22a744725e8ca05c753922b369ced013f`. Modificados: `Assets/HarborPrototype/CostaClimaOptico.cs`, `Assets/HarborPrototype/CostaClimaVisual.cs`, `Tools/Graphics/OpticaSmokeTests/OpticaSmokeTests.csproj`, `Tools/Graphics/OpticaSmokeTests/Program.cs`. 8.540 verificações ópticas na integração; aparência Unity e FPS pendentes. Próximo: ensaio A/B de curvas e câmeras.

Onda 1 encerrada após A/B de nove travessias em .NET. Picos de intensidade iguais no ensaio; saltos nas bordas diminuíram. Risco para próxima rodada: horizonte seco pode cortar objetos antes da neblina completar a transição. Pendências: render Unity e custo GPU.

Onda 2 `e31c16a7a32d8ede1fc4614789720d7ad757ccb6`: `Assets/HarborPrototype/CostaClimaVisual.cs`, `Assets/HarborPrototype/HarborDaylight.cs`, `Tools/Graphics/OPTICA.md`, `Tools/Graphics/OpticaSmokeTests/Program.cs`. Modelo linear seco: contraste próprio residual no corte 27,3182%→0; distância/frustum e variante volumétrica sem mudanças. A segunda câmera do split desktop pode não receber névoa, hipótese para teste no Player. Onda fechada.

9230a5c2590ced0e44988942eb22cccc31b907d8: leitura de histórico inválido bloqueada e exposição remede/recria; textura neutra na falha. 196.147 checagens e dublês de RenderGraph; falta Windows/Linux Unity Player e causa de tela branca não confirmada.
23995727ec5ad376293d5d123dc382fa1a0a2faa: teste reproduzível de 2P; P2 não recebe passes/névoa em desktop elegível e a água analítica permanece. Desenho por câmera e roteiro Player; nenhum efeito reativado sem teste real.

22h03 BRT: maré contínua (lote local original 07ff61d), prova óptica exata 40.730, 18 Python e 5 perfis Roslyn. 60 mil amostras sem alocação na bancada. Próximo: reflexo do céu em amanhecer, chuva e noite, sem mover câmeras ou adicionar passes. Sem Player.

22h13 BRT: água reflete paleta variável do céu e poente em vez de azul quase fixo. A/B externo DXC+llvmpipe confirmou transição em 720 pares; 36/36 DXC, sem novas amostras de textura. No SPIR-V leve 285→304 instruções estáticas, sem medição de FPS. Próximo: comparar ondulações menos regulares com o mesmo orçamento de efeitos.

23h: a bancada atual de tela dividida passou em 16.384 quadros simulados com histórico próprio de cada câmera. O polimento do horizonte se limita à noite escura em névoa linear: discrepância RGB média no modelo a 320 m 0,023683→0,019569; a 900 m 0,028503→0,024189. Preset muda até 0,178/255 em média por canal adicional na simulação; pico de temporal forçado não aumentou. Foram 85.641 verificações ópticas reexecutadas. Sem visual ou FPS medido no Player.

Rodada de 23h45: a compensação de até +0,24 EV da cancela da rodovia agora depende do enquadramento. Frente preservada; virado para trás converge à luz original. Pico absoluto 0,025452 EV igual no ensaio, com 71.746 verificações de câmera reexecutadas e 16.384 quadros de dupla no ensaio do auxiliar. Sem Player.

17/12, 00h33 BRT — contato de solas e pneus (`CostaSombrasContato.shader`, base `3baa4b8`). O azul fixo clareava chão escuro. O passe agora multiplica o RGB pela transmissão calibrada em meio-tom, sem tocar no alfa do destino, profundidade, recursos ou seleção de qualidade. Não muda a rede nem habilita pneus no modo econômico. Em bancada A/B com o fragmento recompilado e blend via llvmpipe, de 21.504 amostras HDR lineares 6.320 clareavam com uma sombra e 6.383 com duas; depois, nenhuma. Centro da amostra de asfalto molhado, luz noturna simulada: sem sombra 17/22/27, antes 24/28/35, depois 14/18/23 (RGB 8 bits). Alfa idêntico nos 256 níveis do EGL RGBA8. DXC externo URP 17.3, 12/12 combinações de vértice/fragmento, linear/gama e três perfis; 26/26 testes Python, incluindo arredondamento binary16 em `Tools/Graphics/test_sombras_contato.py`. DXIL de fragmento tem 3 multiplicações e 3 subtrações a mais e saturação; sem novo passe ou amostra. Próximo: comparar o contato a pé e dirigindo no Player sob chuva e faróis e medir GPU em aparelho. Sem Unity ou FPS medido nesta bancada.

17/12, 01h05 BRT — poças da Orla e da rua (`CoastalPuddle.shader`, `CostaMarcasDeRua.shader`, base `3aa2c64`). As portas do reflexo de tela (água visível, ângulo e onda rasante) ligavam a contribuição inteira de uma vez. O traçado conserva os limites, e sua contribuição comprovada é misturada progressivamente ao ambiente; ondulação próxima amplia só a margem rasante. Sem mudar borda física/visível da água, alfa, luzes, passes, leitura de textura ou peso cheio fora da faixa. DXIL sob a macro mobile é idêntico. Em DXC/SPIR-V no llvmpipe, rodando fragmento e traçado de produção contra plano opaco sintético, os saltos de luminância linear diminuíram de 0,189057 para 0,000887 na Orla e de 0,150668 para 0,001737 na rua; mesmos 4.992 e 4.848 raios, respectivamente, mesmo pico e alfa. Nas ondas com câmera rasante e cinco escalas de render simuladas (44–100%), o P95 das amostras que cruzaram a porta em 16 ms caiu de ~0,506 para 0,049–0,085, não elimina toda variação. 84/84 compilações DXC em URP 17.3, 28/28 Python e 85.641 verificações .NET. Há aritmética e um desvio a mais no desktop com SSR, sem FPS medido. Próximo: verificar a rua com chuva/faróis e resolução dinâmica na câmera Unity efetiva.

17/12, rodada 01h30 BRT — estrelas de baixa resolução. Em `CoastalSky.shader`, o pé do filtro cruzava a célula da estrela e era cortado ao girar a câmera. Atenuação suaviza só essa franja; mesmos centros, raio, distribuição e brilho máximo. Modelo Float32 do auxiliar: em 497.516 pares por cenário, pico de salto 0,00412372→7,32e−9 a 360p/66° e 0,00054049→7,50e−9 a 540p/76°; 720p/66° não reproduzia nessa amostra. Energia média no pior filtro sintético preservada em 99,56736%, sem textura, passe ou amostra nova (há aritmética extra no cálculo das estrelas). A coordenação conferiu o hash exato do shader, compilou seis perfis DXC/URP e executou 31 testes Python. Ainda falta câmera real, DRS e GPU no Unity Player.

17/12, rodada 02h BRT — dissolução dos cirros, relevo e ganho estelar entre níveis do céu. Primeiro frame e reentrada conservam o alvo selecionado; a pressão reduz no mesmo Apply, antes de avançar a transição. Um único vetor do céu serve as duas câmeras; fallback sem a propriedade não atualiza o peso. Nas trocas normais: ~0,20 s por camada a 24–120 Hz (mais um tick de fase); delta limitado a 80 ms evita um salto visual em um quadro longo. Mantém aparência nos níveis estáveis: 8,29 milhões de amostras por desktop/mobile, 12 direções e cinco climas, delta RGB máximo 5,96e−8 em DXC/llvmpipe. Pico de salto por quadro simulado a 60 Hz: dia 0,19355→0,02585, noite 0,02431→0,00317; 111 casos de estado e 891 reversões na bancada do auxiliar. Reexecutei seis variantes DXC/URP, 34 testes Python e cinco perfis C#. Aritmética ligeiramente maior durante desenho dessas camadas; nenhuma textura, luz ou passe novo. Sem Unity/FPS. Queda do halo do 2º↔3º poste reproduzida com geometria isolada, não corrigida: risco de apagar luz transitoriamente; verificar no Player com a lista urbana real.
