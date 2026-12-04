# Amizades do Costa Livre 2 no launcher Windows e Linux

A lista vem de Unity Friends, sem banco social paralelo. O jogo usa o PlayerId existente, no projeto e ambiente Unity já usados pelo multiplayer. O launcher recebe apenas dados de exibição num pedido local com nonce aleatório e validade curta; nunca recebe credenciais nem publica presença. A V1 do launcher é só leitura.

## Habilitar o vínculo permanente

1. No Unity Dashboard, em Authentication → Identity providers, habilite Unity Player Accounts e inclua a plataforma PC.
2. No Unity Editor, abra Services → Unity Player Accounts → Configure e preencha o Client ID **público** no projeto. A configuração atual ainda precisa desse ID. Veja [o procedimento oficial](https://docs.unity.com/en-us/authentication/unity-player-accounts).
3. Compile o jogo Windows (a interface de vínculo permanente permanece nela). Em Online → Amigos, clique em **Vincular conta** e conclua no navegador. O código vincula à conta já ativa, em vez de criar outra.
4. Valide com duas contas: compare o ID anterior e o posterior; adicione um amigo no jogo, abra o launcher, confira a amizade e faça o amigo entrar/sair de uma sala. Repita com o jogo fechado após a primeira sincronização. Nenhum fluxo deve inventar presença ou substituir o PlayerId.

A consulta local funciona no Windows e no Linux com a sessão Unity já configurada, mesmo sem vínculo permanente. No Linux, o launcher e o jogo devem compartilhar o mesmo XDG_DATA_HOME ou o diretório padrão ~/.local/share do usuário. Se não houver sessão recuperável, o modo auxiliar pede para abrir o jogo e não cria conta. Convites e entrada em sala continuam no jogo até uma etapa própria.
