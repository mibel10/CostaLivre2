# Verificação

Nenhum teste desta operação concluído na abertura. A confirmação das builds Windows #61, Android #62 e Xbox #63 pertence ao acompanhamento anterior. Registre nome do teste, revisão, ambiente, resultado observado e lacunas. Diferencie verificação estática, teste .NET, build Unity e teste em dispositivo.

## Primeira verificação

- Baseline code-level: executadas suítes Campaign, Save, Performance, Tráfego e Vehicle. Logs sem falhas; 458 verificações puras de campanha, 274.366 de desempenho, 942.705 de trânsito e 53.304 de condução. Nenhum Unity/PhysX.
- Veículos (primeiro lote): 85/91 antes (seis casos negativos) e 91/91 após na bancada .NET com contatos injetados, repetida na integração. Sem teste de controle físico ou render.

- 05.2: 112/112 na integração, contatos injetados .NET, sem PhysX (100/112 na base do agente).
- 06.1: 8.540 verificações ópticas e 60 mil amostras sem alocação gerenciada na integração; não mede GPU, FPS ou imagem Unity.

- Falha solo, 84 verificações, 0 falhas na integração (15 falhas em 84 antes, na bancada de referência). Pedestres: 176.402 verificações .NET. Cadência Android: 275.310 verificações de desempenho; janela simulada a 90 Hz com limite 60 deixou de marcar pressão indevida.

- Integração desta revisão: condução 157/157 (.NET com contatos injetados), falha/morte 602/602, desempenho 276.680 verificações. Sem Unity ou FPS medido.
