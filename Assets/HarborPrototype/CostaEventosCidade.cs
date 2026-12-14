using System;

namespace CostaLivre
{
    internal enum TipoEventoCidade
    {
        Nenhum = 0,
        BlitzPolicial = 1,
        TemporalOrla = 2,
        CarnavalOrla = 3
    }

    [Serializable]
    internal sealed class CostaEventoCidadeFrame
    {
        public int sequence;
        public int tipo;
        public float restante;
        public float x;
        public float y;
        public float z;
        public int recompensa;
    }

    // O disparo local ocorre antes da confirmação do nível de procura. A
    // primeira amostra ainda pode chegar zerada, principalmente pela rede.
    internal struct CostaPassagemBlitz
    {
        private int abordagem, perseguicao;

        internal bool Atualizar(int sequencia, float distancia, int nivel, float velocidade,
            float restante, out bool disparou)
        {
            disparou = sequencia > 0 && abordagem != sequencia &&
                CostaEventosCidadeRegras.BlitzDisparaPerseguicao(distancia, nivel, velocidade);
            if (disparou) abordagem = sequencia;
            if (sequencia <= 0) return false;
            if (abordagem == sequencia && nivel > 0) perseguicao = sequencia;
            return CostaEventosCidadeRegras.BlitzConcluida(distancia, restante, nivel, perseguicao == sequencia);
        }
    }

    internal static class CostaEventosCidadeRegras
    {
        internal const float IntervaloMin = 240f;
        internal const float IntervaloMax = 360f;
        internal const float DuracaoEvento = 90f;
        internal const float RaioBlitz = 26f;
        internal const float RaioCarnaval = 42f;
        internal const float VelocidadeFurarBlitz = 11f;
        internal const int BonusBlitz = 250;
        internal const int BonusTemporal = 300;
        internal const int BonusCarnaval = 220;
        internal const float MultiplicadorAtritoTemporal = 0.72f;

        private static bool Finito(float valor)
        {
            return !float.IsNaN(valor) && !float.IsInfinity(valor);
        }

        internal static bool ValidarQuadro(CostaEventoCidadeFrame quadro)
        {
            if (quadro == null) return false;
            if (quadro.tipo < 0 || quadro.tipo > 3) return false;
            if (quadro.sequence < 0) return false;
            if (quadro.recompensa < 0 || quadro.recompensa > 1000) return false;
            if (!Finito(quadro.x) || !Finito(quadro.y) || !Finito(quadro.z) || !Finito(quadro.restante))
            {
                return false;
            }
            return quadro.restante >= 0f && quadro.restante <= DuracaoEvento + 1f;
        }

        internal static TipoEventoCidade ProximoTipo(TipoEventoCidade anterior, int seed)
        {
            uint hash = unchecked((uint)seed * 2654435761u) ^ 0x9E3779B9u;
            if (anterior == TipoEventoCidade.Nenhum)
            {
                return (TipoEventoCidade)(1 + (int)(hash % 3u));
            }

            int passo = 1 + (int)(hash % 2u);
            int baseIdx = ((int)anterior - 1 + passo) % 3;
            return (TipoEventoCidade)(1 + baseIdx);
        }

        internal static bool BlitzDisparaPerseguicao(float dist, int nivel, float vel)
        {
            return dist <= RaioBlitz && (nivel >= 1 || vel >= VelocidadeFurarBlitz);
        }

        internal static bool BlitzConcluida(float distancia, float restante, int nivel, bool houvePerseguicao) =>
            (restante <= 5f && distancia > RaioBlitz) || (houvePerseguicao && nivel == 0);

        internal static int BonusPorEvento(TipoEventoCidade tipo)
        {
            switch (tipo)
            {
                case TipoEventoCidade.BlitzPolicial: return BonusBlitz;
                case TipoEventoCidade.TemporalOrla: return BonusTemporal;
                case TipoEventoCidade.CarnavalOrla: return BonusCarnaval;
                default: return 0;
            }
        }

        internal static float MultiplicadorAtrito(TipoEventoCidade tipo, float intensidade)
        {
            if (tipo != TipoEventoCidade.TemporalOrla || intensidade <= 0f)
            {
                return 1f;
            }
            float t = intensidade > 1f ? 1f : intensidade;
            return 1f - (1f - MultiplicadorAtritoTemporal) * t;
        }
    }

    internal sealed class CostaDiretorEventos
    {
        private TipoEventoCidade _ultimoTipo;
        private int _seedInicial;

