namespace CostaLivre
{
    // One uninterrupted line of sight is needed before an ambush can hit.
    // The raid itself shares an impact window; three NPCs never deal damage on the same frame.
    internal struct CostaRaidContact
    {
        private const float TempoDeReacao = 1f;
        private const float IntervaloDeTiro = 1.35f;
        private const float IntervaloDeDano = .65f;
        private bool mirando;
        private float proximoDisparo;

        internal enum Sinal { Nada, Aviso, Disparo }

        internal Sinal Tick(float agora,bool linhaLivre,float intervalo=IntervaloDeTiro)
        {
            if(!linhaLivre||!float.IsFinite(agora))
            {
                this = default;
                return Sinal.Nada;
            }
            if (!mirando)
            {
                mirando = true;
                proximoDisparo = agora + TempoDeReacao;
                return Sinal.Aviso;
            }
            if (agora < proximoDisparo)
                return Sinal.Nada;
            proximoDisparo=agora+(float.IsFinite(intervalo)?System.Math.Clamp(intervalo,.65f,2f):IntervaloDeTiro);
            return Sinal.Disparo;
        }

        internal static bool AplicarImpacto(float agora, bool protegido, bool acertou, ref float proximoImpacto)
        {
            if (protegido || !acertou || agora < proximoImpacto)
                return false;
            proximoImpacto = agora + IntervaloDeDano;
            return true;
        }
    }
}
