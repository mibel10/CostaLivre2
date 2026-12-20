# Fontes dos materiais Ultra 4K

Quatro superfícies originais, sem imagens ou marcas de terceiros, próprias de Santa Luz:
asfalto remendado, cerâmica cobalto, couro automotivo costurado/perfurado e placa
esmaltada sem texto (o jogo conserva o texto e a localização).

Python 3.11+, dependências `numpy scipy pillow`:

```sh
python Tools/Ultra/gerar_pacote_ultra.py CL2-ULTRA-4K-v1.zip
python Tools/Ultra/verificar_pacote_ultra.py CL2-ULTRA-4K-v1.zip
```

O exportador produz o ZIP final diretamente, sem copiar um conjunto aberto de PNGs
ou ampliar imagens menores. A posição pseudorrandômica de cada grão e as camadas
periódicas são determinísticas. O manifesto é `CL2-ULTRA/manifest.txt`, seguido
das 12 texturas PNG com resolução real de 4096×4096: albedo RGB sRGB, normal
tangente RGB linear +Y e máscara RGBA linear (R metal, G oclusão, B reservado = 255,
A brilho/smoothness). Ao instalar, extraia `CL2-ULTRA` ao lado do executável conforme
a instrução da edição; não adicione o ZIP a Assets nem à distribuição base.

`--prever` gera amostra 512×512 com outro manifesto (não instalável) para a direção de
arte; passe a mesma opção ao verificador. `--prova imagem.png` no verificador desenha
uma prancha com luz simplificada (requer fonte DejaVu Sans), não uma captura do jogo.
Validação visual em Unity e perfis de memória/desempenho dependem de teste em jogo.
