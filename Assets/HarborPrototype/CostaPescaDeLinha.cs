using System;

namespace CostaLivre
{
    internal struct CostaPescaDeLinha
    {
        internal enum Resultado { EmCurso, Pescado, Escapou, Rompeu }
        internal enum Especie { Robalo, Tainha, Corvina }
        internal const int TotalEspecies=3;
        internal Especie Peixe { get; private set; }

        internal static Especie DaTentativa(int tentativa) =>
            (Especie)((uint)tentativa%TotalEspecies);

        internal static int RegistrarEspecie(int mascara,Especie especie) =>
            (uint)especie<TotalEspecies ? (mascara&7)|(1<<(int)especie) : mascara&7;

        internal static int TotalCapturado(int mascara)
        { int total=0; for(int i=0;i<TotalEspecies;i++) total+=(mascara>>i)&1; return total; }
        internal static float TempoDaJanela(float dt,float restante)=>
            float.IsFinite(dt)&&float.IsFinite(restante)&&dt>0f&&restante>0f?Math.Min(dt,restante):0f;
        internal const double AvisoTensao = .72;
        private const double Rompimento = .98;
        private double recuperado;
        private double tensao;
        private double picoDeTensao;
        internal static bool CapturaDelicada(double pico) =>
            double.IsFinite(pico)&&pico>=.28&&pico<AvisoTensao-.000001;
        internal double PicoDeTensao=>picoDeTensao;
        internal double Recolhido => recuperado;
        internal double Tensao => tensao;

        internal void Fisgar(Especie peixe=Especie.Robalo)
        {
            Peixe=(uint)peixe<TotalEspecies ? peixe : Especie.Robalo;
            tensao = picoDeTensao = .28;
            recuperado = .19;
        }

        internal Resultado Avancar(double dt, bool puxando)
        {
            if (dt <= 0 || double.IsNaN(dt) || double.IsInfinity(dt))
                return Resultado.EmCurso;
            var perfil=Peixe switch
            {
                Especie.Tainha => (.52,.48,.15,.80),
                Especie.Corvina => (.64,.68,.20,.90),
                _ => (.58,.59,.18,.85)
            };
            var (recolher,tensionar,escapar,aliviar)=perfil;
            if (puxando)
            {
                double tempoParaPeixe = (1 - recuperado) / recolher;
                double tempoParaRomper = (Rompimento - tensao) / tensionar;
                if (tempoParaRomper <= tempoParaPeixe && tempoParaRomper <= dt)
                    return Resultado.Rompeu;
                if (tempoParaPeixe <= dt)
                {
                    picoDeTensao=Math.Max(picoDeTensao,tensao+tensionar*tempoParaPeixe);
                    return Resultado.Pescado;
                }
                tensao += tensionar * dt;
                picoDeTensao=Math.Max(picoDeTensao,tensao);
                recuperado += recolher * dt;
            }
            else
            {
                if (recuperado / escapar <= dt) return Resultado.Escapou;
                recuperado -= escapar * dt;
                tensao = Math.Max(.16, tensao - aliviar * dt);
            }
            return Resultado.EmCurso;
        }
    }
}
