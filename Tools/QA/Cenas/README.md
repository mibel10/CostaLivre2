# Entrada, recarga e descarregamento de cenas

Na raiz de um checkout com as cenas e os scripts do projeto:

```sh
python3 -B Tools/QA/Cenas/auditar.py
python3 -B -m unittest discover -s Tools/QA/Cenas -v
dotnet run -c Release --project Tools/QA/Cenas
dotnet run -c Release --project Tools/MarePercursoTests
dotnet run -c Release --project Tools/SaveSmokeTests
```

- O inventário lê o YAML das cenas de texto, verifica referências internas e os vínculos de entrada do HarborRun, compara a lista de builds com os GUIDs e cruza o manifesto com o lockfile. Não abre recursos externos nem verifica a disponibilidade de pacotes no Editor.
- A bancada C# executa o ciclo e o adaptador de produção contra um motor de teste. Inclui pré-carga, promoção para entrada, espera de texturas, falha, recusa de recarga, reentrância e descarte. Os métodos condicionados por UNITY_EDITOR exigem validação separada.
- O teste de percurso abre arquivos temporários com CostaSlots e CostaArquivoTransacional. Uma trava real impede a escrita da escolha e, em outro caso, impede a restauração. A cena anterior fica presa ao mesmo livro até o próximo Awake.

## Verificação pendente no Unity

Somente em perfil descartável de QA: abrir a cena inicial nas configurações de build atuais, aguardar o início da pré-carga, desativar e reativar o GameObject do controlador. Entrar na campanha e repetir confirmando rapidamente com o controle. Verificar um único jogador, um NavMesh registrado e ausência de comandos repetidos. Voltar ao menu e trocar de slots durante a pré-carga, após o carregamento e com gravação pendente. Reabrir o jogo e comparar o slot, as prévias e os progressos individuais.

Abrir futebol de areia, sair e entrar novamente em solo e com anfitrião/cliente. Conferir pelo painel Hierarchy que a cena temporária sai e que a câmera retoma o campo de visão anterior. No Profiler, observar a contagem de objetos após várias trocas. Repetir os cenários em Players reais; os testes acima não medem FPS nem garantem compatibilidade.
