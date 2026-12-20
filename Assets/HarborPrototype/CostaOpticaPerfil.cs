using System;

namespace CostaLivre
{
    internal static class CostaOpticaPerfil
    {
        [Flags]
        internal enum Efeitos { Nenhum = 0, Pocas = 1, Vidros = 2, Calor = 4, Agua = 8 }

        internal static bool AceitaPerfil(int preset, int pressao) => preset >= 3 && pressao < 2;
        internal static bool PerfilCompleto(int preset, int pressao) => preset >= 4 && pressao == 0;
        internal static bool AceitaSsr(int preset, int pressao, float umidade) =>
            AceitaPerfil(preset, pressao) && umidade > .20f;
        internal static bool AceitaMemoria(int ram) => ram >= 6000;
        internal static bool AceitaVideo(int shaderLevel, int vram) => shaderLevel >= 45 && vram >= 3000;

        internal static Efeitos Escolher(int preset, int pressao, bool agua, bool poca, bool comVidro, bool calor)
        {
            if (!AceitaPerfil(preset, pressao)) return Efeitos.Nenhum;
            Efeitos perfil = Efeitos.Nenhum;
            if (agua) perfil |= Efeitos.Agua;
            if (comVidro) perfil |= Efeitos.Vidros;
            if (poca) perfil |= Efeitos.Pocas;
            if (PerfilCompleto(preset, pressao) && calor) perfil |= Efeitos.Calor;
            return perfil;
        }

        internal static int NitidezDaPista(int qualidade, int pressao, bool limitado) =>
            qualidade <= 0 ? 1 : limitado ? (pressao < 2 ? 2 : 1) :
            pressao >= 3 ? 2 : qualidade == 1 || pressao >= 1 ? 4 : qualidade >= 3 ? 12 : 8;

        private static bool VizinhoDoTrecho(float x, float z, float x0, float z0, float x1, float z1, float alcance)
        {
            float dx = x1 - x0, dz = z1 - z0;
            float t = Math.Clamp(((x - x0) * dx + (z - z0) * dz) / (dx * dx + dz * dz), 0f, 1f);
            float a = x - (x0 + dx * t), b = z - (z0 + dz * t);
            return a * a + b * b <= alcance * alcance;
        }

        internal static bool CostaProxima(float x, float y, float z) => y > -2f && y < 48f && (
            VizinhoDoTrecho(x, z, 40f, 12f, 48f, 12f, 46f) ||
            VizinhoDoTrecho(x, z, 48f, 6f, 68f, 6f, 46f) ||
            VizinhoDoTrecho(x, z, 68f, 9f, 76f, 9f, 46f) ||
            VizinhoDoTrecho(x, z, 178f, 48f, 178f, 82f, 46f) ||
            VizinhoDoTrecho(x, z, 25f, -62f, 25f, 22f, 46f) ||
            VizinhoDoTrecho(x, z, 78f, 22f, 78f, 168f, 46f) ||
            VizinhoDoTrecho(x, z, 50f, 205f, 50f, 325f, 46f));

        // Santa Luz e Orla: só solicitar os buffers nas proximidades das
        // manchas de água já existentes, não durante a chuva no mapa inteiro.
        internal static bool PocaProxima(float x, float y, float z) => y > -.6f && y < 11f &&
            (VizinhoDoTrecho(x, z, 62f, 36f, 65f, 156f, 20f) ||
             VizinhoDoTrecho(x, z, -35f, 37f, 15f, 137f, 35f));
    }
}
