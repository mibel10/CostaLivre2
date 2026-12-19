# Costa Livre 2: pré-lançamento dos dias 09 e 10

Este relatório adianta os dias 09 e 10, conforme combinado. **Não é um anúncio de lançamento.** O Dia 08 (builds e compatibilidade) ainda não foi executado nesta rodada.

## Dia 09: regressões e congelamento

- O teste optativo do Player Linux aceitava um log real da build anterior #99, mesmo sem rodar as provas dos dias 06 e 07. Agora exige os dois resultados. Uma execução sem foco acusa que a retomada ainda precisa ser conferida; não é um teste de controle físico.
- A etapa optativa também rodava depois de disponibilizar o artefato. Agora o Linux com validação ativada só disponibiliza o pacote depois de passar no teste. O log ainda é guardado se falhar.
- Evidência: reprodução com o log antigo, oito testes do verificador/ordem do workflow e 27 de empacotamento; prova repetida com código do Dia 07 no Player Linux local. Bancadas de saves, percursos da campanha e criador de missões também passaram. Isso não confirma um workflow hospedado nem uma build final.
- Nenhuma build foi disparada. Não se confirma ausência de bugs críticos sem os testes de instalação e partida. O código **não foi congelado**.

## Evidência disponível antes de gerar pacotes

| Área | Comprovado | Ainda falta no pacote da revisão final |
| --- | --- | --- |
| Campanha/atividades | [Dia 06](validacao-dia-06.md): 16 aberturas e nove atividades no Player Linux sem janela; bancada cobriu três finais. | Jogar com tela, som e controle; validar falha, retomada e recompensa sem duplicação. |
| Multiplayer/tela dividida | [Dia 07](validacao-dia-07.md): 177 cenários locais, 116 retomadas e duas orientações no Player Linux. | Partida privada entre aparelhos, controles físicos e confirmação de compatibilidade. |
| Desempenho | Há medições de revisões antigas e ensaios de código. | Repetir o mesmo percurso na build final; não prometer 60 FPS no Android. |
| Pacotes | #96 Windows, #97 Android, #98 Xbox e #99 Linux são anteriores a esta etapa. | Builds e teste de instalação do mesmo commit em todas as plataformas. |

## Dia 10: decisão de candidata e distribuição

1. No Dia 08, fixar o SHA de referência e disparar **quatro execuções separadas em paralelo**, uma por plataforma. A opção **Todas** do workflow executa a matriz em série. Conferir o SHA exibido em cada execução; descartar da rodada qualquer resultado de outro commit. No Linux, marcar a opção de regressão do Player e guardar o log.
2. Arquivar por plataforma: SHA, ID da execução, URL do artefato, checksum do pacote, dispositivo/SO e resultado de instalação, primeira partida, fechamento e reabertura. Registrar plataforma não testada como pendente, não como aprovada.
3. Não congelar com bloqueador: falha de build/instalação, crash na abertura, perda de save ou recompensa duplicada, travamento de progressão ou falha de sessão essencial. Corrigir na `main`, gerar novamente os pacotes afetados e verificar que o conjunto escolhido vem de um único SHA.
4. Só quando os critérios passarem, apontar a candidata para aquele SHA. Não criar tag, página pública, release ou enviar a arte sem aprovação. Para teste externo, revisar notas, versão, hashes e plataformas antes do envio.
5. Gravar e editar a partir do [roteiro de 52 segundos](trailer-dia-10.md), com cenas da candidata real e sem anunciar funções não confirmadas.

Os campos de SHA final, artefatos, instalação, compatibilidade e publicação ainda não têm evidência. A candidata não foi criada e o trailer ainda não foi gravado.
