# Conferência de pacotes Reborn

Depois de compilar, antes de enviar um artefato, use Python 3.10+ na raiz do projeto:

```sh
python3 Tools/QA/Pacotes/validar.py Android
python3 Tools/QA/Pacotes/validar.py Windows
python3 Tools/QA/Pacotes/validar.py Linux
python3 Tools/QA/Pacotes/validar.py Xbox
```

No Windows, use `python` no lugar de `python3`. A opção `--builds CAMINHO` muda
a raiz de saída, que por padrão é `Builds`. Para Linux, verifique no sistema de
arquivos Unix, antes de criar o TAR. Para Xbox, forneça os arquivos da etapa de
empacotamento `-PackageOnly`, que exporta o certificado público de teste ao lado
do APPX. Um pacote assinado separadamente pelo desenvolvedor pode usar outro nome
de certificado e não é o alvo desta conferência.

O teste rápido procura executáveis e bibliotecas do perfil esperado, dados dos
Players de desktop, conteúdo obrigatório de APK IL2CPP ARM64 e APPX x64, CRC dos
ZIPs e presença dos componentes de assinatura UWP. **Não verifica a cadeia de
confiança**, não instala, não acessa chaves, não executa binários e não mede FPS.
A aprovação exige ainda gerar e instalar a revisão nos dispositivos de teste.

Testes locais com estruturas sintéticas e arquivos temporários:
`python3 -B -m unittest discover -s Tools/QA/Pacotes -v`.
