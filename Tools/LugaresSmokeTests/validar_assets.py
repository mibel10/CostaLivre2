"""Verifica reorganização do URP contra uma árvore git anterior sem depender do Editor."""
from pathlib import Path
import re, subprocess, sys

raiz = Path(__file__).resolve().parents[2]
base = sys.argv[1] if len(sys.argv)>1 else "4305e910154bbf9a4ee3203a989644a802492a98"
def git(*args, data=None):
    return subprocess.run(["git", *args], input=data, cwd=raiz,
                          stdout=subprocess.PIPE, check=True).stdout

# Lê blobs em lote para não confundir arquivos ausentes de checkout parcial com remoções.
itens = {p: info.rsplit(" ", 1)[-1] for info, p in
         (l.split("\t", 1) for l in git("ls-tree","-r",base,"--","Assets").decode().splitlines())}
origem = [p for p in itens if p.endswith(".meta") or p.startswith("Assets/Settings/")]
blobs = git("cat-file","--batch",data="".join(itens[p]+"\n" for p in origem).encode())
antigos = {}
offset = 0
for nome in origem:
    fim = blobs.index(b"\n",offset)
    n = int(blobs[offset:fim].split()[2])
    antigos[nome] = blobs[fim+1:fim+1+n]
    offset = fim+n+2
def guid(data):
    return re.search(rb"^guid: ([\da-fA-F]{32})\s*$",data,re.MULTILINE).group(1)
guids = {}
for p, data in antigos.items():
    if p.endswith(".meta"):
        g = guid(data)
        assert g not in guids, ("GUID repetido na base", guids.get(g), p)
        guids[g] = p
referencias = 0
for pasta in ("Renderizadores","PerfisURP","Ambientes"):
    meta = raiz/"Assets/Settings"/(pasta+".meta")
    assert b"folderAsset: yes" in meta.read_bytes()
    g = guid(meta.read_bytes())
    assert g not in guids, ("colisão de pasta",pasta)
    guids[g] = pasta
movidos = 0
for p in origem:
    if not p.startswith("Assets/Settings/") or not p.endswith(".asset"):
        continue
    nome = Path(p).name
    alvos = list((raiz/"Assets/Settings").rglob(nome))
    assert len(alvos)==1, (p,alvos)
    destino = alvos[0]
    assert destino.read_bytes()==antigos[p], ("conteúdo diferente",p)
    assert Path(str(destino)+".meta").read_bytes()==antigos[p+".meta"], ("meta diferente",p)
    if destino != raiz/p:
        movidos += 1
        for arquivo in (raiz/"Assets").rglob("*.cs"):
            assert p.encode() not in arquivo.read_bytes(), ("caminho antigo",arquivo)
    for ref in re.findall(rb"guid: ([\da-f]{32})",destino.read_bytes()):
        if ref in guids and guids[ref].startswith("Assets/Settings/"):
            referencias += 1
assert movidos == 11 and referencias >= 5, (movidos,referencias)
print(f"{len(guids)-3} GUIDs de origem; 3 pastas; {movidos} assets e .meta idênticos; {referencias} referências URP internas preservadas.")
