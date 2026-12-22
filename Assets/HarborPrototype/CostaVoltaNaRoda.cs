using System;

namespace CostaLivre
{
    internal struct CostaVoltaNaRoda
    {
        internal const float GrausPorSegundo = 7f;
        internal const float Duracao = 360f / GrausPorSegundo;
        private float tempo;
        internal bool Completa => tempo >= Duracao;
        internal float Progresso => Math.Clamp(tempo / Duracao, 0f, 1f);
        internal float Passo(float dt)
        {
            if (!float.IsFinite(dt) || dt <= 0f || Completa) return 0f;
            float antes = tempo;
            tempo = Math.Min(Duracao, tempo + Math.Min(dt, .08f));
            return tempo - antes;
        }
        internal static bool PodeEmbarcar(float x, float y, float z) =>
            Math.Abs(y) <= .85f && x*x + z*z <= 1.65f*1.65f;
        internal static float Rumo(bool alternativo) => alternativo ? 133f : 194f;
        internal static float Rumo(int vista) => vista switch { 1 => 133f, 2 => 310f, _ => 194f };
        internal static int ProximaVista(int vista) => vista is 0 or 1 ? vista + 1 : 0;
        internal static float LarguraBotao(float largura) => Math.Clamp((largura - 36f) * .5f, 0f, 88f);
    }
}