        internal TipoEventoCidade Tipo { get; private set; }
        internal float ProximoEm { get; private set; }
        internal float Restante { get; private set; }
        internal int Sequencia { get; private set; }
        internal bool IniciouAgora { get; private set; }
        internal bool TerminouAgora { get; private set; }
        internal float X { get; private set; }
        internal float Y { get; private set; }
        internal float Z { get; private set; }

        internal CostaDiretorEventos(int seed = 0)
        {
            _seedInicial = seed;
            Reset(seed);
        }

        private readonly CostaEventoCidadeFrame quadroCache = new CostaEventoCidadeFrame();

        internal void Atualizar(float dt, bool pausado, int seed)
        {
            IniciouAgora = false;
            TerminouAgora = false;

            if (pausado || dt <= 0f)
            {
                return;
            }

            if (Tipo == TipoEventoCidade.Nenhum)
            {
                ProximoEm -= dt;
                if (ProximoEm <= 0f)
                {
                    ProximoEm = 0f;
                    var proximo = CostaEventosCidadeRegras.ProximoTipo(_ultimoTipo, seed + Sequencia);
                    AtivarEvento(proximo, CostaEventosCidadeRegras.DuracaoEvento);
                }
            }
            else
            {
                Restante -= dt;
                if (Restante <= 0f)
                {
                    Restante = 0f;
                    _ultimoTipo = Tipo;
                    Tipo = TipoEventoCidade.Nenhum;
                    X = 0f;
                    Y = 0f;
                    Z = 0f;
                    TerminouAgora = true;
                    ProximoEm = CalcularIntervalo(seed + Sequencia);
                }
            }
        }

        internal void Forcar(TipoEventoCidade tipo, float duracao = CostaEventosCidadeRegras.DuracaoEvento)
        {
            IniciouAgora = false;
            TerminouAgora = false;

            if (tipo == TipoEventoCidade.Nenhum)
            {
                _ultimoTipo = Tipo != TipoEventoCidade.Nenhum ? Tipo : _ultimoTipo;
                Tipo = TipoEventoCidade.Nenhum;
                Restante = 0f;
                X = 0f;
                Y = 0f;
                Z = 0f;
                TerminouAgora = true;
                ProximoEm = CalcularIntervalo(_seedInicial + Sequencia);
                return;
            }

            float d = duracao > 0f ? duracao : CostaEventosCidadeRegras.DuracaoEvento;
            AtivarEvento(tipo, d);
        }

        internal void Reset()
        {
            Reset(_seedInicial);
        }

        internal void Reset(int seed)
        {
            _seedInicial = seed;
            _ultimoTipo = TipoEventoCidade.Nenhum;
            Tipo = TipoEventoCidade.Nenhum;
            Sequencia = 0;
            Restante = 0f;
            X = 0f;
            Y = 0f;
            Z = 0f;
            IniciouAgora = false;
            TerminouAgora = false;
            ProximoEm = CalcularIntervalo(seed);
        }

        internal CostaEventoCidadeFrame CapturarQuadro()
        {
            if (Tipo == TipoEventoCidade.Nenhum)
            {
                return null;
            }

            quadroCache.sequence = Sequencia;
            quadroCache.tipo = (int)Tipo;
            quadroCache.restante = Restante;
            quadroCache.x = X;
            quadroCache.y = Y;
            quadroCache.z = Z;
            quadroCache.recompensa = CostaEventosCidadeRegras.BonusPorEvento(Tipo);
            return quadroCache;
        }

        private void AtivarEvento(TipoEventoCidade tipo, float duracao)
        {
            Tipo = tipo;
            Restante = duracao;
            ProximoEm = 0f;
            Sequencia++;
            IniciouAgora = true;
            AplicarAncora(tipo);
        }

        private void AplicarAncora(TipoEventoCidade tipo)
        {
            switch (tipo)
            {
                case TipoEventoCidade.BlitzPolicial:
                    X = 0f;
                    Y = 0f;
                    Z = 180f;
                    break;
                case TipoEventoCidade.TemporalOrla:
                    X = 35f;
                    Y = 0f;
                    Z = 220f;
                    break;
                case TipoEventoCidade.CarnavalOrla:
                    X = 52f;
                    Y = 0f;
                    Z = 260f;
                    break;
                default:
                    X = 0f;
                    Y = 0f;
                    Z = 0f;
                    break;
            }
        }

        private static float CalcularIntervalo(int seed)
        {
            uint hash = unchecked((uint)seed * 1664525u + 1013904223u);
            float frac = (hash & 0xFFFFu) / 65535f;
            return CostaEventosCidadeRegras.IntervaloMin +
                   (CostaEventosCidadeRegras.IntervaloMax - CostaEventosCidadeRegras.IntervaloMin) * frac;
        }
    }
}
