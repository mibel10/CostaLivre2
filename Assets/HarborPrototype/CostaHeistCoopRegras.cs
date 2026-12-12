using System;

namespace CostaLivre
{
    /// <summary>
    /// Regras puras do modo cooperativo de assalto, sem dependência de UnityEngine.
    /// </summary>
    internal static class CostaHeistCoopRegras
    {
        internal const float ResistenciaPitMotorista = 0.65f;
        internal const float RaioAlertaVigia = 45f;
        internal const int BonusApoioPorcento = 15;
        internal const long JanelaBaseMs = 20000L;
        internal const long JanelaOperadorMs = 25000L;

        internal static int NivelDeFuga(int membros, bool forcada)
        {
            if (membros <= 0)
                return 0;

            if (!forcada)
                return 2;

            return membros <= 2 ? 3 : 5;
        }

        internal static PitImpulso AjustarPitParaPapel(PitImpulso basePit, bool motoristaNaFuga)
        {
            if (!motoristaNaFuga)
                return basePit;

            return new PitImpulso(
                basePit.Lateral * ResistenciaPitMotorista,
                basePit.Giro * ResistenciaPitMotorista,
                basePit.Duracao,
                basePit.Dano);
        }

        internal static long JanelaCoordenadaMs(bool temOperador)
        {
            return temOperador ? JanelaOperadorMs : JanelaBaseMs;
        }

        internal static bool AlertaVigiaAtivo(
            bool eVigia,
            bool emFugaOuExecucao,
            float distanciaViatura,
            bool swatAtiva)
        {
            if (!eVigia || !emFugaOuExecucao)
                return false;

            if (swatAtiva)
                return true;

            return distanciaViatura > 0f && distanciaViatura <= RaioAlertaVigia;
        }

        internal static int BonusEquipeIntacta(
            int premioBase,
            int membros,
            bool temApoio,
            bool semBaixas)
        {
            if (premioBase <= 0 || membros < 2 || !temApoio || !semBaixas)
                return 0;

            return premioBase * BonusApoioPorcento / 100;
        }
    }
}
