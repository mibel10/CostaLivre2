# Operação Overnight • Costa Livre 2

- Branch de trabalho `overnight/2026-12-06`; main preservada.
- Corrigido o regulador de carga de pedestres e trânsito: antes, uma meta de 30 FPS podia reduzir a população apesar de estar sendo cumprida. Agora usa a meta do jogo ou o refresh efetivo com VSync, com tolerâncias de entrada/saída e proteção contra pico isolado.
- Pendente: medir frame time na Unity com os mesmos percursos, em Android e desktop, com caps de 30 e 60. Não há promessa de 60 FPS.
- Próximos: eventos orgânicos da cidade, streaming e transições/pose do personagem, sem mudar o visual baseado na referência.

- C# de referência: Windows, Linux, Android e Xbox compilados. Sem Play Mode ou build.
