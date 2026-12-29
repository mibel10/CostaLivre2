using UnityEngine;
using static CostaLivre.CostaText;
using Fase = CostaLivre.CostaServicos21.Fase;
using Motivo = CostaLivre.CostaServicos21.Motivo;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaServicos21.Trabalho servico21Solo = new();
        private readonly CostaServicos21.Vista vistaServico21 = new();
        private CostaLedger.Account contaServico21;
        private CostaLedger livroServico21;
        private CostaVehicle carroServico21;
        private HarborCharacter socorrido21;
        private GameObject sinalServico21;
        private float etapaSocorroMudouEm;
        private bool mostrarAlta21;
        private Vector3 acessoAlta21;
        private float pagarServico21Em;
        private int servico21UltimoTipo = -1, servico21UltimaFase, servico21UltimaEtapa;
        private (int tipo, int etapa, int segundos, bool pt) chaveServico21 = (-1, 0, 0, false);
        private string textoServico21 = "";

        private CostaServicos21.Vista VistaServico21
        {
            get
            {
                if (session?.Online == true) return session.Servico21Recebido;
                if (servico21Solo.Tipo < 0 || contaServico21 != jobs?.Account) return null;
                servico21Solo.Preencher(vistaServico21, Time.time);
                return vistaServico21;
            }
        }

        private bool Servico21Ativo => VistaServico21 is { } v && v.f is (int)Fase.EmCurso or (int)Fase.Pagando;
        private static Vector3 PontoEntradaServico21(int tipo) => tipo == CostaServicos21.Emergencia ?
            CostaServicos21.VagaDaAmbulancia21 : CostaServicos21.Base(tipo);
        private Vector3? PontoServico21 => VistaServico21 is { EmCurso: true } vista ?
            CostaServicos21.Alvo(vista.t, vista.r, vista.e) : null;

        private bool PodeFazerServico21 =>
            session != null && (session.Online ? !session.UsesChaosRounds : CampanhaPrincipalPausada) &&
            !EstouNaLancha && !Mergulhando && !IsPolice && !deathScreen.BlocksGameplay &&
            !AberturaAtiva && !tutorialDaBalsaAtivo && !UsandoPlanoSolo && !FreteAtivo && !harborJob &&
            !chamado.Ativo && !encounter.Active && sideJobs?.Active != true &&
            CheckpointDaTemporada == null && CheckpointDaProva == null && !RachaEmCurso;

        private bool PilotoServico21(int tipo, out int indice)
        {
            indice = -1;
            if (!CanUseDrivingControls || vehicleMotion.Active || car.Wrecked || car.FuelBurning ||
                car.AcrobaciaPendente || (tipo == CostaServicos21.Emergencia && car.IsBike)) return false;
            if (tipo == CostaServicos21.Emergencia &&
                car.VisualStyle == CostaVehicle.Style.Ambulancia)
            {
                indice = CostaVehicle.IndiceServico21(CostaVehicle.Style.Ambulancia, session.Online);
                return (uint)indice < (uint)cars.Length && cars[indice] == car;
            }
            indice = IndiceCivilDaCondicao();
            if (indice < 0) return false;
            return tipo != CostaServicos21.Mecanica || (CurrentOwnedVehicles & (1L << indice)) != 0;
        }

        private CostaVehicle AmbulanciaDisponivel21()
        {
            if (car != null || !grounded || crouching || rollClock > 0f || vehicleMotion.Active ||
                Carga21Ativa || VistaCarga21?.p == 1 || !PodeFazerServico21 ||
                !CostaServicos21.NaBaseDoHospital(player.transform.position, 8f))
                return null;
            int indice = CostaVehicle.IndiceServico21(CostaVehicle.Style.Ambulancia, session.Online);
            if ((uint)indice >= (uint)cars.Length || cars[indice] is not { } ambulancia ||
                !ambulancia.Root.gameObject.activeInHierarchy || ambulancia.Wrecked || ambulancia.FuelBurning ||
                !session.Online && VeiculoOcupadoPelaDupla(ambulancia) ||
                ambulancia.Speed > 1f || !CostaServicos21.NaBaseDoHospital(ambulancia.Root.position) ||
                (player.transform.position - ambulancia.Root.position).sqrMagnitude > 3.25f * 3.25f ||
                session.Online && (!session.CarRelevant(indice) || session.Cars[indice].driver != 0))
                return null;
            if (Physics.Linecast(player.transform.position + Vector3.up * .8f, ambulancia.Root.position + Vector3.up * .8f,
                out RaycastHit obstrucao, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                !ambulancia.OwnsCollider(obstrucao.collider))
                return null;
            return ambulancia;
        }

        private int Servico21NaBase()
        {
            if (!CanUseDrivingControls || Mathf.Abs(car.SignedSpeed) > 1.2f || !PodeFazerServico21) return -1;
            Vector3 posicao = car.Root.position;
            if (CostaServicos21.RegiaoDaOficina(posicao) >= 0 && PilotoServico21(CostaServicos21.Mecanica, out int civil) &&
                CostaServicos21.PrecisaMecanica(EstadoMecanica21(civil))) return CostaServicos21.Mecanica;
            return CostaServicos21.NaBaseDoHospital(posicao) && PilotoServico21(CostaServicos21.Emergencia, out _)
                ? CostaServicos21.Emergencia : -1;
        }

        private CostaCondicaoVeicular.Estado EstadoMecanica21(int civil) =>
            session.Online ? session.CondicaoDoPiloto : CostaLedger.EstadoDaFrota(jobs.Account, civil);

        private void IniciarServico21(int tipo)
        {
            if ((uint)tipo > CostaServicos21.Emergencia || Servico21Ativo || Carga21Ativa || VistaCarga21?.p == 1 || !PodeFazerServico21 ||
                (!session.Online && servico21Solo.Estado == Fase.Pagando)) return;
            bool ok = PilotoServico21(tipo, out int civil);
            if (!ok || Mathf.Abs(car.SignedSpeed) > 1.2f || (tipo == CostaServicos21.Mecanica
                    ? CostaServicos21.RegiaoDaOficina(car.Root.position) < 0
                    : !CostaServicos21.NaBaseDoHospital(car.Root.position)))
            {
                ShowWorldNotice(tipo == CostaServicos21.Mecanica
                    ? L("Stop your own car in workshop bay B.", "Pare seu veículo próprio na vaga B da garagem.")
                    : ok ? L("Stop your vehicle at the hospital base.", "Pare o veículo na base do hospital.")
                        : L("Use the hospital ambulance or an eligible civilian car.",
                            "Use a ambulância do hospital ou um carro civil adequado."));
                return;
            }
            if (tipo == CostaServicos21.Mecanica &&
                !CostaServicos21.PrecisaMecanica(EstadoMecanica21(civil)))
            {
                ShowWorldNotice(L("Your fleet vehicle does not need servicing yet.",
                    "Esse veículo ainda não precisa de revisão."));
                return;
            }
            if (session.Online) session.Request("prof_servico_iniciar", tipo);
            else if (servico21Solo.Iniciar(tipo, civil, car.Root.position, car.SignedSpeed, car.Damage.x + car.Damage.y, Time.time))
            {
                contaServico21 = jobs.Account;
                livroServico21 = jobs.Ledger;
                carroServico21 = car;
                pagarServico21Em = 0f;
            }
            cityMap.ClearWaypoint();
        }

        private void CancelarServico21()
        {
            if (session.Online) session.Request("prof_servico_cancelar");
            else servico21Solo.Cancelar();
        }

        private bool UsarServico21()
        {
            if (VistaServico21 is { EmCurso: true } vista)
            {
                if (vista.a == 0) return false;
                if (!PilotoServico21(vista.t, out int indice)) return false;
                if (session.Online) session.Request("prof_servico_usar", vista.e);
                else servico21Solo.Interagir(vista.e, indice, true, car.Root.position, car.SignedSpeed);
                return true;
            }
            if (Servico21Ativo) return false;
            if (AmbulanciaDisponivel21() is { } emprestada)
            {
                if (session.Online)
                {
                    session.Request("prof_ambulancia_pegar");
                    return true;
                }
                if (!BeginSoloBoarding(emprestada)) return false;
                ShowWorldNotice(L("Ambulance on loan · Start your shift here.", "Ambulância emprestada · Comece o plantão aqui."));
                return true;
            }
            int tipo = Servico21NaBase();
            if (tipo < 0) return false;
            IniciarServico21(tipo);
            return true;
        }

        private void AtualizarServico21()
        {
            if (servico21Solo.Estado == Fase.Pagando && Time.unscaledTime >= pagarServico21Em)
            {
                pagarServico21Em = Time.unscaledTime + 2.5f;
                bool ok = servico21Solo.Tipo == CostaServicos21.Mecanica
                    ? livroServico21.ConcluirMecanica21(contaServico21, servico21Solo.Veiculo, out _)
                    : livroServico21.Apply(contaServico21, CostaLedger.Operation.Reward, servico21Solo.Premio);
                if (ok) servico21Solo.Confirmar();
            }
            if (servico21Solo.Estado != Fase.Pagando &&
                (session.Online || (contaServico21 != null && contaServico21 != jobs.Account)))
            {
                if (servico21Solo.Tipo >= 0) servico21Solo = new CostaServicos21.Trabalho();
                contaServico21 = null;
                livroServico21 = null;
                carroServico21 = null;
            }
            else if (servico21Solo.Estado == Fase.EmCurso)
            {
                bool ok = PilotoServico21(servico21Solo.Tipo, out int indice) && car == carroServico21 && PodeFazerServico21;
                Vector2 dano = ok ? car.Damage : default;
                servico21Solo.Atualizar(indice, ok, ok ? car.Root.position : default,
                    ok ? car.SignedSpeed : 0f, dano.x + dano.y, Time.time);
            }

            var vista = VistaServico21;
            bool mudou = vista != null &&
                (servico21UltimoTipo != vista.t || servico21UltimaFase != vista.f || servico21UltimaEtapa != vista.e);
            if (mudou && (vista.t != CostaServicos21.Emergencia || vista.f == (int)Fase.Falhou ||
                vista.EmCurso && vista.e < 2))
                mostrarAlta21 = false;
            if (mudou && vista.t == CostaServicos21.Emergencia &&
                vista.f is (int)Fase.Pagando or (int)Fase.Concluida &&
                servico21UltimoTipo == CostaServicos21.Emergencia && servico21UltimaFase == (int)Fase.EmCurso &&
                servico21UltimaEtapa == 2)
            {
                Vector3 acesso = CostaServicos21.Base(CostaServicos21.Emergencia) + Vector3.right * 3.7f;
                if (car != null && car.TryBestExit(1, out _, out Vector3 saida)) acesso = saida;
                acessoAlta21 = acesso;
                mostrarAlta21 = true;
                etapaSocorroMudouEm = Time.time;
            }
            ApresentarServico21(vista);
            if (vista == null)
            {
                servico21UltimoTipo = -1;
                return;
            }
            if (!mudou) return;
            servico21UltimoTipo = vista.t; servico21UltimaFase = vista.f; servico21UltimaEtapa = vista.e;
            switch ((Fase)vista.f)
            {
                case Fase.EmCurso:
                    effects.Play(Cue.Alert, .28f);
                    break;
                case Fase.Falhou:
                    ShowWorldNotice((Motivo)vista.m switch
                    {
                        Motivo.Veiculo => L("Contract ended: assigned vehicle lost.", "Plantão encerrado: veículo indisponível."),
                        Motivo.Conducao => L("Contract stopped: unsafe driving.", "Serviço suspenso por condução insegura."),
                        Motivo.Tempo => L("The dispatch timed out.", "O chamado expirou."),
                        _ => L("Contract cancelled.", "Serviço cancelado.")
                    });
                    break;
                case Fase.Concluida:
                    int premio = vista.t == CostaServicos21.Mecanica ? CostaServicos21.PremioMecanica : CostaServicos21.PremioEmergencia;
                    effects.Play(Cue.Reward);
                    ShowWorldNotice(vista.t == CostaServicos21.Mecanica
                        ? L($"Service logged · +${premio}", $"Revisão registrada · +${premio}")
                        : L($"Patient handed over · +${premio}", $"Paciente entregue · +${premio}"));
                    break;
            }
        }

        private void ApresentarServico21(CostaServicos21.Vista vista)
        {
            bool emCurso = vista?.EmCurso == true;
            if (sinalServico21 == null && emCurso)
                sinalServico21 = harbor.Part(transform, PrimitiveType.Cylinder, "Baliza do plantão", Vector3.zero,
                    new Vector3(1.35f, .034f, 1.35f), HarborBlockout.Mint, false);
            if (sinalServico21 != null)
            {
                if (sinalServico21.activeSelf != emCurso) sinalServico21.SetActive(emCurso);
                if (emCurso)
                {
                    Vector3 alvo = CostaServicos21.Alvo(vista.t, vista.r, vista.e) + Vector3.up * .06f;
                    if (!sinalServico21.transform.position.Equals(alvo)) sinalServico21.transform.position = alvo;
                }
            }
            if (vista == null) mostrarAlta21 = false;
            bool naOcorrencia = emCurso && vista.t == CostaServicos21.Emergencia && vista.e < 2;
            bool aBordo = emCurso && vista.t == CostaServicos21.Emergencia && vista.e == 2 &&
                PilotoServico21(CostaServicos21.Emergencia, out int indice) && BancoDoSocorroLivre21(indice);
            float decorrido = Time.time - etapaSocorroMudouEm;
            bool alta = mostrarAlta21 && decorrido < 11.8f && vista?.t == CostaServicos21.Emergencia;
            bool mostrar = naOcorrencia &&
                (player.transform.position - CostaServicos21.Paciente(vista.r)).sqrMagnitude < 80f * 80f ||
                aBordo || alta && (player.transform.position - acessoAlta21).sqrMagnitude < 48f * 48f;
            if (socorrido21 == null && mostrar)
                socorrido21 = harbor.Person("Paciente do plantão", transform, acessoAlta21, new Color(.80f,.48f,.27f));
            if (socorrido21 == null) return;
            if (socorrido21.Root.gameObject.activeSelf != mostrar) socorrido21.Root.gameObject.SetActive(mostrar);
            if (!mostrar) return;
            if (aBordo)
            {
                socorrido21.Root.SetPositionAndRotation(car.RaizOcupante(1), car.RotacaoCabine);
                socorrido21.Passageiro(car);
            }
            else if (alta)
            {
                Vector3 entrada = CostaInteriorPlan.Hospital.Entrance;
                Vector3 lado = entrada + Vector3.back * 2.3f;
                Vector3 canto = new(acessoAlta21.x, acessoAlta21.y, lado.z);
                Vector3 posicao = decorrido < 1.15f ? Vector3.Lerp(acessoAlta21, canto, decorrido / 1.15f)
                    : decorrido < 10.1f ? Vector3.Lerp(canto, lado, (decorrido - 1.15f) / 8.95f)
                    : Vector3.Lerp(lado, entrada, (decorrido - 10.1f) / 1.7f);
                Vector3 rumo = decorrido < 1.15f ? canto - acessoAlta21 : decorrido < 10.1f ? lado - canto : entrada - lado;
                rumo.y = 0f;
                socorrido21.Root.SetPositionAndRotation(posicao, rumo.sqrMagnitude > .01f ?
                    Quaternion.LookRotation(rumo) : Quaternion.identity);
                socorrido21.Animate(HarborCharacter.Motion.Walk);
            }
            else
            {
                Vector3 ponto = CostaServicos21.Paciente(vista.r);
                if (!socorrido21.Root.position.Equals(ponto)) socorrido21.Root.position = ponto;
                socorrido21.Animate(HarborCharacter.Motion.Idle);
            }
        }

        private bool BancoDoSocorroLivre21(int indice)
        {
            if (!session.Online) return true;
            // A presença de um passageiro humano ganha prioridade no mesmo
            // banco. O progresso de resgate continua confirmado pelo anfitrião.
            foreach (var pessoa in session.Players)
                if (pessoa != null && pessoa.vehicle == indice && pessoa.seatIndex == 1)
                    return false;
            return true;
        }

        private string StatusServico21()
        {
            var v = VistaServico21;
            if (v is null || v.f != (int)Fase.EmCurso && v.f != (int)Fase.Pagando) return "";
            if (v.f == (int)Fase.Pagando) return L("Saving service payment…", "Gravando pagamento do serviço…");
            var chave = (v.t, v.e, v.s, Portuguese);
            if (chaveServico21 == chave) return textoServico21;
            chaveServico21 = chave;
            string tarefa = v.t == CostaServicos21.Mecanica ? v.e switch
            {
                0 => L("Stop at bay B and inspect", "Pare na vaga B e inspecione"),
                1 => L("Drive through test gate 1 at 7–47 km/h", "Passe no ponto 1 do teste a 7–47 km/h"),
                2 => L("Drive through test gate 2 at 7–47 km/h", "Passe no ponto 2 do teste a 7–47 km/h"),
                _ => L("Return to bay B and sign off", "Volte à vaga B e finalize a revisão")
            } : v.e switch
            {
                0 => L("Stop beside the patient and assess", "Pare junto ao paciente e avalie"),
                1 => L("Stay stopped and help the patient aboard", "Fique parado e embarque o paciente"),
                _ => L("Drive gently to the hospital and hand over", "Leve ao hospital sem correr e entregue")
            };
            return textoServico21 = $"{CostaServicos21.Nome(v.t)} · {tarefa} · {v.s}s";
        }

        private string PromptServico21(string use)
        {
            var v = VistaServico21;
            if (v?.EmCurso == true && v.a != 0)
            {
                string acao = v.t == CostaServicos21.Mecanica
                    ? v.e == 0 ? L("Inspect vehicle", "Inspecionar veículo") : L("Finish service", "Finalizar revisão")
                    : v.e == 0 ? L("Assess patient", "Avaliar paciente")
                    : v.e == 1 ? L("Help patient aboard", "Embarcar paciente") : L("Hand over patient", "Entregar paciente");
                return textoConducao.Acao(use, acao);
            }
            if (Servico21Ativo) return "";
            if (AmbulanciaDisponivel21() != null)
                return textoConducao.Acao(use, L("Borrow ambulance", "Pegar ambulância emprestada"));
            int tipo = Servico21NaBase();
            return tipo >= 0 ? textoConducao.Acao(use, CostaServicos21.Nome(tipo)) : "";
        }
    }
}
