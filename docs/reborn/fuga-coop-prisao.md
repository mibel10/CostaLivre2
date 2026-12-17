# Fuga cooperativa da prisão

Em uma sala multiplayer normal e atualizada, quem foi preso pode apertar **Usar** na cela e chamar ajuda. Isso abre um convite de até 44 segundos por opção do jogador; o mesmo comando cancela o convite e restaura a pena comum. Sem pedir ajuda, nada muda na detenção de sete segundos.

1. O parceiro segue o marcador até o relé fictício no pátio da carceragem de Santa Luz e aceita a ajuda. Se o preso está em esquadrão, só um integrante desse esquadrão pode assumir o posto. Sem esquadrão, outro civil da sala pode aceitar.
2. Cada jogador confirma o relé da própria posição no intervalo de 12 segundos. A mesma pessoa não pode fazer a parte da outra. A prisão não fecha as portas para o resto da sala.
3. O anfitrião devolve o movimento ao preso, sem teleportar ou devolver itens apreendidos. A dupla tem 40 segundos para alcançar o ponto marcado, do lado de fora do pátio, e ficar junta por um instante.
4. Se alguém cair da sala ou abandonar a etapa, a tentativa encerra. Antes da soltura, a pena retorna ao prazo original. Depois da soltura, ninguém volta automaticamente à cela.

A fuga tem um resultado próprio, sem pagamento ou mudanças no save. Só uma dupla usa os relés por vez; policiais, partidas de Caos e anfitriões antigos não oferecem a atividade. Rotas, posição, posse dos relés, confirmação e conclusão são verificadas pelo anfitrião.

## Validação
- `dotnet run --project Tools/SessionIntegrationTests -p:UnityManagedDir=... -- detencao fugaprisao fugaprisaoKcp cancelafugaprisao`
- A bancada cobre prisão normal, convite, interação longe do relé, confirmação sem parceiro, saída conjunta, ações repetidas e queda/reconexão.
- O mapa, a navegação de verdade, o controle físico e o tempo com duas pessoas ainda precisam de playtest no Unity Player.
