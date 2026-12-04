using UnityEngine;

namespace CostaLivre
{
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
                return new(MargemAndroid, 32 - deslocamento, 134, 100);
            if (Xbox)
                return new(18, 42 - deslocamento, 174, 128);
            return new(18, 39 - deslocamento, 152, 112);
        }

        internal float ColunaDireita => Safe.Width - MargemAndroid - LarguraMedidor;
        internal float CentroAndroid => (158f + ColunaDireita - 10f) * .5f;
        internal float LarguraCentral => ColunaDireita - 168f;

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
