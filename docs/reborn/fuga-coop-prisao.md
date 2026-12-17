# Fuga da prisão multiplayer

Em uma sala multiplayer normal e atualizada, quem foi preso pode apertar **Usar** na cela e chamar ajuda. Isso abre um convite de até 44 segundos por opção do jogador; o mesmo comando cancela o convite e restaura a pena comum. Sem pedir ajuda, nada muda na detenção de sete segundos.

1. O parceiro segue o marcador até o relé fictício no pátio da carceragem de Santa Luz e aceita a ajuda. Se o preso está em esquadrão, só um integrante desse esquadrão pode assumir o posto. Sem esquadrão, outro civil da sala pode aceitar.
2. Cada jogador confirma o relé da própria posição no intervalo de 12 segundos. A mesma pessoa não pode fazer a parte da outra. A prisão não fecha as portas para o resto da sala.
3. O anfitrião devolve o movimento ao preso, sem teleportar ou devolver itens apreendidos. A dupla tem 40 segundos para alcançar o ponto marcado, do lado de fora do pátio, e ficar junta por um instante.
4. Se alguém cair da sala ou abandonar a etapa, a tentativa encerra. Antes da soltura, a pena retorna ao prazo original. Depois da soltura, ninguém volta automaticamente à cela.

A fuga tem um resultado próprio, sem pagamento ou mudanças no save. Só uma dupla usa os relés por vez; policiais, partidas de Caos e anfitriões antigos não oferecem a atividade. Rotas, posição, posse dos relés, confirmação e conclusão são verificadas pelo anfitrião.

## Fuga solo

Na cela, o botão de **Pular** começa a fuga solo, **Usar** chama um parceiro, e não apertar nada mantém a pena comum. No solo, siga três sinais virtuais do painel com os botões mostrados. Um erro reinicia a sequência; **Rolar** desiste enquanto ainda estiver na cela. Com o painel concluído, siga a pé até o relé do pátio, use-o e alcance a saída marcada.

O solo não ocupa a vaga da fuga cooperativa. Durante o painel, desistir ou perder a conexão restaura a pena original. Se a porta já foi liberada, falhar ou cair da sala não recoloca o jogador na cela. Não há pagamento, teleporte nem devolução da apreensão. Anfitriões antigos preservam a fuga cooperativa que já ofereciam, sem mostrar a opção solo.

## Validação
- `dotnet run --project Tools/SessionIntegrationTests -p:UnityManagedDir=... -- detencao fugaprisao fugaprisaoKcp cancelafugaprisao`
- Conceitos exercitados: prisão normal, convite e cancelamento em dupla, sinais solo, rota a pé com relé obrigatório, cancelamento, expiração e retomada sem parceiros.
- Cenários solo: `fugasolo fugasoloKcp cancelaFugaSolo expiraFugaSolo retomaFugaSolo abandonaPatioSolo`. Justificam a lógica em bancada, não um playtest.
- O mapa, a navegação de verdade, o controle físico e o tempo com duas pessoas ainda precisam de playtest no Unity Player.
