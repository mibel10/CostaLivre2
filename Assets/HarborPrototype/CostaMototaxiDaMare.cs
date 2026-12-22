using System;

namespace CostaLivre
{
    // The first trip teaches the same route clients use; no timer or speed bonus.
    internal struct CostaMototaxiDaMare
    {
        internal enum Passo { Nenhum, Embarque, RuaLeste, Patamar, Alto, Desembarque }
        internal Passo Etapa { get; private set; }
        internal bool Ativo => Etapa != Passo.Nenhum;
        internal bool Abrigo { get; private set; }
        internal bool Noite { get; private set; }
        internal bool Estreia { get; private set; }
        internal bool TemPassageiro => !Estreia && Etapa > Passo.Embarque;
        internal int Completas { get; private set; }
        internal int Recompensa => Estreia ? 0 : Abrigo ? 85 : Noite ? 135 : 115;
        internal const float Parada = .85f;
        internal static (float x, float y, float z) Ponto(Passo passo, bool abrigo, bool noite) => passo switch
        {
            Passo.Embarque => noite ? (-75f, 0f, -12.8f) : (-75f, 0f, -4f),
            Passo.RuaLeste => (-75f, 0f, -31.5f),
            Passo.Patamar => (-75f, 1.2f, -40f),
            Passo.Alto => (-75f, 4.2f, -57.5f),
            Passo.Desembarque => abrigo ? (-75f, 1.2f, -41.6f) : (-75f, 7.25f, -72.3f),
            _ => throw new ArgumentOutOfRangeException(nameof(passo))
        };

        internal void Iniciar(bool abrigo, bool noite)
        {
            if (Ativo) return;
            Estreia = Completas == 0;
            Abrigo = abrigo;
            Noite = noite;
            Etapa = Estreia ? Passo.RuaLeste : Passo.Embarque;
        }

        internal void Cancelar() { Etapa = Passo.Nenhum; }

        internal static bool Perto(Passo etapa, bool abrigo, bool noite, float x, float y, float z)
        {
            var ponto = Ponto(etapa, abrigo, noite);
            float deltaX = x - ponto.x, deltaZ = z - ponto.z;
            return Math.Abs(y - ponto.y) <= .94f && deltaX * deltaX + deltaZ * deltaZ <=
                (etapa == Passo.Embarque || etapa == Passo.Desembarque ? 4f : 2.89f);
        }

        internal bool Avancar(float x, float y, float z, float velocidade, bool usar, Func<int, bool> guardar)
        {
            if (!Ativo || !Perto(Etapa, Abrigo, Noite, x, y, z) || !(velocidade >= 0)) return false;
            bool parada = Etapa is Passo.Embarque or Passo.Desembarque;
            if (parada && (!usar || velocidade > Parada)) return false;
            if (Etapa == Passo.Desembarque)
            {
                if (!Estreia && (guardar == null || !guardar(Recompensa))) return true;
                if (Completas < int.MaxValue) Completas++;
                Cancelar();
                return true;
            }
            Etapa = Etapa switch
            {
                Passo.Embarque => Passo.RuaLeste,
                Passo.RuaLeste => Passo.Patamar,
                Passo.Patamar => Abrigo ? Passo.Desembarque : Passo.Alto,
                _ => Passo.Desembarque
            };
            return true;
        }
    }
}
