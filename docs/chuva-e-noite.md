# Chuva e noite em Santa Luz

As placas do comércio de Santa Luz, Calado, Antutu e Vice agora escurecem o metal e acendem um contorno suave, com uma temperatura de luz para cada cidade. A iluminação das vitrines acompanha o mesmo relógio. Não há pontos de luz em tempo real novos, bloom obrigatório, transparências sobre a fachada nem alteração de horários/sincronização em multiplayer.

O atlas original de água (256×256, RGBA linear com mips) usa dois canais para o sedimento e o grão das poças e outros dois para gotas e bordas de brilho nos vidros. É distribuído dentro do jogo, não pelo launcher nem como download extra. A textura modula cor/aspereza visual sem mudar a silhueta física das poças e seus respingos. O reflexo leve e o SSR opcional continuam usando a mesma superfície das builds anteriores.

As gotas próximas acompanham as coordenadas dos vidros da carroceria, então o segundo jogador vê o mesmo material no mesmo carro. Não há render de câmera adicional, refração nova ou draw extra no vidro. A intensidade usa a chuva geral e a frente regional; fachadas, perfil econômico e mobile não amostram o atlas. Em opções de acessibilidade, **Reduzir movimento** congela a descida das gotas sem esconder a chuva. O atlas só entra em memória com chuva/umidade elegível no perfil Médio ou acima, sem pressão gráfica alta.

## Checagem em um Player desktop

- Com o mesmo preset, compare a mesma rua a meio-dia e às 20:00, quando a faixa de letreiro e a luz no teto das vitrines devem estar visíveis sem mudar a cor do texto.
- Durante a chuva, compare poças na avenida da Orla e na rua em Médio e Super Batata. Em Médio há detalhe no fundo próximo; a área das poças e os respingos permanecem iguais.
- Entre num carro de cabine detalhada; confira movimento das gotas no vidro, visibilidade em primeira pessoa e sua ausência no tempo seco. Repita com Reduzir movimento e em tela dividida.
- O controle de FPS deve medir o mesmo trajeto, câmera e preset antes/depois. A bancada não substitui esta verificação.
