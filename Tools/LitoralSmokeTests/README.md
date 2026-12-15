# Reborn · Dia 1 — litoral, parques e rodovia

Execute na raiz com .NET 8:

    dotnet run --project Tools/LitoralSmokeTests/LitoralSmokeTests.csproj -c Release

A suíte compila e executa os geradores de praia, parques, vias, vegetação,
monumentos e malhas do jogo. O coletor substitui o motor Unity e os sistemas
adjacentes. Amostra os trajetos das novas áreas, confirma que o ponto de
campanha (42,0,18) cai em piso sólido de areia e verifica as faixas fora das
interseções, o sentido das faces e a paridade física entre os dois perfis.
A contagem de módulos representa comandos de montagem antes do agrupamento,
não draw calls. Não é um ensaio de FPS, NavMesh, rede ou física do Unity.

Verificações de integração no Player:
1. Caminhar da Av. 67 ao cais pela Praia das Velas, testar o desvio de campanha
   pelo ponto da areia e a travessia para a ilha. O Farol do Cobre fica após a vila.
2. Dirigir da entrada da rodovia até a cancela e retornar, usando as seis
   conversões laterais. Conferir carros, escolta, pórticos e sinalização.
3. Marcar os parques de Antutu e Vice no mapa. Percorrer as duas alamedas e
   seus retornos, ver o astrolábio e as velas e conferir as visitas no save.
4. Repetir em perfis leve e completo, solo e com anfitrião e cliente. Verificar
   oclusão, colisões, quedas, seleção no GPS, memória e tempo de frame em aparelho.
