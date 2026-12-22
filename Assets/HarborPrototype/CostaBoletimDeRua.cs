using System;

namespace CostaLivre
{
    internal static class CostaBoletimDeRua
    {
        internal const int Total = 3;
        internal const float LimiarSeco = .12f;
        internal static (float x, float y, float z, string linha) Parada(int i) => i switch
        {
            0 => (-84.89f, .10f, 51f, "02   PORTO"),
            1 => (72.93f, .10f, 97f, "04   ORLA"),
            _ => (-128.95f, .10f, 139f, "11   MARÉ BAIXA")
        };

        // O poste é deslocado no mundo; o ponto de uso fica pelo lado da frente da placa.
        internal static float DeslocamentoDoPoste(float x) => x < 0f ? -.72f : .72f;
        internal static int Perto(float x, float y, float z, float raio)
        {
            for (int i = 0; i < Total; ++i)
            {
                var p = Parada(i);
                float dx = x - p.x - DeslocamentoDoPoste(p.x);
                float dy = y - p.y;
                float dz = z - p.z - .85f;
                if (dx*dx+dy*dy+dz*dz <= raio*raio) return i;
            }
            return -1;
        }

        // O mesmo relógio do jogo, amostrado minuto a minuto por até 24h.
        // Arredonda o primeiro minuto de mudança para cima, nunca promete alívio antes.
        internal static int ProximaMudanca(float hora, bool chove, Func<float, float> chuvaNoRelogio)
        {
            if (!float.IsFinite(hora) || hora < 0f || hora >= 24f || chuvaNoRelogio == null) return -1;
            int inicial = (int)Math.Floor(hora * 60f);
            for (int delta = 1; delta <= 1440; ++delta)
            {
                int futuro = (inicial + delta) % 1440;
                float chuva = chuvaNoRelogio(futuro / 60f);
                if (float.IsFinite(chuva) && (chuva > LimiarSeco) != chove) return futuro;
            }
            return -1;
        }

        internal static int FimDaChuvaPrevista(int inicio, Func<float, float> chuvaNoRelogio) =>
            (uint)inicio < 1440u ? ProximaMudanca(inicio / 60f, true, chuvaNoRelogio) : -1;

        internal static bool LeituraLocal(float chuvaReal, float chuvaDoRelogio) =>
            float.IsFinite(chuvaReal) && float.IsFinite(chuvaDoRelogio) &&
            Math.Abs(chuvaReal - chuvaDoRelogio) <= .06f;

        internal static bool CondicaoDoAviso(float chuvaReal, bool chegada) =>
            float.IsFinite(chuvaReal) && (chegada ? chuvaReal > LimiarSeco : chuvaReal <= LimiarSeco);

        internal static bool Avisar(float chuvaReal, float inicioSeco, float agora, bool chegada = false) =>
            CondicaoDoAviso(chuvaReal, chegada) && float.IsFinite(inicioSeco) &&
            float.IsFinite(agora) && agora - inicioSeco >= .8f;
    }
}
