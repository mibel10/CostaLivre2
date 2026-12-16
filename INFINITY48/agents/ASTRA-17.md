# Astra 17 · Arquitetura e integração

- Estado no início: na fila; ainda não iniciado.
- Em execução: nenhuma tarefa atribuída nesta onda
- Concluído: nada verificado.
- Pendente: Arquitetura e integração e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: aguardar vaga e consultar fila de integração.
- Próxima ação: selecionar escopo verificável ao assumir a frente

Iniciado GPT-6.3 Astra / Persistente. Integração e correção de risco de migração de save reproduzido pelo 16; patches 01/16 isolados na nuvem, não publicados. Reabrir sem migrar fallback temporário e testar 11 casos antes da revisão independente.

Corrigiu primeira migração e consolidou os patches em `1a9aa5b593984c9f8b4d8e2e137b02ceca9e2d76`, publicada após leitura cruzada com 16. Mudou 19 arquivos isolados do ciclo de save e suas provas. Testes: 11/11 migrações, 71/71 sessão, 36/36 falhas temporárias após abrir. Sem Unity. Próximo: validar P2 seletor/UX em Player e não retornar ao fallback incerto.

Investigado P2: 18/18 casos em três slots/processos, sem duplicação e sem sobrescrita; renomeação ambígua injetada derruba inferência de não pagamento. Encaminhado à 01 só diagnóstico; versão durável não iniciada.
913b9e55e15c9b648ccc98edb82e19e48ff39684: motivo curto na HUD/troca de slot, histórico de salva incerta prioritário; não recarrega, não escreve nem diz que não pagou. Prova física de layout pendente.
7216b34f8cc84b3425cfdf7e4a90375dba3a4a92: QA 24/24 com fontes A e B e saves fictícios. Binário A reaberto pode regravar geração v2 hipotética; sidecar perde/duplica dependendo da ordem. Mantenha aviso atual; rollout futuro com autoridade/perfil separado e verificação Unity/FS. Sem mudança de schema.