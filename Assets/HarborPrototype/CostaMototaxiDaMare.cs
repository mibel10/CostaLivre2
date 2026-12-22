using System;

namespace CostaLivre
{
    // The first trip teaches the same route clients use; no timer or speed bonus.
    internal struct CostaMototaxiDaMare
    {
        internal enum Passo { Nenhum, Embarque, RuaLeste, Patamar, Alto, Desembarque,
            SubidaVazia, PatamarVazio, AltoVazio, RetornoAlto, RetornoPatamar, RetornoRua }
        internal Passo Etapa { get; private set; }
        internal bool Ativo => Etapa != Passo.Nenhum;
        internal bool Abrigo { get; private set; }
        internal bool Noite { get; private set; }
        internal bool Estreia { get; private set; }
        internal bool Descida { get; private set; }
        internal bool TemPassageiro => !Estreia && Etapa is Passo.RuaLeste or Passo.Patamar or Passo.Alto or
            Passo.Desembarque or Passo.RetornoAlto or Passo.RetornoPatamar or Passo.RetornoRua;
        internal int Completas { get; private set; }
        internal int Recompensa => Estreia ? 0 : Abrigo ? 85 : Noite ? 135 : 115;
        internal const float Parada = .85f;
        private CostaConducao.AvaliacaoTaxi conforto;
        internal int Conforto => TemPassageiro?conforto.Nota:0;
        // A viela pede condução mais suave que uma avenida. Não mexe em
        // pagamento, prazo, potência ou limite físico de velocidade.
        internal void PausarConforto()=>conforto.PausarAmostra();
        internal void ObservarConforto(float velocidade,float dt)
        {
            if(TemPassageiro)conforto.Observar(velocidade,dt,12f,5.5f);
        }
        internal static (float x, float y, float z) Ponto(Passo passo, bool abrigo, bool noite, bool descida=false) => passo switch
        {
            Passo.Embarque => descida?(-75f,7.25f,-72.3f):noite ? (-75f, 0f, -12.8f) : (-75f, 0f, -4f),
            Passo.RuaLeste or Passo.SubidaVazia or Passo.RetornoRua => (-75f, 0f, -31.5f),
            Passo.Patamar or Passo.PatamarVazio or Passo.RetornoPatamar => (-75f, 1.2f, -40f),
            Passo.Alto or Passo.AltoVazio or Passo.RetornoAlto => (-75f, 4.2f, -57.5f),
            Passo.Desembarque => descida?(-75f,0f,-4f):abrigo ? (-75f, 1.2f, -41.6f) : (-75f, 7.25f, -72.3f),
            _ => throw new ArgumentOutOfRangeException(nameof(passo))
        };

        internal bool ProximaDescida(bool abrigo,bool noite) => Completas>0&&!abrigo&&!noite&&(Completas&1)==0;
        internal void Iniciar(bool abrigo, bool noite)
        {
            if (Ativo) return;
            conforto=default;
            Estreia = Completas == 0;
            Abrigo = abrigo;
            Noite = noite;
            Descida=ProximaDescida(abrigo,noite);
            Etapa = Estreia ? Passo.RuaLeste : Descida ? Passo.SubidaVazia : Passo.Embarque;
        }

        internal void Cancelar() { Etapa = Passo.Nenhum; }

        internal static bool Perto(Passo etapa, bool abrigo, bool noite, float x, float y, float z, bool descida=false)
        {
            var ponto = Ponto(etapa, abrigo, noite,descida);
            float deltaX = x - ponto.x, deltaZ = z - ponto.z;
            return Math.Abs(y - ponto.y) <= .94f && deltaX * deltaX + deltaZ * deltaZ <=
                (etapa == Passo.Embarque || etapa == Passo.Desembarque ? 4f : 2.89f);
        }

        internal bool Avancar(float x, float y, float z, float velocidade, bool usar, Func<int, bool> guardar)
        {
            if (!Ativo || !Perto(Etapa, Abrigo, Noite, x, y, z,Descida) || !float.IsFinite(velocidade) || velocidade<0) return false;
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
                Passo.SubidaVazia => Passo.PatamarVazio,
                Passo.PatamarVazio => Passo.AltoVazio,
                Passo.AltoVazio => Passo.Embarque,
                Passo.Embarque => Descida?Passo.RetornoAlto:Passo.RuaLeste,
                Passo.RetornoAlto => Passo.RetornoPatamar,
                Passo.RetornoPatamar => Passo.RetornoRua,
                Passo.RetornoRua => Passo.Desembarque,
                Passo.RuaLeste => Passo.Patamar,
                Passo.Patamar => Abrigo ? Passo.Desembarque : Passo.Alto,
                _ => Passo.Desembarque
            };
            return true;
        }
    }
}
