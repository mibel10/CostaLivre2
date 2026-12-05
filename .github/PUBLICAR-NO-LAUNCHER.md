# Preparar uma build para o launcher
1. Em **Actions → Preparar release do launcher**, selecione **Run workflow** na main.
2. Deixe **Automático (mesmo commit)** ou escolha Windows/Linux. Para selecionar uma execução específica, cole opcionalmente o número do link da build.
3. **Somente prévia** mostra o commit e os pacotes sem upload. **Criar rascunho** verifica os pacotes, coloca os nomes certos e envia para uma pré-release em rascunho no repositório [CostaLivre2-Downloads](https://github.com/mibel10/CostaLivre2-Downloads/releases).
4. Confira o commit (pode ser anterior à main se ainda não saiu build nova) e os arquivos no rascunho. Só então use **Publish release** no GitHub. O launcher exige que o jogador tenha optado por receber betas.

O GitHub só oferece o botão quando o workflow está na branch padrão. Não é necessário baixar ou renomear arquivos, e o workflow não compila nada. Em automático, o pacote complementar só pode vir de outra execução se tiver o mesmo commit. Rascunhos nunca afetam quem já está jogando.

## Configuração única
Crie um [token fine-grained](https://github.com/settings/personal-access-tokens/new) com acesso ao **CostaLivre2-Downloads** apenas e permissão **Contents: Read and write**. Salve como **CL2_DOWNLOADS_RELEASE_TOKEN** nos [segredos do Actions do repositório privado do jogo](https://github.com/mibel10/CostaLivre2/settings/secrets/actions). Não envie o token pelo chat. A prévia usa apenas o token temporário de leitura do próprio workflow e não precisa desse segredo. Se uma transferência falhar, o rascunho pode ficar incompleto; não publique esse rascunho.
