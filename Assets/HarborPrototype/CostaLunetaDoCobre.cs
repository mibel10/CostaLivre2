using System;

namespace CostaLivre
{
    internal struct CostaLunetaDoCobre
    {
        internal enum Panorama { Vila, Travessia, SantaLuz, Ceu }
        internal enum Ceu { Diurno, Encoberto, Favoravel }
        internal enum Mare { Estavel, Subindo, Baixando }
        internal const float ZoomMin = 19f, ZoomMax = 64f;
        internal const int Total = 4;
        internal Panorama Vista { get; private set; }
        internal float Abertura { get; private set; }
        private bool travaDoEixo;
        internal static float AberturaDaVista(Panorama vista) => vista switch
        {
            Panorama.Vila => 48f, Panorama.Travessia => 36f, Panorama.Ceu => 27f, _ => 40f
        };

        internal void Iniciar()
        {
            this = default;
            Abertura = AberturaDaVista(Vista);
            travaDoEixo = true; // O movimento que trouxe o jogador à luneta não troca a primeira vista.
        }

        internal bool Controlar(float lateral, float zoom, float dt, int botaoDeTroca)
        {
            lateral = Normalizar(lateral);
            zoom = Normalizar(zoom);
            bool mudou = false;
            int passo = Math.Sign(botaoDeTroca);
            if (Math.Abs(lateral) < .25f)
                travaDoEixo = false;
            else if (!travaDoEixo && Math.Abs(lateral) >= .73f)
            {
                if (passo == 0) passo = Math.Sign(lateral);
                travaDoEixo = true;
            }
            if (passo != 0)
            {
                Vista = (Panorama)(((int)Vista + passo + Total) % Total);
                Abertura = AberturaDaVista(Vista);
                mudou = true;
            }
            if (float.IsFinite(dt) && dt > 0f)
                Abertura = Math.Clamp(Abertura - zoom * 21f * Math.Min(dt, .08f), ZoomMin, ZoomMax);
            return mudou;
        }

        internal int NumeroDaVista => (int)Vista + 1;

        internal static float EscalaDoPainel(float largura, float altura, float preferida)
        {
            if (!float.IsFinite(largura) || !float.IsFinite(altura) || largura <= 0f || altura <= 0f) return 0f;
            if (!float.IsFinite(preferida) || preferida <= 0f) preferida = 1f;
            return Math.Min(Math.Min(preferida, 2f), Math.Min(largura / 392f, altura / 250f));
        }

        internal static Ceu EstadoDoCeu(float alturaSolar, float nuvens, float chuva)
        {
            if (!float.IsFinite(alturaSolar) || alturaSolar >= -.12f) return Ceu.Diurno;
            return !float.IsFinite(nuvens) || !float.IsFinite(chuva) || nuvens >= .75f || chuva >= .7f ?
                Ceu.Encoberto : Ceu.Favoravel;
        }

        private static float Normalizar(float valor) => float.IsFinite(valor) ? Math.Clamp(valor, -1f, 1f) : 0f;

        internal static (int Cm, Mare Fase) Leitura(float hora, float chuva)
        {
            float atual = CostaClimaVisual.MareDaOrla(hora, chuva);
            float anterior = CostaClimaVisual.MareDaOrla(hora - .045f, chuva);
            float proxima = CostaClimaVisual.MareDaOrla(hora + .045f, chuva);
            float tendencia = proxima - anterior;
            Mare fase = tendencia >= .0014f ? Mare.Subindo : tendencia <= -.0014f ? Mare.Baixando : Mare.Estavel;
            return ((int)MathF.Round(atual * 100f), fase);
        }
    }
}
