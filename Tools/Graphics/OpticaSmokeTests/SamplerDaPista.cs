using System;
using System.Collections.Generic;
using static CostaLivre.CostaOpticaPerfil;

namespace UnityEngine
{
    // Fachada mínima para testar as chamadas do código de produção sem Unity.
    internal sealed class Texture2D { internal int anisoLevel; }
    internal static class Application { internal static bool isMobilePlatform; }
    internal static class SystemInfo
    {
        internal static int Ram, Leituras;
        internal static int systemMemorySize { get { ++Leituras; return Ram; } }
    }
    internal static class Mathf { internal static int Min(int a, int b) => Math.Min(a, b); }
}

namespace CostaLivre
{
    using UnityEngine;

    internal static class HarborGraphics { internal static bool PerfilLeveDoLauncher; }
    internal sealed partial class HarborBlockout
    {
        private readonly Dictionary<string, (Texture2D Color, Texture2D Normal, Texture2D Response)> maps = new();
        internal static (int Verificacoes, int Leituras) VerificarSampler()
        {
            int verificacoes = 0, leituras = 0;
            foreach (int ram in new[] { 0, 2048, 4096, 4097, 8192 })
            foreach (bool mobile in new[] { false, true })
            foreach (bool launcher in new[] { false, true })
            foreach (bool comMapasExtras in new[] { false, true })
            {
                SystemInfo.Ram = ram;
                SystemInfo.Leituras = 0;
                Application.isMobilePlatform = mobile;
                HarborGraphics.PerfilLeveDoLauncher = launcher;
                var arte = new HarborBlockout();
                var cor = new Texture2D { anisoLevel = 7 };
                var relevo = comMapasExtras ? new Texture2D { anisoLevel = 3 } : null;
                var resposta = comMapasExtras ? new Texture2D { anisoLevel = 5 } : null;
                arte.FiltrarTexturasDaPista(3, 0); // texturas ainda não montadas
                arte.maps.Add("Asphalt", (cor, relevo, resposta));
                arte.FiltrarTexturasDaPista(3, 0); // mesma entrada precisa aplicar
                for (int q = 3; q >= -1; --q)
                for (int pressao = 0; pressao <= 6; ++pressao)
                for (int f = 0; f < 120; ++f)
                {
                    arte.FiltrarTexturasDaPista(q, pressao);
                    int antes = NitidezDaPista(q, pressao, mobile || launcher || ram is > 0 and <= 4096);
                    if (cor.anisoLevel != antes || comMapasExtras &&
                        (relevo.anisoLevel != Math.Min(8, antes) || resposta.anisoLevel != Math.Min(4, antes)))
                        throw new InvalidOperationException("O filtro mudou de nível em relação à regra anterior.");
                    ++verificacoes;
                }
                arte.RestaurarTexturasDaPista();
                if (cor.anisoLevel != 7 || comMapasExtras && (relevo.anisoLevel != 3 || resposta.anisoLevel != 5))
                    throw new InvalidOperationException("Os samplers originais não foram restaurados.");
                if (SystemInfo.Leituras != (mobile || launcher ? 0 : 1))
                    throw new InvalidOperationException("A RAM física voltou a ser consultada por quadro.");
                leituras += SystemInfo.Leituras;
            }
            return (verificacoes, leituras);
        }
    }
}
