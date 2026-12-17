using UnityEngine;
using UnityEngine.InputSystem;
using TouchControl = CostaLivre.CostaTouch.Control;
using static CostaLivre.CostaText;
using Deposito = CostaLivre.CostaUltimoDepositoRules;
using FaseDeposito = CostaLivre.CostaUltimoDepositoRules.Fase;
using CargaDeposito = CostaLivre.CostaUltimoDepositoRules.CargaTipo;
using SaidaDeposito = CostaLivre.CostaUltimoDepositoRules.Saida;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Deposito deposito;
        private CostaLedger.Account contaDeposito;
        private Transform salaDeposito;
        private Transform portaDeposito;
        private Transform[] vigiasDeposito, marcosDeposito;
        private Transform[] cargasDeposito;
        private readonly Vector3[] retornoDeposito = new Vector3[2];
        private readonly float[] quedaDeposito = new float[2];
        private readonly bool[] posturaDeposito = new bool[2];
        private readonly string[] avisoDeposito = new string[2];
        private readonly float[] avisoDepositoAte = new float[2];
        private float passoVigiaDeposito, relerPremioDeposito;
        private int premioDepositoPendente;
        private bool avisoFechamentoDeposito;
        private string resumoDeposito;
        private float resumoDepositoAte;
        private GUIStyle painelDeposito;
        private static Vector3 EntradaDeposito => CostaInteriorPlan.Bancos[0].Entrance + new Vector3(0, 0, -2.6f);
        private static Vector3 EntregaDoLivro => EntradaDeposito + new Vector3(0, 0, -5.2f);
        private static Vector3 OrigemDeposito => EntradaDeposito + Vector3.up * 72f;

        // Coordenadas da planta. Dois painéis independentes divididos por vidro ficcional.
        private static Vector3 PontoDeposito(int i, float y = 0f) => i switch
        {
            0 => new(-7.6f, y, 4f), 1 => new(7.6f, y, 4f), // as duas pistas
            2 => new(-3f, y, 8f), 3 => new(3f, y, 8f),     // votar A/B
            4 => new(-2.4f, y, 15f), 5 => new(2.4f, y, 15f), // painéis do cofre
            6 => new(-2.2f, y, 23f), 7 => new(2.2f, y, 23f), // recompensas
            8 => new(0, y, 1.1f), 9 => new(10.3f, y, 21.5f), // saídas
            _ => new(0, y, 10f)
        };

        private bool PodeIniciarDeposito => secondPlayer != null && session?.Online == false &&
            !duoSystem.WheelOpen && !duoSystem.IsSwitching &&
            CampanhaPrincipalPausada && !inMenu && car == null && grounded && !FreteAtivo && !jobs.InProgress &&
            !EstouNaLancha && CurrentSeat < 0 && CurrentLift < 0 && !pursuit && wantedLevel == 0 &&
            !Mergulhando && !AberturaAtiva && !UsandoPlanoSolo && sideJobs?.Active != true && !photoActive &&
            premioDepositoPendente == 0;

        private bool UsarDepositoP1() => interact.WasPressedThisFrame() ||
            primeiroPad?.buttonWest.wasPressedThisFrame == true;
        private static bool PertoDeposito(Vector3 a, Vector3 b, float r = 1.65f) =>
            Mathf.Abs(a.y - b.y) < 1.3f && (a - b).sqrMagnitude <= r * r;

        private bool AtualizarUltimoDeposito()
        {
            if (premioDepositoPendente != 0 && Time.unscaledTime >= relerPremioDeposito)
            {
                relerPremioDeposito = Time.unscaledTime + 4f;
                GravarPremioDeposito();
            }
            if (deposito == null)
            {
                if (!PodeIniciarDeposito) return false;
                Vector3 p = player.transform.position;
                if (PertoDeposito(p, EntregaDoLivro) && (jobs.Account.ultimoDepositoPremios & 2) != 0 &&
                    (jobs.Account.ultimoDepositoPremios & 8) == 0 && UsarDepositoP1())
                {
                    contaDeposito = jobs.Account;
                    premioDepositoPendente = 8;
                    GravarPremioDeposito();
                    return true;
                }
                if (!PertoDeposito(p, EntradaDeposito) || !UsarDepositoP1()) return false;
                if (!PertoDeposito(secondPlayer.transform.position, EntradaDeposito, 4f))
                {
                    ShowWorldNotice(L("Bring your partner to the bank entrance.", "Traga seu parceiro para a entrada do banco."));
                    return true;
                }
                IniciarDeposito();
                return true;
            }

            if (secondPlayer == null || session?.Online != false || jobs.Account != contaDeposito)
            {
                FecharDeposito(restaurar: true, apurar: secondPlayer == null && jobs.Account == contaDeposito);
                return true;
            }
            if (Pressed(openMenu, TouchControl.Menu))
            {
                ShowMenu(pause: true);
                return true;
            }
            float dt = Mathf.Min(Time.deltaTime, .10f);
            if (dt <= 0f || !Application.isFocused) return true;
            deposito.Tick(dt);
            if (deposito.AvisoFechamento && !avisoFechamentoDeposito)
            {
                avisoFechamentoDeposito = true;
                effects.Play(CostaEffects.Cue.Discovery, .46f);
            }
            AtualizarVigiasDeposito(dt);
            FaseDeposito anterior = deposito.Stage;
            MoverNoDeposito(0, dt);
            MoverNoDeposito(1, dt);
            if (deposito.EmCurso && deposito.Stage == anterior)
            {
                LerDeposito(0, UsarDepositoP1());
                // Não usar o mesmo quadro de entrada para aceitar a etapa seguinte.
                if (deposito.Stage == anterior) LerDeposito(1, secondPad?.buttonWest.wasPressedThisFrame == true);
            }
            ReverMarcosDeposito();
            if (!deposito.EmCurso) FecharDeposito(restaurar: true, apurar: true);
            return true;
        }

        private void IniciarDeposito()
        {
            contaDeposito = jobs.Account;
            deposito = new Deposito(unchecked(System.Environment.TickCount ^ Time.frameCount));
            retornoDeposito[0] = player.transform.position;
            retornoDeposito[1] = secondPlayer.transform.position;
            avisoDeposito[0] = avisoDeposito[1] = null;
            avisoDepositoAte[0] = avisoDepositoAte[1] = 0;
            avisoFechamentoDeposito = false;
            passoVigiaDeposito = 0;
            quedaDeposito[0] = quedaDeposito[1] = 0;
            ClearFootInput();
            ResetFootMotion();
            MontarDeposito();
            MudarPosicaoDeposito(player, OrigemDeposito + new Vector3(-6.8f, .12f, 3.35f));
            MudarPosicaoDeposito(secondPlayer, OrigemDeposito + new Vector3(6.8f, .12f, 3.35f));
            Physics.SyncTransforms();
            yaw = secondYaw = 0;
            pitch = secondPitch = 2f;
            PositionCamera(false, true);
            PositionSecondCamera(false, true);
        }

        private static void MudarPosicaoDeposito(CharacterController corpo, Vector3 destino)
        {
            if (corpo == null) return;
            corpo.enabled = false;
            corpo.transform.position = destino;
            corpo.enabled = true;
        }

        private void FecharDeposito(bool restaurar, bool apurar)
        {
            if (deposito == null) return;
            deposito.Desistir();
            if (apurar)
            {
                premioDepositoPendente = (int)deposito.Resgatado | (deposito.FinalPerfeito ? 4 : 0);
                string texto = deposito.Resgatado switch
                {
                    CargaDeposito.Ambos => deposito.FinalPerfeito
                        ? L("Perfect deposit: both players escaped unseen.", "Depósito perfeito: os dois escaparam sem o alarme geral.")
                        : L("Cash and ledger extracted.", "Dinheiro e livro-caixa extraídos."),
                    CargaDeposito.Livro => L("Ledger recovered. Meet the contact outside.", "Livro-caixa recuperado. Procure o contato do lado de fora."),
                    CargaDeposito.Dinheiro => L("Cash extracted. The ledger stayed behind.", "Dinheiro extraído. O livro-caixa ficou para trás."),
                    _ => L("No bags recovered. Return to the entrance for a rematch.", "Nenhum malote recuperado. Volte à entrada para a revanche.")
                };
                ResumirDeposito(texto);
            }
            deposito = null;
            if (salaDeposito != null) { salaDeposito.gameObject.SetActive(false); Destroy(salaDeposito.gameObject); }
            salaDeposito = portaDeposito = null;
            vigiasDeposito = marcosDeposito = cargasDeposito = null;
            if (restaurar)
            {
                MudarPosicaoDeposito(player, retornoDeposito[0]);
                MudarPosicaoDeposito(secondPlayer, retornoDeposito[1]);
                Physics.SyncTransforms();
                ResetFootMotion();
                travessiaP2 = default;
                velocidadeP2 = Vector3.zero;
                secondFall = 0;
                secondBody?.ClearFootContacts();
                PositionCamera(false, true);
                if (secondPlayer != null) PositionSecondCamera(false, true);
            }
            if (apurar && premioDepositoPendente != 0) GravarPremioDeposito();
        }

        private void ResumirDeposito(string mensagem)
        {
            resumoDeposito = mensagem;
            resumoDepositoAte = Time.unscaledTime + 9f;
            ShowWorldNotice(mensagem);
        }

        private void GravarPremioDeposito()
        {
            if (jobs == null || jobs.Account != contaDeposito || session?.Online != false) return;
            if (!jobs.Ledger.ConcluirUltimoDeposito(contaDeposito, premioDepositoPendente, out int valor))
            {
                if (relerPremioDeposito <= Time.unscaledTime)
                    ResumirDeposito(L("Reward pending: save is busy or cash is at its limit.",
                        "Prêmio pendente: gravação ocupada ou carteira no limite."));
                return;
            }
            bool livro = (premioDepositoPendente & 2) != 0, contato = (premioDepositoPendente & 8) != 0;
            premioDepositoPendente = 0;
            if (contato)
                ResumirDeposito(L("The contact took the ledger. Varela’s accounts are exposed.", "O contato recebeu o livro. As contas do Varela foram expostas.") +
                    (valor > 0 ? "   +" + Money(valor) : ""));
            else if (valor > 0)
            {
                effects.Play(CostaEffects.Cue.Reward, .55f);
                ResumirDeposito((resumoDepositoAte > Time.unscaledTime ? resumoDeposito :
                    L("Deposit saved.", "Depósito salvo.")) + "   +" + Money(valor) +
                    (livro ? L(" · Contact unlocked", " · Contato liberado") : ""));
            }
        }

        private void MontarDeposito()
        {
            salaDeposito = new GameObject("O Último Depósito • Banco das Marés").transform;
            salaDeposito.SetParent(transform, false);
            salaDeposito.position = OrigemDeposito;
            Color pedra = new(.22f, .28f, .32f), piso = new(.43f, .45f, .43f), ouro = new(.76f, .52f, .24f);
            Color azul = new(.16f, .59f, .67f), cobre = new(.89f, .37f, .19f), preto = new(.095f, .13f, .16f);
            void Placa(string nome, Vector3 p, float yawDaPlaca = 0)
            {
                var placa = harbor.Sign(nome, OrigemDeposito + p, .18f, new Color(.97f, .87f, .65f), yawDaPlaca);
                if (placa != null) placa.transform.SetParent(salaDeposito, true);
            }
            Placa(L("TIDE BANK  •  FINAL NIGHT", "BANCO DAS MARÉS  •  ÚLTIMA NOITE"), new(0, 2.68f, .03f), 180);
            Placa(L("LOBBY", "SAGUÃO"), new(-7.4f, 2.5f, 7.3f));
            Placa(L("DELIVERIES", "ENTREGAS"), new(7.4f, 2.5f, 7.3f));
            Placa("A", new(-3f, 2.24f, 8.15f));
            Placa("B", new(3f, 2.24f, 8.15f));
            Placa(L("RESONANCE VAULT", "COFRE DE RESSONÂNCIA"), new(0, 3.45f, 18.7f));
            Placa(L("SERVICE EXIT", "SAÍDA DE SERVIÇO"), new(10.5f, 2.35f, 22.9f));
            GameObject Caixa(string nome, Vector3 p, Vector3 s, Color c, bool solida = true) =>
                harbor.Part(salaDeposito, PrimitiveType.Cube, nome, p, s, c, solida);
            Caixa("Piso em granito", new(0, -.18f, 13f), new(24, .36f, 27), piso);
            Caixa("Forro acústico", new(0, 3.6f, 13f), new(24, .26f, 27), pedra);
            Caixa("Fachada do banco", new(0, 1.75f, -.25f), new(24, 3.5f, .45f), pedra);
            Caixa("Parede posterior", new(0, 1.75f, 26.25f), new(24, 3.5f, .45f), pedra);
            foreach (int sinal in new[] { -1, 1 })
            {
                Caixa("Parede externa", new(sinal * 11.9f, 1.75f, 13f), new(.4f, 3.5f, 26), pedra);
                Caixa("Balcão de recepção", new(sinal * 7.5f, .52f, 2.4f), new(5f, 1.04f, .65f), preto);
                Caixa("Divisória de acesso", new(sinal * 7.75f, 1.66f, 19f), new(8.5f, 3.32f, .35f), pedra);
                Caixa("Ilha de arquivo", new(sinal * 5.4f, .59f, 11f), new(.9f, 1.18f, 4.0f), preto);
                Caixa("Cobertura de coluna", new(sinal * 3.65f, 1.67f, 6f), new(.56f, 3.35f, .56f), pedra);
                Caixa("Canal de luz", new(sinal * 6f, 3.44f, 13f), new(.10f, .07f, 24f), ouro, false);
                var luz = new GameObject("Ricochete do teto").AddComponent<Light>();
                luz.transform.SetParent(salaDeposito, false);
                luz.transform.localPosition = new Vector3(sinal * 5.5f, 2.85f, 13.5f);
                luz.color = new Color(1f, .85f, .64f);
                luz.range = 17f;
                luz.intensity = 1.3f;
                luz.shadows = LightShadows.None;
            }
            portaDeposito = Caixa("Folha do cofre de ressonância", new(0, 1.63f, 19f), new(7.1f, 3.26f, .35f), ouro).transform;
            marcosDeposito = new Transform[10];
            for (int i = 0; i < marcosDeposito.Length; i++)
            {
                Color c = i is 0 or 4 ? azul : i is 1 or 5 ? cobre : ouro;
                Vector3 local = PontoDeposito(i, .012f);
                var marco = harbor.Part(salaDeposito, PrimitiveType.Cylinder, "Estação " + i,
                    local, new Vector3(.98f, .016f, .98f), c).transform;
                Caixa("Sinal de piso", local + new Vector3(0, .05f, .31f), new(.51f, .045f, .05f), preto, false).transform.SetParent(marco, true);
                marcosDeposito[i] = marco;
            }
            vigiasDeposito = new Transform[2];
            cargasDeposito = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var pivot = new GameObject("Vigia do banco").transform;
                pivot.SetParent(salaDeposito, false);
                vigiasDeposito[i] = pivot;
                harbor.Part(pivot, PrimitiveType.Capsule, "Casaco do vigia", new(0, .82f, 0), new(.46f, .60f, .31f), preto);
                harbor.Part(pivot, PrimitiveType.Sphere, "Rosto do vigia", new(0, 1.46f, .02f), new(.23f, .25f, .23f), new(.63f, .45f, .35f));
                harbor.Part(pivot, PrimitiveType.Cube, "Orientação do vigia", new(0, 1.04f, .19f), new(.18f, .12f, .06f), cobre);
                cargasDeposito[i] = Caixa(i == 0 ? "Malote de dinheiro" : "Livro-caixa", PontoDeposito(6 + i, .23f),
                    i == 0 ? new Vector3(.48f, .34f, .26f) : new Vector3(.31f, .22f, .38f), i == 0 ? ouro : azul, false).transform;
            }
        }

        private void AtualizarVigiasDeposito(float dt)
        {
            passoVigiaDeposito += dt;
            for (int i = 0; i < 2; i++)
            {
                var vigia = vigiasDeposito[i];
                float lado = i == 0 ? -1f : 1f, t = (passoVigiaDeposito + i * 3.1f) * (.33f + (deposito.Alarme ? .09f : 0f));
                float alcance = deposito.Alarme ? 10f : 7f;
                // Ida e volta contínuas no corredor livre, sem atravessar o arquivo.
                vigia.localPosition = new Vector3(lado * 3.7f, 0, 12.25f + 4.8f * Mathf.Sin(t));
                vigia.localRotation = Quaternion.Euler(0, Mathf.Cos(t) > 0 ? 0 : 180, 0);
                for (int j = 0; j < 2; j++)
                {
                    if (deposito.Saiu(j)) continue;
                    var corpo = j == 0 ? player : secondPlayer;
                    Vector3 pos = corpo.transform.position, origem = vigia.position + Vector3.up * 1.45f;
                    Vector3 dir = pos + Vector3.up * (posturaDeposito[j] ? .54f : .98f) - origem;
                    if (dir.sqrMagnitude > alcance * alcance || Vector3.Dot(dir.normalized, vigia.forward) < .62f) continue;
                    // O jogador não bloqueia o próprio raio; paredes/balcões continuam oferecendo cobertura.
                    if (Physics.Raycast(origem, dir.normalized, out RaycastHit obstaculo, dir.magnitude,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && obstaculo.collider != corpo) continue;
                    float z = pos.z - OrigemDeposito.z;
                    deposito.Suspeitar(j, z < 7 ? 0 : z < 15 ? 1 : 2, dt * (posturaDeposito[j] ? 8f : 27f));
                }
            }
        }

        private void MoverNoDeposito(int i, float dt)
        {
            bool segundo = i == 1;
            var cc = segundo ? secondPlayer : player;
            var corpo = segundo ? secondBody : playerBody;
            Gamepad pad = segundo ? secondPad : primeiroPad;
            Vector2 eixo = segundo ? MoldarCaminhadaDoControle(pad.leftStick.ReadUnprocessedValue()) : MovementInput();
            Vector2 visao;
            if (segundo || pad != null && look.activeControl?.device == pad)
            {
                var ajuste = Vector2.Scale(ShapeGamepadLook(pad.rightStick.ReadUnprocessedValue(), menu.ZonaCamera), menu.GanhoCamera);
                visao = new Vector2(ajuste.x * 150, ajuste.y * 108) * dt;
            }
            else visao = look.ReadValue<Vector2>() * .115f;
            ref float angulo = ref (segundo ? ref secondYaw : ref yaw);
            ref float vertical = ref (segundo ? ref secondPitch : ref pitch);
            angulo += visao.x;
            vertical = Mathf.Clamp(vertical - visao.y, -25f, 55f);
            bool baixo = segundo ? pad.leftShoulder.isPressed : crouchKey.IsPressed() || pad?.leftShoulder.isPressed == true;
            posturaDeposito[i] = baixo;
            bool carga = deposito.Carga(i) != CargaDeposito.Nenhuma;
            float velocidade = baixo ? 1.85f : carga ? 2.45f : 4.45f;
            Vector3 deslocamento = Quaternion.Euler(0, angulo, 0) * new Vector3(eixo.x, 0, eixo.y);
            Vector3 anterior = cc.transform.position;
            if (!deposito.Saiu(i))
            {
                quedaDeposito[i] = cc.isGrounded ? -1.5f : Mathf.Max(-18, quedaDeposito[i] - dt * 17);
                cc.Move(Vector3.ClampMagnitude(deslocamento, 1) * (dt * velocidade) + Vector3.up * (dt * quedaDeposito[i]));
            }
            Vector3 andou = cc.transform.position - anterior;
            corpo.Root.localPosition = Vector3.zero;
            if (deslocamento.sqrMagnitude > .02f) corpo.Root.rotation = Quaternion.LookRotation(deslocamento, Vector3.up);
            float metros = new Vector2(andou.x, andou.z).magnitude;
            corpo.PassoRemoto(metros > .003f, metros / dt > 3.6f, baixo, metros, metros / dt, 1f, false);
            if (baixo) corpo.CrouchPose();
            if (segundo) PositionSecondCamera(false, false);
            else PositionCamera(false);
        }

        private void LerDeposito(int i, bool usar)
        {
            if (deposito.Saiu(i)) return;
            Vector3 p = (i == 0 ? player : secondPlayer).transform.position - OrigemDeposito;
            Gamepad pad = i == 0 ? primeiroPad : secondPad;
            bool menos = pad?.dpad.left.wasPressedThisFrame == true ||
                i == 0 && Keyboard.current?.leftArrowKey.wasPressedThisFrame == true;
            bool mais = pad?.dpad.right.wasPressedThisFrame == true ||
                i == 0 && Keyboard.current?.rightArrowKey.wasPressedThisFrame == true;
            if (deposito.Stage == FaseDeposito.Cofre && PertoDeposito(p, PontoDeposito(4 + i)))
            {
                if (menos != mais) deposito.Girar(i, mais ? 1 : -1);
                else if (usar && deposito.Confirmar(i)) SomDeposito();
                return;
            }
            if (!usar) return;
            if (deposito.Stage == FaseDeposito.Pistas)
            {
                if (PertoDeposito(p, PontoDeposito(i)) && deposito.Observar(i)) SomDeposito();
                else if (PertoDeposito(p, PontoDeposito(2)) || PertoDeposito(p, PontoDeposito(3)))
                {
                    int escolha = p.x < 0 ? 0 : 1;
                    if (deposito.EscolherMalote(i, escolha))
                    {
                        SomDeposito();
                        if (deposito.Stage == FaseDeposito.Pistas && deposito.Voto(i) < 0)
                        {
                            AvisarDeposito(0, L("Wrong bag. Suspicion rose.", "Malote errado. A suspeita subiu."));
                            AvisarDeposito(1, L("Wrong bag. Suspicion rose.", "Malote errado. A suspeita subiu."));
                        }
                    }
                }
            }
            else if (deposito.Stage is FaseDeposito.Carga or FaseDeposito.Fuga)
            {
                bool saiu = PertoDeposito(p, PontoDeposito(8)) ? deposito.Sair(i, SaidaDeposito.Saguao) :
                    PertoDeposito(p, PontoDeposito(9)) && deposito.Sair(i, SaidaDeposito.Servico);
                if (saiu) { SomDeposito(); return; }
                if (PertoDeposito(p, PontoDeposito(8)) && deposito.SaidaServico)
                    AvisarDeposito(i, L("Lobby closed. Take the service exit.", "Saguão fechado. Vá pela saída de serviço."));
                for (int k = 0; k < 2; k++)
                    if (PertoDeposito(p, PontoDeposito(6 + k)))
                    {
                        var item = k == 0 ? CargaDeposito.Dinheiro : CargaDeposito.Livro;
                        if ((deposito.Carga(i) == item ? deposito.Largou(i, item) : deposito.Pegar(i, item))) SomDeposito();
                    }
            }
        }

        private void SomDeposito() => effects.Play(CostaEffects.Cue.Discovery, .27f);
        private void AvisarDeposito(int i, string mensagem)
        {
            avisoDeposito[i] = mensagem;
            avisoDepositoAte[i] = Time.unscaledTime + 3.5f;
        }

        private void ReverMarcosDeposito()
        {
            var fase = deposito.Stage;
            portaDeposito.gameObject.SetActive(fase < FaseDeposito.Carga);
            for (int i = 0; i < 10; i++)
            {
                bool mostrar = i < 4 ? fase == FaseDeposito.Pistas :
                    i < 6 ? fase == FaseDeposito.Cofre : fase is FaseDeposito.Carga or FaseDeposito.Fuga;
                if (i == 8 && deposito.SaidaServico) mostrar = false;
                if (marcosDeposito[i].gameObject.activeSelf != mostrar) marcosDeposito[i].gameObject.SetActive(mostrar);
            }
            for (int k = 0; k < 2; k++)
            {
                var item = k == 0 ? CargaDeposito.Dinheiro : CargaDeposito.Livro;
                var carga = cargasDeposito[k];
                int dono = deposito.Carga(0) == item ? 0 : deposito.Carga(1) == item ? 1 : -1;
                bool mostrar = fase >= FaseDeposito.Carga && (dono < 0 || !deposito.Saiu(dono));
                carga.gameObject.SetActive(mostrar);
                if (!mostrar) continue;
                if (dono < 0) carga.localPosition = PontoDeposito(6+k, .23f);
                else
                {
                    var personagem = dono == 0 ? playerBody : secondBody;
                    var raiz = personagem.Root;
                    carga.position = raiz.position + raiz.forward * .33f + Vector3.up * (posturaDeposito[dono] ? .76f : 1.04f);
                    carga.rotation = raiz.rotation;
                }
            }
        }

        private static string MarcaDeposito(int valor) => valor == 0 ? L("Moon", "Lua") : L("Sun", "Sol");
        private static string DiscoDeposito(int valor) => valor switch
        {
            0 => L("Moon", "Lua"), 1 => L("Sun", "Sol"), 2 => L("Wave", "Onda"),
            3 => L("Star", "Estrela"), 4 => L("Tower", "Torre"), _ => L("Kite", "Pipa")
        };

        private Vector3? DestinoDeposito(int i)
        {
            if (deposito == null)
                return PodeIniciarDeposito && (jobs.Account.ultimoDepositoPremios & 10) == 2 ? EntregaDoLivro : null;
            if (deposito.Saiu(i)) return null;
            return OrigemDeposito + (deposito.Stage switch
            {
                FaseDeposito.Pistas => !deposito.Observou(i) ? PontoDeposito(i) : PontoDeposito(2 + Mathf.Max(0, deposito.Voto(i))),
                FaseDeposito.Cofre => PontoDeposito(4 + i),
                FaseDeposito.Carga when deposito.Carga(i) == CargaDeposito.Nenhuma => PontoDeposito(6 + i),
                _ => PontoDeposito(deposito.SaidaServico ? 9 : 8)
            });
        }

        private string TeclaPainelDeposito(int i) =>
            i == 0 && primeiroPad == null ? NomeDoAtalho(3, "Use", "Usar") : "X";

        private string FaseNoPainelDeposito(int i, Vector3 p, string tecla)
        {
            // O aviso substitui a etapa inteira. Não formate pistas ou discos ocultos.
            if (Time.unscaledTime < avisoDepositoAte[i]) return avisoDeposito[i];
            if (deposito.Stage == FaseDeposito.Pistas)
            {
                int selo = deposito.SeloDaPista(i);
                string pista = selo < 0 ? (i == 0 ? L("Read the lobby note", "Leia a nota no saguão") :
                    L("Check the delivery board", "Confira o quadro da entrega")) :
                    (i == 0 ? L("Original seal: ", "Selo do original: ") + MarcaDeposito(selo)
                        : $"A: {MarcaDeposito(selo)}  /  B: {MarcaDeposito(1 - selo)}");
                return deposito.AmbosLeram ? pista + L(" · A left / B right. Agree together.", " · A esquerda / B direita. Escolham juntos.") : pista;
            }
            if (deposito.Stage == FaseDeposito.Cofre)
            {
                if (!PertoDeposito(p, PontoDeposito(4 + i), 2.05f))
                    return L("Reach your own resonance panel.", "Vá até seu painel de ressonância.");
                string acao = deposito.Confirmou(i) ? L(" · Waiting for partner", " · Aguardando parceiro")
                    : " · " + tecla + L(" confirm", " confirmar");
                string anel = DiscoDeposito(deposito.Anel(i)), outro = DiscoDeposito(deposito.Anel(1 - i));
                return $"←/→: {anel} | {L("Partner ring", "Parceiro")}: {outro} → {DiscoDeposito(deposito.Simbolo(i))}{acao}";
            }
            if (deposito.Saiu(i)) return L("Outside · partner still in the bank", "Em segurança · parceiro ainda no banco");
            if (deposito.Stage == FaseDeposito.Carga && deposito.Carga(i) == CargaDeposito.Nenhuma)
                return L("Left: cash · Right: ledger. One per player.", "Esquerda: dinheiro · Direita: livro-caixa. Um por jogador.");
            return deposito.SaidaServico ? L("Escape through the service exit", "Fuja pela saída de serviço") :
                L("Leave through the lobby or service exit.", "Saia pelo saguão ou pelo serviço.");
        }

        private void DesenharUltimoDeposito(int i, Rect vista, Vector3 posicao, Vector3? alvo, int alturaTela)
        {
            bool exibirResumo = deposito == null && Time.unscaledTime < resumoDepositoAte &&
                !string.IsNullOrEmpty(resumoDeposito);
            string desc;
            if (exibirResumo) desc = resumoDeposito;
            else if (deposito == null)
            {
                if (!PodeIniciarDeposito) return;
                bool contato = i == 0 && (jobs.Account.ultimoDepositoPremios & 10) == 2 && PertoDeposito(posicao, EntregaDoLivro, 2.2f);
                if (!contato && !PertoDeposito(posicao, EntradaDeposito, 4f)) return;
                desc = i != 0 ? L("Wait for P1 to start The Last Deposit", "Aguarde o P1 iniciar O Último Depósito") :
                    TeclaPainelDeposito(i) + (contato ? L(" · Deliver ledger to the contact", " · Entregar o livro-caixa ao contato") :
                        L(" · Start The Last Deposit with your partner", " · Começar O Último Depósito em dupla"));
            }
            else
            {
                Vector3 p = posicao - OrigemDeposito;
                bool saiu = deposito.Saiu(i);
                string tecla = saiu ? null : TeclaPainelDeposito(i);
                string fase = FaseNoPainelDeposito(i, p, tecla);
                int setor = p.z < 7 ? 0 : p.z < 15 ? 1 : 2;
                int segundos = Mathf.CeilToInt(deposito.SegundosRestantes);
                string alerta = deposito.Alarme ? L(" · ALARM", " · ALARME") : deposito.AvisoFechamento ? L(" · Closing", " · Fechando") : "";
                string acao = saiu ? "" : " · " + tecla + L(" interact", " interagir");
                string titulo = L("THE LAST DEPOSIT", "O ÚLTIMO DEPÓSITO"), medidor = L("Suspicion", "Suspeita");
                desc = $"{titulo}  {segundos/60}:{segundos%60:00}  |  {medidor} {deposito.Suspeita(i, setor):0}%{alerta}\n{fase}{acao}";
                const float margem = 24f;
                Camera cam = i == 0 ? followCamera : secondCamera;
                if (alvo.HasValue && cam != null)
                {
                    Vector3 noQuadro = cam.WorldToScreenPoint(alvo.Value + Vector3.up * .65f);
                    if (noQuadro.z > 0 && noQuadro.x > vista.xMin + margem && noQuadro.x < vista.xMax - margem &&
                        noQuadro.y > vista.yMin + margem && noQuadro.y < vista.yMax - margem)
                        GUI.Box(new Rect(noQuadro.x - 11, alturaTela - noQuadro.y - 11, 22, 22), "◆");
                }
            }
            painelDeposito ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 13, wordWrap = true };
            float largura = Mathf.Min(vista.width - 18, 560);
            if (largura <= 0) return;
            GUI.Box(new Rect(vista.center.x - largura * .5f, alturaTela - vista.yMax + 37, largura, largura < 365 ? 70 : 52), desc, painelDeposito);
        }
    }
}
