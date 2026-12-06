# Experimentos jogáveis do Costa Livre 2
Esta branch é separada. Não mesclar sem o usuário decidir o que fica.

## Contra o próprio tempo
No modo solo, conclua um percurso de parkour e corra o mesmo percurso
de novo sem sair da sessão. O início mostra seu melhor tempo; cada
parcial indica quanto você ganhou ou perdeu em relação àquele percurso
completo, e a chegada confirma um novo melhor tempo quando houver.
Não cria recompensa nova, não interfere no ranking online e não escreve
em saves. O recorde dura só a sessão aberta.

Validação disponível: compilação C# de referência. Na Unity, completar
duas voltas, repetir uma mais lenta, abortar uma tentativa e checar as
notificações e a recompensa no ponto final. A parte online deve seguir
sem estes avisos.

## A descobrir
Abra o mapa e selecione **A descobrir** para limpar os pontos já visitados
do mapa e da seleção por toque, mouse ou controle. O destino já marcado,
o objetivo ativo e os alertas do mundo continuam visíveis. O filtro usa
as visitas do modo solo registradas pelo jogo; não altera recompensas
nem mexe nos outros filtros. Volte a **Todos** para restaurar a lista.
Validar também a largura do menu e os atalhos de missão em tela estreita.
