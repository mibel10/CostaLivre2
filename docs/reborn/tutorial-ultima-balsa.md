# Última Balsa
Prólogo opcional da nova campanha. Usa a rua de Calado, um carro emprestado temporário e a Duda. Ensina pelo que o jogador faz: andar até o veículo, embarcar, seguir os marcos do GPS, parar e chamar a Duda. O contador só corre durante o exercício. Perder o horário ou errar a esquina não reinicia a missão; a Duda pode pegar a próxima balsa.

- **Primeira campanha:** aparece antes da abertura original. `Pausa → Pular tutorial` volta à abertura sem alterar o progresso da história. Concluir ou pular grava só a preferência daquele slot.
- **Modo Livre:** continua sem tutorial automático. A opção separada fica em `Campanha → Modo livre → Aprender a jogar` e volta ao menu ao terminar. Não entrega prêmios, não adiciona o carro à garagem e não grava checkpoint de treino.
- **Controles:** teclado tem atalhos lidos do mapeamento atual; controle usa analógico e gatilhos; toque usa os botões do HUD. O mapa e o minimapa mostram o próximo marco do treino.
- Teste de bancada: `dotnet run --project Tools/TutorialDaBalsaSmokeTests`. Cobre sete taxas de quadros, atraso, esquina alternativa e conclusão a pé ou do carro parado. Ainda precisa de playtest no Unity Player (trajeto, colisões, câmera e toque).
