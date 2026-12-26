using UnityEngine;
using static CostaLivre.CostaText;
using Tipo = CostaLivre.CostaTurnoDupla21;
using FaseCarga = CostaLivre.CostaCargas21.Fase;
using FaseServico = CostaLivre.CostaServicos21.Fase;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaTurnoDupla21 turnoP2;
        private Transform profissaoCenaP2;
        private CostaVehicle carroP2;
        private int indiceCarroP2 = -1, orientacaoP2 = Tipo.Entrega;
        private bool seguindoProfissaoP2;
        private Vector3? apontamentoP2;
        private string avisoProfissaoP2 = "";
        private float avisoProfissaoP2Ate, vistaCarroP2;
        private int ultimoEstadoCargaP2 = -1, ultimoEstadoPlantaoP2 = -1;
        private GUIStyle oficioP2Style;
        private (int, int, bool) chaveRotaP2 = (-1, -1, false);
        private string textoRotaP2 = "";
        private HarborCharacter pacienteP2;
        private CostaVehicle rebocadoP2;
        private Transform volumesP2;

        private bool ProfissoesDaDuplaDisponiveis => secondPlayer != null && session != null &&
            !session.Online && !session.Hosting && !session.Connecting && CampanhaPrincipalPausada &&
            deposito == null && !CenaLocalIsolada && !AberturaAtiva && !UsandoPlanoSolo && !FreteAtivo &&
            !harborJob && !tutorialDaBalsaAtivo && !photoActive && football == null && minigames?.BlocksWorld != true;

        private bool VeiculoOcupadoPelaDupla(CostaVehicle veiculo) => veiculo != null && veiculo == carroP2;

        private void PrepararProfissaoP2()
        {
            profissaoCenaP2 ??= new GameObject("Profissões · Jogador 2").transform;
            profissaoCenaP2.SetParent(transform, false);
            turnoP2 ??= new CostaTurnoDupla21(new CostaSideJobs(harbor, profissaoCenaP2) { Efeitos = effects });
        }

        private void AvisarProfissaoP2(string texto)
        {
            avisoProfissaoP2 = texto;
            avisoProfissaoP2Ate = Time.unscaledTime + 3.1f;
        }

        private void PagarProfissaoP2()
        {
            if (turnoP2 == null || !turnoP2.Pendente) return;
            int valor = turnoP2.Depositar(Time.unscaledTime);
            if (valor <= 0) return;
            if (secondPlayer == null || turnoP2.Conta != jobs.Account) return;
            effects.Play(CostaEffects.Cue.Reward, .42f);
            AvisarProfissaoP2(L($"P2 · +${valor} saved to your shared slot",
                $"P2 · +${valor} gravados no save da dupla"));
        }

        private void ReiniciarProfissoesP2(bool liberar = false)
        {
            if (carroP2 != null)
            {
                var veiculo = carroP2;
                if (!liberar && secondPlayer != null)
                    SairDoCarroP2(veiculo.SaidaDeEmergencia(HarborBlockout.Spawn));
                else
                {
                    veiculo.StopForBoarding();
                    carroP2 = null;
                    indiceCarroP2 = -1;
                }
            }
            turnoP2?.Cancelar();
            PagarProfissaoP2();
            seguindoProfissaoP2 = false;
            apontamentoP2 = null;
            ultimoEstadoCargaP2 = ultimoEstadoPlantaoP2 = -1;
            avisoProfissaoP2Ate = 0f;
            ApresentarServicoP2(false);
            if (!liberar || turnoP2?.Pendente == true) return;
            turnoP2?.Transporte.Liberar();
            if (pacienteP2 != null) pacienteP2.Release();
            if (profissaoCenaP2 != null) Destroy(profissaoCenaP2.gameObject);
            profissaoCenaP2 = null;
            pacienteP2 = null;
            volumesP2 = null;
            rebocadoP2 = null;
            turnoP2 = null;
        }

        private bool VeiculoLivreParaP2(CostaVehicle veiculo, int indice) =>
            veiculo != null && veiculo.Root.gameObject.activeInHierarchy && !veiculo.Wrecked &&
            !veiculo.FuelBurning && !veiculo.AcrobaciaPendente && veiculo.Speed < 1.5f &&
            veiculo != car && veiculo != vehicleMotion.Vehicle && veiculo != carroEmRetirada && veiculo != RebocadoGuinchoRealSolo &&
            (!encounter.Active || !encounter.ReservesVehicle(indice)) && VeiculoAceitoPorP2(veiculo, indice);

        private static bool VeiculoAceitoPorP2(CostaVehicle veiculo, int indice) =>
            CostaPostosVeiculares.Civil(indice) || (veiculo.VisualStyle is CostaVehicle.Style.Caminhao or
            CostaVehicle.Style.Guincho or CostaVehicle.Style.Ambulancia &&
            CostaVehicle.IndiceServico21(veiculo.VisualStyle, false) == indice);
        private static bool CarroDePassageirosP2(CostaVehicle veiculo, int indice) =>
            veiculo != null && CostaPostosVeiculares.Civil(indice) && !veiculo.IsBike && veiculo.SeatCount > 1;
        private static bool CarroDeEmergenciaP2(CostaVehicle veiculo, int indice) =>
            veiculo != null && (veiculo.VisualStyle == CostaVehicle.Style.Ambulancia &&
                CostaVehicle.IndiceServico21(CostaVehicle.Style.Ambulancia, false) == indice || CarroDePassageirosP2(veiculo, indice));

        private bool TentarEntrarCarroP2(Vector3 origem)
        {
            CostaVehicle melhor = null;
            int indice = -1;
            float menor = 3.25f * 3.25f;
            for (int i = 0; i < cars.Length; ++i)
            {
                CostaVehicle alvo = cars[i];
                if (!VeiculoLivreParaP2(alvo, i)) continue;
                float d2 = (alvo.Root.position - origem).sqrMagnitude;
                if (d2 > menor || !alvo.TryBoard(origem, alvo.Root.position, alvo.Root.rotation, out _, out _)) continue;
                melhor = alvo;
                menor = d2;
                indice = i;
            }
            if (melhor == null || !VeiculoLivreParaP2(melhor, indice)) return false;
            melhor.StopForBoarding();
            carroP2 = melhor;
            indiceCarroP2 = indice;
            secondPlayer.enabled = false;
            secondArsenal.SetVisible(false);
            secondFall = 0f;
            saltoP2 = default;
            velocidadeP2 = Vector3.zero;
            miraAlternadaP2 = false;
            secondYaw = melhor.Root.eulerAngles.y;
            secondPitch = 14f;
            VistaCarroP2(melhor, true);
            effects.Play(CostaEffects.Cue.Mount, .31f);
            return true;
        }

        private void SairDoCarroP2(Vector3 saida)
        {
            var veiculo = carroP2;
            carroP2 = null;
            indiceCarroP2 = -1;
            veiculo?.StopForBoarding();
            secondPlayer.enabled = false;
            secondPlayer.transform.position = saida;
            secondBody.Root.localPosition = Vector3.zero;
            secondBody.Root.rotation = Quaternion.Euler(0f, secondYaw, 0f);
            secondBody.ClearFootContacts();
            secondArsenal.SetVisible(true);
            secondPlayer.enabled = true;
            secondFall = -.8f;
            cameraAPeP2 = default;
            PositionSecondCamera(false, true);
        }

        private void VistaCarroP2(CostaVehicle veiculo, bool cortar = false)
        {
            secondPlayer.transform.position = veiculo.Root.position;
            if(veiculo.IsBike)
            {
                var poseDaMoto=veiculo.PoseOcupanteDaMoto(0);
                secondBody.Root.SetPositionAndRotation(poseDaMoto.Posicao,poseDaMoto.Rotacao);
            }
            else secondBody.Root.SetPositionAndRotation(veiculo.RaizOcupante(0),veiculo.RotacaoCabine);
            secondBody.PosaAoVolante(veiculo);
            var assinatura = AssinaturaDaCamera(veiculo);
            Quaternion rotacao = Quaternion.Euler(secondPitch, secondYaw, 0f);
            float altura = veiculo.VisualStyle == CostaVehicle.Style.Caminhao ? 3.35f :
                veiculo.VisualStyle is CostaVehicle.Style.Guincho or CostaVehicle.Style.Ambulancia ? 2.85f : assinatura.Altura;
            Vector3 pivo = veiculo.Root.position + Vector3.up * altura;
            Vector3 direcao = -(rotacao * Vector3.forward);
            float distancia = altura > 2.7f ? assinatura.Distancia + 1.45f : assinatura.Distancia;
            vistaCarroP2 = SmoothCameraBoom(vistaCarroP2, distancia,
                CameraClearance(pivo, direcao, distancia + CameraWallCushion, veiculo),
                Mathf.Min(Time.deltaTime, .1f), false, cortar);
            secondCamera.transform.SetPositionAndRotation(pivo + direcao * vistaCarroP2, rotacao);
            secondCamera.fieldOfView = FovBaseAtual;
        }

        private void DirigirCarroP2(float delta, bool suspenso)
        {
            suspenso|=!CostaUi.PadValido(secondPad);
            var veiculo = carroP2;
            if (!ProfissoesDaDuplaDisponiveis || veiculo.Wrecked || !veiculo.Root.gameObject.activeInHierarchy)
            {
                hapticsP2.Stop();
                ReiniciarProfissoesP2();
                return;
            }
            if(CostaDanoVeicular.PriorizarSaidaDeIncendio(veiculo.FuelBurning,!suspenso,false,
                !suspenso&&secondPad.buttonWest.wasPressedThisFrame,false))
            {
                hapticsP2.Stop();
                if(veiculo.TryBestExit(-1,out _,out Vector3 emergencial))SairDoCarroP2(emergencial);
                else AvisarProfissaoP2(L("No safe space to exit.","Sem espaço seguro para sair."));
                return;
            }
            Vector2 giro = suspenso ? Vector2.zero : Vector2.Scale(
                ShapeGamepadLook(secondPad.rightStick.ReadUnprocessedValue(), menu.ZonaCameraP2, menu.CurvaCamera), menu.GanhoCameraP2);
            giro=EntradaFinita(giro);
            giro.y = CostaControlesHud.AplicarInversaoY(giro.y, menu.InverterY);
            if (!float.IsFinite(secondYaw)) secondYaw=veiculo.Root.eulerAngles.y;
            if (!float.IsFinite(secondPitch)) secondPitch=12f;
            if (giro.sqrMagnitude > .015f)
            {
                secondYaw += giro.x * 135f * delta;
                secondPitch = Mathf.Clamp(secondPitch - giro.y * 92f * delta, 2f, 55f);
            }
            else if (veiculo.Speed > 1.5f)
                secondYaw = Mathf.LerpAngle(secondYaw, veiculo.Root.eulerAngles.y, 1f - Mathf.Exp(-delta * 3.4f));

            Vector2 comando = suspenso ? Vector2.zero : new(
                Mathf.Clamp(MoldarCaminhadaDoControle(secondPad.leftStick.ReadUnprocessedValue()).x * menu.GanhoDirecaoP2, -1f, 1f),
                secondPad.rightTrigger.ReadValue() - secondPad.leftTrigger.ReadValue());
            comando=EntradaFinita(comando);
            bool frear = suspenso || secondPad.leftShoulder.isPressed;
            bool civil = CostaPostosVeiculares.Civil(indiceCarroP2);
            var condicao = civil ? CostaLedger.EstadoDaFrota(jobs.Account, indiceCarroP2) : default;
            Vector3 anterior = veiculo.Root.position;
            veiculo.AjustarAtritoDePiso(effects, Time.unscaledTime, delta);
            if (veiculo.Drive(comando, frear, elapsed: delta, acrobacias: true, condicao: condicao))
                Physics.SyncTransforms();
            if (civil && veiculo.PercorreuNoDrive)
            {
                Vector3 d = veiculo.Root.position - anterior;
                if (condicao.Rodar(Mathf.Sqrt(d.x * d.x + d.z * d.z), veiculo.Speed, false, veiculo.IsBike, veiculo.Drifting))
                {
                    jobs.Ledger.RegistrarCondicaoVeicular(jobs.Account, indiceCarroP2, condicao);
                    if (Time.unscaledTime >= proximaGravacaoVeicular)
                    {
                        proximaGravacaoVeicular = Time.unscaledTime +
                            (jobs.Ledger.IniciarGravacaoDeRodagem() ? 18f : 1f);
                    }
                }
            }
            if (veiculo.DriveObstacle != null)
            {
                float impacto = veiculo.ImpactNormalSpeed;
                veiculo.AvaliarIncendioPorImpacto(impacto);
                if (impacto > 2.6f)
                {
                    effects.VehicleContact(veiculo, impacto);
                    if (!suspenso && menu.VibracaoColisao)
                        hapticsP2.Colisao(impacto, impacto * .6f, menu.GanhoVibracaoChoque);
                }
            }
            if (!suspenso && Application.isFocused && Time.timeScale > 0f)
            {
                float motorP2 = Mathf.Clamp01(.28f * Mathf.Abs(comando.y) + .72f * veiculo.Speed / Mathf.Max(1f, veiculo.TopSpeed));
                float derrapeP2 = menu.VibracaoAderencia
                    ? Mathf.InverseLerp(2f, 13f, Mathf.Abs(veiculo.Slip)) * Mathf.InverseLerp(4f, 13f, veiculo.Speed) * menu.GanhoVibracaoPiso
                    : 0f;
                hapticsP2.Update(secondPad, secondHealth, menu.IntensidadeVibracao, motorP2 * menu.GanhoVibracaoMotor,
                    false, derrapeP2, allowMobile: false, ganhoDeImpacto: menu.GanhoVibracaoChoque);
            }
            else
                hapticsP2.Stop();
            livingWorld?.ReagirAVeiculo(veiculo);
            VistaCarroP2(veiculo);

            bool usar = !suspenso && secondPad.buttonWest.wasPressedThisFrame;
            if (AtualizarProfissaoP2(delta, usar, apoiado: false) || !usar) return;
            if (veiculo.TryBestExit(-1, out _, out Vector3 saida))
                SairDoCarroP2(saida);
            else AvisarProfissaoP2(L("No safe space to exit.", "Sem espaço seguro para sair."));
        }

        private int PostoProfissaoP2(Vector3 ponto)
        {
            var transporte = CostaSideJobs.AtStand(ponto);
            if (transporte == CostaSideJobs.JobType.Taxi) return Tipo.Taxi;
            if (transporte == CostaSideJobs.JobType.Delivery) return Tipo.Entrega;
            if (transporte == CostaSideJobs.JobType.PrivateDriver) return Tipo.Particular;
            for (int i = 0; i < CostaCargas21.Rotas.Length; i++)
                if (CostaCargas21.Perto(ponto, CostaCargas21.Rotas[i].Base, CostaCargas21.RaioDaBase))
                    return i == CostaCargas21.Frete ? Tipo.Frete : Tipo.Guincho;
            if (CostaServicos21.RegiaoDaOficina(ponto) >= 0) return Tipo.Mecanica;
            return CostaServicos21.NaBaseDoHospital(ponto) ? Tipo.Emergencia : -1;
        }

        private bool AtualizarProfissaoP2(float delta, bool acao, bool apoiado)
        {
            if (!ProfissoesDaDuplaDisponiveis)
            {
                if (turnoP2?.Ativo == true) ReiniciarProfissoesP2();
                return false;
            }
            bool controleAtivo=!entradaP2Suspensa&&CostaUi.PadValido(secondPad);
            acao&=controleAtivo;
            var veiculo = carroP2;
            Vector3 ponto = veiculo != null ? veiculo.Root.position : secondPlayer.transform.position;
            bool dirigindo = veiculo != null && !veiculo.Wrecked && !veiculo.FuelBurning && !veiculo.AcrobaciaPendente;
            bool taxi = dirigindo && CarroDePassageirosP2(veiculo, indiceCarroP2);
            float velocidade = veiculo?.SignedSpeed ?? 0f, rumo = veiculo?.Root.eulerAngles.y ?? 0f;
            Vector2 dano = veiculo?.Damage ?? default;
            float agora = Time.time;

            if (turnoP2?.Ativo == true)
            {
                if(controleAtivo&&secondPad.buttonEast.wasPressedThisFrame&&!turnoP2.Pendente)
                {
                    turnoP2.Cancelar();
                    apontamentoP2 = null;
                    ApresentarServicoP2(false);
                    AvisarProfissaoP2(L("Player 2 shift ended.", "Turno do jogador 2 encerrado."));
                    return acao;
                }
                var retorno = turnoP2.Simular(jobs.Account, delta, agora, indiceCarroP2, dirigindo, taxi, apoiado,
                    ponto, rumo, velocidade, dano.x + dano.y, veiculo);
                if (retorno.Aviso != CostaSideJobs.Notice.None)
                {
                    AvisarProfissaoP2(turnoP2.Transporte.AvisoNoSolo(retorno.Aviso, retorno.Valor));
                    if (retorno.Aviso == CostaSideJobs.Notice.Paid)
                        effects.Play(CostaEffects.Cue.Reward, .42f);
                }
                if (acao && dirigindo && turnoP2.Interagir(indiceCarroP2, ponto, rumo, velocidade, agora))
                {
                    ApresentarServicoP2(true);
                    return true;
                }
                var estadoCarga = (int)turnoP2.Carga.Estado;
                var estadoPlantao = (int)turnoP2.Plantao.Estado;
                if (estadoCarga == (int)FaseCarga.Falhou && ultimoEstadoCargaP2 != estadoCarga ||
                    estadoPlantao == (int)FaseServico.Falhou && ultimoEstadoPlantaoP2 != estadoPlantao)
                    AvisarProfissaoP2(L("P2 · Contract failed.", "P2 · Serviço não concluído."));
                ultimoEstadoCargaP2 = estadoCarga;
                ultimoEstadoPlantaoP2 = estadoPlantao;
                ApresentarServicoP2(true);
                return false;
            }

            // Sem turno, não ler dpad de aparelho desconectado ou
            // suspenso. Com turno, a simulação acima continua sem comandos.
            if(!controleAtivo)return false;
            int direcao = secondPad.dpad.left.wasPressedThisFrame ? -1 : secondPad.dpad.right.wasPressedThisFrame ? 1 : 0;
            if (direcao != 0)
            {
                orientacaoP2 = Tipo.Proximo(orientacaoP2, direcao);
                seguindoProfissaoP2 = true;
            }
            else if (secondPad.dpad.up.wasPressedThisFrame)
                seguindoProfissaoP2 = !seguindoProfissaoP2;
            apontamentoP2 = seguindoProfissaoP2 ? Tipo.Base(orientacaoP2) : null;
            if (!acao || !(dirigindo || apoiado) || lojaP2 >= 0) return false;
            int tipo = PostoProfissaoP2(ponto);
            if (tipo < 0 || !dirigindo && tipo != Tipo.Entrega) return false;
            PrepararProfissaoP2();
            if (!turnoP2.Iniciar(tipo, jobs.Ledger, jobs.Account, indiceCarroP2,
                tipo == Tipo.Emergencia ? CarroDeEmergenciaP2(veiculo, indiceCarroP2) : taxi,
                dirigindo, ponto, velocidade, dano.x + dano.y, agora))
            {
                // Um carro que não atende o posto pode sair normalmente com X.
                AvisarProfissaoP2(L("Check the required vehicle and stop at the job post.",
                    "Confira o veículo exigido e pare no posto."));
                return false;
            }
            seguindoProfissaoP2 = false;
            apontamentoP2 = null;
            ultimoEstadoCargaP2 = ultimoEstadoPlantaoP2 = -1;
            AvisarProfissaoP2(L("Player 2 shift started.", "Turno do jogador 2 iniciado."));
            ApresentarServicoP2(true);
            return true;
        }

        private void ApresentarServicoP2(bool exibir)
        {
            if (turnoP2 == null) return;
            if (exibir) turnoP2.Transporte.Present();
            var plantao = turnoP2.Plantao;
            bool socorro = exibir && plantao.Estado == FaseServico.EmCurso && plantao.Tipo == CostaServicos21.Emergencia &&
                secondPlayer != null && (plantao.Etapa >= 2 ? carroP2 != null :
                    (secondPlayer.transform.position - CostaServicos21.Paciente(plantao.Rota)).sqrMagnitude < 80f * 80f);
            if (socorro && pacienteP2 == null)
                pacienteP2 = harbor.Person("Paciente · jogador 2", profissaoCenaP2,
                    CostaServicos21.Paciente(plantao.Rota), HarborBlockout.Mint);
            if (pacienteP2 != null)
            {
                if (pacienteP2.Root.gameObject.activeSelf != socorro) pacienteP2.Root.gameObject.SetActive(socorro);
                if (socorro && plantao.Etapa >= 2)
                {
                    pacienteP2.Root.SetPositionAndRotation(carroP2.RaizOcupante(1), carroP2.RotacaoCabine);
                    pacienteP2.Passageiro(carroP2);
                }
                else if (socorro)
                {
                    pacienteP2.Root.position = CostaServicos21.Paciente(plantao.Rota);
                    pacienteP2.Animate(HarborCharacter.Motion.Idle);
                }
            }

            var carga = turnoP2.Carga;
            bool transportar = exibir && carroP2 != null && carga.Estado is >= FaseCarga.Transporte and <= FaseCarga.Conferir;
            bool frete = transportar && carga.Id == CostaCargas21.Frete;
            if (frete && volumesP2 == null)
            {
                volumesP2 = new GameObject("Volumes · jogador 2").transform;
                volumesP2.SetParent(profissaoCenaP2, false);
                for (int lado = -1; lado <= 1; lado += 2)
                    harbor.Part(volumesP2, PrimitiveType.Cube, "Embalagem",
                        new(lado * .29f, .23f, 0f), new(.49f, .46f, .52f), HarborBlockout.Amber);
            }
            if (volumesP2 != null)
            {
                if (volumesP2.gameObject.activeSelf != frete) volumesP2.gameObject.SetActive(frete);
                if (frete)
                {
                    Vector3 encaixe = carroP2.VisualStyle == CostaVehicle.Style.Caminhao ?
                        new Vector3(0f, 1.21f, -1.30f) : new Vector3(0f, 1.71f, -.63f);
                    volumesP2.SetPositionAndRotation(carroP2.Root.TransformPoint(encaixe), carroP2.Root.rotation);
                }
            }

            bool guincho = exibir && carga.Ativo && carga.Id == CostaCargas21.Guincho;
            if (guincho)
            {
                var rota = CostaCargas21.Rotas[carga.Id];
                Vector3 estacionado = rota.Coleta + Vector3.forward * 5.75f;
                rebocadoP2 ??= new CostaVehicle(harbor, profissaoCenaP2, estacionado, rota.Rumo, HarborBlockout.Mint,
                    style: CostaVehicle.Style.Compact, traffic: true, preview: true);
                if (!rebocadoP2.Root.gameObject.activeSelf) rebocadoP2.Root.gameObject.SetActive(true);
                Vector3 alvo = transportar ? carroP2.Root.TransformPoint(new Vector3(0f, .12f, -5.6f)) : estacionado;
                rebocadoP2.ApplyNetwork(alvo, transportar ? carroP2.Root.eulerAngles.y : rota.Rumo, transportar ? carroP2.SignedSpeed : 0f,
                    snap: !transportar);
            }
            else if (rebocadoP2 != null && rebocadoP2.Root.gameObject.activeSelf)
                rebocadoP2.Root.gameObject.SetActive(false);
        }

        private string EstadoProfissaoP2()
        {
            if (carroP2?.FuelBurning == true) return AvisoDeIncendio(carroP2, segundo: true);
            if(!ProfissoesDaDuplaDisponiveis)return AvisoDeAvariaRecente(segundo:true);
            if (Time.unscaledTime < avisoProfissaoP2Ate) return avisoProfissaoP2;
            if (turnoP2?.Pendente == true) return L("P2 · Saving payment…", "P2 · Gravando pagamento…");
            if (turnoP2?.Transporte.Active == true) return turnoP2.Transporte.HudStatus;
            if (turnoP2?.Carga.Ativo == true)
            {
                var vista = turnoP2.VistaCarga(Time.time);
                bool reboque = vista.id == CostaCargas21.Guincho;
                var chave = (vista.id, vista.f * 4 + vista.g, Portuguese);
                if (chave == chaveRotaP2) return textoRotaP2;
                chaveRotaP2 = chave;
                return textoRotaP2 = (FaseCarga)vista.f switch
                {
                    FaseCarga.Coleta => reboque ? L("Reach the car · X Couple", "Chegue ao carro · X Acoplar") :
                        L("Reach pickup · X Load", "Chegue à coleta · X Carregar"),
                    FaseCarga.Preparar => L("Hold position", "Mantenha o carro parado"),
                    FaseCarga.Transporte => L($"Pass checkpoint {vista.g + 1}/2", $"Passe pelo ponto {vista.g + 1}/2"),
                    FaseCarga.Entrega => L("Align at destination · X Deliver", "Alinhe no destino · X Entregar"),
                    _ => L("Stay parked for inspection", "Fique parado para a conferência")
                };
            }
            if (turnoP2?.Plantao.Estado == FaseServico.EmCurso)
            {
                int etapa = turnoP2.Plantao.Etapa;
                return turnoP2.Plantao.Tipo == CostaServicos21.Mecanica
                    ? etapa is 1 or 2 ? L("Drive through the inspection checkpoint", "Passe pelo ponto de inspeção") :
                        etapa == 0 ? L("X · Inspect at bay B", "X · Inspecionar na vaga B") :
                        L("X · Sign off at bay B", "X · Finalizar na vaga B")
                    : etapa == 0 ? L("X · Assess the patient", "X · Avaliar paciente") :
                        etapa == 1 ? L("X · Assist patient aboard", "X · Embarcar paciente") : L("X · Deliver at hospital", "X · Entregar ao hospital");
            }
            string avaria=AvisoDeAvariaRecente(segundo:true);
            if(avaria.Length>0)return avaria;
            Vector3 ponto = carroP2 != null ? carroP2.Root.position : secondPlayer.transform.position;
            int posto = PostoProfissaoP2(ponto);
            if (posto >= 0 && (carroP2 != null || posto == Tipo.Entrega))
                return L("X · Start ", "X · Iniciar ") + NomeProfissao21(posto);
            if (seguindoProfissaoP2) return NomeProfissao21(orientacaoP2);
            return carroP2 == null ? L("D-pad ↑ Guide · X Enter vehicle", "Direcional ↑ Guia · X Entrar no carro") :
                L("RT Accelerate · LT Reverse · LB Brake", "RT Acelerar · LT Ré · LB Freio");
        }

        private void DesenharProfissaoP2(Rect vista)
        {
            string texto = EstadoProfissaoP2();
            if (texto.Length == 0 || vista.width < 120 || vista.height < 100) return;
            oficioP2Style ??= new GUIStyle(GUI.skin.label)
            {
                clipping = TextClipping.Clip, wordWrap = true, alignment = TextAnchor.MiddleCenter
            };
            oficioP2Style.normal.textColor = carroP2?.FuelBurning == true ? new Color(1f,.90f,.80f) : Color.white;
            oficioP2Style.fontSize = vista.height >= 320f && vista.width > 360f ? 15 : 12;
            bool incendio = carroP2?.FuelBurning == true;
            bool gestor = !incendio && turnoP2?.Ativo == true;
            float segundos = gestor ? (turnoP2.Transporte.Active ? turnoP2.Transporte.Timer :
                turnoP2.Carga.Ativo ? turnoP2.VistaCarga(Time.time).s :
                turnoP2.Plantao.Estado == FaseServico.EmCurso ? turnoP2.VistaPlantao(Time.time).s : -1f) : -1f;
            var dica = incendio ? L("X · Exit", "X · Sair") : gestor ? (segundos >= 0f ? L($"{Mathf.CeilToInt(segundos)}s · B End shift", $"{Mathf.CeilToInt(segundos)}s · B Encerrar turno") : "") :
                seguindoProfissaoP2 ? L("← → Choose · ↑ Hide", "← → Escolher · ↑ Ocultar") : carroP2 != null ? L("X · Exit", "X · Sair") : "";
            float largura = Mathf.Min(vista.width - 20f, 400f);
            Rect caixa = new(vista.center.x - largura / 2f,
                CostaFaixasHud.TopoCartaoLocal(Screen.height - vista.yMin, vista.height, 47f), largura, 47f);
            Color antes = GUI.color;
            GUI.color = new Color(.035f, .065f, .075f, .94f);
            GUI.DrawTexture(caixa, Texture2D.whiteTexture);
            GUI.color = antes;
            GUI.Label(new Rect(caixa.x + 5f, caixa.y, caixa.width - 10f, dica.Length > 0 ? 27f : caixa.height), texto, oficioP2Style);
            if (dica.Length > 0)
                GUI.Label(new Rect(caixa.x + 5f, caixa.y + 26f, caixa.width - 10f, 19f), dica, oficioP2Style);
        }
    }
}
