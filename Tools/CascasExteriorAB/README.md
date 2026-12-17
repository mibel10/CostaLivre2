# LOD das fachadas: comparação local em .NET 8

Na raiz do repositório, com Python 3 e a revisão anterior disponível no Git:

```sh
python3 "Tools/CascasExteriorAB/comparar.py"
```

Use `--antes COMMIT` para comparar com outra revisão anterior que contenha
o mesmo trecho de registro e atualização. Esta ferramenta usa os arquivos
da cópia de trabalho e compila o código de ambas as versões num diretório
temporário. Não depende de Unity ou de serviços de rede.

O ensaio percorre uma amostra reconstruída de 35 volumes de Santa Luz e dos três
distritos, em solo e dupla, nos perfis leve e com transições. Compara as mudanças
de material na mesma ordem e o estado de cada casca (distância, malha, sombras e
LOD). Há verificações adicionais de limites da faixa, coordenadas inválidas e uma
vizinhança que não permite pular testes no eixo Z. O código de registro, seleção e
transição vem do jogo. Bounds, renderizadores e demais APIs da Unity são dublês.

A medição usa o perfil leve, 20 ciclos de 1.500 revisões por amostra, quatro
aquecimentos e mediana de 17 rodadas alternando A/B e B/A. A contagem é de
chamadas a SqrDistance, não de draw calls. O tempo e os bytes medidos são só
da execução .NET. Não medem o custo nativo ou o FPS do jogo.
