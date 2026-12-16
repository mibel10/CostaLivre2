# Movimento e luz da orla

## Roteiro de teste no Unity Player

Use o mesmo preset, resolução, hora do jogo e percurso antes e depois. Não trate os testes .NET como validação de animação, colisão ou renderização na engine.

| Trecho | Verificar |
| --- | --- |
| Calçada e escada da orla | Arranque, inversão de 180° andando e em sprint, pé no degrau e quadril em rampas. A pose não deve atrasar o comando. |
| Banco, mureta e corredor estreito | Transpor no solo pelo lado com espaço. Repetir com destino bloqueado, teto baixo e sem tocar no botão. O gesto visual no corredor não altera a cápsula. |
| Beirada no solo | Soltar e reapertar o salto para subir, andar lateralmente e recuar para soltar. Verificar beirada reta, quina e pouso obstruído. A suspensão lateral não foi habilitada para sessão online ou dupla. |
| Quedas e rolamento | Comparar desnível baixo, médio e queda forte. Tocar no rolamento perto do chão e repetir junto a um muro. Conferir separadamente o atalho de impulso com sprint em terra. |
| Veículo e controles | Testar ambos os lados junto a muro e saída em rampa. Comparar zona morta e tamanho do joystick no Android e a curva de movimento do Xbox, sem alterar sensibilidade de câmera. |
| Orla, porto, centro e portal do túnel | Comparar dia, noite e chuva: luz regional, postes emissivos no perfil leve, vidro, poças, névoa, sombras de contato e adaptação de exposição. O túnel não foi aberto por esta mudança. |
| Acessibilidade e desempenho | Repetir com tremor e desfoque desligados, em tela dividida e no preset leve. Registrar tempo de quadro e picos, memória e eventuais regressões, sem assumir ganho. |

A iluminação exterior continua em runtime, com parâmetros regionais preparados no código. Não há novo bake de lightmaps. A névoa por altitude é volumétrica; o perfil leve usa a névoa linear existente com parâmetros regionais.
