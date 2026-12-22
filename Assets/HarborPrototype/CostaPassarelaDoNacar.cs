using System;

namespace CostaLivre
{
    internal struct CostaPassarelaDoNacar
    {
        internal const float CentroX = 8.60f, CentroZRelativo = 56f, PivotZRelativo = 52.02f;
        internal const float Comprimento = 7.98f, Largura = 1.79f, Topo = .86f;
        internal const float SulSeco = 49.99f, NorteSeco = 62.05f, LimiteInferior = 49.5f, LimiteSuperior = 62.48f;
        internal const float TempoAberta = 24f, TempoDeGiro = 1.16f, TempoLivre = .36f;
        internal enum Fase { Guardada, Baixando, Aberta, Esperando, Subindo }
        internal Fase Estado { get; private set; }
        internal bool Apoio => Estado is Fase.Aberta or Fase.Esperando;
        internal bool Ativa => Estado != Fase.Guardada;
        internal float Progresso { get; private set; }
        internal float Angulo => -84f * (1f - Progresso * Progresso * (3f - 2f * Progresso));
        private float abertaPor, livrePor;

        internal static bool NaPassarela(float x, float y, float zRelativo) =>
            Math.Abs(x - CentroX) <= 1.33f && y is >= -.35f and <= 2.8f &&
            zRelativo is >= LimiteInferior and <= LimiteSuperior;

        internal void Alternar()
        {
            switch (Estado)
            {
                case Fase.Guardada:
                case Fase.Subindo:
                    Estado = Fase.Baixando;
                    break;
                case Fase.Baixando:
                    Estado = Fase.Subindo;
                    break;
                case Fase.Aberta:
                    livrePor = 0f;
                    Estado = Fase.Esperando;
                    break;
                case Fase.Esperando:
                    abertaPor = TempoAberta;
                    Estado = Fase.Aberta;
                    break;
            }
        }

        internal void PedirRecolher()
        {
            if (Estado == Fase.Aberta)
            {
                livrePor = 0f;
                Estado = Fase.Esperando;
            }
            else if (Estado == Fase.Baixando) Estado = Fase.Subindo;
        }

        internal void Avancar(float delta, bool ocupada)
        {
            if (!float.IsFinite(delta) || delta <= 0f) return;
            float dt = Math.Min(delta, .10f);
            switch (Estado)
            {
                case Fase.Baixando:
                    if (ocupada) return;
                    Progresso = Math.Min(1f, Progresso + dt / TempoDeGiro);
                    if (Progresso >= 1f)
                    {
                        abertaPor = TempoAberta;
                        Estado = Fase.Aberta;
                    }
                    break;
                case Fase.Aberta:
                    abertaPor = Math.Max(0f, abertaPor - dt);
                    if (abertaPor <= 0f) PedirRecolher();
                    break;
                case Fase.Esperando:
                    livrePor = ocupada ? 0f : livrePor + dt;
                    if (livrePor >= TempoLivre) Estado = Fase.Subindo;
                    break;
                case Fase.Subindo:
                    if (ocupada) return;
                    Progresso = Math.Max(0f, Progresso - dt / TempoDeGiro);
                    if (Progresso <= 0f) Estado = Fase.Guardada;
                    break;
            }
        }

        internal void Limpar() => this = default;
    }
}
