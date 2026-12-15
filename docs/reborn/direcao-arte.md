# Costa Livre 2 · Linha de maré

**Direção do Reborn — Dia 2, objetivo 01.** A cidade deve parecer um porto habitado que reaproveita materiais: pedra aquecida pelo sol junto ao chão, serralheria escurecida pelo sal, cobre nas peças de orientação. De longe, reconhecer o lugar pelo recorte no céu; de perto, confirmar a chegada por uma placa da cidade. Não usar o brilho como substituto para o desenho da forma.

## Referências do próprio jogo

- **Praia das Velas e Ilha das Garças** — o estrado claro, a borda de areia úmida e os guarda-sóis em [CostaCity.Praias.cs](../../Assets/HarborPrototype/CostaCity.Praias.cs) dão a escala do chão. O Farol do Cobre é o único dos três marcos que emite luz.
- **Praças da Orla** — a onda de pedra, o filete de latão e as duas velas maciças da galeria em [CostaCity.RebornUrbano.cs](../../Assets/HarborPrototype/CostaCity.RebornUrbano.cs) são a origem do traço horizontal e das velas. No parque, vazados entre nervuras substituem a massa de pedra; não duplicar a escultura da galeria.
- **Bosque da Brisa e Parque das Fitas** — preservar a diferença entre a pérgula regular do bosque e os arcos em onda do parque em [CostaCity.Parques.cs](../../Assets/HarborPrototype/CostaCity.Parques.cs). O instrumento circular sinaliza a pausa entre colunas; duas velas de alturas diferentes respondem ao movimento das fitas.

## Paleta e hierarquia

Usar as cores já compartilhadas por CostaCity. Os valores abaixo são entradas RGB de material, não cores finais de tela.

| Papel | Cor do projeto | RGB normalizado | Regra |
|---|---|---|---|
| Plano mineral | AreiaQuente | 0,87 · 0,75 · 0,53 | Embasamento fosco; não competir com a letra clara. |
| Estrutura | Marinho | 0,088 · 0,19 · 0,212 | Aro, mastro, guarda-corpo e fundo de placa. Conservar o contraste em silhueta. |
| Cobre envelhecido | Brisa | 0,158 · 0,445 · 0,446 | Cobertura, faixa da torre, equador e pano maior. |
| Âmbar | Brass | 0,82 · 0,60 · 0,28 | Agulha, marcas de leitura, costuras e filetes; não usar como luz ambiente. |
| Cal e texto | LinenSign | 0,95 · 0,93 · 0,86 | Fuste principal e letras sobre Marinho. |
| Acento local | Terracotta | 0,82 · 0,44 · 0,33 | Vela curta. Não pintar os demais monumentos com o mesmo destaque. |
| Sinal emissivo | NeonGold | 0,98 · 0,74 · 0,28 | Lente do farol, sem luz dinâmica adicional. |

A placa municipal é uma linha de latão interrompida por um sol quadrado. Fica sob o nome, não sobre as letras. O motivo deve permanecer no mobiliário público; não usá-lo para missões, compras ou ícones do HUD. Em fachadas e lojas próximas, privilegiar volumes de fundo e evitar outra fonte emissiva dourada da escala da lente.

## Aplicação navegável

As três obras são geradas em [CostaCity.Marcos.cs](../../Assets/HarborPrototype/CostaCity.Marcos.cs). São destinos existentes de [CostaMap](../../Assets/HarborPrototype/CostaMap.cs), não novos objetivos de campanha. Coordenadas X/Z em metros no solo:

| Região / aproximação | Forma dominante | Versão leve |
|---|---|---|
| Ilha das Garças · (174,6; 68), olhar +Z | Farol escalonado com duas faixas largas, lanterna enquadrada e coroa em cone. | Quatro apoios sustentam a coroa; retirar cata-vento, aros da porta e postes intermediários, não a lente. |
| Antutu City · (40,8; 530), olhar −X | Astrolábio com aro escuro, equador inclinado e agulha diagonal. | Doze segmentos por aro e quatro marcas cardeais em vez de 24 e doze. |
| Vice City · (40,8; 756), olhar −X | Velas assimétricas, veios de luz entre ripas e uma dobra central em cada pano. | Sete nervuras por pano em vez de onze. Conservar mastros, costuras e vãos. |

**Orçamento.** Usar o seletor existente RuaLeve (mobile ou VRAM informada abaixo de 1.536 MB). Não se trata de troca de LOD por distância. Detalhes entram nos lotes da cidade e reutilizam perfis de revolução, cubos e materiais existentes, sem novo atlas, script por peça ou mudança de colisão. O desenho acrescenta geometria; a redução é entre os dois perfis novos, não contra o jogo anterior.

| Triângulos nominais sem texto | Antes | Depois | Teto de regressão |
|---|---:|---:|---:|
| Três marcos completos | 1.624 | 2.068 | 2.100 |
| Três marcos leves | 1.192 | 1.408 | 1.440 |

## Verificação

- Rodar `dotnet run --project Tools/MarcosSmokeTests` para conferir placas, volumes de visita, matrizes, redução por marco e teto de geometria. A contagem considera 12 triângulos por caixa e os índices dos perfis, antes de batching e culling. Não equivale a custo de GPU.
- Rodar `dotnet run --project Tools/LitoralSmokeTests` para rever os acessos e a paridade física dos perfis no coletor .NET.
- Na revisão de formas, olhar os três marcos sem cor e com a câmera na direção do visitante. O farol não deve ter núcleo opaco atravessando a lente, o equador tem de continuar aberto e as nervuras precisam tocar as duas extremidades das velas.
- Ainda verificar em Unity no aparelho: contraste das letras no enquadramento real, oclusão à distância, brilho à noite, chuva, sombras, custo de GPU e estabilidade dos 60 FPS. Pranchas de estúdio em Blender não validam esses pontos.
