using System;

namespace CostaLivre
{
    // Regra isolada; a cena decide colisão, autoridade, controles e persistência.
    internal sealed class CostaCeu22
    {
        internal enum Estado { Inativo, Queda, Aberto }
        internal enum Fim { Nenhum, Aterrissou, Falhou }
        internal Estado Fase { get; private set; }
        internal float VelocidadeVertical { get; private set; }
        internal bool Ativo => Fase != Estado.Inativo;
        internal void Iniciar() { Fase = Estado.Queda; VelocidadeVertical = -2f; }
        internal bool Abrir()
        {
            if (Fase != Estado.Queda) return false;
            Fase = Estado.Aberto;
            return true;
        }
        internal float Passo(float dt)
        {
            if (!Ativo || float.IsNaN(dt) || float.IsInfinity(dt) || dt <= 0) return 0f;
            dt = Math.Min(dt, .1f);
            float limite = Fase == Estado.Aberto ? -3.8f : -16f;
            VelocidadeVertical = Math.Max(limite, VelocidadeVertical - 11f * dt);
            return VelocidadeVertical * dt;
        }
        internal Fim Pousar()
        {
            if (!Ativo) return Fim.Nenhum;
            Fim resultado = Fase == Estado.Aberto && VelocidadeVertical >= -6f
                ? Fim.Aterrissou : Fim.Falhou;
            Cancelar();
            return resultado;
        }
        internal void Cancelar() { Fase = Estado.Inativo; VelocidadeVertical = 0; }
    }

    // Marca o fim de um voo de rampa uma única vez; nunca distribui crédito.
    internal sealed class CostaAcrobacia22
    {
        internal enum Resultado { Nenhum, Pouso, Impacto }
        private bool armado, voando;
        private float sx, sz, antesDano, tempo;
        internal Resultado Passo(bool rampa, bool ar, bool perigoso, float x, float z,
            float dano, float dt)
        {
            if (float.IsNaN(x) || float.IsNaN(z) || float.IsNaN(dano) ||
                float.IsInfinity(x) || float.IsInfinity(z) || float.IsInfinity(dano) ||
                float.IsNaN(dt) || float.IsInfinity(dt) || dt < 0f)
            { Reset(); return Resultado.Nenhum; }
            if (perigoso) { Reset(); return Resultado.Nenhum; }
            if (!armado && rampa && !ar)
            {
                armado = true; sx = x; sz = z; antesDano = dano; tempo = 0;
            }
            if (!armado) return Resultado.Nenhum;
            tempo += Math.Min(dt, .2f);
            if (tempo > 12f) { Reset(); return Resultado.Nenhum; }
            if (ar) { voando = true; return Resultado.Nenhum; }
            if (voando)
            {
                float dx = x - sx, dz = z - sz;
                Resultado retorno = dx * dx + dz * dz >= 16f && dano - antesDano < .08f
                    ? Resultado.Pouso : Resultado.Impacto;
                Reset();
                return retorno;
            }
            if (!rampa) Reset();
            return Resultado.Nenhum;
        }
        internal void Reset() { armado = voando = false; tempo = 0; }
    }
}
