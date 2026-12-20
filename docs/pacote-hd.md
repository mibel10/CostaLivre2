# Costa Livre 2 · Pacote HD opcional

O pacote fornece materiais originais de 2048 × 2048 para carros, Costa Motors e orla de Santa Luz. A edição base não inclui os PNGs. O pacote é local e não altera saves, colisões, regras ou protocolo de rede.

## Instalação no PC

Use uma build **com suporte ao Pacote HD** para Windows ou Linux. A build #111 não lê o pacote. Extraia a pasta `CL2-HD` do ZIP ao lado do executável (não dentro de `_Data`). O resultado esperado é:

```text
(pasta do jogo)/
  (executável do jogo)
  CL2-HD/
    manifest.txt
    textures/
```

No menu Gráficos, ative Pacote HD. Para voltar ao original, desligue a opção. Para desinstalar tudo, feche o jogo e remova apenas a pasta `CL2-HD`. O Android e o Xbox permanecem com os materiais normais nesta primeira versão.

## Reproduzir e validar

O gerador e o empacotador do diretório `Tools/HD` rodam fora de `Assets`. Cada material tem cor, relevo (normal tangente +Y) e máscara (metal, oclusão e brilho). O comando de empacotar recebe a pasta de texturas e um caminho ZIP de destino. O empacotador requer Python 3.11+ e Pillow. Ele valida as oito famílias e os 24 PNGs estáticos, testa a integridade do ZIP e imprime o SHA-256. Não copie `CL2-HD` para dentro de `Assets`, `Resources` ou `StreamingAssets`.

## Aceitação no Player

1. Abra uma instalação sem a pasta opcional. Confirme que os presets existentes carregam normalmente, inclusive Super Batata.
2. Instale o ZIP, abra a Costa Motors e compare um carro prata e um carro colorido com o HD desligado e ligado. Confirme que as pinturas originais continuam distintas e que os carros podem ser trocados sem retenção crescente de memória.
3. Na orla de Santa Luz, compare pavimento, calçada e fachadas no mesmo lugar, horário e clima. Repita em tela dividida para verificar que os materiais aparecem nas duas câmeras sem duplicação de texturas.
4. Desative em sessão; confirme a restauração dos materiais originais inclusive depois de trocar de região. Teste reinício, arquivo faltando, ZIP não extraído e manifest inválido.
5. Registre FPS, memória e piores travadas na mesma rota e preset, com o pacote ausente, presente/desligado e ligado. Compilação de referência e checagem de arquivos não substituem esse teste.
