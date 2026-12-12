using System;

namespace CostaLivre
{
    // Tabela unica de constantes de game feel e toggles de acessibilidade (P-18, P-29).
    internal static class CostaFeelConfig
    {
        // S-01: Variacao de pitch em cues repetidos
        internal const float PitchVariacaoMin = 0.94f;
        internal const float PitchVariacaoMax = 1.06f;

        // S-02: Escada de pitch em sequencias ritmicas
        internal const int ComboSemitoneInicio = 3;
        internal const int ComboSemitonesMax = 4;

        // S-03: Coyote time e jump buffer
        internal const float CoyoteTimeSegundos = 0.10f;
        internal const float JumpBufferSegundos = 0.12f;

        // S-04: Hit-flash em NPCs
        internal const float HitFlashSegundos = 0.06f;
        internal const float HitFlashIntensidade = 0.75f;

        // S-05: Headroom de audio por categoria
        internal const float VolumeFrequente = 0.18f;
        internal const float VolumeArma = 0.26f;
        internal const float VolumeAssinatura = 0.35f;

        // S-07: Micro hit-stop em impactos pesados/letais
        internal const float HitStopLeveSegundos = 0.04f;
        internal const float HitStopKillSegundos = 0.08f;
        internal const float HitStopEscala = 0.05f;
        internal const float HitStopIntervaloMin = 0.25f;

        internal static bool HitStopAtivo = true;
        internal static bool ReduzirMovimento = false;
        internal static float EscalaTremor = 0.65f;

        internal static float FatorTremor => ReduzirMovimento ? 0f : Math.Clamp(EscalaTremor, 0f, 1f);

        internal static float PitchCombo(int combo)
        {
            if (combo < ComboSemitoneInicio)
            {
                return 1f;
            }

            int degrau = Math.Min(ComboSemitonesMax, combo - (ComboSemitoneInicio - 1));
            return (float)Math.Pow(2.0, degrau / 12.0);
        }
    }
}
