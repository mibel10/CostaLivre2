# Operação Overnight • Costa Livre 2

- Branch de trabalho `overnight/2026-12-06`; main preservada.
- Corrigido o regulador de carga de pedestres e trânsito: antes, uma meta de 30 FPS podia reduzir a população apesar de estar sendo cumprida. Agora usa a meta do jogo ou o refresh efetivo com VSync, com tolerâncias de entrada/saída e proteção contra pico isolado.
- Pendente: medir frame time na Unity com os mesmos percursos, em Android e desktop, com caps de 30 e 60. Não há promessa de 60 FPS.
- Próximos: eventos orgânicos da cidade, streaming e transições/pose do personagem, sem mudar o visual baseado na referência.

- C# de referência: Windows, Linux, Android e Xbox compilados. Sem Play Mode ou build.

- Eventos solo: caixa sem colisão nem coleta pelo batching, ocultada ao entrar online. Intervalo passa a contar do fim da ocorrência. Pontos sem chão ou ocupados são descartados. Validar em Play Mode e ao entrar/sair de sala.

- Portado o modelo v2 que já tinha sido preparado e aprovado, com a mesma aparência e as novas curvas de movimento. Usa o rig e as ações já existentes, sem alterar saves; visual padrão local e prévia do menu. Vestuário personalizado mantém visual clássico. Falta validar materiais, mira e clipping dentro da Unity.

- Elevador: o andar de destino do passageiro passa à frente do pré-carregamento especulativo. Sem ampliar o orçamento de streaming. Falta testar travessias em Play Mode.

- C# de referência recompilado em Windows, Linux, Android e Xbox após a alteração.

- NPCs de interiores: guias sem NavMesh permanecem em idle sem consultar velocidade de um agente desativado. Evita cálculos por sala quando não há visitante e a iluminação não precisa de atualização. C# de referência nos quatro alvos; testar guia, NPC em movimento e luzes no Play Mode.

- Áudio espacial: evita escritas nativas repetidas para volume estável e corte passa-baixas, sem interromper fades; lê a posição do ouvinte uma vez por efeito e reaproveita a relevância na escolha de voz. Efeito não tenta tocar se ouvinte foi destruído. C# com referências nos quatro alvos; validar audição, reverb e Profiler em Unity, sem ganho de FPS alegado.

- Saves: o leitor fixa o tamanho observado e recusa cabeçalho ou carga incompletos. Compartilha exclusão enquanto mantém a própria revisão aberta para não bloquear a substituição do slot inativo no Windows. Gravações de prévia fora de ordem não sobrescrevem o pedido mais recente do mesmo slot. C# de referência Windows/Linux/Android/Xbox e 11 verificações de leitura, fallback e recuperação executadas no Linux com `dotnet run --project Tools/SaveSmokeTests`. Validação de troca rápida e compartilhamento de arquivos no Windows/Unity continua pendente.

- Trânsito: a geometria de um incidente passa a ser sincronizada antes de os veículos consultarem a pista, inclusive quando o evento muda entre dois passos da frota. Uma consulta de colisão que enche o buffer sem confirmar o caminho livre agora faz o carro frear, em vez de tratar a leitura incompleta como pista vazia. C# de referência nos quatro alvos; falta validar incidente em Play Mode solo/host e medir o custo da sincronização eventual.

- Vibração Android: ausência transitória da Activity ou do contexto não desativa a vibração até reiniciar. Nova tentativa no próximo evento, no máximo uma por segundo durante a transição. Se a ponte do gerenciador moderno falhar, tenta o serviço legado; sem controle de amplitude, usa a amplitude padrão do aparelho. Compilação C# de referência para quatro alvos e quatro verificações com ponte Java simulada; validar pausa/retorno em aparelho ou build Android real.
