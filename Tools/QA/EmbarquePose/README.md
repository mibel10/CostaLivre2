# Passada e porta durante o embarque

Com .NET 8 e as referências gerenciadas da Unity disponíveis:

```sh
UnityManagedDir="/caminho/do/Player/Managed" python3 -B "Tools/QA/EmbarquePose/validar.py"
```

A bancada extrai o avanço da raiz de `CostaVehicleMotion.Sample` e a
escolha de fase e clipe de `HarborCharacter.CruzarPorta`. Confere os dois
na mesma amostra, em 15–120 Hz e em torno de 29% e 35%. Inclui caminhadas,
corridas, carro, moto, porta já aberta, saída e percurso quase imóvel.
Verifica que a entrada na coreografia da porta não muda de tempo e não duplica
a avaliação do corpo. Não mede o contato final da mão, o clipping da malha
nem a avaliação de Playables no Player.
