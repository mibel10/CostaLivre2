# Costa Livre 2 · Pacote HD opcional

O pacote fornece materiais originais de 2048 × 2048 para carros, prévia da Costa Motors e da garagem, Oficina Costeira e orla de Santa Luz. Nas novas builds de PC, os PNGs vão dentro do Player e só são carregados ao ativar o pacote. O pacote é local e não altera saves, colisões, regras ou protocolo de rede.

## Instalação no PC

Nas novas builds normais para Windows e Linux, HD e Ultra vão no próprio jogo.
Extraia apenas a build normal e abra o jogo. Não há ZIP extra para instalar.
Instalações desktop antigas com suporte ao HD ainda aceitam `CL2-HD` ao lado do
executável quando os arquivos integrados não existem. A build #111 não lê o pacote.

Em **Opções → Gráficos → Ajustes avançados**, abra **Pacote HD**, selecione **Ligar Pacote HD** e fique no menu até aparecer **Ativo**. Use preset Médio ou superior e Texturas no Alto. O modo Super Batata não carrega esses arquivos. Para voltar ao original, desligue a opção. Para desinstalar tudo, feche o jogo e remova apenas a pasta `CL2-HD`. Quando a compressão de texturas em tempo de execução não funciona, o pacote tenta uma versão mais leve de até 1024 × 1024. O Android e o Xbox permanecem com os materiais normais nesta primeira versão.

## Reproduzir e validar

O gerador e o empacotador do diretório `Tools/HD` rodam fora de `Assets`. Cada material tem cor, relevo (normal tangente +Y) e máscara (metal, oclusão e brilho). Exemplo (Python 3.11+, Pillow, NumPy e SciPy; a geração e as saídas ficam fora de `Assets`):

```sh
python3 Tools/HD/gerar_texturas.py "/tmp/costa-hd"
python3 Tools/HD/verificar_texturas.py "/tmp/costa-hd"
python3 Tools/HD/empacotar.py "/tmp/costa-hd/textures" "/tmp/Costa-Livre-2-Pacote-HD-v1.zip"
```

O ZIP v1 entregue tem 118.119.427 bytes e SHA-256 `8ca1213301ed0278219bc9da190bb4cbea104377b8213106a7c8214f69936d74`. Ele valida as oito famílias e os 24 PNGs estáticos, testa a integridade do ZIP e imprime o SHA-256. Para checar o carregador de produção com a API gráfica simulada, rode `dotnet run --project Tools/HD/Contrato -- /caminho/do/ZIP`. O GitHub Actions incorpora os mapas em `StreamingAssets` do Player, após a compilação. Não adicione os binários à pasta `Assets` do repositório.

## Aceitação no Player

1. Abra uma instalação sem a pasta opcional. Confirme que os presets existentes carregam normalmente, inclusive Super Batata.
2. Instale o ZIP, abra a Costa Motors e compare um carro prata e um carro colorido com o HD desligado e ligado. Confirme que as pinturas originais continuam distintas e que os carros podem ser trocados sem retenção crescente de memória.
3. Na orla de Santa Luz, compare pavimento, calçada e fachadas no mesmo lugar, horário e clima. Repita em tela dividida para verificar que os materiais aparecem nas duas câmeras sem duplicação de texturas.
4. Desative em sessão; confirme a restauração dos materiais originais inclusive depois de trocar de região. Teste reinício, arquivo faltando, ZIP não extraído e manifest inválido.
5. Registre FPS, memória e piores travadas na mesma rota e preset, com o pacote ausente, presente/desligado e ligado. Compilação de referência e checagem de arquivos não substituem esse teste.

## Geometria HD: carros e calçadão

Builds com a expansão de geometria também mostram as melhorias da Orla Cinematográfica e de seis carros ao ligar a mesma opção. O ZIP do launcher continua sendo o v1; a geometria é montada pelo jogo. [Roteiro de validação da expansão](pacote-hd-geometria.md).
