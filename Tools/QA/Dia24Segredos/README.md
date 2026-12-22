# Dia 24 · Achados da Costa

Em **Modo Livre solo**, abra **Mapa → Achados**. O caderno mostra pistas e quais locais você já descobriu, sem revelar a coordenada exata. São 20 achados novos, cinco em cada região: Santa Luz, Calado, Vértice e Costa Rosa. As 12 relíquias antigas continuam separadas. Para investigar, aproxime-se a pé, no mesmo nível e sem parede entre você e o achado.

Três esconderijos liberam Arraia V12, Corvo e Flecha na garagem, além da recompensa em dinheiro. São carros do catálogo existente; a loja não perdeu nenhum deles. Se você já tem o carro, só recebe o dinheiro. O achado não muda o veículo ativo, carro já comprado, pintura, tuning ou os dados da sua sessão online.

## Bancadas

```sh
python3 Tools/QA/Dia24Segredos/validar_catalogo.py .
dotnet run --project Tools/AchadosVeiculares24Tests
dotnet run --project Tools/SessionIntegrationTests -p:UnityManagedDir=/caminho/Managed -- segredos24 recantos garagens leiturainsegura migracao
```

## Validação no jogo

O workflow Linux com a opção de testar no Player exige também o marcador `COSTA_DIA24_RUNTIME_OK`. O teste usa um perfil isolado e verifica o caderno, piso dos 20 pontos e duas coletas reais no Player (uma veicular e outra comum), incluindo bloqueio de duplicata. Não mede FPS nem inspeciona imagem. No Unity Player jogável, percorra os quatro bairros, teste toque e controle, reabra o mesmo slot e confirme a garagem. No multiplayer e na tela dividida, os novos achados não ficam disponíveis. Este documento não afirma que a build ou esses percursos foram executados.
