# Ensaios de tráfego

`dotnet run --project Tools/TrafegoSmokeTests -c Release` testa as regras
numéricas de trânsito. Para o A/B do laço efetivo de um carro, execute:

```sh
python3 -B Tools/TrafegoSmokeTests/check_step_ab.py
python3 -B Tools/TrafegoSmokeTests/check_step_ab.py --medir
```

O A/B extrai os métodos de produção e usa dublês dos limites da Unity, sem
Player/PhysX. Usa a mesma frota nos dois lados: rua vazia e livre, fila no
perfil Android, tela dividida e anfitrião com 16 observadores. Compara a pose,
velocidade, dano, comando de luzes, parada, cortesia e recuperação de cada vaga e a travessia
de pedestres, com chuva, noite e obstáculos simulados. As sondas físicas devem
ter a mesma contagem. `--medir` desativa os contadores e alterna a ordem A/B em
16 pares aquecidos. Esse tempo não mede FPS nem custo do PhysX. O padrão usa
o blob anterior do controlador; em clone raso, traga a revisão anterior ou
especifique um commit disponível com `--base`.
