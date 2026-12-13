"""Regenerar os álbuns CLM2 e o registro da costa com Python 3 (apenas biblioteca padrão)."""
import marina, figurino, moradores, flora, rua, orla, interiores
from talha import Colecao
from ver_modelos import validar

if __name__=='__main__':
    marina.gerar()
    c=Colecao()
    figurino.gerar(c)
    moradores.gerar(c)
    flora.gerar(c)
    rua.gerar(c)
    orla.gerar(c)
    interiores.gerar(c)
    c.fechar()
    validar()
