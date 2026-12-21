# Madrugada de 20 a 21/12: visual e desempenho

- Até 06h BRT: melhorar materiais, luz e atmosfera usando os recursos já instalados; não adicionar pacotes de texturas ou cenários.
- Das 06h às 10h BRT: melhorar o tempo de quadro sem baixar presets, resolução, sombras, alcance, densidade ou materiais. Manter o perfil integrado e cada efeito visível.
- Às 10h BRT: parar as alterações deste ciclo e separar código publicado, testes de bancada, builds e resultados reais.

## Base para comparação

- Partida: `85bf1937bd9b2bcac1ba8e2fd98636c9574ab463`. Arquivos monitorados: Assets, Packages e ProjectSettings. A soma dos blobs Git nesta base é 90.586.258 bytes; isto **não** é o tamanho da instalação ou do download.
- Alvo de medição: i5-4210U, HD 4400, 4 GB compartilhados e HDD. Alvo de 60 FPS: aproximadamente 16,67 ms por quadro. Não inferir FPS de contagem de instruções ou compilação.
- Comparação em Player: Opções → Gráficos → Diagnóstico. Mesma resolução, preset, efeitos, hora/clima, rota, câmera e modo. Aquecer na mesma rota e repetir a janela de 30 s três vezes por revisão. Medir uma volta na orla com trânsito e uma caminhada por interiores. Comparar média, quadros lentos (P95 e P99), memória, CPU e GPU quando disponíveis. Trocar uma coisa de cada vez e conferir os mesmos quadros, interações e tráfego.
- Nesta sessão não há acesso verificado ao laptop. Sem novo pacote não há tamanho comprimido ou tempo de quadro medido no hardware.

## Primeira rodada

- Verniz: acabamento de fábrica responde à maresia; fosco, metálico e perolizado têm brilhos distintos nos modelos normais e HD. Reutiliza materiais e não adiciona textura ou processamento por quadro. Commit inicial: `5678ac18a7879f5e8b01d1ca52bec79f5d1f9247`.
- Trégua da chuva: a faixa baixa do céu, a bruma e o reflexo do mar passam a acompanhar a luz difusa da abertura entre nuvens. Tempo seco, noite e chuva forte continuam com a paleta anterior. Commit `f01b16a59c9e69d709f5b74e03ab85a3e424277b`.
- Evidência: os cinco perfis C# de referência compilaram (Windows, Linux, Android, Xbox GameCore e UWP); 1.265 GUIDs válidos; 454.543 verificações de regras de luz/clima/verniz em .NET. Nenhuma nova textura, malha, luz ou etapa de desenho. O total rastreado de Assets, Packages e ProjectSettings subiu de 90.586.258 para 90.588.518 bytes (+2.260 bytes de fonte), sem estimar tamanho do pacote.

## 23h BRT · Luz das vitrines

- Café da Praça âmbar, Áurea em creme e latão, Santa Luz Informática em branco azulado. A mudança entra em rampa no começo da noite enquanto o local está em atividade, só na luminária da frente do térreo. A cor diurna, o fundo, os interruptores, a intensidade e a regra de abertura ficam inalterados.
- Reutiliza iluminação, materiais, malhas e texturas. Acrescenta 1.601 bytes de código rastreado aos 2.455 arquivos de Assets, Packages e ProjectSettings (acumulado de +3.861 bytes ante a base). Não mede tamanho do pacote.
- Windows, Linux, Android, Xbox GameCore e UWP compilaram com referências; 1.265 GUIDs válidos; 457.889 verificações de regras de luz em bancada, incluindo 3.346 novas sobre as vitrines. A cena ainda não foi renderizada para comparação.

## 00h BRT · Relevo das calçadas molhadas

- Placas da calçada agora escurecem com a água absorvida antes de ficarem lisas e refletivas. Dá contraste durante a garoa sem apagar o grão nem transformar a calçada em espelho; a aparência seca e os limites sob chuva forte continuam os mesmos.
- Usa os mesmos mapas de cor/relevo e o mesmo shader. Nada novo para carregar; acresce 613 bytes de código aos 2.455 arquivos monitorados (acumulado de +4.474 bytes ante a base).
- Cinco perfis compilados com referências, 1.265 GUIDs válidos e 461.009 verificações de regras em bancada, incluindo 3.120 novos estados de calçada. Sem novo pacote ou avaliação visual em Player.

## 01h BRT · Copas e flores das ruas

- Três paletas: folhas verdes com brotos mais claros, ipês amarelos dourados e ipês rosa com ramos da mesma família de cor. A cor da flor e o giro do ramo não dependem apenas dos últimos bits das coordenadas, evitando repetição em quadras regulares.
- O ramo distante acompanha a tinta e o pivô do detalhe próximo; os números de árvores, malhas, texturas, tintas das copas, configurações de LOD e colisores não aumentaram. +495 bytes de fonte monitorada (+4.969 acumulados).
- 462.339 verificações de regras no total, incluindo 1.330 sobre paleta, contraste e variedade determinística. Cinco perfis C# de referência e 1.265 GUIDs verificados. Sem renderização em Player.

## 02h BRT · Luar no mar

- O rastro da lua continua nítido com nuvens esparsas, mas perde força de forma gradual e desaparece sob céu fechado. O clarão não se soma ao pico de luar. Não muda a névoa, a maré, a espuma nem a luz difusa do céu.
- Reusa o mesmo controle do shader, atualizado no ritmo do clima. Sem textura, iluminação ou passe novo. +501 bytes de fonte monitorada (+5.470 acumulados).
- 474.564 verificações de regras no total, 12.225 novas para a resposta do luar; cinco perfis C# de referência e 1.265 GUIDs válidos. Sem build nova ou comparação visual renderizada.

