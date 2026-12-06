# Experimentos jogáveis do Costa Livre 2
Registro dos experimentos de parkour e modo foto selecionados para integração.

## Contra o próprio tempo
No modo solo, conclua um percurso de parkour e corra o mesmo percurso
de novo sem sair da sessão. O início mostra seu melhor tempo; cada
parcial indica quanto você ganhou ou perdeu em relação àquele percurso
completo, e a chegada confirma um novo melhor tempo quando houver.
Não cria recompensa nova nem interfere no ranking online. O recorde fica no slot solo atual.

Validação disponível: compilação C# de referência. Na Unity, completar
duas voltas, repetir uma mais lenta, abortar uma tentativa e checar as
notificações e a recompensa no ponto final. A parte online deve seguir
sem estes avisos.

## Cartões-postais locais
No modo foto do solo (F6 ou pressionar os dois analógicos), use **P**
ou **X / □** para salvar um PNG sem o painel de instruções. Os arquivos
ficam em `Fotos` dentro da pasta de dados local do jogo. Nada é enviado
nem sobrescrito. Uma captura por vez e máximo de 9 MP; confirme o
enquadramento no arquivo. A tela pode parar brevemente para gravar o PNG.
Validação sugerida: conferir PNG real em Windows, Linux e Xbox, e testar
gravação com disco cheio. C# compilado; não foi rodado na Unity.

## Grade no modo foto
Use **G** ou pressione **L3** no modo foto para ligar/desligar as linhas
de composição dos terços. A grade continua disponível com a ajuda
escondida e não é gravada no PNG. O estado dura só até fechar o jogo.
C# de referência em Windows, Linux, Android e Xbox; verificar
enquadramento e PNG visualmente na Unity.

## Recordes de parkour por save
O recorde e suas parciais do parkour solo agora podem voltar depois de
fechar o jogo: ficam nas preferências transacionais do slot atual. Uma
alteração no traçado invalida o recorde antigo para evitar comparação
injusta. Offline apenas, sem alteração na recompensa nem no multiplayer.
C# de referência passou nos quatro alvos. Validar na Unity com duas voltas,
reinício completo e troca de slot.

## Alvo de foto selecionável
Na câmera livre, mire no ponto central e pressione `R` ou `A / ×` para
escolher uma superfície entre 1 e 18 metros. O foco e a próxima órbita
usam esse ponto em vez de ficar presos ao personagem. Se não acertar
uma superfície válida, mantém o alvo anterior. A mira discreta só aparece
com a ajuda aberta e não vai para o PNG. Uma consulta física por comando,
sem raycasts contínuos. Desfoque mantém as restrições do gráfico atual.
C# de referência passou nos quatro alvos. Ainda falta validar na Unity:
escolher uma fachada, orbitar, mirar no céu e conferir o PNG sem mira.

## Inclinação da câmera no modo foto
Dá para inclinar até 45° em cada sentido sem mudar a direção da câmera
nem abandonar o alvo de órbita. Teclado: `Z / C` para inclinar e os dois
juntos para nivelar. Controle: segure `LB + RB` e use as setas do
direcional; para cima, nivela. Enquanto inclina, o direcional não muda
zoom nem velocidade. O PNG preserva a inclinação, não as guias. C# de
referência nos quatro alvos; verificar os comandos e o PNG no Play Mode.
