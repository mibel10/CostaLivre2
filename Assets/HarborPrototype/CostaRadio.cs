using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Rádio de Santa Luz: 4 estações leves procedurais (síntese em memória de baixo custo)
    // + boletins de notícia dinâmicos reagindo a perseguições, tempestades e OrlaGram.
    internal sealed class CostaRadio : IDisposable
    {
        internal static readonly string[] StationNames =
        {
            "Off / Desligado",
            "CostaVibe FM",
            "Orla Funk & Bass",
            "Rock do Cais",
            "Santa Luz News"
        };

        internal int Station { get; private set; } = 1;
        private readonly AudioSource source;
        private readonly AudioClip[] clips = new AudioClip[StationNames.Length];
        private float nextNewsAt;
        internal string CurrentTicker { get; private set; } = "";
        private string desfechoAnunciado;
        private float boletimDaCampanhaAte;
        internal string AvisoDaCampanha => Time.unscaledTime < boletimDaCampanhaAte
            ? BoletimDoDesfecho(desfechoAnunciado) : "";

        // O trânsito confirma a manobra já realizada. Não anunciar via fechada
        // nem manter a mensagem depois de sair do carro ou desligar a estação.
        private float desvioAte;
        internal string AvisoDeTransito => desvioAte > 0f && Time.time < desvioAte
            ? L("FM · Route 02: drivers detoured around a crash", "FM · Linha 02: desvio após batida na orla") : "";

        internal static float ValidadeDoAviso(float agora, float ate, bool emCarro, int estacao,
            bool desvio, bool presenciou)
        {
            if (!emCarro || estacao == 0 || !desvio) return 0f;
            if (presenciou) return agora + 5f;
            return agora < ate ? ate : 0f;
        }

        internal void LimparAviso()
        {
            desvioAte = boletimDaCampanhaAte = 0f;
            desfechoAnunciado = null;
        }

        internal CostaRadio(Transform parent)
        {
            var go = new GameObject("Santa Luz Radio");
            go.transform.SetParent(parent, false);
            source = go.AddComponent<AudioSource>();
            source.loop = true;
            source.spatialBlend = 0f;
            AjustarVolume(1f);
        }

        internal void AjustarVolume(float ganhoDeFundo)
        {
            // A fonte procedural fica fora do mixer, como o rádio do frete.
            const CostaAudioMix.Canal canal = CostaAudioMix.Canal.Radio;
            float volume = .22f * CostaAudioMix.ComFoco(canal, CostaAudioMix.Nivel(canal), ganhoDeFundo);
            if (source.volume != volume) source.volume = volume;
        }

        internal void CycleStation(int dir, bool tocarAgora = true)
        {
            int estacao = CostaSintoniaDaOrla.Proxima(Station, dir, StationNames.Length);
            if (estacao == Station) return;
            desvioAte = 0f;
            Station = estacao;
            if (Station == 0)
            {
                boletimDaCampanhaAte = 0f;
                source.Stop();
                CurrentTicker = L("Radio Off", "Rádio Desligado");
            }
            else
            {
                if (tocarAgora)
                {
                    EnsureClip(Station);
                    source.clip = clips[Station];
                    source.Play();
                }
                else
                    source.Stop(); // Tick inicia a nova estação só quando voltar ao jogo.
                CurrentTicker = StationNames[Station];
            }
        }

        internal void Tick(bool inVehicle, int wantedLevel, bool storming, int viralFame,
            bool desvio, bool presenciou, string desfechoNaOrla = null)
        {
            if (desvioAte > 0f || presenciou)
                desvioAte = ValidadeDoAviso(Time.time, desvioAte, inVehicle, Station, desvio, presenciou);
            if (!inVehicle || Station == 0)
            {
                boletimDaCampanhaAte = 0f;
                if (source.isPlaying) source.Pause();
                return;
            }
            if (!source.isPlaying)
            {
                EnsureClip(Station);
                if (source.clip != clips[Station]) source.clip = clips[Station];
                source.Play();
            }

            if (wantedLevel > 0 || storming || desfechoNaOrla != desfechoAnunciado)
                boletimDaCampanhaAte = 0f;
            if (PodeAnunciarDesfecho(desfechoNaOrla, desfechoAnunciado, wantedLevel, storming))
            {
                desfechoAnunciado = desfechoNaOrla;
                boletimDaCampanhaAte = Time.unscaledTime + 12f;
            }

            if (Time.unscaledTime >= nextNewsAt)
            {
                nextNewsAt = Time.unscaledTime + 14f;
                if (Station == 4 || wantedLevel >= 2 || storming || viralFame >= 50)
                    CurrentTicker = BuildLiveBulletin(wantedLevel, storming, viralFame);
                else
                    CurrentTicker = StationNames[Station];
            }
        }

        internal static bool PodeAnunciarDesfecho(string confirmado, string anterior, int procurado, bool temporal) =>
            procurado == 0 && !temporal && confirmado != anterior && EhDesfechoDaCampanha(confirmado);

        private static bool EhDesfechoDaCampanha(string desfecho) =>
            desfecho is "cl2_liberdade" or "cl2_imperio" or "cl2_queda";

        internal static string BoletimDoDesfecho(string desfecho) => desfecho switch
        {
            "cl2_liberdade" => L("FM · The port files are public. Families are asking for answers.",
                "FM · Os arquivos do porto vieram a público. As famílias cobram respostas."),
            "cl2_imperio" => L("FM · New management at the docks. The morning shift is already back.",
                "FM · O porto mudou de mãos. O turno da manhã já voltou ao trabalho."),
            "cl2_queda" => L("FM · No statement from the port. The crew is nowhere to be found.",
                "FM · O porto não se pronunciou. Ninguém sabe onde anda a equipe."),
            _ => ""
        };

        internal static string BuildLiveBulletin(int wantedLevel, bool storming, int viralFame)
        {
            if (wantedLevel >= 3)
                return L("NEWS: Police search in Santa Luz.", "PLANTÃO: Buscas policiais em Santa Luz.");
            if (storming)
                return L("NEWS: Heavy rain in Santa Luz.", "PLANTÃO: Chuva forte em Santa Luz.");
            if (viralFame >= 60)
                return L("NEWS: Viral outlaw trending on OrlaGram — bounty active!",
                         "PLANTÃO: Foragido viralizando no OrlaGram — recompensa ativa!");
            return StationNames[4];
        }

        private void EnsureClip(int station)
        {
            if (station <= 0 || station >= clips.Length || clips[station] != null) return;
            const int sr = 11025;
            const int samples = sr * 2; // 2s loop leve (~44 KB)
            var clip = AudioClip.Create($"Radio_{station}", samples, 1, sr, false);
            var data = new float[samples];
            float baseHz = station switch { 1 => 110f, 2 => 73.4f, 3 => 130.8f, _ => 196f };
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float beat = Mathf.Sin(t * Mathf.PI * 4f) > 0f ? 1f : 0.45f;
                float bass = Mathf.Sin(2f * Mathf.PI * baseHz * t) * 0.25f;
                float lead = Mathf.Sin(2f * Mathf.PI * baseHz * (station == 2 ? 2.5f : 1.5f) * t) * 0.12f * beat;
                data[i] = (bass + lead) * 0.35f;
            }
            clip.SetData(data, 0);
            clips[station] = clip;
        }

        public void Dispose()
        {
            for (int i = 0; i < clips.Length; i++)
                if (clips[i] != null) UnityEngine.Object.Destroy(clips[i]);
        }
    }
}
