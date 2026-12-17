# Astra 14 · Texturas e modelos 3D

- Estado no início: na fila; ainda não iniciado.
- Em execução: nenhuma tarefa atribuída nesta onda
- Concluído: nada verificado.
- Pendente: Texturas e modelos 3D e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: aguardar vaga e consultar fila de integração.
- Próxima ação: selecionar escopo verificável ao assumir a frente

Iniciado GPT-6.3 Astra / Persistente: melhorar asset próprio preservando colisão/LOD. A etapa de carregadores está sob 10, sem sobreposição.

Lote 1 `751399d6dd60172569a9a276f173100d9daa3a3e`: `Assets/HarborPrototype/HarborBlockout.cs`, `Assets/HarborPrototype/Resources/Harbor/AtelieCidadeDoca.bytes`, `Tools/CostaCarros/rua.py`, `Tools/CostaCarros/ver_arquitetura.py`. 1.476→1.272 vértices, 828→720 triângulos por corpo; renderizado em Blender 4.3.2 com material de estudo e revisão próxima, não Unity. 45/45 catálogos reproduzidos pelo gerador. Próxima rodada: orientação UV/PBR em lote separado.

Onda 2 `f705f795c552feeadc3ac6ac5d452bdd824eb04b`: UV lateral segue 11 dobras, 180 bases com sinal preservado e A/B Blender com mapas do projeto. Os outros catálogos e colisor não mudaram. URP/ASTC no Player pendente.

14.3 0ff82285e0b5cb263a19ab56570e53da3e1b7c1a: casco aberto e três travessas sustentam o baú na posição original. 312→272 tris, 45/45 catálogos regenerados, verificação arquitetural e três vistas no Blender 4.3.2. Sem render Unity.
d53268033e8f614b5a3c5ffdf2fefc6783be36c9: letra autorada da Corrida Noturna tem chapa marinha chanfada presa a poste. +60 tri, sem colisor, A/B Blender e verificação em escala.

22h13 BRT: Calado, Antutu e Vice agora têm 11 alturas distintas na primeira fila do horizonte (antes 2), com recuos variados e coroamentos próprios. 2.016→1.178 triângulos detalhado; 1.044→794 leve, em malhas de bancada. Mesmos lotes, materiais e colisões; janelas com ocupação diferente e área emissiva frontal mantida a até 5,6%. Prévia externa Blender A/B e 7.955 verificações reexecutadas. Próximo: desgaste não repetitivo das faixas.

### Rodada noturna — travessias
Variou o desgaste de 330 traços sem alterar contorno, normal geométrica, lógica ou colisão. Prévia Blender mantém 9/9 barras distintas no seco e no molhado. Em bancada: 430 lotes de rodovia equivalentes e 516.000 decisões de visibilidade iguais; 11.968 verificações da Orla e 1.156 trechos repetidos pelo coordenador. Troca aceitável a verificar no Player: 6→22 moldes pequenos; 692→712 leituras por propriedade no carregamento da rodovia. Sem novos materiais, texturas ou FPS medido.

23h18 BRT: cinco canteiros da Linha 02 ganharam copas e bromélias variadas. 1.683 checagens de planta e 11.968 da Orla reexecutadas, recortes externos em três ângulos. Sem novos objetos ou materiais, Mirante intacto. Sem Player/FPS.

23h49 BRT: vitrine da Áurea com centro aberto e frisos próprios, mantendo porta, letreiro, materiais e quantidade de peças. 1.697 checagens de planta repetidas; 1.944 raios não detectaram nova obstrução no ensaio do auxiliar. Prévia dia/noite no Blender, sem Player ou FPS.

### 17/12 00h37 BRT · Vice, Arcade Neon

Em `CostaCity.Lugares.cs`, a marquise escondia o letreiro de perto. A placa agora assenta 10 mm no topo do toldo; o ciano da sala sublinha a entrada. Mesmos sólidos, 27 operações, três chaves de material/célula para os adornos e uma luz de ambiente registrada pelo coletor. A moldura das letras, em prévia Blender 1152×648 com a fonte Costa Compat, passou de 38×11 a 64×19 px na aproximação de carro. O teste geométrico contra toldo, fita e placa passou de 3.323 a 0 raios obstruídos em 15.400; 14.520 amostras de trajeto pelas duas portas sem contato nos perfis leve e completo (catálogo e fallback).

Roslyn: cinco perfis sem erro. Lugares 225, Orla–Porto 11.968, Quadras 1.697 e Linha 02 71 verificações. Sem Unity/PhysX nem medição de FPS. Próximo: validar no Player a visibilidade de perto, fontes nativas, neons sob chuva e câmera em salto.

### 17/12 01h07 BRT · Tunagem Antutu

A cabine de reparo agora tem chapa esmaltada, testeira com relevo, persiana cenográfica fechada, respiro e letreiro claro. A mesma caixa continua sólida e a interação continua só de carro com raio de 3 m e preço-base de 120. Sem mudar luz, posição, GPS, NavMesh, fluxo da interface ou rota. Se faltar a arte, caixa e letreiro originais são preservados. Mesmo número de renderizadores: +32 triângulos em uma cabine e um atlas opaco de 512×256 com mipmaps, sem textura duplicada em CPU. Material usa o Lit já presente; não mede GPU/FPS.

