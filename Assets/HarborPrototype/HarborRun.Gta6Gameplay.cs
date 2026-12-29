using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    // Integração em gameplay dos sistemas GTA VI (Etapa A):
    // - Postura tática (segurar Agachar = Prone + troca de ombro)
    // - Bypass em carros estacionados de terceiros (0,8s popular / 1,6s luxo)
    // - Parceiro IA físico (HarborCharacter, toque rápido K, nocaute 25s, sai em coop 2+)
    // - Bolsa Tática 3D estética migrando entre jogador, parceiro e porta-malas
    // - Interação social rápida com NPCs (E / G)
    // - Ação veicular extrema (360° janela + salto contextual entre veículos)
    // - Memória policial de veículo/roupa e polícia tática (megafone/rendição/open carry)
    // Sem OrlaGram e sem smartphone.
    public sealed partial class HarborRun
    {
        private CostaPosturaTatica posturaTatica;
        private CostaBypassVeicular bypassVeicular;
        private CostaBolsaTatica bolsaTatica;
        private CostaAcaoVeicularExtrema acaoVeicularExtrema;
        private CostaIdentidadeProcurada identidadeProcurada;
        private CostaPoliciaTatica policiaTatica;

        private readonly System.Collections.Generic.HashSet<CostaVehicle> carrosDestravadosSessao = new();
        private CostaVehicle carroEmBypass;
        private float tempoSegurandoAgachar;
        private float tempoSegurandoK;
        private bool kAbriuRoda;
        private HarborCharacter parceiroIaCorpo;
        private float parceiroNocauteAte;
        private int parceiroVida = 100;
        private float parceiroTiroEm;
        private GameObject bolsaProp3D;
        private CostaNpcReactions npcSocialAlvo;
        private bool podeSaltarVeiculo;
        private float proximoScanSocial;
        private bool pertoPortaMalasBolsa;
        private bool pertoParceiroBolsa;
        private float proximoAssaltoComboioEm;
        private GUIStyle estiloHudGta6;

        internal CostaPosturaTatica PosturaTatica => posturaTatica;
        internal CostaBolsaTatica BolsaTatica => bolsaTatica;
        internal StatusIdentidadePolicial StatusDisfarceAtual { get; private set; }
        internal float FatorDeteccaoPolicial { get; private set; } = 1f;

        private void AplicarCamposGta6NaPose(CostaSession.Avatar pose)
        {
            if (pose == null) return;
            pose.posturaTatica = car == null ? (int)posturaTatica.Estado : 0;
            pose.inclinadoJanela = car != null && acaoVeicularExtrema.InclinadoJanela;
            pose.anguloTiro360 = acaoVeicularExtrema.AnguloTiro360;
            pose.bolsaPreenchimento = bolsaTatica.Visivel ? bolsaTatica.Preenchimento : 0f;
            pose.statusDisfarce = (int)StatusDisfarceAtual;
        }

        internal void RegistrarSaqueBolsaTatica(float fracao)
        {
            bolsaTatica.RegistrarSaque(fracao);
            SincronizarPropBolsa3D();
        }

        private void AtualizarGameplayGta6(float dt)
        {
            if (!worldReady || inMenu || overlay != FieldOverlay.None || pausedForFocus || deathScreen.BlocksGameplay || chatOpen)
                return;

            var kb = Keyboard.current;
            Gamepad padP1 = P1VinculadoLocal
                ? (VinculoLocalUsaTeclado ? null : ControleVinculadoLocal)
                : promptGamepad ?? Gamepad.current;
            bool dpadLivre = padP1 != null && !rodaRadial.Aberta && !duoSystem.WheelOpen;

            // 1. Postura Tática: segurar Agachar (>= 0,45s) entra em Prone; correr/pular levanta.
            bool correndoOuNoAr = car != null || !grounded || runningPose || rollClock > 0f;
            if (correndoOuNoAr)
            {
                tempoSegurandoAgachar = 0f;
                posturaTatica.Definir(EstadoPosturaTatica.EmPe, emCorridaOuQueda: true);
            }
            else if (crouching)
            {
                tempoSegurandoAgachar += dt;
                if (tempoSegurandoAgachar >= 0.45f)
                    posturaTatica.Definir(EstadoPosturaTatica.DeitadoProne);
                else if (posturaTatica.Estado != EstadoPosturaTatica.DeitadoProne)
                    posturaTatica.Definir(EstadoPosturaTatica.Agachado);
            }
            else
            {
                tempoSegurandoAgachar = 0f;
                posturaTatica.Definir(EstadoPosturaTatica.EmPe);
            }
            posturaTatica.Atualizar(dt);

            // 2. Parceiro IA: desativa automaticamente em coop com 2+ jogadores humanos.
            int humanos = (session?.Online == true ? Mathf.Max(1, session.HumanCount) : 1) + (secondPlayer != null ? 1 : 0);
            if (!duoSystem.ParceiroIa.SincronizarSessao(humanos))
                OcultarParceiroIa();
            else
                AtualizarParceiroIaFisico(dt);

            // 3. Toque rápido em K (chama/alterna ordem); segurar K (>= 0,28s) abre roda de troca.
            if (kb != null && car == null && humanos == 1 && !session.Online)
            {
                if (kb.kKey.isPressed)
                {
                    tempoSegurandoK += dt;
                    if (!kAbriuRoda && tempoSegurandoK >= 0.28f && jobs?.Account?.duo is { } duo && grounded && prisao?.Ativa != true)
                    {
                        kAbriuRoda = true;
                        duoSystem.OpenWheel(duo.activeIndex);
                    }
                }
                else if (kb.kKey.wasReleasedThisFrame)
                {
                    if (!kAbriuRoda)
                        AlternarOuChamarParceiroIa();
                    tempoSegurandoK = 0f;
                    kAbriuRoda = false;
                }
            }

            // 4. Bypass em carros estacionados de terceiros (0,8s popular / 1,6s luxo).
            if (session?.Online == true)
            {
                if (bypassVeicular.Ativo || carroEmBypass != null)
                    ResetBypassVeicular();
            }
            else if (bypassVeicular.Ativo)
            {
                if (carroEmBypass == null || car != null || carroEmBypass.Wrecked || carroEmBypass.FuelBurning ||
                    !carroEmBypass.Root.gameObject.activeSelf ||
                    (player.transform.position - carroEmBypass.Root.position).sqrMagnitude > 4.2f * 4.2f)
                {
                    bypassVeicular.Cancelar();
                    carroEmBypass = null;
                }
                else
                {
                    bool segurando = kb?.fKey.isPressed == true || kb?.eKey.isPressed == true ||
                        (interact != null && interact.IsPressed());
                    bool quebrar = kb?.qKey.wasPressedThisFrame == true || Mouse.current?.leftButton.wasPressedThisFrame == true;
                    var res = bypassVeicular.Avancar(dt, segurando, quebrar, out bool alarme);
                    if (alarme)
                    {
                        var alvo = carroEmBypass;
                        carroEmBypass = null;
                        carrosDestravadosSessao.Add(alvo);
                        alvo.QuebrarJanelaDoCondutor(effects);
                        RegistrarCacoVidroMundo(alvo.Root.position - alvo.Root.right * 1.1f);
                        effects?.Play(Cue.Glass, 0.5f);
                        witnessPhone.OnCrimeCommitted(player.transform.position);
                        StartPursuit(0.25f, combat: false);
                        BeginSoloBoarding(alvo);
                    }
                    else if (res == CostaBypassVeicular.Resultado.AbertoSilencioso)
                    {
                        var alvo = carroEmBypass;
                        carroEmBypass = null;
                        carrosDestravadosSessao.Add(alvo);
                        effects?.Play(Cue.DoorOpen, 0.35f);
                        BeginSoloBoarding(alvo);
                    }
                }
            }

            // 5. Interação social rápida com NPCs próximos (E / G).
            if (car == null && Time.unscaledTime >= proximoScanSocial)
            {
                proximoScanSocial = Time.unscaledTime + 0.18f;
                npcSocialAlvo = BuscarNpcSocialProximo();
            }
            if (car == null && npcSocialAlvo != null)
            {
                if (kb?.eKey.wasPressedThisFrame == true || (dpadLivre && padP1.dpad.right.wasPressedThisFrame))
                    ExecutarInteracaoSocial(IntencaoSocialNpc.Cumprimentar);
                else if (kb?.gKey.wasPressedThisFrame == true || (dpadLivre && padP1.dpad.left.wasPressedThisFrame))
                    ExecutarInteracaoSocial(IntencaoSocialNpc.Provocar);
            }

            // 5b. Transferência interativa da Bolsa Tática 3D (porta-malas ou parceiro IA, tecla B / D-Pad ↓).
            pertoPortaMalasBolsa = false;
            pertoParceiroBolsa = false;
            if (car == null && bolsaTatica.Visivel)
            {
                var carroPerto = NearbyVehicle();
                pertoPortaMalasBolsa = carroPerto != null && CostaTrunkSystem.IsAtTrunk(player.transform.position, carroPerto);
                pertoParceiroBolsa = !pertoPortaMalasBolsa && duoSystem.ParceiroIa.Ativo &&
                    parceiroIaCorpo?.Root != null && parceiroIaCorpo.Root.gameObject.activeInHierarchy &&
                    (player.transform.position - parceiroIaCorpo.Root.position).sqrMagnitude <= 3.2f * 3.2f;
                if (kb?.bKey.wasPressedThisFrame == true || (dpadLivre && padP1.dpad.down.wasPressedThisFrame))
                {
                    if (pertoPortaMalasBolsa && CostaTrunkSystem.AlternarBolsaNoPortaMalas(ref bolsaTatica))
                    {
                        SincronizarPropBolsa3D();
                        effects?.Play(Cue.Equip, 0.32f);
                        ShowWorldNotice(bolsaTatica.Portador == PortadorBolsa.PortaMalas
                            ? L("Tactical bag stowed in trunk", "Bolsa guardada no porta-malas")
                            : L("Tactical bag taken from trunk", "Bolsa retirada do porta-malas"));
                    }
                    else if (pertoParceiroBolsa)
                    {
                        bool mudou = bolsaTatica.Portador == PortadorBolsa.Parceiro
                            ? bolsaTatica.RecuperarDoParceiro()
                            : bolsaTatica.PassarAoParceiro();
                        if (mudou)
                        {
                            SincronizarPropBolsa3D();
                            effects?.Play(Cue.Equip, 0.32f);
                            ShowWorldNotice(bolsaTatica.Portador == PortadorBolsa.Parceiro
                                ? L("Tactical bag handed to partner", "Bolsa passada ao parceiro")
                                : L("Tactical bag retrieved from partner", "Bolsa recuperada do parceiro"));
                        }
                    }
                }
            }

            // 6. Ação veicular extrema: inclinação 360° e salto contextual entre veículos.
            if (car != null)
            {
                bool inclinar = aimingPose && arsenal.HasFirearm;
                acaoVeicularExtrema.AtualizarInclinacao(inclinar, yaw);
                podeSaltarVeiculo = !session.Online && Time.time >= proximoAssaltoComboioEm &&
                    armoredTruck is { EmMovimentoAssaltavel: true } &&
                    CostaAcaoVeicularExtrema.PodeSaltarEntreVeiculos(
                        Vector3.Distance(car.Root.position, armoredTruck.Position), 2f, true, true);
                if (podeSaltarVeiculo && (kb?.rKey.wasPressedThisFrame == true || (dpadLivre && padP1.dpad.up.wasPressedThisFrame)))
                {
                    proximoAssaltoComboioEm = Time.time + 25f;
                    RegistrarSaqueBolsaTatica(0.35f);
                    ShowWorldNotice(L("Boarded convoy!", "A bordo do comboio!"));
                }
            }
            else
            {
                acaoVeicularExtrema.AtualizarInclinacao(false, 0f);
                podeSaltarVeiculo = false;
            }

            // 7. Memória policial & polícia tática (exclusivo solo; online usa autoridade da sessão).
            if (!session.Online)
            {
                AtualizarPoliciaEDisfarce(dt, kb, dpadLivre ? padP1 : null);
            }

            SincronizarPropBolsa3D();
        }

        private void AlternarOuChamarParceiroIa()
        {
            if (duoSystem.ParceiroIa.Ativo)
            {
                var ordem = duoSystem.AlternarOrdemParceiro(player.transform.position);
                ShowWorldNotice(L($"Partner: {ordem}", $"Parceiro: {duoSystem.ParceiroIa.FalaContextual(true)}"));
                return;
            }
            if (duoSystem.ChamarParceiro(1, player.transform.position))
            {
                GarantirParceiroIaCorpo();
                ShowWorldNotice(L("Partner joined you!", "Parceiro chegou para cobertura!"));
            }
        }

        private void GarantirParceiroIaCorpo()
        {
            if (parceiroIaCorpo != null || harbor == null || player == null) return;
            Vector3 spawn = player.transform.position - player.transform.forward * 2.2f;
            parceiroIaCorpo = harbor.Person("Parceiro IA", transform, spawn, new Color(0.24f, 0.78f, 0.88f), usarProtagonista: false);
            parceiroVida = 100;
            parceiroNocauteAte = 0f;
        }

        private void OcultarParceiroIa()
        {
            if (parceiroIaCorpo?.Root != null && parceiroIaCorpo.Root.gameObject.activeSelf)
                parceiroIaCorpo.Root.gameObject.SetActive(false);
        }

        private void AtualizarParceiroIaFisico(float dt)
        {
            GarantirParceiroIaCorpo();
            if (parceiroIaCorpo?.Root == null) return;

            bool nocauteado = Time.time < parceiroNocauteAte;
            if (nocauteado) return;
            if (parceiroVida <= 0)
            {
                parceiroVida = 100;
                ShowWorldNotice(L("Partner recovered!", "Parceiro recuperado!"));
            }

            bool dirigindo = car != null;
            duoSystem.ParceiroIa.AtualizarVeiculo(dirigindo, wantedLevel > 0, false);

            if (dirigindo)
            {
                parceiroIaCorpo.Root.gameObject.SetActive(false);
                if (duoSystem.ParceiroIa.EmDriveBy && Time.time >= parceiroTiroEm)
                {
                    parceiroTiroEm = Time.time + 1.15f;
                    effects?.PlayAt(Cue.Alert, car.Root.position + Vector3.up * 1.2f, 0.25f);
                }
                return;
            }

            if (!parceiroIaCorpo.Root.gameObject.activeSelf)
                parceiroIaCorpo.Root.gameObject.SetActive(true);

            Vector3 alvo = duoSystem.ParceiroIa.Ordem == OrdemParceiroIa.CobrirPosicao
                ? new Vector3(duoSystem.ParceiroIa.AncoraX, player.transform.position.y, duoSystem.ParceiroIa.AncoraZ)
                : player.transform.position - player.transform.forward * 2.1f + player.transform.right * 1.1f;

            Vector3 diff = alvo - parceiroIaCorpo.Root.position;
            diff.y = 0f;
            float dist = diff.magnitude;
            if (dist > 28f)
                parceiroIaCorpo.Root.position = alvo;
            else if (dist > 0.45f)
            {
                Vector3 dir = diff / dist;
                parceiroIaCorpo.Root.position += dir * (Mathf.Min(dist, 5.2f * dt));
                parceiroIaCorpo.Root.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }
        }

        private void SincronizarPropBolsa3D()
        {
            if (!bolsaTatica.Visivel || bolsaTatica.Portador == PortadorBolsa.PortaMalas)
            {
                if (bolsaProp3D != null && bolsaProp3D.activeSelf) bolsaProp3D.SetActive(false);
                return;
            }
            Transform dono = bolsaTatica.Portador == PortadorBolsa.Parceiro && parceiroIaCorpo?.Root != null
                ? parceiroIaCorpo.Root
                : player?.transform;
            if (dono == null) return;
            if (bolsaProp3D == null)
            {
                bolsaProp3D = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bolsaProp3D.name = "Bolsa Tática 3D";
                var col = bolsaProp3D.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            if (bolsaProp3D.transform.parent != dono)
                bolsaProp3D.transform.SetParent(dono, false);
            float escala = Mathf.Lerp(0.75f, 1.15f, bolsaTatica.Preenchimento);
            bolsaProp3D.transform.localPosition = new Vector3(0f, 1.12f, -0.22f);
            bolsaProp3D.transform.localScale = new Vector3(0.38f * escala, 0.28f * escala, 0.22f * escala);
            bool mostrarBolsa = car == null || bolsaTatica.Portador == PortadorBolsa.Parceiro;
            if (bolsaProp3D.activeSelf != mostrarBolsa) bolsaProp3D.SetActive(mostrarBolsa);
        }

        private CostaNpcReactions BuscarNpcSocialProximo()
        {
            var list = CostaNpcReactions.Active;
            CostaNpcReactions melhor = null;
            float melhorDist2 = 4.5f * 4.5f;
            Vector3 origem = player.transform.position;
            Vector3 frente = player.transform.forward;
            for (int i = 0; i < list.Count; i++)
            {
                var npc = list[i];
                if (npc == null || !npc.Alive) continue;
                Vector3 d = npc.transform.position - origem;
                d.y = 0f;
                float d2 = d.sqrMagnitude;
                if (d2 > melhorDist2 || d2 < 0.25f) continue;
                if (Vector3.Dot(frente, d.normalized) < 0.35f) continue;
                melhorDist2 = d2;
                melhor = npc;
            }
            return melhor;
        }

        private void ExecutarInteracaoSocial(IntencaoSocialNpc intencao)
        {
            bool eraTestemunha = witnessPhone.Active;
            if (eraTestemunha && intencao == IntencaoSocialNpc.Cumprimentar)
                intencao = IntencaoSocialNpc.Acalmar;
            var reacao = CostaInteracaoSocialNpc.Resolver(intencao, npcSocialAlvo.GetInstanceID(), eraTestemunha,
                jobs?.Account?.bodyStats?.respect ?? 10);
            if (reacao == ReacaoSocialNpc.TestemunhaAcalmada)
            {
                if (witnessPhone.TentarAcalmar(true, out string calmNotice))
                    ShowWorldNotice(calmNotice);
                return;
            }
            string msg = reacao switch
            {
                ReacaoSocialNpc.DicaCidade => L("Local tip shared! Check the boardwalk tonight.", "Dica local recebida! Confira a orla hoje à noite."),
                ReacaoSocialNpc.Briga => L("They got hostile!", "O pedestre ficou agressivo!"),
                ReacaoSocialNpc.Fuga => L("They fled in panic.", "O pedestre fugiu assustado."),
                _ => L("Friendly chat.", "Conversa tranquila.")
            };
            ShowWorldNotice(msg);
        }

        private void AtualizarPoliciaEDisfarce(float dt, Keyboard kb, Gamepad padP1 = null)
        {
            int roupa = (int)((jobs?.Account?.fashionEquipped ?? 0L) & 0x7fffffffL);
            bool mascara = false;
            int modelo = car != null ? car.EstiloId : 0;
            int cor = car != null ? car.AssinaturaCor : 0;
            int placa = car != null ? car.GetHashCode() : 0;

            if (wantedLevel > 0 && !identidadeProcurada.Ativa)
                identidadeProcurada.RegistrarCrime(modelo, cor, placa, roupa, mascara);
            else if (wantedLevel == 0 && identidadeProcurada.Ativa)
                identidadeProcurada.Limpar();

            StatusDisfarceAtual = identidadeProcurada.Avaliar(car != null, modelo, cor, placa, roupa, mascara, out float fator);
            FatorDeteccaoPolicial = fator;

            policiaTatica.Atualizar(dt, wantedLevel, pursuit, false, false);
            bool pedirRendicao = kb?.rKey.wasPressedThisFrame == true ||
                (padP1 != null && !pertoPortaMalasBolsa && !pertoParceiroBolsa && padP1.dpad.down.wasPressedThisFrame);
            if (policiaTatica.MegafoneAtivo && pedirRendicao && jobs?.Account != null)
            {
                if (policiaTatica.TentarRender(wantedLevel, jobs.Account.cash, out int fianca, out _))
                {
                    jobs.Ledger.ApplyPhoneService(jobs.Account, fianca);
                    policeSystem?.ReduzirEstrelasPorFuga(ref wantedLevel, wantedLevel);
                    pursuit = false;
                    effects?.Play(Cue.Cuffs, 0.4f);
                    ShowWorldNotice(L($"Surrendered · Paid ${fianca} bail", $"Rendeu-se · Fiança ${fianca}"));
                }
            }

            bool armaPesada = car == null && arsenal.Slot is >= 1 and <= 4;
            if (wantedLevel == 0 && policiaTatica.AvaliarOpenCarry(dt, armaPesada, aimingPose, npcSocialAlvo != null, false))
                StartPursuit(0.2f, combat: false);
        }

        private void DesenharCartaoGta6(Rect r, string texto, Color acento)
        {
            estiloHudGta6 ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                wordWrap = false
            };
            Color fundo = CostaTvSettings.ContrasteNaTv
                ? Color.black
                : new Color(0.03f, 0.07f, 0.11f, 0.90f);
            GUI.color = fundo;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = acento;
            GUI.DrawTexture(new Rect(r.x, r.y + 3f, 3f, r.height - 6f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            estiloHudGta6.normal.textColor = CostaTvSettings.ContrasteNaTv ? Color.white : new Color(0.96f, 0.98f, 1f);
            GUI.Label(new Rect(r.x + 8f, r.y, r.width - 12f, r.height), texto, estiloHudGta6);
        }

        private void DesenharHudGta6()
        {
            if (inMenu || overlay != FieldOverlay.None || Event.current.type != EventType.Repaint)
                return;

            Color corAnterior = GUI.color;
            Rect tela = SafeAreaFitter.AreaDaTela;
            float cx = tela.center.x;
            float topY = Screen.height - tela.yMax;
            float bottomY = topY + tela.height;
            bool padAtivo = CostaUi.DicasDeControle;
            Color espuma = new(0.38f, 0.94f, 0.80f, 1f);
            Color ambar = new(0.98f, 0.72f, 0.22f, 1f);

            if (bypassVeicular.Ativo)
            {
                float bw = Mathf.Min(232f, tela.width * 0.65f);
                float bh = 20f;
                float bx = cx - bw * 0.5f;
                float by = topY + tela.height * 0.62f;
                DesenharCartaoGta6(new Rect(bx, by - 26f, bw, 22f),
                    bypassVeicular.EhLuxo ? L("Bypassing luxury lock…", "Destravando carro de luxo…") : L("Unlocking…", "Destravando…"),
                    ambar);
                GUI.color = new Color(0f, 0f, 0f, 0.75f);
                GUI.DrawTexture(new Rect(bx, by, bw, bh), Texture2D.whiteTexture);
                GUI.color = ambar;
                GUI.DrawTexture(new Rect(bx + 2f, by + 2f, (bw - 4f) * bypassVeicular.Razao, bh - 4f), Texture2D.whiteTexture);
            }

            float promptY = bottomY - (CostaTouch.Available ? 236f : 138f);
            if (car == null && npcSocialAlvo != null)
            {
                string prompt = witnessPhone.Active
                    ? (padAtivo ? L("[→] Calm Witness  ·  [←] Intimidate", "[→] Acalmar testemunha  ·  [←] Intimidar")
                                : L("[E] Calm Witness  ·  [G] Intimidate", "[E] Acalmar testemunha  ·  [G] Intimidar"))
                    : (padAtivo ? L("[→] Greet  ·  [←] Antagonize", "[→] Cumprimentar  ·  [←] Provocar")
                                : L("[E] Greet  ·  [G] Antagonize", "[E] Cumprimentar  ·  [G] Provocar"));
                float pw = Mathf.Min(356f, tela.width - 32f);
                DesenharCartaoGta6(new Rect(cx - pw * 0.5f, promptY, pw, 28f), prompt, espuma);
            }
            else if (podeSaltarVeiculo)
            {
                string txt = padAtivo ? L("[↑] Jump to convoy", "[↑] Saltar para o comboio")
                                      : L("[R] Jump to convoy", "[R] Saltar para o comboio");
                float pw = Mathf.Min(260f, tela.width - 32f);
                DesenharCartaoGta6(new Rect(cx - pw * 0.5f, promptY, pw, 28f), txt, ambar);
            }
            else if (policiaTatica.MegafoneAtivo)
            {
                string txt = padAtivo ? L("[↓] Surrender (bail, keep weapons)", "[↓] Render-se (fiança, mantém armas)")
                                      : L("[R] Surrender (bail, keep weapons)", "[R] Render-se (fiança, mantém armas)");
                float pw = Mathf.Min(340f, tela.width - 32f);
                DesenharCartaoGta6(new Rect(cx - pw * 0.5f, promptY, pw, 28f), txt, ambar);
            }
            else if (car == null && pertoPortaMalasBolsa)
            {
                string txt = bolsaTatica.Portador == PortadorBolsa.PortaMalas
                    ? (padAtivo ? L("[↓] Take bag from trunk", "[↓] Retirar bolsa do porta-malas")
                                : L("[B] Take bag from trunk", "[B] Retirar bolsa do porta-malas"))
                    : (padAtivo ? L("[↓] Stow bag in trunk", "[↓] Guardar bolsa no porta-malas")
                                : L("[B] Stow bag in trunk", "[B] Guardar bolsa no porta-malas"));
                float pw = Mathf.Min(312f, tela.width - 32f);
                DesenharCartaoGta6(new Rect(cx - pw * 0.5f, promptY, pw, 28f), txt, espuma);
            }
            else if (car == null && pertoParceiroBolsa)
            {
                string txt = bolsaTatica.Portador == PortadorBolsa.Parceiro
                    ? (padAtivo ? L("[↓] Take bag from partner", "[↓] Pegar bolsa com parceiro")
                                : L("[B] Take bag from partner", "[B] Pegar bolsa com parceiro"))
                    : (padAtivo ? L("[↓] Pass bag to partner", "[↓] Passar bolsa ao parceiro")
                                : L("[B] Pass bag to partner", "[B] Passar bolsa ao parceiro"));
                float pw = Mathf.Min(300f, tela.width - 32f);
                DesenharCartaoGta6(new Rect(cx - pw * 0.5f, promptY, pw, 28f), txt, espuma);
            }

            if (StatusDisfarceAtual == StatusIdentidadePolicial.Disfarcado)
            {
                float dw = Mathf.Min(214f, tela.width - 32f);
                DesenharCartaoGta6(new Rect(cx - dw * 0.5f, bottomY - (CostaTouch.Available ? 204f : 96f), dw, 24f),
                    L("Disguised (-60% sight)", "Disfarçado (-60% visão)"), espuma);
            }

            GUI.color = corAnterior;
        }

        internal bool PrecisaBypassVeicular(CostaVehicle v, out int indice, out bool ehLuxo)
        {
            indice = -1;
            ehLuxo = false;
            if (v == null || v.IsBike || v.Wrecked || v.FuelBurning || v.Speed >= 0.8f) return false;
            if (v == soloDrivenCar || v == prisao?.Carro || carrosDestravadosSessao.Contains(v)) return false;
            indice = cars != null ? System.Array.IndexOf(cars, v) : -1;
            if (indice == 0) return false;
            if (jobs?.Account != null && indice is >= 0 and < 31 &&
                (jobs.Account.ownedVehicles & (1 << indice)) != 0) return false;
            ehLuxo = v.VisualStyle is CostaVehicle.Style.Super or CostaVehicle.Style.Track or
                CostaVehicle.Style.Executive or CostaVehicle.Style.Voluta or CostaVehicle.Style.Vertice or
                CostaVehicle.Style.Arraia or CostaVehicle.Style.Vento or CostaVehicle.Style.Furia or
                CostaVehicle.Style.Corvo or CostaVehicle.Style.Falcao;
            return true;
        }

        private void ResetBypassVeicular()
        {
            bypassVeicular.Cancelar();
            carroEmBypass = null;
            carrosDestravadosSessao.Clear();
        }

        private void LiberarGameplayGta6()
        {
            ResetBypassVeicular();
            if (bolsaProp3D != null) { Destroy(bolsaProp3D); bolsaProp3D = null; }
            if (parceiroIaCorpo?.Root != null) { Destroy(parceiroIaCorpo.Root.gameObject); parceiroIaCorpo = null; }
        }
    }
}
