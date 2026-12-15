# Costa Livre 2 — Reborn Update 2.0
## Dia 7 — Polimento, auditoria e lançamento
Data: 21/12/2026

## Objetivos (25)
- [ ] Auditar código
- [ ] Auditar modelos
- [ ] Auditar animações
- [ ] Auditar materiais e shaders
- [ ] Auditar memória
- [ ] Auditar CPU
- [ ] Auditar GPU
- [ ] Auditar multiplayer
- [ ] Testar missões
- [ ] Testar veículos
- [ ] Testar interfaces
- [ ] Testar touchscreen
- [ ] Testar teclado e mouse
- [ ] Testar controle Xbox
- [ ] Corrigir colisões
- [ ] Corrigir câmera
- [ ] Corrigir textos
- [ ] Corrigir tela branca em presets altos
- [ ] Corrigir travamentos e vazamentos
- [ ] Revisar integração launcher
- [ ] Preparar build Android
- [ ] Preparar build Windows
- [ ] Preparar build Linux
- [ ] Preparar build Xbox
- [ ] Preparar changelog, versão e lançamento

## Execução
- Inspecionar o estado real do projeto e dependências antes de alterar arquivos.
- Trabalhar na nuvem, sem Codex, preferencialmente na branch reborn-update para implementação; preservar funcionalidades, saves e assets existentes.
- Usar subagentes se disponíveis; integrar mudanças reais, sem placeholders.
- Registrar baseline e commits por sistema. Não disparar GitHub Actions enquanto a franquia estiver esgotada.
- Manter Android, Windows, Linux e Xbox como alvos; meta obrigatória de 60 FPS no Android em aparelhos-alvo.

## Validação
Executar regressão completa e registrar evidências por plataforma. Bloquear lançamento se houver falhas críticas ou metas obrigatórias não verificadas.

## Critérios de conclusão
- Cada objetivo marcado somente após integração e teste verificável.
- Registrar arquivos alterados, testes executados, resultados, regressões e bloqueios.
- Não inventar testes ou resultados. Se Unity, Blender, SDK ou hardware não estiver disponível, registrar pendência.
- Priorizar estabilidade; adiar itens não concluídos em vez de declarar sucesso fictício.
- Sete dias são uma meta de planejamento, não garantia de entrega.
