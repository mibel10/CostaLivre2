using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaEnsaioEspecial ensaioEspecial = new();
        private bool especialRodando, especialApurado;
        private int ultimoPulsoEspecial, tomDoEnsaio, recordeEspecial;
        private AudioSource audioEspecial;
        private float acertoEspecialAte;

        private bool PodeAbrirEspecial => worldReady && !inMenu && !session.Online && !session.Hosting &&
            secondPlayer == null && !CenaLocalIsolada && !photoActive && !AberturaAtiva &&
            !worldLoading && cinematics?.Active != true && !deathScreen.BlocksGameplay && !FalhaDaCampanhaAtiva &&
            player != null && car == null && grounded && CurrentSeat < 0 && CurrentLift < 0 && !EstouNaLancha &&
            !Mergulhando && !pursuit && wantedLevel == 0 && !harborJob && !jobs.InProgress &&
            !UsandoPlanoSolo && !FreteAtivo && sideJobs?.Active != true && suspendedCampaign == null;

        private string ChaveRecordeEspecial => CostaSlots.ChaveProgresso("CostaEnsaioOrla.v1." + tomDoEnsaio);

        private void AbrirEspecial()
        {
            if (!PodeAbrirEspecial)
            {
                ShowWorldNotice(L("Open the extra on foot in a calm solo game.",
                    "Abra o extra a pé, em uma partida solo fora de perseguição ou serviço."));
                return;
            }
            tomDoEnsaio = 0;
            audioEspecial = new GameObject("Áudio do ensaio").AddComponent<AudioSource>();
            audioEspecial.transform.SetParent(transform, false);
            audioEspecial.playOnAwake = false;
            audioEspecial.spatialBlend = 0f;
            PrepararEspecial();
            OpenOverlay(FieldOverlay.Especiais);
        }

        private void PrepararEspecial()
        {
            especialRodando = especialApurado = false;
            ultimoPulsoEspecial = -1;
            acertoEspecialAte = -1f;
            ensaioEspecial.Reiniciar();
            recordeEspecial = Mathf.Clamp(CostaPreferencias.GetInt(ChaveRecordeEspecial, 0), 0, CostaBanda.Batidas);
            audioEspecial?.Stop();
        }

        private void LiberarEspecial()
        {
            if (audioEspecial != null)
            {
                audioEspecial.Stop();
                Destroy(audioEspecial.gameObject);
            }
            audioEspecial = null;
            especialRodando = false;
        }

        private void ComandoEspecial(int botao)
        {
            if (!especialRodando) return;
            if (botao >= 3 || !ensaioEspecial.Tocar(botao,
                CostaBanda.NotaDaBatida(tomDoEnsaio, ensaioEspecial.Pulso))) return;
            acertoEspecialAte = Time.unscaledTime + .25f;
            if (audioEspecial != null && CostaAudioMix.GanhoLocalDaMusica > 0f)
                audioEspecial.PlayOneShot(NotaDePalco(tomDoEnsaio, botao), .58f * CostaAudioMix.GanhoLocalDaMusica);
        }

        private void AtualizarEspecial()
        {
            if (session.Online || session.Hosting || secondPlayer != null)
            {
                CloseOverlay();
                return;
            }
            if (!especialRodando || !Application.isFocused || aplicativoSuspenso || pausedForFocus) return;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, .10f);
            var teclado = Keyboard.current;
            var controle = CostaUi.MenuPad;
            int comando = teclado?.digit1Key.wasPressedThisFrame == true || controle?.dpad.left.wasPressedThisFrame == true ? 0
                : teclado?.digit2Key.wasPressedThisFrame == true || controle?.dpad.down.wasPressedThisFrame == true ? 1
                : teclado?.digit3Key.wasPressedThisFrame == true || controle?.dpad.right.wasPressedThisFrame == true ? 2
                : -1;
            ensaioEspecial.Avancar(dt, CostaBanda.Intervalo, CostaBanda.Batidas);
            if (ensaioEspecial.Finalizou) ApurarEspecial(ensaioEspecial.Pontos);
            else if (ensaioEspecial.Pulso != ultimoPulsoEspecial)
            {
                ultimoPulsoEspecial = ensaioEspecial.Pulso;
                if (audioEspecial != null && CostaAudioMix.GanhoLocalDaMusica > 0f)
                    audioEspecial.PlayOneShot(NotaDePalco(0, 1), .20f * CostaAudioMix.GanhoLocalDaMusica);
            }
            if (comando >= 0 && !ensaioEspecial.Finalizou) ComandoEspecial(comando);
        }

        private void ApurarEspecial(int pontos)
        {
            if (especialApurado) return;
            especialRodando = false;
            especialApurado = true;
            if (pontos > recordeEspecial)
            {
                recordeEspecial = pontos;
                CostaPreferencias.SetInt(ChaveRecordeEspecial, recordeEspecial);
                CostaPreferencias.Save();
            }
            effects?.Play(CostaEffects.Cue.PanelClose, .30f);
        }

        private void DesenharEspecial()
        {
            DrawServiceFrame(L("WATERFRONT STAGE · REHEARSAL", "PALCO DA ORLA · ENSAIO"), 441, temaPausa: true);
            try
            {
                if (overlay != FieldOverlay.Especiais) return;
                DesenharEnsaioEspecial();
                if (especialRodando) return;
                if (menu.GaragemBotao(new Rect(14, 387, 586, 42),
                    especialApurado ? L("Play again", "Jogar de novo") : L("Start challenge", "Começar desafio"),
                    0x6E5102, destaque: true, centralizar: true))
                {
                    PrepararEspecial();
                    especialRodando = true;
                }
            }
            finally { EndServiceFrame(); }
        }

        private void DesenharEnsaioEspecial()
        {
            menu.GaragemCartao(new Rect(14, 51, 586, 229), painelPrincipal: true);
            menu.GaragemTexto(new Rect(28, 69, 555, 36), CostaBanda.Instrumento(tomDoEnsaio), destaque: true);
            if (!especialRodando)
            {
                menu.GaragemTexto(new Rect(28, 170, 543, 58), especialApurado
                    ? L($"{ensaioEspecial.Pontos}/{CostaBanda.Batidas} notes hit · record {recordeEspecial}",
                        $"{ensaioEspecial.Pontos}/{CostaBanda.Batidas} notas certas · recorde {recordeEspecial}")
                    : L("Practice the 24-beat stage song. This rehearsal is solo and does not affect shared scores.",
                        "Ensaie as 24 batidas do palco. Este ensaio é solo e não altera o placar coletivo."));
                for (int i = 0; i < 3; i++)
                    if (menu.GaragemBotao(new Rect(18 + i * 194f, 300, 184, 44), CostaBanda.Instrumento(i),
                        0x6E5120 + i, destaque: i == tomDoEnsaio, centralizar: true))
                    { tomDoEnsaio = i; PrepararEspecial(); }
                return;
            }
            int alvo = CostaBanda.NotaDaBatida(tomDoEnsaio, ensaioEspecial.Pulso);
            menu.GaragemTexto(new Rect(29, 120, 542, 43),
                L($"Beat {ensaioEspecial.Pulso+1}/{CostaBanda.Batidas} · Note {alvo+1}",
                    $"Batida {ensaioEspecial.Pulso+1}/{CostaBanda.Batidas} · Nota {alvo+1}"), destaque: true);
            if (Event.current.type == EventType.Repaint)
            {
                float parte = (float)(ensaioEspecial.Tempo / CostaBanda.Intervalo - ensaioEspecial.Pulso);
                Color anterior = GUI.color;
                GUI.color = new(.30f, .84f, .72f);
                GUI.DrawTexture(new Rect(30, 169, 501 * Mathf.Clamp01(parte), 4), Texture2D.whiteTexture);
                GUI.color = anterior;
            }
            menu.GaragemTexto(new Rect(29, 178, 542, 32), Time.unscaledTime < acertoEspecialAte
                ? L("On beat!", "No ritmo!") : L("Match the highlighted note", "Toque a nota destacada"));
            for (int i = 0; i < 3; i++)
                if (menu.GaragemBotao(new Rect(18 + i * 194f, 308, 184, 59),
                    (i + 1).ToString(), 0x6E5123 + i, destaque: i == alvo, centralizar: true)) ComandoEspecial(i);
        }
    }
}
