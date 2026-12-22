using System;
using UnityEngine;

namespace CostaLivre
{
    // A pista usa a mesma simulação determinística em PC, toque e controle.
    // Nenhuma aposta, pagamento ou gravação é disparada por este componente.
    internal sealed partial class CostaBoliche22
    {
        internal enum Fase { Inativo, Mira, Forca, Bola, Resultado }
        internal Fase Estado { get; private set; }
        internal bool Ativo => Estado != Fase.Inativo;
        internal int Rodada { get; private set; }
        internal int Jogada { get; private set; }
        internal int Total { get; private set; }
        internal bool Treino { get; private set; }
        internal int AcertosDoTreino { get; private set; }
        internal const int TotalDeSobras = 4;
        private static readonly ushort[] sobras = {
            (1 << 3) | (1 << 6) | (1 << 7), // três à esquerda
            (1 << 5) | (1 << 8) | (1 << 9), // espelho à direita
            (1 << 1) | (1 << 2) | (1 << 4), // trio central
            (1 << 3) | (1 << 1) | (1 << 4) | (1 << 8) // combinação escalonada
        };
        internal int Restantes => Contar(pinos);
        internal int DerrubadosUltima { get; private set; }
        internal float Mira { get; private set; }
        internal float Forca { get; private set; }
        internal ushort Pinos => pinos;
        private ushort pinos;
        private float direcao,tempo,bolaX,bolaFim,bolaForca;
        private static readonly Vector2[] posicoes =
        {
            new(0,.70f), new(-.14f,.58f), new(.14f,.58f),
            new(-.28f,.46f), new(0,.46f), new(.28f,.46f),
            new(-.42f,.34f), new(-.14f,.34f), new(.14f,.34f), new(.42f,.34f)
        };
        internal void Iniciar(bool treino = false)
        {
            Treino=treino; AcertosDoTreino=0; DerrubadosUltima=0;
            Rodada=1; Jogada=1; Total=0; pinos=treino ? sobras[0] : (ushort)0x3ff;
            Mira=0; Forca=.15f; direcao=1; tempo=0;
            Estado=Fase.Mira;
        }
        internal void Cancelar() { Estado=Fase.Inativo; DestruirVisual(); }
        internal void Acionar()
        {
            if (Estado==Fase.Mira) { Estado=Fase.Forca; Forca=.15f; direcao=1; return; }
            if (Estado==Fase.Forca)
            {
                bolaX=0; bolaFim=Mira; bolaForca=Forca; tempo=0;
                Estado=Fase.Bola;
                return;
            }
            if (Estado==Fase.Resultado) Iniciar(Treino);
        }
        internal void Passo(float dt)
        {
            if (!float.IsFinite(dt) || dt<=0) return;
            dt=Mathf.Min(dt,.1f);
            if (Estado is Fase.Mira or Fase.Forca)
            {
                float v = Estado==Fase.Mira ? Mira + direcao*dt*.80f : Forca + direcao*dt*.75f;
                float lo=Estado==Fase.Mira ? -.72f : .15f;
                float hi=Estado==Fase.Mira ? .72f : 1f;
                if (v>=hi) {v=hi;direcao=-1;}
                if (v<=lo) {v=lo;direcao=1;}
                if (Estado==Fase.Mira) Mira=v; else Forca=v;
            }
            else if (Estado==Fase.Bola)
            {
                tempo+=dt;
                bolaX=Mathf.Lerp(0,bolaFim,Mathf.Clamp01(tempo/1.05f));
                if (tempo>=1.05f) Resolver();
            }
        }
        private void Resolver()
        {
            // As dez posições são pinos individuais; pinos caídos não retornam
            // até o próximo frame. A dispersão aumenta com a força escolhida.
            float raio=.105f+.19f*bolaForca;
            ushort antes=pinos;
            for(int i=0;i<posicoes.Length;i++)
            {
                float alcance=raio*(.85f+.15f*posicoes[i].y);
                if (Mathf.Abs(posicoes[i].x-bolaFim)<=alcance)
                    pinos=(ushort)(pinos & ~(1<<i));
            }
            // Ataque central forte transfere o impacto também aos pinos
            // externos: assim um strike é possível sem ressuscitar pinos.
            if (!Treino && Mathf.Abs(bolaFim) <= .08f && bolaForca >= .80f)
                pinos=0;
            RegistrarImpactoVisual(antes, pinos);
            DerrubadosUltima=Contar((ushort)(antes & ~pinos));
            Total+=DerrubadosUltima;
            if (Treino)
            {
                if (pinos==0) AcertosDoTreino++;
                if (Rodada==TotalDeSobras) {Estado=Fase.Resultado; return;}
                pinos=sobras[Rodada++];
                Mira=0; direcao=1; Estado=Fase.Mira;
                return;
            }
            if (pinos==0 || Jogada==2)
            {
                if (Rodada==5) {Estado=Fase.Resultado; return;}
                Rodada++; Jogada=1; pinos=0x3ff;
            }
            else Jogada=2;
            Mira=0; direcao=1; Estado=Fase.Mira;
        }
        private static int Contar(ushort bits)
        {
            int n=0; while(bits!=0){n+=bits&1;bits>>=1;} return n;
        }
        partial void DestruirVisual();
        partial void RegistrarImpactoVisual(ushort antes, ushort depois);
    }
}
