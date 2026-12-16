# Bugs

| Estado | Ocorrência | Ação |
|---|---|---|
| Em investigação | Fluxo solo de falha, retomada e cursor | 01 revisa; 02 reproduz e corrige se confirmado |
| Incidente prévio de CI | Xbox #63 falhou no Docker antes da Unity | Segundo job `153131703670` pendente na abertura; acompanhamento separado |

| Corrigido em bancada | Capotamento de pouso ignorava lado da deriva | `7a9dd6b38da2011d71e5c815cee6344821c9fc64`: magnitude só decide o limiar; deriva assinada decide o lado |
