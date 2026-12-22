using System;

namespace CostaLivre
{
    internal struct CostaLunetaDoCobre
    {
        internal enum Panorama { Vila, Travessia, SantaLuz }
        internal enum Mare { Estavel, Subindo, Baixando }
        internal const float ZoomMin = 19f, ZoomMax = 64f;
        internal const int Total = 3;
        internal Panorama Vista { get; private set; }
        internal float Abertura { get; private set; }
        private bool travaDoEixo;
        internal static float AberturaDaVista(Panorama vista) => vista switch
        {
            Panorama.Vila => 48f, Panorama.Travessia => 36f, _ => 40f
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
