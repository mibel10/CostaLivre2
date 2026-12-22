# World Overhaul · validação
O gerador de HarborRun agora monta cinco extensões físicas. A quadra da Maré é um local aberto, não um minijogo; a água do Nácar é ornamental e isolada. Não foram introduzidos scripts por quadro, texturas externas ou novas luzes dinâmicas nessas áreas.

| Área | Ponto de partida em coordenadas Unity (x, z) | Revisar no jogo |
| --- | --- | --- |
| Santa Luz | (-96, 4.15) | Da entrada, chegar à quadra e subir ambos os lados do morro, a pé e com o NPC. |
| Calado City | (20.25, 313.7) | Cruzar o entreposto pelos dois portais; depois conferir o frete e o caminho à garagem. |
| Vértice City | (4, 473.2) | Atravessar a Galeria do Eixo para o pátio; conferir a colisão ao redor das três torres. |
| Costa Rosa | (19.85, 770.2) | Ir do deck ao Parque das Fitas; tentar entrar no espelho ornamental e verificar a proteção da borda. |
| Rodovia | (aprox. -38.34 ou -21.66, 164–773) | Verificar os dois passeios, nove paradas, cruzamentos e faixas de veículos nos três entroncamentos. |

O perímetro do mundo, as distâncias entre centros e as coordenadas de objetivos, trânsito, fretes e garagens permanecem. A redução é dos intervalos entre lugares visitáveis, não da distância física dos destinos. A planta existente recebe as novas áreas e destinos marcáveis, não substitui o cenário 3D.

Protocolo **56**: a colisão foi alterada nas novas ruas. Builds 55 ou anteriores não entram na mesma sala; não existe migração do formato de save. A continuação livre tenta primeiro a posição e o entorno originais. Se um obstáculo novo impedir a retomada, pode procurar piso livre próximo dentro da mesma cidade. Campanha não usa essa alternativa.

## Reproduzir
- `python3 Tools/QA/WorldOverhaul/verificar-integracao.py --repo .`
- Com SDK .NET 8: `dotnet run --project` em `Tools/MorroDaMareSmokeTests`, `Tools/CaladoRemakeSmokeTests`, `Tools/QA/WorldOverhaul/ResortVice` e `Tools/RemakeLigacoesSmokeTests`.
- Antutu: `python3 Tools/QA/RemakeAntutu/verificar.py <UnityManagedDir> <dotnet>`.
- Rede: `dotnet run --project Tools/SessionIntegrationTests -p:UnityManagedDir=<UnityManagedDir>`.
- Unity Player Linux: workflow Linux com opção do teste do Dia 21 marcada. Buscar `COSTA_WORLD_REMAKE_RUNTIME_OK` no log para as dez rotas do NavMesh. É um teste sem janela, não comprova FPS nem a apresentação visual.
- Em modo livre, conferir um save antigo em cada área, um save em posição alterada na encosta, um save de campanha e um carro de garagem. Em dupla, entrar e sair das novas áreas nos dois clientes. Em Android, medir tempo de carregamento, memória e tempo de quadro com o perfil usado antes da mudança.

Nenhum resultado de bancada prova a taxa de quadros, a aparência da cena ou o comportamento de colisão da Unity no dispositivo.

A bancada independente `dotnet run --project Tools/QA/WorldOverhaul/Geometria` observa diretamente os comandos dos cinco geradores com dublês de Unity. Os cenários de retomada varrem pontos sobrepostos aos volumes **novos**, não substituem a verificação com os colisores antigos, a recuperação ao vivo ou um teste de estabilidade.
