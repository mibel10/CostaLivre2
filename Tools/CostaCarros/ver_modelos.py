from album import *
import re

def validar_lotes():
    """Espelha o contrato de HarborBlockout.MontarNaRua em todos os kits referenciados."""
    usos=set()
    for p in sorted(OUT.parents[1].glob('*.cs')):
        texto=p.read_text(encoding='utf-8-sig')
        for chamada in re.finditer(r'\.MontarNaRua\(\s*"([^"]+)"\s*,\s*([^,]+),',texto):
            album,expr=chamada.groups()
            # Há seleções condicionais entre o modelo leve e o de detalhe.
            nomes=re.findall(r'"([^"]+)"',expr)
            assert nomes,(p.name,expr,'verificar construção dinâmica')
            for nome in nomes:usos.add((album,nome))
    ultimo=None
    for album,modelo in sorted(usos):
        assert album.startswith('Cidade'),(album,modelo,'grupo somente GPU')
        if album!=ultimo:
            modelos=abrir((OUT/('Atelie'+album+'.bytes')).read_bytes())
            ultimo=album
        assert modelo in modelos,(album,modelo,'kit ausente')
        for nome,eixo,acabamento,cor,pivo,v,ids in modelos[modelo]:
            assert not eixo and pivo==ORIGEM,(album,modelo,nome,'peça móvel em lote estático')
            assert acabamento not in (CRISTAL,VIDRACA),(album,modelo,nome,'material translúcido em lote opaco')
    print('Módulos urbanos opacos, legíveis e sem pivô:',len(usos))

def validar():
    allmodels={}
    for path in sorted(OUT.glob('Atelie*.bytes')):
        models=abrir(path.read_bytes())
        print(path.name,path.stat().st_size,len(models),'modelos')
        for k,parts in models.items():
            for parte in parts:
                ids=parte[-1]
                assert len(set(tuple(sorted(t)) for t in zip(*[iter(ids)]*3)))==len(ids)//3,(k,parte[0],'faces duplicadas')
            t=sum(len(a[-1])//3 for a in parts)
            v=sum(len(a[-2]) for a in parts)
            print(' ',k,len(parts),'grupos',v,'verts',t,'tris')
            if path.stem.endswith('Leve'):assert allmodels[k]>t,(k,t)
            else:allmodels[k]=t
    print('Total',len(allmodels),'modelos distintos')
    validar_lotes()
if __name__=='__main__':validar()