Bancada: 18.818 chamadas por variante na busca de interação, 17.424 amostras de trajetos sem tocar no volume e 40.824 raios livres à placa, com texto aproximado e entorno isolado. Blender a partir da geometria C#: de carro à noite, moldura da letra 47×7 → 66×11 px em 1152×648. Roslyn: cinco perfis C# sem erro; 225 Lugares, 1.697 Quadras e 71 checagens Linha 02. Próximo: conferir a cabine no Player ao dirigir de dia e de noite e medir a importação/VRAM real no mobile; não houve build, PhysX ou FPS medidos.

### 17/12 01h36 BRT · Entrada da Orla de Calado

A placa “Orla de Calado” ganhou nome maior, borda de esmalte e ondas no lugar dos dois frisos retos, sem trocar postes, passagem, pé de palmeiras, deck ou letreiro da Trilha da Maré. Mantém os dois grupos de material/célula dos adornos, dois textos e nenhuma luz. Uma malha de 36 vértices reutilizada nos dois frisos, +40 triângulos no marco, sem estimativa de FPS ou draw calls reais.

Validação: 8.496 amostras de circulação a pé/de carro em ambos os sentidos, 17.640 raios ao letreiro sem oclusão própria e 1.050 visadas da Trilha iguais ao original, na bancada. A/B Blender de dia e noite, em dois tamanhos de tela; testes Litoral (9.884 amostras por perfil e compartilhamento dos frisos), Lugares 225, Orla–Porto 11.968 e Quadras 1.697; cinco perfis C# sem erro. Falta observar contorno, fontes e legibilidade no Player e em dispositivo.

### 17/12 02h08 BRT · Abrigo Linha 02, Santa Luz

A cobertura plana deu lugar a uma chapa dobrada com três canais e bordas chanfradas. A malha mantém o mesmo envelope e os apoios na placa e nos pilares já existentes; o banco e o letreiro não mudaram. Mesmos volumes de colisão e de chuva, pintura, cobertura, oito operações de montagem e grupos de material/célula. Sem novos objetos, texturas, luzes ou lógica por quadro; uma malha de 232 vértices e 116 triângulos substitui o desenho do cubo (+104 triângulos uma vez).

Bancada: 174 arestas recíprocas e 802 pontos de apoio/interseção com a placa, os dois pilares e a fita de neon. Prévia A/B Blender em cinco ângulos e duas resoluções: dobra mais visível a pé e vista do banco; discreta à distância do carro. Roslyn cinco perfis sem erro; Orla–Porto 11.968 verificações e 1.156 trechos, Lugares 225, Quadras 1.697 e Linha 02 71. Sem teste no Player, PhysX, FPS ou contadores de render.

Pendência separada para a reformulação do mapa: a calçada oeste do eixo X=67 passa 3 cm acima do piso da Quadra do Mirante em X=60–62,4 e Z=100,5–115,5. A quadra e suas marcas não foram alteradas nesta rodada.

### Revisão final da Linha 02 — anteparo do letreiro
Os dois textos desenham frente e verso e ficavam residentes quando o grupo opaco Brisa não estava carregado. Isolado somente o fundo da placa, com a mesma geometria/material, sem colisão, sombra projetada ou lógica por quadro. Os azulejos, teto e banco permanecem no fluxo anterior. Custo: um renderer estático isolado; não há medição de draw calls ou custo de GPU.
No recorte de produção com dublês, 6/11 estados de streaming sem anteparo passaram a 0/11 nos perfis leve e alto, incluindo orçamento estrito e P2; 57.240 pares de raios por perfil preservaram leitura na face certa com 10 mm de folga, e 25.500 segmentos banco–rua por perfil continuaram livres. A regressão estrutural rejeitou A e cinco alterações inválidas. Em B, 76 checagens da Linha 02 e 11.968 de Orla–Porto passaram. Auxiliar: cinco perfis Roslyn, 433 fontes. Falta Unity Player, FPS e partida real.

### Revisão do Arcade Neon
Quando o lote Marinho da fachada está ausente, o texto residente pode ficar sem fundo acima da alvenaria, visto da entrada. Apenas a caixa do letreiro passa a acompanhar o texto, sem fixar o toldo, luzes ou outras peças do lote, sem nova colisão ou lógica por quadro. Um renderer isolado pode aumentar o custo; sem contadores reais.
18 poses acessíveis com duas câmeras de ombro e três aspectos: 78.277 de 187.681 amostras 16:9 sobre fundo ausente passaram a zero na bancada geométrica; repetido em perfis leve/alto e com/sem catálogo. Não havia verso visível no ensaio de dentro para fora. Lote anterior ausente em 6/11 estados forçados com 0/1/95/96 vizinhos. 225 verificações de lugares e teste estrutural aprovado (versão anterior + seis mutações rejeitadas); cinco perfis Roslyn pelo auxiliar. Não é cena inteira, Unity, medição de FPS ou de draw calls.
