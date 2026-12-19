using System;

namespace CostaLivre
{
    // Só inicia a varredura global depois de permanecer na capa offline.
    // Não tenta cancelar a operação da Unity depois de iniciada.
    internal struct CostaJanelaDeLimpeza
    {
        private const double EsperaNaCapa = 2d, Intervalo = 30d;
        private double antesDe, proxima;
        private bool pendente, cronometro;
        internal bool Pendente => pendente;

        internal void AoAbrir(bool capaComMundo)
        {
            pendente = capaComMundo;
            cronometro = false;
        }

        internal bool Passo(double agora, bool segura, bool ocupada)
        {
            if (!pendente) return false;
            if (!segura || ocupada || !double.IsFinite(agora) || agora < 0)
            {
                cronometro = false;
                return false;
            }
            if (!cronometro)
            {
                antesDe = agora + EsperaNaCapa;
                cronometro = true;
                return false;
            }
            if (agora < antesDe || agora < proxima) return false;
            pendente = cronometro = false;
            proxima = agora + Intervalo;
            return true;
        }

        // O slot sem captura recente não tem imagem útil a preservar;
        // a pressão só encurta a retenção de um slot sem superfície.
        internal static bool EspelhoOcioso(double agora, double ultimaCaptura, bool pressao) =>
            agora - ultimaCaptura >= (pressao ? 3d : 15d);
    }
}
