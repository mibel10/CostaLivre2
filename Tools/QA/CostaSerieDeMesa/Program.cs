using System;
using CostaLivre;
int n=0;
void Check(bool b){n++;if(!b)throw new Exception($"case {n}");}
foreach(bool domino in new[]{false,true})
foreach(int a in new[]{-1,0,1})
foreach(int b in new[]{-1,0,1})
foreach(int c in new[]{-1,0,1})
{
    CostaSerieDeMesa s=default;
    Check(!s.AbrirRodada(domino)&&!s.Registrar(0));
    s.Iniciar(domino);
    int v=0,d=0,e=0,i=0;
    foreach(int resultado in new[]{a,b,c})
    {
        Check(s.RodadaAtual==i+1 && !s.Concluida && !s.AguardandoResultado);
        Check(!s.AbrirRodada(!domino)&&s.AbrirRodada(domino)&&!s.AbrirRodada(domino));
        Check(!s.Registrar(-2)&&!s.Registrar(2)&&s.AguardandoResultado);
        Check(s.Registrar(resultado)&&!s.Registrar(resultado));
        i++;if(resultado==0)v++;else if(resultado==1)d++;else e++;
        Check(s.Rodadas==i&&s.Vitorias==v&&s.Derrotas==d&&s.Empates==e);
    }
    Check(s.Concluida&&!s.AbrirRodada(domino)&&!s.Registrar(1));
    Check(s.Resultado==(v==d?-1:v>d?0:1));
    s.Iniciar(!domino);
    Check(s.Ativa&&s.Domino!=domino&&s.Rodadas==0&&s.RodadaAtual==1&&s.Empates==0);
}
for(int bits=0;bits<32;bits++)
{
    bool valido=CostaSerieDeMesa.ContextoValido((bits&1)!=0,(bits&2)!=0,(bits&4)!=0,(bits&8)!=0,(bits&16)!=0);
    Check(valido==(bits==31));
    foreach(bool foco in new[]{false,true})
    foreach(bool suspenso in new[]{false,true})
        Check(CostaSerieDeMesa.PodeAvancar(valido,foco,suspenso)==(bits==31&&foco&&!suspenso));
}
for(int p=-2;p<=50;p++)
for(int esq=-2;esq<=7;esq++)
for(int dir=-2;dir<=7;dir++)
{
    int a=p/7,b=p%7;
    bool pecaValida=p>=0&&p<=48&&a<=b;
    bool inicio=esq==-1&&dir==-1;
    bool pontasValidas=esq>=0&&esq<=6&&dir>=0&&dir<=6;
    int mask=CostaGuiaDeDomino.Pontas(p,esq,dir);
    for(int lado=0;lado<=1;lado++)
    {
        bool pode=pecaValida&&(inicio||pontasValidas&&(a==(lado==0?esq:dir)||b==(lado==0?esq:dir)));
        Check(((mask&(1<<lado))!=0)==pode);
        int escolhido=CostaGuiaDeDomino.PontaDaJogada(mask,lado);
        Check(escolhido==-1?mask==0:(mask&(1<<escolhido))!=0);
        if(pode)Check(escolhido==lado);
    }
}
Check(CostaGuiaDeDomino.TemJogada(new[]{0,6,48},6,5));
Check(!CostaGuiaDeDomino.TemJogada(new[]{0,8,16},6,5));
Check(!CostaGuiaDeDomino.TemJogada(null,1,2));
for(int face=0;face<=6;face++)
{
    int mascara=CostaGuiaDeDomino.Pintas(face);
    Check(System.Numerics.BitOperations.PopCount((uint)mascara)==face && mascara<512);
    for(int i=0;i<9;i++)Check(((mascara>>i)&1)==((mascara>>(8-i))&1));
    foreach(float escala in new[]{.35f,.5f,1f,1.5f,2f})
    for(int lado=0;lado<2;lado++)
    for(int i=0;i<9;i++)
    {
        if((mascara&(1<<i))==0)continue;
        float x=(lado==0?5f:25.5f)+i%3*5f,y=6+i/3*5.5f;
        Check(x*escala>=0&&(x+3.8f)*escala<=43*escala&&y>=0&&y+3.8f<=26);
        Check(lado==0?x+3.8f<21.5f:x>21.5f);
    }
}
var rng=new Random(229);
for(int jogo=0;jogo<500;jogo++)
{
    CostaArcadeTreino arcade=default;
    int combo=0,melhor=0,acertos=0,tentativas=0,ultimo=0;
    for(int id=1;id<=36;id++)
    {
        arcade.AtualizarAlvo(id);
        if(id>ultimo+1)combo=0;
        if(rng.Next(3)!=0)
        {
            bool acertou=rng.Next(3)!=0;
            Check(arcade.Registrar(id,acertou)&&!arcade.Registrar(id,!acertou)&&!arcade.Registrar(id-1,true));
            Check(arcade.Estado(id)==(acertou?CostaArcadeTreino.EstadoAlvo.Acerto:CostaArcadeTreino.EstadoAlvo.Erro));
            Check(arcade.Estado(id+1)==CostaArcadeTreino.EstadoAlvo.Pronto);
            ultimo=id;tentativas++;if(acertou)acertos++;
            combo=acertou?combo+1:0;melhor=Math.Max(melhor,combo);
        }
        Check(arcade.Acertos==acertos&&arcade.Tentativas==tentativas&&arcade.Combo==combo&&arcade.MelhorCombo==melhor);
    }
}
for(int anterior=0;anterior<9;anterior++)
{
    int mask=0;
    for(int pos=0;pos<8;pos++)
    {
        int proximo=CostaArcadeTreino.ProximoAlvo(anterior,pos,false);
        Check(proximo>=0&&proximo<9&&proximo!=anterior&&(mask&(1<<proximo))==0);
        mask|=1<<proximo;
    }
    Check(mask==(511^(1<<anterior)));
    Check(CostaArcadeTreino.ProximoAlvo(0,anterior,true)==anterior);
}
Console.WriteLine($"{n} series checks passed");
