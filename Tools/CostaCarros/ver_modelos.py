from album import *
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
if __name__=='__main__':validar()

