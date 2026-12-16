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
