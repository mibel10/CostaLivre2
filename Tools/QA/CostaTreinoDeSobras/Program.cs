using System;
using CostaLivre;
using B = CostaLivre.CostaBoliche22;
using F = CostaLivre.CostaBoliche22.Fase;
namespace UnityEngine
{
    public readonly struct Vector2
    {
        public readonly float x,y;
        public Vector2(float x,float y) {this.x=x;this.y=y;}
    }
    public static class Mathf
    {
        public static float Min(float a,float b) => MathF.Min(a,b);
        public static float Abs(float f) => MathF.Abs(f);
        public static float Clamp01(float x) => Math.Clamp(x,0,1);
        public static float Lerp(float a,float b,float t) => a+(b-a)*Clamp01(t);
    }
}
static class Program
{
    static int n;
    static void Eq(bool ok) { n++; if (!ok) throw new Exception("Check " + n); }
    static void Bola(B jogo,float mira,float forca,float passo)
    {
        int guard=0;
        while (MathF.Abs(jogo.Mira - mira) > passo*.84f && guard++<3000) jogo.Passo(passo);
        Eq(guard<3000 && jogo.Estado==F.Mira); jogo.Acionar();
        guard=0;
        while (jogo.Forca < forca && guard++<3000) jogo.Passo(passo);
        Eq(guard<3000 && jogo.Estado==F.Forca); jogo.Acionar();
        guard=0;
        while (jogo.Estado==F.Bola && guard++<3000) jogo.Passo(passo);
        Eq(guard<3000);
    }
    static void Main()
    {
        for (int hz=20;hz<=240;hz++)
        {
            var b=new B();
            float dt=1f/hz;
            b.Iniciar(treino:true);
            Eq(b.Treino && b.Rodada==1 && b.Restantes==3);
            Bola(b,0,.82f,dt);
            Eq(b.AcertosDoTreino==0 && b.Rodada==2);
            b.Iniciar(treino:true);
            Bola(b,-.28f,.74f,dt);
            Eq(b.AcertosDoTreino==1 && b.Rodada==2);
            Bola(b,.28f,.74f,dt);
            Eq(b.AcertosDoTreino==2 && b.Rodada==3);
            Bola(b,0,.74f,dt);
            Eq(b.AcertosDoTreino==3 && b.Rodada==4);
            Bola(b,-.07f,.81f,dt);
            Eq(b.AcertosDoTreino==4 && b.Estado==F.Resultado);
            b.Acionar();
            Eq(b.Treino && b.Rodada==1 && b.AcertosDoTreino==0 && b.Restantes==3);
            b.Cancelar(); Eq(!b.Ativo);
            b.Iniciar();
            Eq(!b.Treino && b.Restantes==10);
            for (int i=1;i<=5;i++)
            {
                Eq(b.Rodada==i && b.Jogada==1);
                Bola(b,0,.89f,dt);
            }
            Eq(b.Estado==F.Resultado && b.Total==50);
            b.Acionar();
            Eq(!b.Treino && b.Total==0 && b.Rodada==1 && b.Restantes==10);
        }
        Console.WriteLine($"{n} exact bowling engine checks passed");
    }
}
