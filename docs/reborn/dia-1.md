# Costa Livre 2 — Reborn Update 2.0
## Dia 1 — Arquitetura e mundo aberto
Data: 15/12/2026

## Objetivos (25)
- [ ] Auditar projeto Unity
- [ ] Refatorar arquitetura C#
- [ ] Eliminar sistemas redundantes
- [ ] Remover código obsoleto
- [ ] Reconstruir gerenciamento de cenas
- [ ] Reorganizar assets preservando GUIDs
- [ ] Refazer carregamento do mundo
- [ ] Dividir cidade em regiões
- [ ] Reconstruir centro urbano
- [ ] Reconstruir bairros residenciais
- [ ] Remodelar região comercial
- [ ] Remodelar praias
- [ ] Reconstruir rodovias
- [ ] Refazer ruas e calçadas
- [ ] Criar praças
- [ ] Criar parques
- [ ] Adicionar interiores
- [ ] Reconstruir lojas
- [ ] Criar estacionamentos e garagens
- [ ] Melhorar vegetação
- [ ] Criar pontos turísticos originais
- [ ] Adicionar locais secretos
- [ ] Refazer colisões ambientais
- [ ] Reconstruir navegação NPC
- [ ] Integrar streaming assíncrono

## Execução
- Inspecionar o estado real do projeto e dependências antes de alterar arquivos.
- Trabalhar na nuvem, sem Codex, preferencialmente na branch reborn-update para implementação; preservar funcionalidades, saves e assets existentes.
- Usar subagentes se disponíveis; integrar mudanças reais, sem placeholders.
- Registrar baseline e commits por sistema. Não disparar GitHub Actions enquanto a franquia estiver esgotada.
- Manter Android, Windows, Linux e Xbox como alvos; meta obrigatória de 60 FPS no Android em aparelhos-alvo.

## Validação
Testar carregamento e descarregamento de regiões, referências de cenas, navegação e regressões de saves.

## Critérios de conclusão
- Cada objetivo marcado somente após integração e teste verificável.
- Registrar arquivos alterados, testes executados, resultados, regressões e bloqueios.
- Não inventar testes ou resultados. Se Unity, Blender, SDK ou hardware não estiver disponível, registrar pendência.
- Priorizar estabilidade; adiar itens não concluídos em vez de declarar sucesso fictício.
- Sete dias são uma meta de planejamento, não garantia de entrega.

## Resultado do trabalho
Veja [entrega e verificação do Dia 1](resultado-dia-1.md) para as alterações integradas, testes executados e validações ainda pendentes.
