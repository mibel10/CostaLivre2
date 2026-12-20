# Santa Luz Viva: trânsito e bairros

No Modo Livre local, a frota redistribui suas vagas já existentes. O Morro da
Maré recebe mais candidatos de ida e volta do trabalho; o Centro concentra o
movimento diurno e absorve parte do fluxo durante chuva; a Orla ganha movimento
no fim da tarde em tempo seco e perde vagas com chuva mais forte. O teto de
população, a verificação de visibilidade em cada tela, as sondas e a distância
de segurança continuam valendo.

Feira e Volta de Bairro informam zonas transitórias para a frota civil. Nos
cruzamentos, carros nos circuitos afetados podem contornar por outra sequência
real de ruas. Se o carro já entrou no trecho ou se não há rota a partir daquele
ponto, ele reduz a velocidade e termina de passar, ainda obedecendo ao semáforo
e aos pedestres. Não há barreira invisível, teleporte, nova população ou
alteração da rota de ambulância e da frota em rede. A rua volta à rota normal
quando o evento sai do ar; o desvio não é salvo no perfil.

## Validação

`dotnet run --project Tools/SantaLuzTrafficTests -c Release`

A bancada usa as regras e o grafo de produção, com as esquinas dirigidas da frota
local de Santa Luz como entrada. Verifica as duas áreas de evento, preservação
de acesso de emergência, saída por arestas livres, reabertura, proteção contra
dados inválidos, lotação e velocidades em todas as horas do dia, e alocação
gerenciada nas buscas. Não mede FPS nem substitui a verificação de trajetórias
reais com as colisões da cena Unity.

Teste no Player: observar a esquina de Feira, no fim da Linha 02, ou a Volta de
Bairro, no circuito de x=-30/18 e z=76/123. Aproximar-se a pé quando o evento
estiver disponível, sem aceitar uma missão, e observar uma ou mais voltas da
frota. Confirmar também uma troca de hora/clima, o término do evento e a
visibilidade de veículos em tela dividida.
