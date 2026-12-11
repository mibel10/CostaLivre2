# Protagonista: visual DIO (Parte 3)
 
A versão anime 3D substitui o visual padrão civil local (roupa e acessórios no padrão).
Uniformes, outros conjuntos, NPCs, protocolo multiplayer, saves e animações originais
não são trocados. O Calado anterior permanece como reserva se o novo recurso
ou material não puder ser montado; o Walker continua sendo a base da animação.

O FBX reusa a hierarquia e a pose de ligação do Walker. Tem uma malha, um único
slot de material, 29.686 triângulos e paleta embutida por vértice. O material URP usa
luz principal, sombras e neblina, sem texturas adicionais. Não há clipes duplicados
no novo FBX. Guarda-roupa e cenas existentes não precisam de migração.

## Verificar

```sh
blender -b -t 8 --python-exit-code 1 --python Tools/ArteConvidados/validar_protagonista_dio.py
```

O script compara os ossos e suas matrizes de repouso e reaplica 25 amostras
dos cinco clipes do Walker em Blender. Não substitui a validação da Unity.
Na Unity, iniciar um jogo civil com roupa padrão e confirmar que o filho
`Protagonista Dio` está com o SkinnedMeshRenderer ativo, sem material rosa.
Testar locomoção, salto, rolamento, mira e embarque. Trocar a roupa e retornar
ao padrão: o Walker deve aparecer com a roupa escolhida e o DIO deve voltar
ao restaurar o padrão. Conferir a renderização também numa build Android.

Referência visual: [DIO em Stardust Crusaders](https://jojo-portal.com/en/anime/sc/character/07/).
A malha e o figurino são um estudo de fã; nenhum arquivo de arte oficial foi
incluído. Base anatômica MakeHuman (dados [CC0](https://github.com/makehumancommunity/makehuman/blob/master/LICENSE.md)).
