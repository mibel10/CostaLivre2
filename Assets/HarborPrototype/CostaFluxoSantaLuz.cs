using System;

namespace CostaLivre
{
    // Perfil de veículos, separado da agenda dos pedestres. Usa só o
    // orçamento de tráfego que já existe e nunca cria outra população.
    internal static class CostaFluxoSantaLuz
    {
        internal enum Polo { Neutro, Morro, Centro, Orla }

        internal static Polo Bairro(float x, float z)
        {
            if (z < -12f || z > 154f || x < -150f || x > 88f) return Polo.Neutro;
            if (x >= 20f && z < 99f) return Polo.Orla;
            if (x < -72f && z < 87f) return Polo.Morro;
            return Polo.Centro;
        }

        internal static bool Preferir(Polo bairro, float hora, float chuva, float pressao)
        {
            if (pressao >= .55f) return false;
            return bairro switch
            {
                Polo.Morro => Faixa(hora, 6.1f, 8.8f) || Faixa(hora, 16.2f, 19.25f),
                Polo.Centro => Faixa(hora, 7f, 11.5f) || Faixa(hora, 15.6f, 19.6f) || chuva > .62f && Faixa(hora, 10f, 20f),
                Polo.Orla => chuva < .42f && Faixa(hora, 16.35f, 22.5f),
                _ => false
            };
        }

        internal static int AjustarAlvo(int alvo, int limite, Polo bairro, float hora, float chuva, float pressao)
        {
            if (bairro == Polo.Orla && chuva >= .52f) alvo -= 2;
            else if (bairro == Polo.Morro && Faixa(hora, 21.7f, 24f)) alvo -= 1;
            else if (bairro == Polo.Centro && chuva >= .62f && pressao < .32f && Faixa(hora, 10f, 19.5f)) alvo += 1;
            return Math.Clamp(alvo, 1, limite);
        }

        internal static float Velocidade(Polo bairro, float hora, float chuva)
        {
            chuva = Math.Clamp(chuva, 0f, 1f);
            return bairro switch
            {
                // Bairro residencial: mais cautela em horário de ida e volta.
                Polo.Morro => (Preferir(bairro, hora, chuva, 0f) ? 5.9f : 6.8f) - .95f * chuva,
                Polo.Orla => (Faixa(hora, 16.35f, 22.5f) ? 5.3f : 6.35f) - 1.15f * chuva,
                Polo.Centro => 8.5f - 1.1f * chuva,
                _ => float.PositiveInfinity
            };
        }

        // Se já entrou no trecho antes da interdição, progride para sair.
        // O semáforo, a varredura da carroceria e pedestres continuam valendo.
        internal static float LimiteDaInterdicao(CostaCaminhoViario.Interdicao area, float x, float z, float rumoX, float rumoZ)
            => area.Perto(x, z, 8f) && area.Cruza(x, z, rumoX, rumoZ) ? 2.7f : float.PositiveInfinity;

        private static bool Faixa(float hora, float de, float ate) => hora >= de && hora < ate;
    }
}
