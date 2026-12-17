# Bugs

| Estado | Ocorrência | Ação |
|---|---|---|
| Em investigação | Fluxo solo de falha, retomada e cursor | 01 revisa; 02 reproduz e corrige se confirmado |
| Incidente prévio de CI | Xbox #63 falhou no Docker antes da Unity | Segundo job `153131703670` pendente na abertura; acompanhamento separado |

| Corrigido em bancada | Capotamento de pouso ignorava lado da deriva | `7a9dd6b38da2011d71e5c815cee6344821c9fc64`: magnitude só decide o limiar; deriva assinada decide o lado |

| Corrigido em bancada | Giro de carro sem piloto interrompido ao tocar o solo | `61becb14bd9bb2dde97a2f6019f3fbe8962043a9` |
| Corrigido em cálculo, visual pendente | Corte brusco da bruma e da miragem nas bordas | `59b714f22a744725e8ca05c753922b369ced013f` |
| Em correção | Dois cenários injetados de recuperação comprometida de save | 01, reprodução isolada com código real |
| Em reprodução | Contador de travamento e equidade de conversas de pedestres | 04 |

| Corrigido em bancada | Menu, F5 e ações podiam entrar no quadro da morte | `c41cf2cbe4a4088ccec2b94a3dc23faf7dc8fa23` |
| Corrigido em bancada | Passos por quadro podiam acumular falso bloqueio do pedestre | `f1a168af261873ed067091a7502ab843962e9012` |
| Corrigido em bancada | Pressão tratava cadência Android válida como sobrecarga | `1c9eaa28796fb1cf41e817da25e60da4b7f7cd53` |

| Em revisão, sem publicar | Na primeira migração de saves, geração antiga podia entrar quando a atual estivesse travada | 16 reproduziu com legado .old e preferências antigas; deve retornar a 01 |
| Em investigação | Android #62 compilou IL2CPP; plugin Gradle Android 9.1.1 não resolveu | 03 verifica conectividade com Maven oficial e versão da Unity |

| Corrigido em bancada | Após falha de leitura, primeira migração podia usar progresso antigo | `1a9aa5b593984c9f8b4d8e2e137b02ceca9e2d76`: bloqueio, recuperação expressa por reabertura e preservação dos outros slots, ver 17 e QA16 |
| Corrigido em bancada | Falha de síntese roubava voz de efeitos; alerta mudo diminuía trilha | `6ea61b14905fde582afd68da878376ddc5201ab4` e `0adafff25eb04620c6e9da28f138693bf7312ca6` |

- Corrigido na bancada: ambiente antigo permanecia durante transições e suspensão; vento da Vila iniciava durante o boot e podia voltar após pausa sem quadro. Pedestre desistia só por erro ao calcular rota, não por caminho fisicamente travado. B/Esc no Diário fechava toda a interface em vez de voltar uma página. A conferir em Unity.
- P2 confirmado (não duplicação): outra instância grava o slot; a instância antiga não sobrescreve, mas mantém recibo não confirmado só em RAM. Trava temporária e saldo no teto têm saídas distintas. Nunca reaplicar pagamento usando valor ou histórico curto.
- Recuperação defensiva de dimensão/superfície de exposição perdida, sem importar textura inválida e com composição neutra caso recriação falhe (não é confirmação do relato de tela branca). Corrigida perda de convite ainda válido quando somente o destinatário reconecta. Conflito de save agora tem diagnóstico interno, não resolução durável.
- Ré próxima à parede mudava de direção no subpasso final: corrigido em bancada. Dispositivo removido/substituído ou dedo extra herdavam gesto e moviam personagem/câmera: corrigido em bancada. QA achou P2 prévio: `Draw` atualiza safe area antes de `Update` e mantém posse de gesto antigo. 12 preparando correção separada.
- Corrigidos em bancada: PTT herdava o contato de outra tela atual; safe area recalculada no desenho mascarava troca de hitbox; falha da missão solo com vida deixava executar segurança/interação; repouso antes de alcançar a porta. Diagnóstico de serviço pendente convertido em mensagem curta e neutra sem novo retry.
- Corrigido em bancada: desserialização/reset do cenário podia acessar GameObject destruído; remapeamento podia receber entrada de P2 após perder P1; sirene distante retinha estado ao abrir/fechar menu; placa de Antutu tinha apenas texto flutuante. P1 antigo da Trilha atrás do muro eliminado ao mover início e estações para o lado de terra sem abrir a barreira.
- P1 introduzido na 05/06: carro que só desencaixava também entrava na varredura e podia causar dano indevido no personagem; corrigido na main antes de nova build. Último líder público perdia grupo apesar da reserva válida, corrigido. P2 pendente: P2 sem névoa desktop Alto/Ultra em split; não compartilhar fotômetro porque altera P1.
- Cobertura do NPC podia continuar marcada após descarregar teto; reabertura da busca é dirigida pela transição, não força reposição. Risco hipotético de migração v2 regravada por versão antiga comprovado em temporários; o formato do jogo NÃO foi atualizado.
17/12 06h — aderência offline perto do cais: (67,121), evento 0,7; chuva local 0,548607, grip observado 0,755835 em vez de 0,802501 caso siga o limiar local de 0,55. O cálculo do alagamento usa valor do núcleo, embora a chuva da pista já seja atenuada. Reproduzido em bancada; confirmar intenção e faixas com condução/Player antes da correção. Não misturar com os ganhos preservando comportamento.

17/12 08h — corrigido de forma isolada: a chuva do evento passa pelo mesmo cálculo local para aderência e alagamento. No fim da avenida leste (67;121), 0,755835→0,802501; no núcleo, 0,500000 preservado. Chuva geral e modo online permanecem no caminho anterior. Coordenação e QA independente: 297.192 verificações; autor: 1.386.240 amostras A/B de seleção de contexto e 8/8 sessões TCP/KCP. Pendente confirmar condução e tela dividida no Unity Player; não é ganho de FPS.

17/12 08h30 — corrigida a falsa “sala cheia” no TCP. Quando a sala tem vaga mas os desafios de entrada ocupam a admissão, a conexão aguarda na fila já existente. Mantém prazos, limites e recusa de lotação real; relay/KCP não muda. Autor: 8/10→10/10 entradas simultâneas válidas, 132/132 cenários completos; QA 10/10 independentes e coordenação 3/3 na base com os postes. A fila real depende do sistema operacional e o prazo do cliente ainda vale. Sem Unity ou teste pela internet.
