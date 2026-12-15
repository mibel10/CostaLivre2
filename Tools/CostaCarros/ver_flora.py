"""QA offline dos dois kits de vegetação. Não mede FPS nem executa Unity.
Na raiz do projeto: python3 -B Tools/CostaCarros/ver_flora.py
"""
from collections import Counter
from math import cos, pi, sin
from struct import pack

from album import OUT, ORIGEM, NORMAL, abrir, cross, dot, normalizar
from flora import Colecao, gerar


def ler(versao, modelos):
    arq = OUT/('Atelie'+versao+'.bytes')
    dados = arq.read_bytes()
    esperado = pack('<4sH',b'CLM2',len(modelos))+b''.join(m.pacote() for m in modelos)
    assert esperado == dados,(versao,'malhas não regeneradas')
    # abrir testa tamanho, índice, normal unitária, orientação e UV de cada face.
    kit = abrir(dados)
    for nome,pecas in kit.items():
        assert len(pecas)==1
        tinta,eixo,acabamento,cor,pivo,v,ids = pecas[0]
        assert (tinta,eixo,acabamento,cor[3],pivo)==(nome,0,NORMAL,0,ORIGEM)
        assert len(set(tuple(sorted(t)) for t in zip(*[iter(ids)]*3)))==len(ids)//3
        if nome in ('CopaDistante','GalhoDistante','Amendoeira'):
            # Soldar apenas para o teste: as costuras UV da malha são intencionais.
            arestas = Counter()
            volume = 0
            for i in range(0,len(ids),3):
                a,b,c = [v[j][:3] for j in ids[i:i+3]]
                arestas.update(((a,b),(b,c),(c,a)))
                volume += dot(a,cross(b,c))
            assert volume>0 and all(n==1 and arestas[y,x]==1 for (x,y),n in arestas.items()),nome
        if nome.startswith('Palma'):
            faces = Counter(tuple(sorted(v[j][:3] for j in t)) for t in zip(*[iter(ids)]*3))
            assert set(faces.values())=={2},(nome,'lâmina sem verso')
    print(versao,len(kit),'modelos,',len(dados),'bytes')
    return kit


def pontos(kit,nome):
    return {v[:3] for v in kit[nome][0][-2]}


def caixa(pts):
    return [(min(e),max(e)) for e in zip(*pts)]


def tris(kit,nome):
    return len(kit[nome][0][-1])//3


def transicao(kit,perto,longe,escala,tolerancia):
    a,b = pontos(kit,perto),pontos(kit,longe)
    assert tris(kit,longe)<tris(kit,perto)
    if not perto.startswith('Palma'):
        # Por ser uma casca, todo ponto distante veio da copa original.
        assert b.issubset(a) and caixa(a)==caixa(b)==[(-500,500)]*3
    else:
        assert caixa(a)[2]==caixa(b)[2],(perto,'pecíolo ou ponta mudou')
        assert (0,-550,-500) in b and (64,-1424,500) in b

    erros=[]
    for j in range(-6,7):
        elevacao=pi*j/12
        for i in range(1 if abs(j)==6 else 40):
            t=pi*i/20
            eixo=(cos(t)*cos(elevacao),sin(elevacao),sin(t)*cos(elevacao))
            dx,dy,dz=[e*s for e,s in zip(eixo,escala)]
            def apoio(vertices):
                return max(x*dx+y*dy+z*dz for x,y,z in vertices)
            erros.append(abs(apoio(a)-apoio(b)))
    print(f'{perto}: {tris(kit,perto)} → {tris(kit,longe)} faces, '
          f'desvio exterior máximo em {len(erros)} direções: {max(erros):.1f} mm')
    assert max(erros)<tolerancia,(perto,max(erros))


def verificar():
    c=Colecao()
    gerar(c)
    for p,s in c.moldes:normalizar(p,s)
    normal,leve=(ler(nome,c.catalogo[nome]) for nome in ('CidadeFlora','CidadeFloraLeve'))
    assert set(leve)==set(normal)-{'Palma','PalmaLonge','Coqueiro'}
    for nome in leve:
        assert tris(leve,nome)<tris(normal,nome),nome
    for kit in (normal,leve):
        movel=kit is leve
        sufixo='Movel' if movel else ''
        for tronco in ('Coqueiro'+sufixo,'Tronco'):
            assert caixa(pontos(kit,tronco))==[(-500,500),(-1000,1000),(-500,500)]
        assert caixa(pontos(kit,'AmendoeiraTronco'))==[(-500,500)]*3
        assert all(x*x+z*z<=1001**2 and 0<=y<=1000 for x,y,z in pontos(kit,'Amendoeira'))
        assert caixa(pontos(kit,'Bromelia'))[1]==(0,560)
        transicao(kit,'Ipe','CopaDistante',(3.15,2.95,2.85),90)
        transicao(kit,'IpeGalho','GalhoDistante',(2.55,2.15,2.25),80)
        transicao(kit,'Palma'+sufixo,'PalmaLonge'+sufixo,(.74,.65,2.35),90)
    # Antes da reforma: 1048/304 faces no ipê, 452/312 no coqueiro
    # (excluído o passe de sombra) e 132 no conjunto fixo da amendoeira.
    assert tris(leve,'Tronco')+tris(leve,'Ipe')+tris(leve,'IpeGalho')<=1048
    assert tris(leve,'Tronco')+tris(leve,'CopaDistante')+tris(leve,'GalhoDistante')<=304
    assert tris(leve,'CoqueiroMovel')+5*tris(leve,'PalmaMovel')<=452
    assert tris(leve,'CoqueiroMovel')+5*tris(leve,'PalmaLongeMovel')<=312
    assert tris(leve,'AmendoeiraTronco')+3*tris(leve,'Amendoeira')<=132
    assert tris(leve,'Bromelia')<=132
    print('Regeneração idêntica, envelopes, pivôs, LODs, UVs, normais e orçamentos OK.')


if __name__=='__main__':verificar()
