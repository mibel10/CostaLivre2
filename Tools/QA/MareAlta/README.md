# Frequência das Garças: teste de rede
Com .NET SDK 8 e as referências de um Player disponíveis:

```sh
python3 Tools/QA/MareAlta/validar_rede.py --managed /caminho/Managed
```

Executa a mesma campanha de 29 etapas em TCP local e KCP em memória,
com 80 ms nominais e 2% de perda configurada. A entrada dos dois papéis,
a navegação por rádio, a interrupção da dupla, a recuperação da sessão
e o embarque/desembarque passam pela sessão e pelo protocolo de produção.
A bancada controla as posições, a física não roda. Como a rotação em Y
da lancha usa `Quaternion.Euler` nativo da Unity, o teste troca apenas
as duas rotações de vetores sobre Y por seno/cosseno em uma cópia
temporária do arquivo. Não altera o código de produção, não abre Unity,
não conecta a uma sala externa e não valida desempenho ou controles reais.
