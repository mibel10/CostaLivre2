using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private enum FreteEtapa { Disponivel, Embarque, Dirigir, Icar, Girar, Baixar, Show, Revelar, Concluido }

        private static readonly Vector3 EntradaFrete = new(18f, .04f, 23f);
        private static readonly Vector3 EstacionarFrete = new(18f, .04f, 12f);
        private static readonly Vector3 ComandoGuindaste = new(22.2f, .08f, 12f);
        private static readonly Vector3 CaixaNoCais = new(23f, .54f, 13.2f);
        private static readonly Vector3 CaixaNoPalco = new(32.4f, .50f, 13.2f);
        private static readonly Vector3 MesaDoShow = new(32.1f, .07f, 10.2f);
        private static readonly Vector3[][] RotasDoFrete =
        {
            new[] { new Vector3(-30,0,76), new Vector3(18,0,76), new Vector3(18,0,29) },
            new[] { new Vector3(-30,0,29), new Vector3(18,0,29) }
        };

        private CostaVehicle kombiDoFrete;
        private Transform caixaDoFrete, ganchoDoFrete, caboDoFrete;
        private AudioSource radioDoFrete, palcoDoFrete;
        private CostaVozFrete vozFrete;
        private CostaVozFrete VozFrete => vozFrete ??= new CostaVozFrete(gameObject);

        private void AvisarFrete(CostaVozFrete.Recado recado)
        {
            ShowWorldNotice(recado.Texto);
            VozFrete.Tocar(recado);
        }

        private void AtualizarVozFrete()
        {
            if (vozFrete == null || !vozFrete.Ativa && !EmCenaDoCais) return;
            if (!worldReady || !soloFrete || TransicaoDaSala || inMenu && !pauseMenu ||
                cinematics?.Active == true || deathScreen.BlocksGameplay || FalhaDaCampanhaAtiva ||
                overlay is not (FieldOverlay.Frete or FieldOverlay.None))
            {
                vozFrete.Parar();
                return;
            }
            bool pausa = aplicativoSuspenso || pausedForFocus || !Application.isFocused || inMenu || photoActive;
            vozFrete.Pausar(pausa);
            if (pausa) return;
            if (!EmCenaDoCais && overlay != FieldOverlay.Frete && !transitions.Active &&
                (Time.unscaledTime >= interiorNoticeUntil || !vozFrete.RecadoVisivel(interiorNotice)))
            {
                vozFrete.Parar();
                return;
            }
            vozFrete.Atualizar(Time.unscaledDeltaTime, EmCenaDoCais ? revelacaoFrete : null);
        }

        private CostaWorldBeacon farolDoFrete;
        private FreteEtapa etapaFrete;
        private int rotaFrete, paradaFrete, amostraFrete;
        private float animacaoFrete, revelacaoFrete;
        private bool guiaContinuo, encurtarRevelacao;
        private Vector3 posicaoAnteriorFrete;
        private GUIStyle legendaDoCais, pularNoCais;
        private bool EmCenaDoCais => etapaFrete == FreteEtapa.Revelar && !inMenu &&
            !pausedForFocus && overlay == FieldOverlay.None && worldReady && soloFrete;
        private bool soloFrete => IsSinglePlayer;
        private bool FreteEmReplay => suspendedCampaign != null && replayRecord == CostaMareDeVirada.Primeiro;
        private int progressoFreteReplay;
        private int ProgressoFrete => FreteEmReplay ? progressoFreteReplay : jobs.Account.ultimoFrete;
        private FreteEtapa etapaAntesDoReplay;
        private double diaAntesDoReplay;
        private Vector3 caixaAntesDoReplay;
        private Quaternion orientacaoAntesDoReplay;
        private bool SalvarEtapaFrete(int etapa)
        {
            if (suspendedCampaign == null)
                return jobs.Ledger.SalvarUltimoFrete(jobs.Account, etapa);
            if (!FreteEmReplay)
                return false;
            progressoFreteReplay = etapa;
            return true;
        }

        private void PrepararFreteReplay()
        {
            etapaAntesDoReplay = etapaFrete;
            diaAntesDoReplay = soloDaySeconds;
            caixaAntesDoReplay = caixaDoFrete.position;
            orientacaoAntesDoReplay = caixaDoFrete.rotation;
            etapaFrete = FreteEtapa.Disponivel;
            proximoSaveFrete = 0f;
            progressoFreteReplay = paradaFrete = amostraFrete = 0;
            animacaoFrete = revelacaoFrete = 0f;
            AtualizarCenarioFrete();
        }

        private void EncerrarFreteReplay(bool restaurar)
        {
            vozFrete?.Parar();
            etapaFrete = etapaAntesDoReplay;
            soloDaySeconds = diaAntesDoReplay;
            progressoFreteReplay = paradaFrete = amostraFrete = 0;
            animacaoFrete = revelacaoFrete = 0f;
            if (!restaurar || !worldReady || caixaDoFrete == null)
                return;
            if (vehicleMotion.Active) vehicleMotion.Clear();
            if (car == kombiDoFrete && car != null)
            {
                car.StopForBoarding();
                car = null;
                ApplyVehiclePresentation();
            }
            caixaDoFrete.SetPositionAndRotation(caixaAntesDoReplay, orientacaoAntesDoReplay);
            if (palcoDoFrete != null) palcoDoFrete.Stop();
            AtualizarCenarioFrete();
        }
        private bool FreteAtivo => soloFrete && etapaFrete is > FreteEtapa.Disponivel and < FreteEtapa.Concluido;
        private bool OferecerFrete => soloFrete && !CampanhaPrincipalPausada && (suspendedCampaign == null || FreteEmReplay) && etapaFrete == FreteEtapa.Disponivel && ProgressoFrete == 0
            && !harborJob && !jobs.InProgress && secondPlayer == null;
        private float HoraDoFrete => 21.1f + Mathf.Min((float)(soloDaySeconds / 3600d), .8f);
        private bool MostrarReinicioFrete => FreteAtivo && etapaFrete != FreteEtapa.Revelar;

        private Vector3? DestinoFrete => !soloFrete ? null : etapaFrete switch
        {
            FreteEtapa.Disponivel when OferecerFrete => CostaComercio.Pontos[0],
            FreteEtapa.Embarque => kombiDoFrete.Root.position,
            FreteEtapa.Dirigir when car != kombiDoFrete => kombiDoFrete.Root.position,
            FreteEtapa.Dirigir => paradaFrete < RotasDoFrete[rotaFrete].Length ? RotasDoFrete[rotaFrete][paradaFrete] : EstacionarFrete,
            FreteEtapa.Icar or FreteEtapa.Girar or FreteEtapa.Baixar => ComandoGuindaste,
            FreteEtapa.Show => MesaDoShow,
            _ => null
        };

        private void MontarUltimoFrete()
        {
            kombiDoFrete = new CostaVehicle(harbor, transform, new Vector3(-30.2f, 0f, 39.8f), 180f,
                new Color(.67f,.33f,.18f), style: CostaVehicle.Style.Kombi);
            kombiDoFrete.Root.gameObject.SetActive(false);
            caixaDoFrete = harbor.Box("Caixa da mesa de som", CaixaNoCais, new(.95f,.55f,.68f),
                new(.25f,.27f,.28f), bake: false).transform;
            caixaDoFrete.gameObject.SetActive(false);
            ganchoDoFrete = harbor.Box("Gancho do frete", CaixaNoCais + Vector3.up * 1.2f, new(.18f,.32f,.18f),
                HarborBlockout.Amber, bake: false).transform;
            ganchoDoFrete.gameObject.SetActive(false);
            caboDoFrete = harbor.Box("Cabo do frete", CaixaNoCais, new(.035f, 1f, .035f),
                new Color(.24f,.28f,.30f), bake: false).transform;
            caboDoFrete.gameObject.SetActive(false);
            harbor.Box("Marca de estacionamento do frete", EstacionarFrete + Vector3.up * .008f, new(3.3f,.016f,5.6f),
                new Color(.60f,.39f,.15f));
            harbor.Box("Convés da barca-palco", new(33.9f,-.44f,12f), new(9.6f,1f,9.1f),
                new(.19f,.31f,.35f), true, "Concrete");
            harbor.Box("Mesa do show", MesaDoShow + new Vector3(.55f,.44f,.63f), new(1.18f,.78f,.50f),
                new(.20f,.22f,.25f), true);
            harbor.Sign("BARCA DA ORLA", new Vector3(36.9f,2.17f,13.6f), .49f, HarborBlockout.Mint, 90f);
            harbor.Sign("GUINDASTE / FRETE", ComandoGuindaste + new Vector3(0,1.55f,.9f), .21f, HarborBlockout.Amber);
            harbor.NeonTrim(new Vector3(37.1f,.16f,12), new(.055f,.08f,8f), HarborBlockout.Mint);

            AudioClip faixa = Resources.Load<AudioClip>("Harbor/Score/Shore");
            radioDoFrete = CriarSomFrete("Rádio da Kombi", kombiDoFrete.Root, faixa, 5f);
            CostaAudioMix.Roteiar(radioDoFrete, CostaAudioMix.Canal.Radio);
            palcoDoFrete = CriarSomFrete("Som da barca", transform, faixa, 32f);
            palcoDoFrete.transform.position = MesaDoShow + Vector3.up;
            if (ProgressoFrete == 2)
            {
                etapaFrete = FreteEtapa.Concluido;
                caixaDoFrete.position = CaixaNoPalco;
            }
        }

        private static AudioSource CriarSomFrete(string nome, Transform pai, AudioClip faixa, float alcance)
        {
            var som = new GameObject(nome).AddComponent<AudioSource>();
            som.transform.SetParent(pai, false);
            CostaAudioMix.Roteiar(som, CostaAudioMix.Canal.Musica);
            som.dopplerLevel = 0f;
            som.clip = faixa;
            som.playOnAwake = false;
            som.loop = true;
            som.spatialBlend = .8f;
            som.rolloffMode = AudioRolloffMode.Linear;
            som.minDistance = 2f;
            som.maxDistance = alcance;
            return som;
        }

        private bool UsarUltimoFrete()
        {
            if (!soloFrete || secondPlayer != null || (!grounded && car == null) || vehicleMotion.Active)
                return false;
            Vector3 pos = player.transform.position;
            if (OferecerFrete && car == null && CostaSede.Perto(pos, CostaComercio.Pontos[0]))
            {
                OpenOverlay(FieldOverlay.Frete);
                return true;
            }
            if ((etapaFrete is FreteEtapa.Embarque or FreteEtapa.Dirigir) && car == null &&
                CostaJobs.Near(pos, kombiDoFrete.Root.position, 3.3f))
                return !kombiDoFrete.Wrecked && BeginSoloBoarding(kombiDoFrete);
            if (car != null || animacaoFrete > 0f)
                return false;
            if ((etapaFrete is FreteEtapa.Icar or FreteEtapa.Girar or FreteEtapa.Baixar) &&
                CostaSede.Perto(pos, ComandoGuindaste))
            {
                animacaoFrete = 3f;
                effects.Play(CostaEffects.Cue.PanelOpen, .5f);
                return true;
            }
            if (etapaFrete != FreteEtapa.Show || !CostaSede.Perto(pos, MesaDoShow))
                return false;
            if (!SalvarEtapaFrete(2))
            {
                if (jobs.Ledger.GravacaoOcupada)
                    ShowWorldNotice(L("A save is in progress. Try again in a moment.", "Ainda estou salvando. Tente daqui a pouco."));
                else
                    AvisarFalhaFrete();
                return true;
            }
            VozFrete.PrepararCais();
            etapaFrete = FreteEtapa.Revelar;
            revelacaoFrete = 0f;
            encurtarRevelacao = false;
            touch.ResetInput();
            ClearFootInput();
            groundVelocity = Vector3.zero;
            walking = runningPose = aimingPose = false;
            playerBody.Animate(HarborCharacter.Motion.Idle, snap: true);
            haptics.Stop();
            SetCursor(false);
            if (palcoDoFrete.clip != null)
            {
                palcoDoFrete.timeSamples = Mathf.Clamp(amostraFrete, 0, Mathf.Max(0, palcoDoFrete.clip.samples - 1));
                palcoDoFrete.Play();
            }
            transitions.Begin(L("The Last Delivery of the Night", "O Último Frete da Noite"), 3f, .45f);
            return true;
        }

        private void DesenharUltimoFrete()
        {
            DrawServiceFrame(L("THE LAST DELIVERY OF THE NIGHT", "O ÚLTIMO FRETE DA NOITE"), 260);
            menu.GaragemTexto(new Rect(22, 53, 566, 27), CostaVozFrete.Convite.Texto);
            menu.GaragemTexto(new Rect(22, 83, 566, 28), L("Get the mixing desk to the crane on the pier.",
                "Leve a mesa de som até o guindaste do píer."), destaque: true);
            if (CostaUi.Button(new Rect(22, 118, 276, 42), L("Take the avenue", "Ir pela avenida"), serviceButton))
                IniciarUltimoFrete(0);
            if (CostaUi.Button(new Rect(307, 118, 276, 42), L("Take the market shortcut", "Ir pelo atalho do mercado"), serviceButton))
                IniciarUltimoFrete(1);
            GUI.Label(new Rect(22, 165, 267, 44), L("Long road · wider turns", "Volta longa · curvas abertas"));
            GUI.Label(new Rect(307, 165, 267, 44), L("Short route · tight corners", "Via curta · curvas fechadas"));
            EndServiceFrame();
        }

        private void IniciarUltimoFrete(int rota)
        {
            rotaFrete = rota;
            paradaFrete = 0;
            guiaContinuo = false;
            etapaFrete = FreteEtapa.Embarque;
            kombiDoFrete.Reset();
            kombiDoFrete.Root.gameObject.SetActive(true);
            amostraFrete = 0;
            cityMap.ClearWaypoint();
            CloseOverlay();
            AvisarFrete(rota == 0 ? CostaVozFrete.Avenida : CostaVozFrete.Mercado);
        }

        private bool RestaurarUltimoFrete(bool retomarSalvo = false)
        {
            if (!soloFrete || !(FreteAtivo || retomarSalvo && ProgressoFrete == 1))
                return false;
            if (ProgressoFrete == 2)
            {
                etapaFrete = FreteEtapa.Concluido;
                return true;
            }
            ResetRun();
            guiaContinuo = false;
            animacaoFrete = 0;
            if (ProgressoFrete == 1)
            {
                VozFrete.PrepararCais();
                etapaFrete = FreteEtapa.Icar;
                kombiDoFrete.Reset();
                kombiDoFrete.ApplyNetwork(EstacionarFrete, 180f, 0f, true);
                MoverFrentePorto(EntradaFrete, 180f);
                caixaDoFrete.position = CaixaNoCais;
            }
            else
            {
                etapaFrete = FreteEtapa.Embarque;
                paradaFrete = 0;
                amostraFrete = 0;
                kombiDoFrete.Reset();
                MoverFrentePorto(CostaComercio.Pontos[0] + Vector3.back * 2f, 180f);
            }
            cityMap.ClearWaypoint();
            AtualizarCenarioFrete();
            Physics.SyncTransforms();
            return true;
        }

        private void AvisarFalhaFrete() =>
            ShowWorldNotice(L("Could not save the delivery. Try again.", "Não foi possível salvar o frete. Tente de novo."));

        private void AtualizarCenarioFrete()
        {
            if (kombiDoFrete == null)
                return;
            bool veiculo = FreteAtivo && etapaFrete < FreteEtapa.Revelar;
            kombiDoFrete.Root.gameObject.SetActive(veiculo);
            bool transporte = veiculo && etapaFrete <= FreteEtapa.Dirigir;
            bool guindaste = soloFrete && etapaFrete is >= FreteEtapa.Icar and <= FreteEtapa.Baixar;
            caixaDoFrete.gameObject.SetActive(transporte || soloFrete && etapaFrete >= FreteEtapa.Icar);
            if (transporte)
                caixaDoFrete.SetPositionAndRotation(kombiDoFrete.Root.TransformPoint(new Vector3(0, 2.2f, -.65f)),
                    kombiDoFrete.Root.rotation);
            else if (guindaste)
            {
                caixaDoFrete.rotation = Quaternion.identity;
                ganchoDoFrete.position = caixaDoFrete.position + Vector3.up * .48f;
                Vector3 topo = new(ganchoDoFrete.position.x, 11.3f, 12f);
                Vector3 cabo = topo - ganchoDoFrete.position;
                caboDoFrete.SetPositionAndRotation(ganchoDoFrete.position + cabo * .5f,
                    Quaternion.FromToRotation(Vector3.up, cabo));
                caboDoFrete.localScale = new Vector3(.035f, cabo.magnitude, .035f);
            }
            ganchoDoFrete.gameObject.SetActive(guindaste);
            caboDoFrete.gameObject.SetActive(guindaste);
            harbor.PortaoDoPier.SetActive(!soloFrete || etapaFrete < FreteEtapa.Show);
            Vector3? destino = !inMenu && FreteAtivo ? DestinoFrete : null;
            if (destino.HasValue)
                farolDoFrete ??= new CostaWorldBeacon(transform);
            farolDoFrete?.Set(destino);
            farolDoFrete?.Update(Time.unscaledTime);

            bool radio = veiculo && car == kombiDoFrete && !inMenu && !pausedForFocus && etapaFrete <= FreteEtapa.Dirigir;
            if (radio && radioDoFrete.clip != null && !radioDoFrete.isPlaying)
            {
                radioDoFrete.timeSamples = Mathf.Clamp(amostraFrete, 0, Mathf.Max(0, radioDoFrete.clip.samples - 1));
                radioDoFrete.Play();
            }
            else if (!radio && radioDoFrete.isPlaying)
            {
                amostraFrete = radioDoFrete.timeSamples;
                radioDoFrete.Stop();
            }
            radioDoFrete.volume = CostaAudioMix.Nivel(CostaAudioMix.Canal.Radio) * .65f * ganhoDeFundo;
            palcoDoFrete.volume = soloFrete ? CostaAudioMix.GanhoLocalDaMusica * .7f : 0f;
        }

        // A barca aparece primeiro ao fundo e ocupa o centro no último plano.
        // O desenho usa somente a câmera da gameplay e não carrega assets.
        private void EnquadrarRevelacaoDoCais()
        {
            float tempo = revelacaoFrete;
            float subir = CostaPlanoDoCais.Avanco(tempo, .8f, 6.4f);
            float revelar = CostaPlanoDoCais.Avanco(tempo, 2.2f, 7.7f);
            if (menu.ReduzirMovimento) subir = revelar = .68f;
            Vector3 alvo = Vector3.Lerp(MesaDoShow + Vector3.up * 1.18f, new Vector3(50f, 1.8f, 52f), revelar);
            Vector3 vista = Vector3.Lerp(new Vector3(35f, 3.8f, 18f), new Vector3(46f, 14f, 36f), subir);
            vista.x += (rotaFrete == 0 ? 3.5f : -3.5f) * subir * (1f - subir) * 4f;
            Vector3 braco = vista - alvo;
            float distancia = braco.magnitude;
            Vector3 rumo = braco / Mathf.Max(.001f, distancia);
            float alcance = CameraClearance(alvo, rumo, distancia, null, RaioDaCamera);
            followCamera.transform.SetPositionAndRotation(alvo + rumo * alcance, Quaternion.LookRotation(-rumo));
            followCamera.fieldOfView = Mathf.Lerp(51f, 42f, revelar);
        }

        private void DesenharRevelacaoDoCais()
        {
            Rect safe = SafeAreaFitter.AreaDaTela;
            if (safe.width < 1f || safe.height < 1f) return;
            float topo = Screen.height - safe.yMax;
            float escala = Mathf.Clamp(safe.height / 700f, .8f, 2f);
            legendaDoCais ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter,
                wordWrap = true, fontStyle = FontStyle.Bold };
            legendaDoCais.fontSize = Mathf.RoundToInt((CostaUi.DicasDeControle ? 22f : 19f) * escala);
            pularNoCais ??= new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
            pularNoCais.fontSize = Mathf.RoundToInt(16f * escala);
            string legenda = CostaVozFrete.NoCais(revelacaoFrete).Texto;
            float largura = Mathf.Min(safe.width * .94f, 740f * escala);
            Rect ret = new(safe.center.x - largura * .5f, topo + safe.height - 96f * escala, largura, 72f * escala);
            Color antes = GUI.color;
            GUI.color = new Color(.018f, .04f, .046f, .9f);
            GUI.DrawTexture(ret, Texture2D.whiteTexture);
            GUI.color = antes;
            GUI.Label(ret, legenda, legendaDoCais);
            float botao = Mathf.Min(158f * escala, safe.width * .42f);
            if (CostaPlanoDoCais.PodePular(revelacaoFrete) && CostaUi.Button(new Rect(safe.xMax - botao - 12f,
                topo + 12f, botao, Mathf.Max(44f, escala * 42f)), L("Skip scene", "Pular cena"), pularNoCais))
                encurtarRevelacao = true;
            transitions.Draw();
            CostaUi.DrawPointer();
        }

        // O último checkpoint guarda a chegada; os três comandos do guindaste são refeitos ao reiniciar.
        private bool AtualizarUltimoFrete()
        {
            if (!FreteAtivo)
                return false;
            if (etapaFrete == FreteEtapa.Revelar)
            {
                if (!Application.isFocused || pausedForFocus) return true;
                revelacaoFrete += Time.unscaledDeltaTime;
                CostaUi.Update(false, confirmTouchOnRelease: true, scope: 714);
                SetCursor(false);
                bool pular = encurtarRevelacao || interact.WasPressedThisFrame() || openMenu.WasPressedThisFrame() ||
                    CostaUi.MenuPad?.buttonSouth.wasPressedThisFrame == true ||
                    CostaUi.MenuPad?.buttonEast.wasPressedThisFrame == true;
                if (!CostaPlanoDoCais.Encerrar(revelacaoFrete, pular))
                {
                    EnquadrarRevelacaoDoCais();
                    return true;
                }
                vozFrete?.Parar();
                soloDaySeconds = HarborDaylight.CycleSecondsFromHour(HoraDoFrete) -
                    HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour);
                etapaFrete = FreteEtapa.Concluido;
                touch.ResetInput();
                SetCursor(true);
                PositionCamera(false, true);
                transitions.Begin(L("Pier open", "Píer aberto"), 1.65f, .38f,
                    L("Find Lia by the sound desk.", "Encontre Lia perto da mesa de som."));
                // Não reutilizar o comando de pular na conversa seguinte.
                return true;
            }
            if (etapaFrete == FreteEtapa.Embarque && car == kombiDoFrete && !vehicleMotion.Active)
                etapaFrete = FreteEtapa.Dirigir;
            if (etapaFrete != FreteEtapa.Dirigir || car != kombiDoFrete) guiaContinuo = false;
            if (etapaFrete == FreteEtapa.Dirigir && car == kombiDoFrete)
            {
                Vector3 pos = car.Root.position;
                Vector3 antes = guiaContinuo ? posicaoAnteriorFrete : pos;
                posicaoAnteriorFrete = pos;
                guiaContinuo = true;
                Vector3[] rota = RotasDoFrete[rotaFrete];
                if (paradaFrete < rota.Length && CostaPlanoDoCais.Cruzou(antes.x, antes.z, pos.x, pos.z,
                    rota[paradaFrete].x, rota[paradaFrete].z))
                {
                    paradaFrete++;
                    if (paradaFrete == rota.Length)
                        AvisarFrete(CostaVozFrete.Portao);
                    else if (paradaFrete == 1)
                        AvisarFrete(CostaVozFrete.Barca);
                }
                if (paradaFrete == rota.Length && car.Speed < .85f && CostaJobs.Near(pos, EstacionarFrete, 3.6f))
                {
                    if (Time.unscaledTime < proximoSaveFrete)
                        return false;
                    if (jobs.Ledger.GravacaoOcupada)
                    {
                        proximoSaveFrete = Time.unscaledTime + .25f;
                        return false;
                    }
                    proximoSaveFrete = Time.unscaledTime + 3f;
                    if (!SalvarEtapaFrete(1))
                    {
                        AvisarFalhaFrete();
                        return false;
                    }
                    etapaFrete = FreteEtapa.Icar;
                    caixaDoFrete.position = CaixaNoCais;
                    ShowWorldNotice(FreteEmReplay
                        ? L("Replay · get out and use the crane.", "Replay · desça e opere o guindaste.") :
                        L("Dock checkpoint saved. Get out and use the crane.",
                        "Checkpoint do cais salvo. Desça e opere o guindaste."));
                }
            }
            if (animacaoFrete > 0)
            {
                animacaoFrete = Mathf.Max(0f, animacaoFrete - Time.deltaTime);
                float t = Mathf.SmoothStep(0f, 1f, 1f - animacaoFrete / 3f);
                float altura = 4.25f;
                Vector3 suspensa = new(CaixaNoCais.x, altura, CaixaNoCais.z);
                Vector3 sobrePalco = new(CaixaNoPalco.x, altura, CaixaNoPalco.z);
                (Vector3 de, Vector3 para) = etapaFrete switch
                {
                    FreteEtapa.Icar => (CaixaNoCais, suspensa),
                    FreteEtapa.Girar => (suspensa, sobrePalco),
                    _ => (sobrePalco, CaixaNoPalco)
                };
                caixaDoFrete.position = Vector3.Lerp(de, para, t);
                if (animacaoFrete == 0)
                {
                    effects.PlayAt(CostaEffects.Cue.MetalHit, ganchoDoFrete.position, .24f);
                    etapaFrete++;
                }
            }
            return false;
        }

        private float proximoSaveFrete;

        private string StatusUltimoFrete() => etapaFrete switch
        {
            FreteEtapa.Disponivel when OferecerFrete => L("Last Delivery · Visit the snack bar", "Último Frete · Vá à lanchonete"),
            FreteEtapa.Embarque => L("Get into the van", "Entre na Kombi"),
            FreteEtapa.Dirigir when car != kombiDoFrete => L("Return to the van", "Volte à Kombi"),
            FreteEtapa.Dirigir when paradaFrete < RotasDoFrete[rotaFrete].Length => rotaFrete == 0
                ? L("Follow the avenue to the dock", "Siga pela avenida até o cais")
                : L("Follow the market shortcut to the dock", "Siga pelo atalho do mercado até o cais"),
            FreteEtapa.Dirigir => L("Park in the dock bay", "Estacione na faixa do cais"),
            FreteEtapa.Icar => L("Get out and lift the sound desk", "Desça e ice a mesa de som"),
            FreteEtapa.Girar => L("Swing the crane toward the barge", "Gire o guindaste para a barca"),
            FreteEtapa.Baixar => L("Lower the load onto the stage", "Baixe a carga sobre o palco"),
            FreteEtapa.Show => L("Cross the pier and turn on the stage sound", "Atravesse o píer e ligue o som do palco"),
            _ => ""
        };

        private string PromptUltimoFrete(string usar)
        {
            if (car != null || animacaoFrete > 0f || DestinoFrete is not Vector3 alvo)
                return "";
            bool embarque = etapaFrete is FreteEtapa.Embarque or FreteEtapa.Dirigir;
            if (embarque ? kombiDoFrete.Wrecked || !CostaJobs.Near(player.transform.position, alvo, 3.3f)
                : !CostaSede.Perto(player.transform.position, alvo))
                return "";
            return usar + " · " + StatusUltimoFrete();
        }
    }
}