## 03h BRT · Pintura das faixas depois da chuva

- A tinta das faixas ganha brilho na garoa antes de suavizar o granulado. Em chuva forte, a cor escurece um pouco sem mudar de tom nem azular a faixa amarela. Limites de brilho por plataforma e aparência seca preservados; o asfalto continua com sua própria resposta.
- Mesmas faixas, materiais, texturas, shader e número de passes. +562 bytes de fonte monitorada (+6.032 acumulados), sem estimar tamanho do download.
- 4.160 novas verificações de cor, granulado e brilho (478.724 no total); cinco perfis C# de referência e 1.265 GUIDs passaram. Sem build ou imagem renderizada em Player.

## 04h BRT · Luz do ateliê da Costa Motors

- Um foco mais neutro deixa ler a tinta do carro; o outro conserva o tom quente da madeira. As faixas luminosas, posições e ângulos dos focos, intensidade configurada e luminância linear das cores foram preservados.
- Reutiliza as duas luzes existentes, sem nova sombra, textura, material ou geometria. Calcula a cor ao montar a galeria. +582 bytes de fonte monitorada (+6.614 acumulados).
- 463 verificações novas de cor e luminância (479.187 no total); cinco perfis C# de referência e 1.265 GUIDs passaram. Sem build ou renderização em Player.

## 05h BRT · Janelas do horizonte

- As janelas distantes deixam de emitir durante o dia. Ao escurecer, Calado ganha janelas âmbar, as torres de Antutu acendem um pouco depois em tons frios e os hotéis de Vice ficam cobre. O vidro continua visível sem emissão.
- Mesmas malhas, alcance e shader. Três materiais de cena substituem o material emissivo compartilhado; sem luzes, passagens de renderização ou texturas novas. Reaproveita o ciclo já usado pelos postes. +1.999 bytes de fonte monitorada (+8.613 acumulados).
- 773 verificações novas de cor, intensidade e transição (479.960 no total); cinco perfis C# de referência e 1.265 GUIDs passaram. Sem build ou renderização em Player.

## 06h BRT · Mar: não repetir cálculo com as mesmas entradas

- A CPU deixa de recalcular maré, luz do mar e hora azul quando hora, chuva, cena e o estado do detalhe são iguais aos do quadro anterior. Mudanças pequenas continuam passando para os mesmos limiares originais. Trocar cena ou recriar material força republicação. A espuma continua animada no shader; não muda textura, preset, alcance ou efeito.
- Bancada de maré e espuma, com 40.000 quadros sintéticos (parte com entradas congeladas): 20.056 recálculos, em vez de 40.000, com 368 publicações iguais em quadro, valores e fase. Não é porcentagem de FPS nem retrato de uma sessão real.
- Cinco perfis C# de referência passaram, 1.265 GUIDs válidos e 480.330 verificações de regras. Sem build ou medição no i5-4210U/HD 4400.

## 07h BRT · Filtro do asfalto e cabines sem painel

- O filtro do asfalto consulta a RAM física uma vez por cena, quando necessário. Qualidade e pressão gráfica continuam sendo avaliadas ao vivo com os mesmos níveis de filtragem.
- Antes de consultar a posição de um veículo para atualizar a cabine, pula apenas objetos sem painel montado. Os 35 m de alcance, a seleção por ambas as câmeras e as poses e animações dos painéis existentes não mudam.
- Na bancada com as rotinas de filtro de produção e substitutos das chamadas Unity: 168.000 comparações equivalentes, incluindo alternância de qualidade/pressão, instalação tardia e restauração. Nos dez cenários desktop que leem RAM, 42.020 consultas esperadas pela regra antiga passaram a dez. A suíte óptica também passou (165.976 regras). Os cinco perfis C# de referência e 1.265 GUIDs passaram. Sem medição de FPS ou teste dos painéis em Player.

## 08h BRT · Intensidade e sombra dos postes

- Os mesmos postes são escolhidos com o mesmo orçamento de luzes, posição, cor, alcance e suavidade de sombra. Quando a intensidade ou força da sombra é idêntica à última enviada, não reenvia esse valor ao Unity. Alterações, por menores que sejam, passam intactas; recriar a luz invalida os dois valores.
- Bancada de 40.000 quadros sintéticos com troca de sombra, desligamento, reativação e recriação: 57.164 → 4.342 escritas, com os mesmos valores efetivos. Não é contagem de uma partida nem ganho medido de FPS.
- 537.495 verificações de regras da suíte de luz, cinco perfis C# de referência e 1.265 GUIDs válidos. Sem build ou comparação em Player.

## 09h BRT · Fachadas com as duas câmeras paradas

- A revisão das fachadas não percorre todos os prédios se posição de câmera(s), alcance efetivo e número de volumes permanecerem iguais. Qualquer movimento, entrada/saída de P2, troca de alcance ou inclusão de volume volta ao teste anterior. Os horários de atualização, a histerese, a distância e as sombras ficam iguais.
- Comparação de código real extraído com substitutos Unity: 349.398 estados iguais, mais teste de volume adicionado com câmera parada. Em um recorte sintético estacionário de 35 volumes, 510.293 → 1.533 consultas de distância. Em movimento, a contagem foi igual; esse atalho não acelera a rota em si.
- Cinco perfis C# de referência, 1.265 GUIDs e diferenças sem erro de espaçamento. Nenhuma build gerada; falta medir FPS, travadas e efeito real no notebook, com preset idêntico.
