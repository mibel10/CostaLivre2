# Marcas de chão e partículas reaproveitadas

Na raiz do repositório, com .NET 8 e o Git contendo a revisão anterior:

```sh
python3 -B "Tools/QA/ImpactoVisual/validar.py"
python3 -B "Tools/QA/ImpactoVisual/validar.py" --medir
```

O padrão é `ad6b66c`; use `--base SHA` se a mesma revisão local tiver
outro identificador. A bancada compila o arquivo de produção nos dois lados,
incluindo seleção do chão, emissão e liberação, sem carregar a cena.
Em 48 mil quadros para cada capacidade (24 e 12 vagas), compara a escolha
e a pose das marcas, ativações, expiração, contagem/ordem/parâmetros de cada
partícula e estado do gerador aleatório. Inclui fila cheia, lacunas, vários
vencimentos no mesmo instante, tempo parado ou revertido, raiz desativada,
encerramento da sessão, shader ausente e superfícies que não aceitam marcas.

As duas capacidades somaram 893.788 emissões iguais. As consultas a
`activeSelf` passaram de 1.366.316 a 3.789 com 24 vagas e de 665.024 a 1.857
com 12 vagas. Preparar a cor uma vez por rajada reduziu as conversões
`Color→Color32` de 531.678 a 65.684 e de 362.110 a 56.658, respectivamente.
O teste verifica também a direção, a velocidade, a rotação, o tamanho, a
duração e a posição individual. São contagens do teste, não medições do
custo nativo.
A opção `--medir` alterna AB/BA após aquecimento, com marcas esparsas e em
rajada, e mede separadamente o preparo dos parâmetros das emissões. Registra
as alocações gerenciadas do teste. Não mede o renderizador, a
simulação física das partículas, o custo da GPU ou o FPS no Unity Player.
