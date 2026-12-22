using System;

namespace CostaLivre
{
    internal struct CostaPortaDoEntreposto
    {
        internal const float X = 34.65f, ZRelativo = 51.9f, Largura = 1.72f, Altura = 2.2f;
        internal const float Duracao = .65f, Espera = 16f;
        internal float Fracao { get; private set; }
        internal bool Bloqueia { get; private set; }
        internal bool QuerAbrir { get; private set; }
        private float recolher;
        internal bool TemEstado => QuerAbrir || Fracao > 0f;
        internal bool Fechada => !TemEstado;

        internal static bool Perto(float dx,float dy,float dz) =>
            Math.Abs(dy) <= .54f && Math.Abs(dx) <= .95f && Math.Abs(dz) >= .60f && Math.Abs(dz) <= 1.76f;
        internal static bool CorpoNoBatente(float dx,float dy,float dz) =>
            Math.Abs(dx) <= 1.13f && dy >= -.40f && dy <= Altura && Math.Abs(dz) <= .66f;

        internal void Alternar(float agora)
        {
            if (Fechada) Bloqueia = true;
            QuerAbrir = !QuerAbrir;
            if (QuerAbrir) recolher = agora + Espera;
        }

        internal bool ChecarFechamento(float agora,bool contexto) =>
            !QuerAbrir || !contexto || agora >= recolher;

        internal void PedirFechar() => QuerAbrir = false;

        internal void Resgatar(float agora)
        {
            QuerAbrir = true;
            Fracao = 1f;
            Bloqueia = false;
            recolher = agora + Espera;
        }

        internal void Avancar(float agora,float delta,bool livre,bool ocupado)
        {
            if (!TemEstado) { Bloqueia = true; return; }
            if (!float.IsFinite(delta) || delta <= 0f) return;
            float passo = Math.Min(.1f,delta) / Duracao;
            if ((!livre || agora >= recolher) && QuerAbrir) QuerAbrir = false;
            if (!QuerAbrir && ocupado)
            {
                // A porta nunca desce sobre um corpo. Se já tinha descido em
                // parte, recolha a lâmina sem ativar o colisor.
                Fracao = Math.Min(1f,Fracao + passo);
                if (Fracao >= 1f) Bloqueia = false;
                return;
            }
            Fracao = QuerAbrir ? Math.Min(1f,Fracao + passo) : Math.Max(0f,Fracao - passo);
            if (Fracao >= 1f) Bloqueia = false;
            if (Fracao <= 0f) Bloqueia = true;
        }
    }
}
