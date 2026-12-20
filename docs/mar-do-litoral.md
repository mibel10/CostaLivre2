# Mar do litoral

A água do Costa Livre 2 tem três faixas de cor: verde-água sobre a areia, azul-petróleo na plataforma rasa e ultramarino ao largo. A turbidez muda com a chuva. Na Praia das Velas a quebra de onda segue os sete segmentos reais da margem, incluindo as reentrâncias, e na Ilha das Garças segue a costa leste. A faixa prateada do mar fica voltada para a mesma lua da cúpula do céu e enfraquece sob nuvens e chuva. O mesmo material funciona nos perfis econômicos; não são necessários ray tracing, downloads extras, sondas novas ou passes adicionais.

O efeito não muda o nível físico da água, áreas navegáveis, limites de banho, colisores, acústica, barcos, jet ski, relógio do servidor ou clima sincronizado. As referências de praia vão para o material na montagem do mapa. O shader descarta a procura de segmentos fora das duas praias. O perfil alto conserva a opção já existente de usar profundidade/cor opacas para compor o leito real; os demais usam cor, espuma e reflexo analíticos.

## Verificação com o Player

Na orla, observe a Praia das Velas a partir do quiosque e da areia; o verde deve acompanhar os recortes da margem e dar lugar a azul mais forte além da avenida costeira. Repita na praia leste da Ilha das Garças. Em tempo limpo após as 20h, vire a câmera em direção à lua e depois para longe dela: a faixa só deve aparecer a favor da lua. Repita em tela dividida e no Super Batata. A bancada de shader não comprova aparência ou FPS no dispositivo.
