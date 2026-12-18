using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private enum Especial { Duelo, Ensaio }
        private Especial especialAtivo;
        private readonly CostaDueloDio dueloEspecial = new();
        private readonly CostaEnsaioEspecial ensaioEspecial = new();
        private bool especialRodando, especialApurado, especialAcessivel;
        private int faixaEspecial, ultimoPulsoEspecial, tomDoEnsaio, recordeEspecial;
        private double tempoEspecial;
        private float poseEspecial;
        private Transform palcoEspecial;
        private HarborCharacter chefeEspecial, desafianteEspecial;
        private Transform avisoDeFaixaEspecial, pulsoVisualEspecial;
        private Camera cameraEspecial;
        private RenderTexture imagemEspecial;
        private AudioSource audioEspecial;
        private float acertoEspecialAte;
        private int ultimoSomDaFase, quadroDaPreviaEspecial;
        private static readonly Vector3 OrigemEspecial = new(260, -430, 570);

        private bool PodeAbrirEspecial => worldReady && !inMenu && !session.Online && !session.Hosting &&
            secondPlayer == null && !CenaLocalIsolada && !photoActive && !AberturaAtiva &&
            !worldLoading && cinematics?.Active != true && !deathScreen.BlocksGameplay && !FalhaDaCampanhaAtiva &&
            player != null && car == null && grounded && CurrentSeat < 0 && CurrentLift < 0 && !EstouNaLancha &&
            !Mergulhando && !pursuit && wantedLevel == 0 && !harborJob && !jobs.InProgress &&
            !UsandoPlanoSolo && !FreteAtivo && sideJobs?.Active != true && suspendedCampaign == null;

        private string ChaveRecordeEspecial => CostaSlots.ChaveProgresso(especialAtivo == Especial.Duelo
            ? (especialAcessivel ? "CostaDioAssistido.v1" : "CostaDioPadrao.v1") : "CostaEnsaioOrla.v1." + tomDoEnsaio);

        private void AbrirEspecial(Especial modo)
        {
            if (!PodeAbrirEspecial)
            {
                ShowWorldNotice(L("Open the extra on foot in a calm solo game.",
                    "Abra o extra a pé, em uma partida solo fora de perseguição ou serviço."));
                return;
            }
            especialAtivo = modo;
            especialAcessivel = menu.ReduzirMovimento;
            tomDoEnsaio = 0;
            PrepararEspecial();
            try { MontarPalcoEspecial(); }
            catch (System.InvalidOperationException erroDeArte)
            {
                // Rig ausente/incompatível não impede a partida nem deixa
                // câmera/objetos de prévia vivos no mundo.
                LiberarEspecial();
                Debug.LogWarning("Especial: a arena 3D não pôde ser aberta. " + erroDeArte.Message);
            }
            OpenOverlay(FieldOverlay.Especiais);
        }

        private void PrepararEspecial()
        {
            especialRodando = especialApurado = false;
            tempoEspecial = 0d;
            faixaEspecial = 0;
            poseEspecial = 0f;
            ultimoPulsoEspecial = ultimoSomDaFase = -1;
            acertoEspecialAte = -1f;
            dueloEspecial.Reiniciar();
            ensaioEspecial.Reiniciar();
            recordeEspecial = Mathf.Clamp(CostaPreferencias.GetInt(ChaveRecordeEspecial, 0), 0,
                especialAtivo == Especial.Duelo ? 33 : CostaBanda.Batidas);
            audioEspecial?.Stop();
        }

        private void MontarPalcoEspecial()
        {
            if (palcoEspecial != null) return;
            palcoEspecial = new GameObject("Special chapter preview").transform;
            palcoEspecial.SetParent(transform, false);
            palcoEspecial.position = OrigemEspecial;

            // Palco independente: nada é salvo, nada registra geometria no
            // NavMesh, e o jogador principal nunca troca de posição.
            if (especialAtivo == Especial.Ensaio)
            {
                audioEspecial = palcoEspecial.gameObject.AddComponent<AudioSource>();
                audioEspecial.playOnAwake = false;
                audioEspecial.spatialBlend = 0f;
                return;
            }
            imagemEspecial = new RenderTexture(Application.isMobilePlatform ? 480 : 704,
                Application.isMobilePlatform ? 210 : 308, 16, RenderTextureFormat.ARGB32)
                { name = "Golden Wind preview", antiAliasing = 1 };
            if (!imagemEspecial.Create())
            {
                imagemEspecial.Release();
                Destroy(imagemEspecial);
                imagemEspecial = null;
                return; // as faixas do HUD continuam jogáveis
            }

            Color ouro = new(.79f, .55f, .22f);
            Color roxo = new(.20f, .10f, .29f);
            void Bloco(string nome, Vector3 p, Vector3 escala, Color cor) =>
                harbor.Part(palcoEspecial, PrimitiveType.Cube, nome, p, escala, cor);
            Bloco("Special stage floor", new(0, -.17f, .7f), new(12f, .30f, 12f), new(.095f, .079f, .14f));
            Bloco("Special stage backdrop", new(0, 2.5f, 5.2f), new(11f, 5.0f, .18f), roxo);
            for (int i = -2; i <= 2; i++)
            {
                Bloco("Gold frame", new(i * 2.15f, 2.16f, 5.04f), new(.075f, 4.4f, .19f), ouro);
                if (i is -2 or 2) Bloco("Stage side", new(i * 2.69f, .28f, .86f), new(.12f, .62f, 8.6f), ouro);
            }
            foreach (float lado in new[] { -1.25f, 1.25f })
                Bloco("Lane border", new(lado, .013f, .38f), new(.045f, .025f, 8.4f), ouro);

            avisoDeFaixaEspecial = harbor.Part(palcoEspecial, PrimitiveType.Cube, "Safe lane",
                new(0, .026f, -1.9f), new(2.30f,.032f,1.18f), HarborBlockout.Mint).transform;
            pulsoVisualEspecial = harbor.Part(palcoEspecial, PrimitiveType.Cube, "Rhythm pulse",
                new(0,.21f,2.55f), new(9.2f,.09f,.12f), ouro).transform;
            chefeEspecial = harbor.Person("Dio · arena especial", palcoEspecial, OrigemEspecial + new Vector3(0,0,2.58f),
                ouro, usarProtagonista: true);
            chefeEspecial.VisualCalado(true);
            chefeEspecial.Root.rotation = Quaternion.Euler(0, 180f, 0);
            chefeEspecial.Animate(HarborCharacter.Motion.Idle, snap: true);
            desafianteEspecial = harbor.Person("Desafiante da arena", palcoEspecial, OrigemEspecial + new Vector3(0,0,-1.9f), HarborBlockout.Mint);
            desafianteEspecial.Animate(HarborCharacter.Motion.Idle, snap: true);

            cameraEspecial = new GameObject("Special stage camera").AddComponent<Camera>();
            cameraEspecial.transform.SetParent(palcoEspecial, false);
            cameraEspecial.transform.localPosition = new(0, 4.05f, -7.7f);
            cameraEspecial.transform.rotation = Quaternion.LookRotation(OrigemEspecial + new Vector3(0,.85f,.42f) - cameraEspecial.transform.position);
            cameraEspecial.clearFlags = CameraClearFlags.SolidColor;
            cameraEspecial.backgroundColor = new(.040f, .035f, .069f);
            cameraEspecial.nearClipPlane = .10f;
            cameraEspecial.farClipPlane = 19f;
            cameraEspecial.fieldOfView = 41f;
            cameraEspecial.targetTexture = imagemEspecial;
            cameraEspecial.cullingMask = CostaItemPreview.Mask;
            cameraEspecial.allowHDR = cameraEspecial.allowMSAA = false;
            cameraEspecial.useOcclusionCulling = false;
            var dados = cameraEspecial.GetUniversalAdditionalCameraData();
            dados.renderPostProcessing = dados.renderShadows = false;
            dados.volumeLayerMask = 0;
            SetWorkshopLayer(palcoEspecial);
            quadroDaPreviaEspecial = Time.frameCount;
        }

        private void LiberarEspecial()
        {
            if (cameraEspecial != null) { cameraEspecial.enabled = false; cameraEspecial.targetTexture = null; }
            if (imagemEspecial != null) { imagemEspecial.Release(); Destroy(imagemEspecial); }
            if (audioEspecial != null) audioEspecial.Stop();
            chefeEspecial?.Release();
            desafianteEspecial?.Release();
            if (palcoEspecial != null) { palcoEspecial.gameObject.SetActive(false); Destroy(palcoEspecial.gameObject); }
            cameraEspecial = null;
            imagemEspecial = null;
            audioEspecial = null;
            chefeEspecial = desafianteEspecial = null;
            palcoEspecial = avisoDeFaixaEspecial = pulsoVisualEspecial = null;
            especialRodando = false;
        }

        private void ComandoEspecial(int botao)
        {
            if (!especialRodando) return;
            if (especialAtivo == Especial.Duelo)
            {
                if (botao < 3) { faixaEspecial = botao - 1; return; }
                if (dueloEspecial.Revidar())
                {
                    acertoEspecialAte = Time.unscaledTime + .30f;
                    effects?.Play(CostaEffects.Cue.Lock, .28f);
                }
                return;
            }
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
            if (cameraEspecial != null && imagemEspecial != null)
            {
                if (!imagemEspecial.IsCreated() && Application.isFocused && imagemEspecial.Create())
                    quadroDaPreviaEspecial = Time.frameCount;
                // A última textura é mantida na tela de instruções/resultado.
                cameraEspecial.enabled = Application.isFocused && (especialRodando || Time.frameCount <= quadroDaPreviaEspecial + 1);
            }
            if (!especialRodando || !Application.isFocused || aplicativoSuspenso || pausedForFocus) return;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, .10f);
            var teclado = Keyboard.current;
            var controle = CostaUi.MenuPad;
            int comando = teclado?.digit1Key.wasPressedThisFrame == true || controle?.dpad.left.wasPressedThisFrame == true ? 0
                : teclado?.digit2Key.wasPressedThisFrame == true || controle?.dpad.down.wasPressedThisFrame == true ? 1
                : teclado?.digit3Key.wasPressedThisFrame == true || controle?.dpad.right.wasPressedThisFrame == true ? 2
                : teclado?.digit4Key.wasPressedThisFrame == true || controle?.buttonWest.wasPressedThisFrame == true ? 3 : -1;
            if (especialAtivo == Especial.Duelo)
            {
                if (comando is >= 0 and < 3) ComandoEspecial(comando);
                tempoEspecial += dt * (especialAcessivel ? .75 : 1.0);
                int anteriores = dueloEspecial.Impactos;
                int vitais = dueloEspecial.Vitais;
                dueloEspecial.Observar(tempoEspecial, faixaEspecial, true);
                if (comando == 3) ComandoEspecial(comando);
                if (dueloEspecial.Fase != ultimoSomDaFase)
                {
                    ultimoSomDaFase = dueloEspecial.Fase;
                    effects?.Play(CostaEffects.Cue.PanelOpen, .24f);
                }
                if (dueloEspecial.Impactos != anteriores)
                    effects?.Play(vitais != dueloEspecial.Vitais ? CostaEffects.Cue.Hurt : CostaEffects.Cue.PanelClose, .25f);
                if (palcoEspecial != null && avisoDeFaixaEspecial != null)
                {
                    poseEspecial = menu.ReduzirMovimento ? faixaEspecial : Mathf.MoveTowards(poseEspecial, faixaEspecial, dt * 6f);
                    desafianteEspecial.Root.localPosition = new(poseEspecial * 2.52f, 0, -1.9f);
                    avisoDeFaixaEspecial.localPosition = new(dueloEspecial.FaixaAlvo * 2.52f, .026f, -1.9f);
                    bool animar = !menu.ReduzirMovimento;
                    pulsoVisualEspecial.gameObject.SetActive(dueloEspecial.Aviso && animar);
                    pulsoVisualEspecial.localPosition = new(0, .21f, Mathf.Lerp(2.55f,-2.5f,dueloEspecial.Antecipacao));
                    if (animar)
                    {
                        desafianteEspecial.Animate(Mathf.Abs(faixaEspecial - poseEspecial) > .075f
                            ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle, tempoAmostrado: dt * (especialAcessivel ? .75f : 1f));
                        chefeEspecial.Animate(HarborCharacter.Motion.Idle, tempoAmostrado: dt * (especialAcessivel ? .75f : 1f));
                    }
                }
                if (dueloEspecial.Encerrado)
                    ApurarEspecial(10 * dueloEspecial.Respostas + dueloEspecial.Vitais);
            }
            else
            {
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
        }

        private void ApurarEspecial(int pontos)
        {
            if (especialApurado) return;
            especialRodando = false;
            especialApurado = true;
            quadroDaPreviaEspecial = Time.frameCount;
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
            bool duelo = especialAtivo == Especial.Duelo;
            DrawServiceFrame(duelo ? L("GOLDEN WIND · DIO DUEL", "GOLDEN WIND · DUELO DIO")
                : L("WATERFRONT STAGE · REHEARSAL", "PALCO DA ORLA · ENSAIO"), 441, temaPausa: true);
            try
            {
                if (overlay != FieldOverlay.Especiais) return;
                if (duelo) DesenharDueloEspecial();
                else DesenharEnsaioEspecial();
                if (especialRodando) return;
                if (duelo && menu.GaragemBotao(new Rect(14, 387, 255, 42), especialAcessivel
                    ? L("Pace: assisted", "Ritmo: assistido") : L("Pace: standard", "Ritmo: padrão"), 0x6E5101))
                {
                    especialAcessivel = !especialAcessivel;
                    PrepararEspecial();
                }
                if (menu.GaragemBotao(new Rect(278, 387, 322, 42),
                    especialApurado ? L("Play again", "Jogar de novo") : L("Start challenge", "Começar desafio"),
                    0x6E5102, destaque: true, centralizar: true))
                {
                    PrepararEspecial();
                    especialRodando = true;
                }
            }
            finally { EndServiceFrame(); }
        }

        private static string NomeDaFaixa(int i) => i switch
        {
            -1 => L("Left", "Esquerda"), 1 => L("Right", "Direita"), _ => L("Center", "Centro")
        };

        private void DesenharDueloEspecial()
        {
            menu.GaragemCartao(new Rect(14, 51, 586, 229), painelPrincipal: true);
            if (imagemEspecial != null && imagemEspecial.IsCreated())
                GUI.DrawTexture(new Rect(20, 57, 574, 217), imagemEspecial, ScaleMode.ScaleToFit);
            menu.GaragemTexto(new Rect(26, 55, 220, 29), "DIO  /  GOLDEN WIND", destaque: true);
            if (!especialRodando)
            {
                menu.GaragemTexto(new Rect(19, 285, 570, 32), especialApurado
                    ? dueloEspecial.Venceu ?
                        (dueloEspecial.Perfeito ? L("Victory · perfect round", "Vitória · duelo perfeito") : L("Victory", "Vitória"))
                        : L("Try again · answer all three rounds.", "Tente de novo · responda às três rodadas.")
                    : L("Read the lane, dodge the pulses and answer on the opening.",
                        "Leia a faixa, desvie dos pulsos e responda na abertura."), destaque: true);
                menu.GaragemTexto(new Rect(19, 320, 570, 27),
                    L("1–3 or D-pad: lanes. 4 or X: counter.", "1–3 ou direcional: faixas. 4 ou X: contra-ataque."));
                menu.GaragemTexto(new Rect(19, 348, 570, 27),
                    L($"Record: {recordeEspecial / 10}/3 counters · no story rewards",
                        $"Recorde: {recordeEspecial / 10}/3 respostas · sem prêmio de campanha"));
                return;
            }
            string fase = dueloEspecial.Janela ? L("COUNTER NOW!", "CONTRA-ATAQUE AGORA!")
                : dueloEspecial.Aviso ? (dueloEspecial.SegundoGolpe
                    ? L("Second pulse · hold the center", "Segundo pulso · segure o centro")
                    : L("Safe lane: ", "Faixa segura: ") + NomeDaFaixa(dueloEspecial.FaixaAlvo))
                : Time.unscaledTime < acertoEspecialAte ? L("Counter landed!", "Contra-ataque certo!")
                : L("Wait for the opening.", "Aguarde a abertura.");
            menu.GaragemTexto(new Rect(19, 284, 575, 31), fase, destaque: true);
            menu.GaragemTexto(new Rect(19, 315, 575, 28),
                L($"Round {dueloEspecial.Fase + 1}/3 · Life {dueloEspecial.Vitais} · Counters {dueloEspecial.Respostas}/3",
                    $"Rodada {dueloEspecial.Fase + 1}/3 · Vida {dueloEspecial.Vitais} · Respostas {dueloEspecial.Respostas}/3"));
            for (int i = 0; i < 3; i++)
            {
                int faixa = i - 1;
                if (menu.GaragemBotao(new Rect(14 + i * 147, 349, 139, 39), NomeDaFaixa(faixa), 0x6E5110 + i,
                    faixa == faixaEspecial, centralizar: true)) ComandoEspecial(i);
            }
            bool anterior = GUI.enabled;
            GUI.enabled = anterior && dueloEspecial.Janela;
            if (menu.GaragemBotao(new Rect(14, 394, 580, 38), L("Counter", "Contra-atacar"), 0x6E5113,
                destaque: dueloEspecial.Janela, centralizar: true)) ComandoEspecial(3);
            GUI.enabled = anterior;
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
