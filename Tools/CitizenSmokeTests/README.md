# Cidadãos — testes isolados

- `CitizenSmokeTests.csproj` compila apenas regras de agenda, vida, validação de DTO e watchdog, sem referência à Unity. Execução futura autorizada: `dotnet run --project "Tools/CitizenSmokeTests/CitizenSmokeTests.csproj"`.
- `python -B "Tools/CitizenSmokeTests/check_sources.py"` apenas lê fontes/metas e verifica invariantes estruturais. Não é teste de compilação, física, cena ou rede.
- Este recorte não executa builds, Unity ou `dotnet run`. A validação central deve compilar as fontes de jogo e testar NavMesh/rotas, pooling visível, morte/respawn e host+cliente em processos separados.
- Casos puros cobrem identidade independente da ordem, turno noturno/almoço, prioridade perigo/chuva, vida única e 100 resets, watchdog com espera legítima, geometria de corredor e DTOs inválidos/limitados.
- Santa Luz Viva exercita a agenda dos 64 IDs por minuto do dia útil e do fim de semana, a janela seca, prioridades da feira, posições no areal/marquise e fases das lojas entre dias. Os dublês de A/B da rota, da chuva e de cidadãos sem corpo continuam medindo a rotina anterior, sem o roteiro específico de Santa Luz.

### A/B: destinos de pedestres

Execute `python3 "Tools/CitizenSmokeTests/check_route_ab.py"` com Git e o SDK .NET 8. A revisão de referência é o começo da INFINITY48; ela precisa estar disponível no histórico local. É possível fornecê-la com `--base REV` ou escolher o SDK com `--dotnet EXECUTÁVEL`.

O script compila em pasta temporária os trechos de planejamento, amostragem e chegada extraídos da base e da árvore de trabalho. Compara obstáculo e passagem livre em 30, 60 e 120 Hz e cinco cadências de movimento. O cenário bloqueado exige concluir com até três planos, sem arrastar o endereço da agenda. Os dublês simulam o piso e o deslocamento; o teste não executa NavMesh, PhysX ou Unity.

### A/B: perda de cobertura

Execute `python3 -B "Tools/CitizenSmokeTests/check_shelter_ab.py"` com os mesmos argumentos opcionais. O teste reaproveita a sondagem, a decisão e a busca reais em uma bancada com teto e movimento simulados. Cobre duas perdas de teto, confirmação estável, seca, espera no semáforo, NavMesh indisponível e falta de teto alternativo. As falhas devem devolver o morador à agenda após três tentativas; os casos de espera não podem abrir uma rota nova. Não é teste de Unity.

### A/B: moradores sem corpo entre decisões

`python3 -B Tools/CitizenSmokeTests/check_idle_ab.py` usa a base `ed55708` (ou
`--base REV`) e extrai o laço de `TickAuthority` de cada revisão. As duas versões
compartilham a navegação, as regras e os dublês da árvore atual. Compara 64
cadastros, 0–52 corpos e 0/1/2/16 observadores a 30, 60 e 120 Hz, incluindo
ameaça, esquiva, morte, falta de rota e esgotamento do orçamento de planos.
A distância é observada no ponto de chamada da animação; sem render, PhysX,
NavMesh real, trocas de pool nem clientes de rede. As trajetórias do teste,
a chuva, o semáforo e o piso são artificiais.

Para tempo e alocações da bancada, acrescente `--medir`. O contador de distância
fica desligado. A mediana usa 16 pares alternados A/B–B/A de 6.000 passos a
60 Hz simulados, cada execução após 900 passos de aquecimento. A medição inclui
os dublês, não o custo nativo da Unity, e não mede FPS.
