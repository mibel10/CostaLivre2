# Saves: leitura por duas versões e rollback

Bancada local .NET 8 e Python 3. Congele os dois commits na mesma cópia
do Git e execute sem executar o jogo:

```sh
python3 -B Tools/QA/VersoesSave/validar.py --a 68fcd416e92e9c3eaf3e7388ee6319f0bd2f8502 --b bd105d0cd2fe21cd0989280e41725cbf0969cd61
```

Se a cópia for rasa, os dois commits precisam estar presentes nela. Não há
download de pacote, ações remotas, escrita no checkout ou leitura dos dados
do jogo instalado. A bancada congela só os fontes dos commits e usa caminhos
numerados que ela criou no diretório temporário. Interrompe exclusivamente
os processos filhos da própria bancada.

A e B compilam o ledger e o arquivo transacional do jogo contra os substitutos
da suíte Liberdade. As versões v2 e os recibos de serviço são **payloads de
teste**, não funcionalidades presentes em uma build. O teste demonstra a
perda do livro/da marca pelo escritor A, e os riscos de publicação em dois
arquivos. A situação atual só distingue e mostra o diagnóstico; não faz replay.

O dotnet pode ser indicado por `DOTNET`. A bancada foi executada em .NET 8
sobre Linux. Não comprova comportamento do Player/JsonUtility, arquivos
Android/UWP, cloud saves, ou recuperação de queda de energia.
