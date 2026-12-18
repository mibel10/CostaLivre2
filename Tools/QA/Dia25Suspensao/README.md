# Dia 25 — Física veicular e suspensão

As rodas passam a atualizar a suspensão após o deslocamento vertical de rampas e pousos, no mesmo subpasso. O piso abaixo do curso não conta como apoio. As rampas de salto ativas entram apenas na sondagem da suspensão, sem virar obstáculos nas varreduras de movimento.

O amortecimento visual aumenta no retorno da roda e perto dos batentes, mantendo os acertos por modelo e de oficina. Com exatamente três rodas confirmadas, o eixo com apenas uma roda apoiada recebe 8% menos aderência antes da suavização já existente. Leituras com zero, um, dois ou quatro apoios seguem as regras anteriores; isso preserva a condução das motos. Não há migração de save, alteração no protocolo ou ampliação de colisores.

## Validação

- `dotnet run -c Release --project Tools/ChassiSmokeTests`: bancada de mola, chassi, piso misto e aderência dos eixos.
- `dotnet run -c Release --project Tools/VehicleSmokeTests`: regressões da condução.
- `python3 Tools/QA/Conducao/validar.py`: extração de trechos de produção com contatos simulados, contratos de ordem e de máscara, rodas, painel e retomada ociosa.
- `Tools/QA/Profissoes21/validar-player-linux.sh <Player Linux> <log>`: cenário opcional em execução headless, com perfil isolado. O esperado é `COSTA_DIA25_RUNTIME_OK` após piso plano, apoio parcial na borda, ausência de apoio acima do curso, retorno ao piso e sonda na rampa.
- No Player com interface, compare sedã, supercarro, caminhão e moto em lombadas e no mesmo salto. Confira aproximação lenta, pouso quase sem avanço, freada na aterrissagem, troca de piso em curva, tela dividida e duas máquinas em uma sala. No Android, meça o tempo de quadro na mesma rota e no mesmo preset antes e depois.

As bancadas C# e os testes de sessão em memória não executam PhysX. É necessário um Player atualizado para executar o cenário headless e testar sensação, compatibilidade e desempenho no aparelho.
