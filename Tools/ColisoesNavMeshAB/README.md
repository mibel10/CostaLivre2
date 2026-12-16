# Fontes da navegação: comparação A/B

Requer Python 3, Git, .NET SDK 8 e o diretório com
`UnityEngine.CoreModule.dll` e `UnityEngine.AIModule.dll`. A Unity não é
iniciada, e a restauração deste projeto não usa fontes de pacotes externas.

```sh
python3 "Tools/ColisoesNavMeshAB/reproduzir.py" --refs "$UNITY_MANAGED_DIR"
```

Também é possível configurar as referências com `UNITY_MANAGED_DIR` sem
`--refs`. Use `--dotnet` ou `DOTNET` para apontar outro executável do SDK.
A referência padrão é a revisão `bd105d0`; ela precisa estar no histórico
local. Para comparar com outro estado anterior à mudança, use `--antes COMMIT`.

O teste extrai os métodos reais `PrepararColisoes` e `AddNavigationBox` do
Git e do checkout em uma pasta temporária. As caixas, transformações e
PhysX são dublês determinísticos; o vetor contém o tipo
`NavMeshBuildSource` das referências da Unity. Há caixas válidas,
destruídas, inativas, de gatilho e com dimensão inválida. O teste compara a
lista completa em ordem, os 16 valores de cada matriz, dimensões, área,
formas, avanços e contagem de chamadas. Se a reserva aumentar em qualquer
cenário, a prova falha.

No ensaio de 5.260 caixas válidas, a última capacidade caiu de 8.192 para
5.324 fontes, com 64 fontes declaradas antes das caixas. O trecho simulado
alocou 1.575.128 B antes e 1.299.800 B depois. Os números dependem da
quantidade de caixas e não são medidas de tempo, memória nativa, RAM ou FPS
do Player. O teste não valida o NavMesh ou fração de quadro no Unity.
