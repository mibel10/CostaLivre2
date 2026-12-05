using UnityEngine;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal static class CostaTvSettings
    {
        private const string Escala = "CostaTvHud";
        private const string Legenda = "CostaTvLegenda";
        private const string Margem = "CostaTvMargem";
        private const string Acoes = "CostaTvAcoes";
        private const string Contraste = "CostaTvContraste";
        private const string ChaveClaroes = "CostaReduzirClaroes";
        internal static bool ReduzirClaroes { get; private set; } = PlayerPrefs.GetInt(ChaveClaroes, 0) == 1;

        internal static void AlternarClaroes()
        {
            ReduzirClaroes = !ReduzirClaroes;
            Salvar(ChaveClaroes, ReduzirClaroes ? 1 : 0);
        }
        private const string ChaveRetornoCamera = "CostaRetornoCameraVeiculo";
        internal const int MaximoRetornoCamera = 4;
        internal static int RetornoCameraIndice { get; private set; } =
            Mathf.Clamp(PlayerPrefs.GetInt(ChaveRetornoCamera, 1), 0, MaximoRetornoCamera);
        internal static float RetornoCameraSegundos => RetornoCameraIndice switch
        {
            0 => .35f,
            1 => .85f,
            2 => 1.6f,
            3 => 3f,
            _ => float.PositiveInfinity,
        };

        internal static void MudarRetornoCamera(int direction)
        {
            RetornoCameraIndice = Mathf.Clamp(RetornoCameraIndice + direction, 0, MaximoRetornoCamera);
            Salvar(ChaveRetornoCamera, RetornoCameraIndice);
        }

        internal static int Hud { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(Escala, 0), 0, 3);
        internal static int Legendas { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(Legenda, 0), 0, 3);
        internal static int AreaSegura { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt(Margem, 0), 0, 4);
        private static int acoes = PlayerPrefs.GetInt(Acoes, 6) & 7;

        internal static float EscalaHud => 1f + Hud * .10f;
        internal static float EscalaLegendas => 1f + Legendas * .20f;
        internal static bool AlternarMira => (acoes & 1) != 0;
        internal static bool AlternarCorrida => (acoes & 2) != 0;
        internal static bool AlternarAgachar => (acoes & 4) != 0;
        private const string ChaveCorridaTouch = "CostaCorridaAutomaticaTouch";
        internal static bool CorridaAutomaticaTouch { get; private set; } = PlayerPrefs.GetInt(ChaveCorridaTouch, 0) == 1;
        internal static void MudarCorridaTouch()
        {
            CorridaAutomaticaTouch = !CorridaAutomaticaTouch;
            Salvar(ChaveCorridaTouch, CorridaAutomaticaTouch ? 1 : 0);
        }
        internal static bool AltoContraste { get; private set; } = PlayerPrefs.GetInt(Contraste, 0) == 1;
        internal static bool ContrasteNaTv => CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox && AltoContraste;
        internal static float MargemXbox(int indice) => .05f + Mathf.Clamp(indice, 0, 4) * .0075f;

        internal static void AlternarContraste()
        {
            AltoContraste = !AltoContraste;
            Salvar(Contraste, AltoContraste ? 1 : 0);
        }

        internal static void MudarHud(int direction)
        {
            Hud = Mathf.Clamp(Hud + direction, 0, 3);
            Salvar(Escala, Hud);
        }

        internal static void MudarLegendas(int direction)
        {
            Legendas = Mathf.Clamp(Legendas + direction, 0, 3);
            Salvar(Legenda, Legendas);
        }

        internal static void MudarArea(int direction)
        {
            AreaSegura = Mathf.Clamp(AreaSegura + direction, 0, 4);
            Salvar(Margem, AreaSegura);
        }

        internal static void MudarAcao(int bit)
        {
            acoes ^= bit;
            Salvar(Acoes, acoes);
        }

        internal static Rect AplicarMargem(Rect safe)
        {
            float margem = AreaSegura * .015f;
            if (CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox)
                margem = MargemXbox(AreaSegura);
            float x = safe.width * margem;
            float y = safe.height * margem;
            return Rect.MinMaxRect(safe.xMin + x, safe.yMin + y, safe.xMax - x, safe.yMax - y);
        }

        private static void Salvar(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
    }
}
