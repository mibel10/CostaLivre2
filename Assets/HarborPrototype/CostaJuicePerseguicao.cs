using System;
using UnityEngine;

namespace CostaLivre
{
    /// <summary>
    /// Feedback sensorial da perseguicao policial: shake/haptics/slow-mo no PIT,
    /// stinger de nivel de procura e reflexo discreto de giroflex na tela.
    /// </summary>
    internal sealed class CostaJuicePerseguicao
    {
        internal const float ShakeMin = .35f;
        internal const float ShakeMax = .75f;
        internal const float CamaraLentaEscala = CostaPerseguicaoRegras.CamaraLentaEscala;
        internal const float CamaraLentaDuracao = CostaPerseguicaoRegras.CamaraLentaDuracao;
        internal const float FrequenciaLuzHz = 2f;
        internal const float AlfaLuzMax = .08f;
        internal const float AlfaLuzReduzida = .03f;
        internal const float DistanciaLuzMax = 25f;
        internal const float VolumeStinger = .34f;

        private bool camaraLentaAtiva;
        private float camaraLentaAte;
        private int ultimoNivel;

        internal bool CamaraLentaAtiva => camaraLentaAtiva;

        internal void AoPit(
            PitEvento e,
            bool online,
            bool pausado,
            bool reduzirMovimento,
            float ganhoVibracao,
            Action<float> cameraKick,
            CostaHaptics haptics)
        {
            if (!reduzirMovimento)
                cameraKick?.Invoke(Mathf.Lerp(ShakeMin, ShakeMax, e.Intensidade));

            if (haptics != null && ganhoVibracao > 0f)
                haptics.Play(CostaHaptics.Cue.VehicleImpact, Mathf.Clamp01(e.Intensidade * ganhoVibracao));

            if (CostaPerseguicaoRegras.CamaraLentaPermitida(online, reduzirMovimento, e.Primeiro, pausado))
            {
                Time.timeScale = CamaraLentaEscala;
                camaraLentaAte = Time.unscaledTime + CamaraLentaDuracao;
                camaraLentaAtiva = true;
            }
        }

        internal void Atualizar(
            int nivel,
            bool online,
            bool pausado,
            CostaEffects effects)
        {
            if (camaraLentaAtiva && (online || pausado || Time.unscaledTime >= camaraLentaAte))
            {
                if (!pausado && Mathf.Approximately(Time.timeScale, CamaraLentaEscala))
                    Time.timeScale = 1f;
                camaraLentaAtiva = false;
            }

            if (nivel > ultimoNivel && nivel > 0)
                effects?.Play(CostaEffects.Cue.Lock, VolumeStinger);

            ultimoNivel = nivel;
        }

        internal Color? CorDeTela(int nivel, float distanciaViaturaMaisProxima)
        {
            if (Application.isMobilePlatform || nivel <= 0 || distanciaViaturaMaisProxima > DistanciaLuzMax)
                return null;

            if (CostaTvSettings.ReduzirClaroes)
                return new Color(0.18f, 0.28f, 0.72f, AlfaLuzReduzida);

            float alpha = Mathf.Min(AlfaLuzMax, 0.02f * nivel);
            bool vermelho = Mathf.Repeat(Time.unscaledTime * FrequenciaLuzHz, 1f) < 0.5f;
            return vermelho
                ? new Color(0.85f, 0.14f, 0.16f, alpha)
                : new Color(0.14f, 0.34f, 0.90f, alpha);
        }

        internal static bool DeveDesenharOverlay(int nivel) =>
            nivel > 0 && !Application.isMobilePlatform && Event.current?.type == EventType.Repaint;

        internal void DesenharOverlay(int nivel, float distanciaViaturaMaisProxima)
        {
            if (!DeveDesenharOverlay(nivel))
                return;

            Color? cor = CorDeTela(nivel, distanciaViaturaMaisProxima);
            if (!cor.HasValue)
                return;

            Color anterior = GUI.color;
            GUI.color = cor.Value;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = anterior;
        }

        internal void Reset()
        {
            if (camaraLentaAtiva && Mathf.Approximately(Time.timeScale, CamaraLentaEscala))
                Time.timeScale = 1f;

            camaraLentaAtiva = false;
            camaraLentaAte = 0f;
            ultimoNivel = 0;
        }
    }
}
