# Costa Livre 2 — Reborn Update 2.0
## Dia 6 — Multiplayer e otimização
Data: 20/12/2026

## Objetivos (25)
- [ ] Auditar arquitetura multiplayer
- [ ] Consolidar servidor autoritativo
- [ ] Validar movimentação no servidor
- [ ] Validar economia e inventário
- [ ] Melhorar sincronização dos jogadores
- [ ] Melhorar sincronização veicular
- [ ] Melhorar interpolação
- [ ] Reconstruir matchmaking
- [ ] Melhorar reconexão
- [ ] Melhorar persistência
- [ ] Revisar proteção contra trapaças
- [ ] Otimizar mensagens de rede
- [ ] Gerenciar relevância por distância
- [ ] Otimizar streaming
- [ ] Melhorar GPU instancing
- [ ] Reduzir draw calls
- [ ] Otimizar LODs
- [ ] Implementar culling hierárquico
- [ ] Otimizar texturas e mipmaps
- [ ] Otimizar shaders
- [ ] Reduzir alocações e GC
- [ ] Expandir pooling
- [ ] Otimizar física e animações distantes
- [ ] Melhorar resolução dinâmica
- [ ] Implementar HUD de diagnóstico

## Execução
- Inspecionar o estado real do projeto e dependências antes de alterar arquivos.
- Trabalhar na nuvem, sem Codex, preferencialmente na branch reborn-update para implementação; preservar funcionalidades, saves e assets existentes.
- Usar subagentes se disponíveis; integrar mudanças reais, sem placeholders.
- Registrar baseline e commits por sistema. Não disparar GitHub Actions enquanto a franquia estiver esgotada.
- Manter Android, Windows, Linux e Xbox como alvos; meta obrigatória de 60 FPS no Android em aparelhos-alvo.

## Validação
Testar sessões multiplayer, latência, reconexão e persistência. Medir CPU/GPU, memória e frame time; metas: 60 FPS Android, -40% draw calls e -30% memória frente ao baseline.

## Critérios de conclusão
- Cada objetivo marcado somente após integração e teste verificável.
- Registrar arquivos alterados, testes executados, resultados, regressões e bloqueios.
- Não inventar testes ou resultados. Se Unity, Blender, SDK ou hardware não estiver disponível, registrar pendência.
- Priorizar estabilidade; adiar itens não concluídos em vez de declarar sucesso fictício.
- Sete dias são uma meta de planejamento, não garantia de entrega.
