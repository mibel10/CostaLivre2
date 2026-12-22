using UnityEngine;
using PlayerPrefs = CostaLivre.CostaPreferencias;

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
            Safe = new SafeAreaFitter(AreaUtil(perfil, area, width, height, margem), width, height, escala, gameplay: perfil);
        }

        // O primeiro quadro ou uma troca de orientação pode retornar um recorte vazio.
        // Recuperar a tela antes de reservar a margem da TV, não depois.
        internal static Rect AreaUtil(Plataforma perfil, Rect area, int width, int height, int margem)
        {
            float w = Mathf.Max(1, width), h = Mathf.Max(1, height);
            float x0 = Mathf.Clamp(area.xMin, 0, w), x1 = Mathf.Clamp(area.xMax, 0, w);
            float y0 = Mathf.Clamp(area.yMin, 0, h), y1 = Mathf.Clamp(area.yMax, 0, h);
            area = x1 > x0 && y1 > y0 ? Rect.MinMaxRect(x0, y0, x1, y1) : new Rect(0, 0, w, h);
            float reserva = perfil switch
            {
                Plataforma.Android => 0f,
                Plataforma.Xbox => CostaTvSettings.MargemXbox(margem),
                _ => Mathf.Clamp(margem, 0, 4) * .015f
            };
            float x = area.width * reserva, y = area.height * reserva;
            return Rect.MinMaxRect(area.xMin + x, area.yMin + y, area.xMax - x, area.yMax - y);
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

        internal Rect Saldo(bool toque, float mapa, float medidores)
        {
            Rect mini = Android ? MiniMapa(1f) : default;
            float x = Android ? MargemAndroid : 18f;
            float teto = Android ? Mathf.Min(Safe.Height, FaixaAndroid) : Safe.Height;
            float largura = Mathf.Min(Android ? mini.width : 152f, Safe.Width - 2f * x);
            if (largura < 36f || teto < 32f) return default;
            float y = Android ? mini.yMax + 6f
                : toque ? 47f + 119f * mapa + medidores : Safe.Height - 54f - medidores;
            return new Rect(x, Mathf.Clamp(y, 4f, teto - 28f), largura, 24f);
        }

        internal Rect DeltaDoSaldo(Rect saldo, bool toque, float deslocamento)
        {
            if (Android || saldo.width <= 0f) return default;
            // Quando a tela baixa não comporta mais o delta sob o cartão,
            // mantenha a animação no espaço de cima, sem invadir o saldo.
            float y = saldo.yMax + deslocamento;
            if (!toque || y + 19f > Safe.Height - 4f)
                y = Mathf.Max(4f, saldo.y - 19f - deslocamento);
            return y + 19f <= saldo.y || y >= saldo.yMax
                ? new Rect(saldo.x + 8f, y, saldo.width - 8f, 19f)
                : default;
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
            Mathf.Max(Safe.Area.yMin, Safe.Area.yMax - FaixaAndroid * Safe.Scale));

        internal static Rect BotaoDeToque(Rect tela, Rect controles, Vector2 centro, float tamanho, int altura)
        {
            float lado = Mathf.Max(0f, Mathf.Min(Mathf.Min(tela.width, tela.height) * tamanho, controles.height));
            float x = tela.xMin + tela.width * centro.x - lado * .5f;
            float y = altura - tela.yMax + tela.height * centro.y - lado * .5f;
            float xMax = Mathf.Max(tela.xMin, tela.xMax - lado);
            float yMin = altura - controles.yMax;
            float yMax = Mathf.Max(yMin, altura - tela.yMin - lado);
            return new Rect(Mathf.Clamp(x, tela.xMin, xMax), Mathf.Clamp(y, yMin, yMax), lado, lado);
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
