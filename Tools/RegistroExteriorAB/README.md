# Registro das malhas exteriores: comparação A/B

Execute na raiz do repositório. Requer Python 3, Git, .NET SDK 8 e a pasta da
Unity que contém `UnityEngine.CoreModule.dll`. Não inicia Unity, não instala
pacotes e não usa rede ou CI.

```sh
python3 "Tools/RegistroExteriorAB/reproduzir.py" --refs "$UNITY_MANAGED_DIR"
```

O parâmetro `--refs` também pode ser omitido se `UNITY_MANAGED_DIR` já estiver
definido. Use `--dotnet` ou `DOTNET` para apontar outro executável do SDK.
A comparação usa por padrão `8d3da6d` como código anterior. Esse commit
precisa estar no histórico local. Se necessário, escolha outro commit anterior
à otimização com `--antes COMMIT`.

O runner extrai `Registrar` das duas versões de `CostaExteriorStreaming.cs`
e compila os trechos em uma pasta temporária. Os dois casos recebem as mesmas
fontes: a rodovia produzida por `MontarPistas` nos dois perfis, limites e
contagens dos catálogos urbanos CLM2 do projeto e casos adversos de partição,
troca de submalha, atualização da malha entre registros e entradas inválidas.
Os arquivos de arte são lidos no lugar, sem cópias. A prova compara a ordem
e identidade das fontes, matrizes, raio, bytes previstos, filtros e formato de
índice. Ao executar, uma diferença nesses resultados faz o teste falhar.

As classes que acessam Unity nativa são **dublês que registram chamadas**.
A prova não cria Textures, Renderers ou Meshes nativas nem mede o carregamento
do jogo, FPS ou memória do Player. O gerador de rodovia é real, mas o agrupamento
e as primitivas são reconstruídos para o ensaio. A bancada não substitui o
percurso no Player nos perfis leve e detalhado.

Referência da primeira execução: 7.416 para 2.472 resoluções de malha no
conjunto rodovia + módulos, com os mesmos raios e orçamentos. Os tempos
em milissegundos e bytes da bancada dependem do SDK e do hardware.
