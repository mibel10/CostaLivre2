"""Doze relíquias de Santa Luz, uma por ponto existente. Mantêm a posição e o bit do save."""
from talha import *

def medalha(p):
    aro(p,ORIGEM,.061,.492,.031,18,2)
    aro(p,(0,.469,0),.037,.081,.025,8,2)

def farol(p):
    perfil(p,[(-.351,0,0,.198,.148),(-.268,0,0,.2,.166),(.157,0,0,.119,.107),(.208,0,0,.174,.131)],7,.84)
    torno(p,ORIGEM,[(.22,.096),(.329,.096),(.35,.143),(.41,.027)],8,caps=True)

def ancora(p):
    haste(p,(0,-.312,0),(0,.204,0),.034,n=7)
    aro(p,(0,.289,0),.04,.096,.029,9,2)
    haste(p,(-.175,.118,0),(.175,.118,0),.027,n=6)
    curva(p,[(-.289,-.069,0),(-.223,-.213,0),(0,-.337,0),(.223,-.213,0),(.289,-.069,0)],.034,7)
    for s in(-1,1):painel(p,[(.219*s,-.118,.019),(.322*s,-.165,.019),(.34*s,-.014,.019)],(0,0,1),.038)

def chave(p):
    aro(p,(0,.213,0),.049,.146,.046,10,2)
    haste(p,(0,.114,0),(0,-.379,0),.045,n=6)
    for h in(-.32,-.209):bloco(p,(.082,h,0),(.14,.069,.074))

def roda(p):
    aro(p,ORIGEM,.037,.274,.038,16,2)
    torno(p,ORIGEM,[(-.065,.093),(.065,.093)],8,2,caps=True)
    for i in range(8):
        t=i*pi/4
        haste(p,(0,0,0),(.379*cos(t),.379*sin(t),0),.018,.031,6)
def bungalow(p):
    bloco(p,(0,-.115,0),(.467,.314,.21))
    painel(p,[(-.333,.052,.172),(0,.292,.172),(.333,.052,.172)],(0,0,1),.346)
    for z in(-1,1):bloco(p,(.084,-.16,z*.119),(.118,.198,.046))
def saude(p):
    bloco(p,(0,0,0),(.182,.613,.14))
    bloco(p,(0,0,0),(.614,.181,.141))
def viola(p):
    for y,r in ((-.163,.196),(.029,.139)):
        torno(p,(0,y,0),[(-.066,r*.86),(-.033,r),(.057,r)],9,2,caps=True)
    bloco(p,(0,.236,0),(.076,.33,.118))
    for h in(.276,.351):haste(p,(-.081,h,0),(.081,h,0),.016,n=5)
def vela(p):
    haste(p,(0,-.152,0),(0,.349,0),.017,n=6)
    painel(p,[(-.335,-.161,.091),(-.204,-.274,.091),(.196,-.274,.091),(.329,-.161,.091)],(0,0,1),.182)
    for x,h in((-.247,.248),(.22,.181)):
        painel(p,[(x,-.092,.032),(x*.102,h,.032),(x*.102,-.09,.032)],(0,0,1),.064)
def circuito(p):
    friso(p,ORIGEM,(.441,.466,.156))
    for i in (-1,0,1):
        haste(p,(-.343,i*.141,0),(.343,i*.141,0),.021,n=5)
        haste(p,(i*.141,-.353,0),(i*.141,.353,0),.021,n=5)
    friso(p,ORIGEM,(.251,.244,.218))
def chave_inglesa(p):
    aro(p,(0,-.248,0),.045,.099,.034,9,2)
    haste(p,(0,-.163,0),(0,.129,0),.047,n=7)
    curva(p,[(-.093,.298,0),(-.139,.193,0),(-.081,.093,0),(.079,.095,0),(.139,.189,0),(.103,.298,0)],.043,6)
def sol(p):
    torno(p,ORIGEM,[(-.095,.107),(0,.202),(.095,.107)],12,2,caps=True)
    for j in range(9):
        a=j*2*pi/9
        painel(p,[(cos(a+b)*r,sin(a+b)*r,.02)for b,r in[(-.177,.224),(.177,.224),(.062,.376)]],(0,0,1),.04)
def lua(p):
    curva(p,[(.066,.334,0),(-.156,.244,0),(-.266,.081,0),(-.238,-.113,0),(-.124,-.217,0),(.083,-.263,0),(.249,-.155,0)],.064,7)
    painel(p,[(0,.044,.031),(.119,.225,.031),(.218,.054,.031),(.119,-.065,.031)],(0,0,1),.062)

def gerar(c):
    for i,(nome,criar) in enumerate(zip(
            ('Ancora','Farol','Chave','RodaGigante','Vila','Socorro','Viola','Veleiro','Chip','Oficina','Poente','Crescente'),
            (ancora,farol,chave,roda,bungalow,saude,viola,vela,circuito,chave_inglesa,sol,lua))):
        p=c.molde('CidadeDistintivo','Insignia'+nome,'Relic '+str(i+1),'Sphere')
        medalha(p)
        criar(p)
        # Projeção nos dois lados e no perfil: a espessura externa é calibrada
        # pelo aro de custódia para o objeto continuar legível ao girar.
        aro(p,ORIGEM,.039,.476,.026,18,0)

