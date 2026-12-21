using UnityEngine;
using static CostaLivre.CostaOpticaPerfil;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private int filtroDaPista = -1;
        private (int Cor, int Relevo, int Resposta) filtroOriginal;
        private bool asfaltoComFiltro;
        private bool? pistaEmHardwareLimitado;

        internal void FiltrarTexturasDaPista(int qualidade, int pressao)
        {
            // Tipo de plataforma, argumentos do launcher e RAM física
            // não variam por quadro. Pressão e qualidade continuam ao vivo.
            bool limitado = pistaEmHardwareLimitado ??= Application.isMobilePlatform ||
                HarborGraphics.PerfilLeveDoLauncher || SystemInfo.systemMemorySize is > 0 and <= 4096;
            int nivel = NitidezDaPista(qualidade, pressao, limitado);
            if (nivel == filtroDaPista || !maps.TryGetValue("Asphalt", out var asfalto)) return;

            if (!asfaltoComFiltro)
            {
                filtroOriginal = (asfalto.Color != null ? asfalto.Color.anisoLevel : 1,
                    asfalto.Normal != null ? asfalto.Normal.anisoLevel : 1,
                    asfalto.Response != null ? asfalto.Response.anisoLevel : 1);
                asfaltoComFiltro = true;
            }
            // Texturas compartilhadas por pista e acostamento; só atualizar o
            // sampler quando o nível muda, sem material ou textura duplicados.
            filtroDaPista = nivel;
            if (asfalto.Color != null) asfalto.Color.anisoLevel = nivel;
            if (asfalto.Normal != null) asfalto.Normal.anisoLevel = Mathf.Min(nivel, 8);
            if (asfalto.Response != null) asfalto.Response.anisoLevel = Mathf.Min(nivel, 4);
        }

        private void RestaurarTexturasDaPista()
        {
            if (!asfaltoComFiltro || !maps.TryGetValue("Asphalt", out var asfalto)) return;
            if (asfalto.Color != null) asfalto.Color.anisoLevel = filtroOriginal.Cor;
            if (asfalto.Normal != null) asfalto.Normal.anisoLevel = filtroOriginal.Relevo;
            if (asfalto.Response != null) asfalto.Response.anisoLevel = filtroOriginal.Resposta;
            asfaltoComFiltro = false;
            filtroDaPista = -1;
        }
    }
}
