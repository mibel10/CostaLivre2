# Auditoria de mídia

Na raiz do jogo, com Python 3.9+ e `ffprobe` no PATH:

```sh
python3 Tools/QA/Midia/auditar.py .
(cd Tools/QA/Midia && python3 -B -m unittest -v)
```

A auditoria é somente leitura: inventaria bytes nos arquivos-fonte em Assets, identifica
codecs/canais e compara os importadores Unity. Estéreo da trilha e dos ambientes, áudio 3D
mono, taxa e quantidade de amostras dos dois loops PCM e leitura de amostras das falas
têm regras específicas. Um vídeo novo ou override de importação exige revisão explícita.
Não estima bytes instalados e não comprova qualidade sonora, repetição sem estalos ou
compatibilidade real de reprodução: essas verificações exigem Player Unity.
