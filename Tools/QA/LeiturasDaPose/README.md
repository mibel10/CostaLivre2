# Leituras de pose: braço, perna, olhar e dedos

Na raiz do repositório, com Python 3, Git, .NET 8 e uma pasta Managed do Player Mono:

```sh
python3 -B "Tools/QA/LeiturasDaPose/validar.py" --managed "$MANAGED"
```

Por padrão, compara com `f0eaa25` (mesmos arquivos de animação de `938cda1`).
Para usar outra revisão anterior à mudança, passe `--base SHA`. A revisão
precisa estar disponível localmente. A bancada compila os trechos de produção
de `AlignArm`, `AlignLimb`, `OlharPara` e `Palma.Fechar`, com o cálculo real
do polo da mão e vetores da DLL. Não redistribui a DLL.

O dublê resolve rotações em hierarquia. Girar o ombro desloca de imediato
cotovelo e pulso: usar o pulso antigo no segundo giro faz a comparação falhar.
Os casos incluem alvos coincidentes e fora do alcance, juntas degeneradas,
mudanças de pai, dedos e olhos ausentes, giros sucessivos na mesma amostra,
ambos os lados, escala da raiz e relógios de 10 a 144 Hz. Compara as rotações
locais, posições mundiais, contagem de escritas por junta, memória do polo e
estado do olhar sem tolerância. Entradas inválidas do braço não podem alterar
a pose nem a memória.

A contagem inclui consultas a `position`, `rotation`, `parent` e
`GetPositionAndRotation` (uma chamada para dois valores). `up` e `right`
consultam a rotação. Não conta operações de conversão de direção ou o trabalho
interno da hierarquia. A fase cronometrada alterna a ordem AB/BA depois de
aquecer e inclui a preparação dos casos, sem as comparações de estado.

É uma prova de equivalência sob dublês, não de tempo nativo ou FPS. Validar
também no Player os pés em rampas, postura baixa, volante, olhar em diálogos
e mãos de pedestres em interação, inclusive com P2 e uma réplica remota.

## Gestos dos moradores

A comparação separada de `HarborCharacter.Rua.cs` usa o método `Morador`
com os 64 IDs, as 16 atividades, os dois níveis de detalhe e 16 variações
de amostra. Exercita entrada e saída da faixa de proximidade, chamadas
sem nova pose, alerta, conversa, telefone, pasta, pesca, gestos de repouso
e abrigo. Compara tronco, cabeça, ombros, estado dos objetos e sequência
completa de parâmetros enviados aos auxiliares de gesto, olhar e IK.

O teste injeta a decisão de amostrar e intercepta as chamadas subsequentes,
sem usar a cena nem o sistema de navegação. `TransformPoint` é contado à
parte. O tempo desta fase exclui a criação inicial dos objetos de rua e
não deve ser somado ao tempo da bancada de juntas.
