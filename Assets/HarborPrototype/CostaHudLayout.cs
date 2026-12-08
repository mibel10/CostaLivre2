using UnityEngine;

namespace CostaLivre
{
    [System.Flags]
    internal enum HudFixo
    {
        Mapa = 1, Bussola = 2, Medidores = 4, Dinheiro = 8,
        Equipamento = 16, Atalhos = 32, ControlesDeCombate = 64
    }

    internal static class CostaHudContexto
    {
        private const string Chave = "CostaHudFixos";
        private static HudFixo fixos = (HudFixo)(PlayerPrefs.GetInt(Chave, 0) & 127);
        internal static bool PlataformaAdaptada => CostaHudLayout.Atual != CostaHudLayout.Plataforma.Padrao;
        internal static bool Fixado(HudFixo item) => (fixos & item) != 0;

        internal static void Alternar(HudFixo item)
        {
            fixos ^= item;
            PlayerPrefs.SetInt(Chave, (int)fixos);
            PlayerPrefs.Save();
        }

        internal static bool Adaptativo(HarborHud.Mode modo) => PlataformaAdaptada && modo != HarborHud.Mode.Full;

        internal static bool Mostrar(bool adaptativo, bool padrao, bool contexto, HudFixo item) =>
            DeveMostrar(adaptativo, padrao, contexto, Fixado(item));

        internal static bool DeveMostrar(bool adaptativo, bool padrao, bool contexto, bool fixado) =>
            adaptativo ? contexto || fixado : padrao;
    }

    internal readonly struct CostaHudLayout
    {
        internal enum Plataforma { Padrao, Android, Xbox }

        internal static readonly Plataforma Atual = Detectar();
        internal const float FaixaAndroid = 210f;
        internal const float MargemAndroid = 12f;
        internal const float LarguraMedidor = 152f;

        internal readonly SafeAreaFitter Safe;
        internal readonly Plataforma Perfil;

        internal static CostaHudLayout Current => new(Atual, Screen.safeArea, Screen.width, Screen.height,
            CostaTvSettings.EscalaHud, CostaTvSettings.AreaSegura);

        internal bool Android => Perfil == Plataforma.Android;
        internal bool Xbox => Perfil == Plataforma.Xbox;

        internal CostaHudLayout(Plataforma perfil, Rect area, int width, int height, float escala, int margem)
        {
            Perfil = perfil;
            float proporcao = perfil switch
            {
                Plataforma.Android => 0f,
                Plataforma.Xbox => CostaTvSettings.MargemXbox(margem),
                _ => margem * .015f
            };
            if (proporcao > 0f)
                area = Rect.MinMaxRect(area.xMin + area.width * proporcao, area.yMin + area.height * proporcao,
                    area.xMax - area.width * proporcao, area.yMax - area.height * proporcao);
            Safe = new SafeAreaFitter(area, width, height, escala, gameplay: perfil);
        }

        internal Rect MiniMapa(float visibilidade)
        {
            float deslocamento = (1 - visibilidade) * 8;
            if (Android)
                {
                float largura = Mathf.Clamp(Safe.Width * .222f, 102f, 140f);
                return new(MargemAndroid, 34 - deslocamento, largura, largura * .72f);
            }
            if (Xbox)
                return new(25, 49 - deslocamento, 191, 139);
            return new(18, 39 - deslocamento, 152, 112);
        }

        internal float ColunaDireita => Safe.Width - MargemAndroid - LarguraMedidor;
        internal float CentroAndroid => (LimiteEsquerdoAndroid + ColunaDireita - 12f) * .5f;
        internal float LarguraCentral => Mathf.Max(124f, ColunaDireita - 12f - LimiteEsquerdoAndroid);
        internal float LimiteEsquerdoAndroid => MiniMapa(1f).xMax + 14f;
        internal float PosicaoMarcador(float x, float largura)
        {
            float esquerda = Android ? LimiteEsquerdoAndroid : Xbox ? 222f : 179f;
            float direita = Android ? ColunaDireita - 12f : Safe.Width - esquerda;
            if (direita - esquerda < largura)
                return Safe.Width * .5f;
            return Mathf.Clamp(x, esquerda + largura * .5f, direita - largura * .5f);
        }

        internal Rect AreaDosControles => Rect.MinMaxRect(Safe.Area.xMin, Safe.Area.yMin, Safe.Area.xMax,
            Safe.Area.yMax - FaixaAndroid * Safe.Scale);

        internal static Rect BotaoDeToque(Rect tela, Rect controles, Vector2 centro, float tamanho, int altura)
        {
            float lado = Mathf.Min(Mathf.Min(tela.width, tela.height) * tamanho, controles.height);
            float x = tela.xMin + tela.width * centro.x - lado * .5f;
            float y = altura - tela.yMax + tela.height * centro.y - lado * .5f;
            return new Rect(Mathf.Clamp(x, tela.xMin, tela.xMax - lado),
                Mathf.Clamp(y, altura - controles.yMax, altura - tela.yMin - lado), lado, lado);
        }

        private static Plataforma Detectar()
        {
#if (UNITY_XBOXONE || UNITY_GAMECORE_XBOXONE || UNITY_GAMECORE_SCARLETT) && !UNITY_EDITOR
            return Plataforma.Xbox;
#elif UNITY_WSA && ENABLE_WINMD_SUPPORT && !UNITY_EDITOR
            if (Windows.System.Profile.AnalyticsInfo.VersionInfo.DeviceFamily == "Windows.Xbox")
                return Plataforma.Xbox;
#endif
            return Application.platform == RuntimePlatform.Android ? Plataforma.Android : Plataforma.Padrao;
        }
    }
}
