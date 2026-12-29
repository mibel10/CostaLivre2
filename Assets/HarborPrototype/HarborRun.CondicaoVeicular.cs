using UnityEngine;
using static CostaLivre.CostaText;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaVehicle carroDoSensorDeRe;
        private CostaConducao.SensorDeRe sensorDeRe;
        private CostaConducao.RitmoDoEstacionamento ritmoDoEstacionamento;
        private (int Distancia, int Lado, bool Pt) chaveSensorDeRe;
        private string textoSensorDeRe;

        private void LimparSensorDeRe()
        {
            carroDoSensorDeRe = null;
            sensorDeRe = default;
        }

        private void AtualizarSensorDeRe(CostaVehicle veiculo, float acelerador, bool freando)
        {
            if (carroDoSensorDeRe != veiculo)
            {
                LimparSensorDeRe();
                carroDoSensorDeRe = veiculo;
            }
            int lado = veiculo != null && !veiculo.IsBike && !veiculo.Wrecked && !veiculo.FuelBurning ?
                CostaConducao.LadoDoSensor(veiculo.SignedSpeed, acelerador, freando,
                    ContextoDasViagens && !pursuit && wantedLevel == 0 && !TreinoVeicularAtivo) : 0;
            float agora=Time.unscaledTime;
            if (sensorDeRe.Amostrar(agora, lado))
            {
                var leitura=veiculo.ObstaculoDeManobra(lado);
                sensorDeRe.Medir(leitura.Distancia,leitura.Confiavel);
            }
            int distancia=sensorDeRe.Ler(agora);
            // O aviso sonoro é exclusivamente do manobrista solo, com a
            // leitura real e fresca do sensor. Não envia nada pela rede.
            if(distancia is >=1 and <=20 && ritmoDoEstacionamento.Tocar(agora,lado,distancia,
                menu.AvisoSonoroEstacionamento && ContextoDasViagens && !pursuit && wantedLevel==0 && !TreinoVeicularAtivo &&
                !RachaEmCurso && !TemProfissaoAtiva && !inMenu && overlay==FieldOverlay.None &&
                CanUseDrivingControls && !pausedForFocus && !aplicativoSuspenso && Application.isFocused))
                effects?.PlayWithPitch(Cue.Estacionamento,.17f,lado<0?1f:.88f);
        }

        private string AvisoSensorDeRe(out bool urgente)
        {
            urgente = false;
            if (car == null || carroDoSensorDeRe != car || car.Wrecked || car.FuelBurning ||
                car.IsBike || !CanUseDrivingControls || inMenu || vehicleMotion.Active ||
                overlay != FieldOverlay.None)
                return "";
            int distancia = sensorDeRe.Ler(Time.unscaledTime);
            if(distancia==CostaConducao.SensorDeRe.LeituraIncompleta)
                return L("Parking sensor unavailable · Check surroundings", "Sensor sem leitura · Confira ao redor");
            if (distancia < 0) return "";
            urgente = CostaConducao.SensorUrgente(distancia);
            var chave = (distancia, sensorDeRe.Lado, Portuguese);
            if (textoSensorDeRe == null || chaveSensorDeRe != chave)
            {
                chaveSensorDeRe = chave;
                string medida = distancia <= 1 ? L("≤0.1 m", "≤0,1 m") :
                    "~" + (distancia / 10f).ToString("0.0", Portuguese ?
                        System.Globalization.CultureInfo.GetCultureInfo("pt-BR") : System.Globalization.CultureInfo.InvariantCulture) + " m";
                textoSensorDeRe = sensorDeRe.Lado < 0 ? L($"Reverse · obstacle {medida}", $"Ré · obstáculo {medida}") :
                    L($"Front · obstacle {medida}", $"Frente · obstáculo {medida}");
            }
            return textoSensorDeRe;
        }

        private CostaVehicle condicaoVeiculoConsultado;
        private int condicaoIndice = -1;
        private float proximaGravacaoVeicular;
        private int combustivelHud = -1, desgasteHud = -1;
        private bool idiomaCondicao;
        private int faixaDoCombustivelHud = -1, servicoSugeridoHud = -2;
        private System.Action marcarPostoDaReserva;
        private string condicaoHud = "";
        private (int Preco, bool Manutencao, int Parcial, bool Pt) chaveDaCotacaoVeicular;
        private string textoDaCotacaoVeicular;

        private CostaCondicaoVeicular.Viagem[] viagensDaGaragem;
        private CostaLedger.Account contaDasViagens;
        private int slotDasViagens=-1;

        private bool ContextoDasViagens => IsSinglePlayer && secondPlayer==null && !session.Online &&
            CampanhaPrincipalPausada && jobs?.Account!=null && !trocandoSlot;

        private bool DonoDasViagens => ReferenceEquals(contaDasViagens,jobs?.Account) &&
            slotDasViagens==CostaSlots.Atual;

        private void RegistrarViagemDaGaragem(int indice,float metros,float velocidade,float antes,float depois,bool eco)
        {
            if (!ContextoDasViagens || (uint)indice>=CostaVehicle.GarageSize ||
                !PossuiNaColecao(jobs.Account.OwnedVehiclesMask,indice)) return;
            if (!DonoDasViagens)
            {
                contaDasViagens=jobs.Account;
                slotDasViagens=CostaSlots.Atual;
                if (viagensDaGaragem!=null) System.Array.Clear(viagensDaGaragem,0,viagensDaGaragem.Length);
            }
            viagensDaGaragem ??= new CostaCondicaoVeicular.Viagem[CostaVehicle.GarageSize];
            ref var viagem = ref viagensDaGaragem[indice];
            int anterior=viagem.MarcoEconomico;
            if(!viagem.Registrar(metros,velocidade,antes,depois,eco))return;
            int marco=viagem.MarcoEconomico;
            if(marco>anterior && !RachaEmCurso && !TemProfissaoAtiva && !pursuit && wantedLevel==0 &&
                !TreinoVeicularAtivo && !car.FuelBurning && !car.Wrecked)
                ShowWorldNotice(L($"Eco drive · {marco} m accumulated!",$"Condução eco · {marco} m acumulados!"));
        }

        private bool PodeZerarViagem(int indice) => ContextoDasViagens && DonoDasViagens &&
            viagensDaGaragem != null && (uint)indice < (uint)viagensDaGaragem.Length &&
            PossuiNaColecao(jobs.Account.OwnedVehiclesMask, indice) && viagensDaGaragem[indice].TemLeitura;

        private void ZerarViagemSelecionada(int indice)
        {
            if (!PodeZerarViagem(indice) || !CostaCondicaoVeicular.ZerarViagem(viagensDaGaragem, indice)) return;
            dealerMessage = L("Trip reset. Odometer and fuel kept.", "Viagem zerada. Odômetro e tanque mantidos.");
        }

        private (int Indice,int Total,int Sessao,int Velocidade,bool Pt) chaveDaViagem;
        private string textoDaViagem;

        private string ResumoDaViagemDaGaragem(int indice)
        {
            if (!ContextoDasViagens || !PossuiNaColecao(jobs.Account.OwnedVehiclesMask,indice)) return null;
            var viagem = DonoDasViagens && viagensDaGaragem != null &&
                (uint)indice < (uint)viagensDaGaragem.Length ? viagensDaGaragem[indice] : default;
            double odometro = CostaLedger.EstadoDaFrota(jobs.Account,indice).odometroMetros;
            int metrosTotais = CostaCondicaoVeicular.MetrosNoMostrador(odometro);
            int unidade = CostaCondicaoVeicular.MetrosNoMostrador(viagem.Metros);
            int pico=Mathf.RoundToInt(viagem.PicoKmH);
            var chave=(indice,metrosTotais,unidade,pico,Portuguese);
            if (textoDaViagem==null || chaveDaViagem!=chave)
            {
                chaveDaViagem=chave;
                string Mostrar(int metros) => metros < 1000 ? metros+" m" : $"{metros/1000d:0.0} km";
                string distancia = Mostrar(unidade), total = Mostrar(metrosTotais);
                if (!viagem.TemLeitura)
                    textoDaViagem = L($"Odometer: {total}", $"Odômetro: {total}");
                else
                    textoDaViagem = L($"Total {total} · Trip {distancia} · Max {pico} km/h",
                        $"Total {total} · Sessão {distancia} · Pico {pico} km/h");
            }
            return textoDaViagem;
        }

        private (int Indice, int Metros, int Eco, int Marco, bool SemCombustivel, bool Pt) chaveDaAutonomia;
        private string textoDaAutonomia;

        private string ResumoDaAutonomiaDaGaragem(int indice)
        {
            if (!ContextoDasViagens || !DonoDasViagens || viagensDaGaragem == null ||
                (uint)indice >= (uint)viagensDaGaragem.Length ||
                !PossuiNaColecao(jobs.Account.OwnedVehiclesMask, indice)) return null;
            float tanque = CostaLedger.EstadoDaFrota(jobs.Account, indice).Combustivel;
            var viagem=viagensDaGaragem[indice];
            int estimativa=viagem.AutonomiaEstimada(tanque),eco=viagem.PercentualEco,marco=viagem.MarcoEconomico;
            if(estimativa<0&&eco<0)return null;
            var chave = (indice, estimativa, eco, marco, tanque == 0f, Portuguese);
            if (textoDaAutonomia == null || chaveDaAutonomia != chave)
            {
                chaveDaAutonomia = chave;
                string alcance = estimativa == 0 && tanque > 0f ? "<100 m" :
                    estimativa < 1000 ? estimativa + " m" : $"{estimativa / 1000d:0.0} km";
                textoDaAutonomia = estimativa>=0?L("Range ", "Autonomia ")+(estimativa>0?"~":"")+alcance:"";
                if(eco>=0)
                {
                    if(textoDaAutonomia.Length>0)textoDaAutonomia+=" · ";
                    textoDaAutonomia+=$"Eco {eco}%";
                    if(estimativa<0)
                    {
                        int proximo=CostaCondicaoVeicular.ProximoMarcoEco(viagem.MetrosEco);
                        textoDaAutonomia+=proximo>0?L($" · Goal {proximo} m",$" · Meta {proximo} m"):L(" · Max goal reached"," · Meta final atingida");
                    }
                }
            }
            return textoDaAutonomia;
        }

        private (int Meta,bool Pt) chaveDaMetaEco;
        private string textoDaMetaEco;
        private string DicaDaMetaEco(int indice)
        {
            if(!ContextoDasViagens||!PossuiNaColecao(jobs.Account.OwnedVehiclesMask,indice))return null;
            double metros=DonoDasViagens&&viagensDaGaragem!=null&&(uint)indice<(uint)viagensDaGaragem.Length?
                viagensDaGaragem[indice].MetrosEco:0d;
            int meta=CostaCondicaoVeicular.ProximoMarcoEco(metros);
            var chave=(meta,Portuguese);
            if(textoDaMetaEco==null||chaveDaMetaEco!=chave)
            {
                chaveDaMetaEco=chave;
                textoDaMetaEco=L("Eco: ≤50 km/h, no boost, drift or impacts","Eco: ≤50 km/h, sem nitro, deriva ou impacto")+
                    (meta>0?L($" · Goal {meta} m",$" · Meta {meta} m"):L(" · All goals met"," · Metas atingidas"));
            }
            return textoDaMetaEco;
        }

        private int IndiceCivilDaCondicao()
        {
            if (condicaoVeiculoConsultado == car)
                return condicaoIndice;
            condicaoVeiculoConsultado = car;
            int i = car != null ? System.Array.IndexOf(cars, car) : -1;
            condicaoIndice = CostaPostosVeiculares.Civil(i) ? i : -1;
            return condicaoIndice;
        }

        private bool CondicaoVeicularAtiva =>
            CanUseDrivingControls && (session.Online ? session.TemCondicaoVeicular : CampanhaPrincipalPausada &&
                !UsandoPlanoSolo && !AberturaAtiva && !tutorialDaBalsaAtivo && !FreteAtivo &&
                IndiceCivilDaCondicao() >= 0);

        private CostaCondicaoVeicular.Estado CondicaoAtualDoVeiculo() => CondicaoVeicularAtiva
            ? session.Online ? session.CondicaoDoPiloto : CostaLedger.EstadoDaFrota(jobs.Account, IndiceCivilDaCondicao())
            : default;

        private void RegistrarRodagemSolo(CostaCondicaoVeicular.Estado estado, Vector3 anterior)
        {
            if (!car.PercorreuNoDrive) return;
            Vector3 deslocamento = car.Root.position - anterior;
            float metros = Mathf.Sqrt(deslocamento.x * deslocamento.x + deslocamento.z * deslocamento.z);
            if (metros < .0001f) return;
            int indice=IndiceCivilDaCondicao();
            float antes = estado.combustivelConsumido;
            bool mudou = estado.Rodar(metros, car.Speed, car.NitroActive, car.IsBike, car.Drifting);
            int marcoNovo = 0;
            if (ContextoDasViagens && PossuiNaColecao(jobs.Account.OwnedVehiclesMask, indice))
            {
                int marcoAnterior = CostaCondicaoVeicular.MarcoDaRodagem(estado.odometroMetros);
                if (estado.RegistrarOdometro(metros, car.Speed))
                {
                    mudou = true;
                    int marco = CostaCondicaoVeicular.MarcoDaRodagem(estado.odometroMetros);
                    if (marco > marcoAnterior) marcoNovo = marco;
                }
            }
            bool eco=CostaCondicaoVeicular.TrechoEconomico(car.SignedSpeed,car.NitroActive,car.Drifting,
                car.DriveObstacle!=null&&car.ImpactNormalSpeed>.40f);
            RegistrarViagemDaGaragem(indice, metros, car.Speed, antes, estado.combustivelConsumido,eco);
            if (!mudou) return;
            jobs.Ledger.RegistrarCondicaoVeicular(jobs.Account, indice, estado);
            if (marcoNovo > 0 && !RachaEmCurso && !TemProfissaoAtiva && !pursuit && wantedLevel == 0 &&
                !car.FuelBurning && !car.Wrecked && CostaDealership.FindListing(indice, out var modelo) &&
                CostaCondicaoVeicular.MarcoDaRodagem(CostaLedger.EstadoDaFrota(jobs.Account, indice).odometroMetros) >= marcoNovo)
                ShowWorldNotice(L($"{modelo.Name} · {marcoNovo} km milestone!", $"{modelo.Name} · Marco de {marcoNovo} km!"));
            if (Time.unscaledTime < proximaGravacaoVeicular) return;
            proximaGravacaoVeicular = Time.unscaledTime + (jobs.Ledger.IniciarGravacaoDeRodagem() ? 18f : 1f);
        }

        private string ResumoCondicaoVeicular()
        {
            if (!CondicaoVeicularAtiva) return "";
            var estado = CondicaoAtualDoVeiculo();
            int tanque = Mathf.RoundToInt(estado.Combustivel * 100f);
            int desgaste = Mathf.RoundToInt(estado.desgaste * 100f);
            int faixa = estado.FaixaDoCombustivel, servico = estado.ServicoSugerido;
            if (combustivelHud != tanque || desgasteHud != desgaste || faixaDoCombustivelHud != faixa ||
                servicoSugeridoHud != servico || idiomaCondicao != Portuguese)
            {
                faixaDoCombustivelHud = faixa;
                servicoSugeridoHud = servico;
                combustivelHud = tanque;
                desgasteHud = desgaste;
                idiomaCondicao = Portuguese;
                condicaoHud = faixa == 2
                    ? L($"Fuel {tanque}% · Wear {desgaste}% · Limp mode", $"Combustível {tanque}% · Desgaste {desgaste}% · Marcha de emergência")
                    : faixa == 1
                        ? L($"Fuel {tanque}% · Wear {desgaste}% · Reserve", $"Combustível {tanque}% · Desgaste {desgaste}% · Reserva")
                        : servico == 1
                            ? L($"Fuel {tanque}% · Wear {desgaste}% · Service advised", $"Combustível {tanque}% · Desgaste {desgaste}% · Revisão")
                            : L($"Fuel {tanque}% · Wear {desgaste}%", $"Combustível {tanque}% · Desgaste {desgaste}%");
            }
            return condicaoHud;
        }

        private bool ContextoRotaDePosto => IsSinglePlayer && secondPlayer == null && overlay == FieldOverlay.Map &&
            !trocandoSlot && !inMenu && !vehicleMotion.Active && CondicaoVeicularAtiva &&
            car != null && !car.Wrecked && !car.FuelBurning && !car.AcrobaciaPendente &&
            !pursuit && wantedLevel == 0 && cityMap != null && !cityMap.Waypoint.HasValue;

        private (System.Action acao,bool manutencao) ControlesRotaDePosto(bool temObjetivo)
        {
            if (temObjetivo || !ContextoRotaDePosto) return default;
            int servico = CondicaoAtualDoVeiculo().ServicoSugerido;
            return servico < 0 ? default : (marcarPostoDaReserva ??= MarcarPostoDaReserva, servico == 1);
        }

        private void MarcarPostoDaReserva()
        {
            if (!ContextoRotaDePosto) return;
            var rota = RotaVisualDaPartida(null);
            if (rota.Obrigatorio.HasValue || rota.Missao.HasValue) return;
            int servico = CondicaoAtualDoVeiculo().ServicoSugerido;
            if (servico < 0 || !CostaPostosVeiculares.MaisProximo(car.Root.position, out Vector3 ponto, servico == 1)) return;
            cityMap.Marcar(ponto);
        }

        private bool PodeAbastecerParcial => IsSinglePlayer && secondPlayer == null && !session.Online;

        private bool CotarServicoDoVeiculo(out bool manutencao, out int preco, out int parcial)
        {
            preco = 0;
            parcial = -1;
            manutencao = false;
            if (!CondicaoVeicularAtiva || vehicleMotion.Active || car.Wrecked || car.FuelBurning ||
                car.AcrobaciaPendente) return false;
            float velocidade = car.Speed;
            if (!float.IsFinite(velocidade) || Mathf.Abs(velocidade) > CostaCondicaoVeicular.VelocidadeDeServico) return false;
            Vector3 posicao = car.Root.position;
            var estado = CondicaoAtualDoVeiculo();
            if (CostaPostosVeiculares.Cotar(posicao, velocidade, false, estado, out preco))
            {
                if (PodeAbastecerParcial && estado.CotarAbastecimentoParcial(jobs.Credits, out int custo, out var tanque))
                {
                    preco = custo;
                    parcial = Mathf.RoundToInt(tanque.Combustivel * 100f);
                }
                return true;
            }
            manutencao = true;
            return CostaPostosVeiculares.Cotar(posicao, velocidade, true, estado, out preco);
        }

        private bool NaLavagemDaGaragem()
        {
            if(!Application.isFocused||inMenu||overlay!=FieldOverlay.None||trocandoSlot||
                !IsSinglePlayer||secondPlayer!=null||!PodeFazerServico21||TemProfissaoAtiva||pursuit||wantedLevel!=0||
                !CondicaoVeicularAtiva||vehicleMotion.Active||car.Wrecked||car.FuelBurning||
                car.AcrobaciaPendente||!car.PodeLavarPintura)return false;
            int indice=IndiceCivilDaCondicao();
            return indice>=0&&(CurrentOwnedVehicles&(1L<<indice))!=0&&
                CostaPostosVeiculares.NoPontoLavagem(car.Root.position,car.Speed);
        }

        private string PromptServicoVeicular(string use)
        {
            if(NaLavagemDaGaragem())return textoConducao.Acao(use,L("R2 · Wash paint · Free","R2 · Lavar pintura · Grátis"));
            if (!CotarServicoDoVeiculo(out bool manutencao, out int preco, out int parcial)) return "";
            var cotacao = (Preco: preco, Manutencao: manutencao, Parcial: parcial, Pt: Portuguese);
            if (textoDaCotacaoVeicular == null || chaveDaCotacaoVeicular != cotacao)
            {
                chaveDaCotacaoVeicular = cotacao;
                string acao = manutencao ? L("Service · ", "Fazer revisão · ") : L("Refuel · ", "Abastecer · ");
                textoDaCotacaoVeicular = parcial >= 0
                    ? L($"Partial refuel · {Money(preco)} · Tank to {parcial}%",
                        $"Abastecer parcial · {Money(preco)} · Tanque até {parcial}%")
                    : acao + Money(preco);
            }
            return textoConducao.Acao(use, textoDaCotacaoVeicular);
        }

        private bool UsarServicoDoVeiculo()
        {
            if(NaLavagemDaGaragem())
            {
                bool lavou=car.LavarPintura();
                ShowWorldNotice(lavou?L("Paint washed · Cosmetic only","Pintura lavada · Só visual"):
                    L("Wash unavailable for this model","Lavagem indisponível neste modelo"));
                return true;
            }
            if (!CotarServicoDoVeiculo(out bool manutencao, out int preco, out _)) return false;
            if (session.Online)
                session.PedirServicoVeicular(manutencao);
            else if (jobs.Ledger.ComprarServicoVeicular(jobs.Account, IndiceCivilDaCondicao(),
                CondicaoAtualDoVeiculo(), manutencao, 0, out var pronto, permitirParcialSolo: PodeAbastecerParcial))
            {
                effects.Play(Cue.Purchase, .30f);
                int percentual = Mathf.RoundToInt((manutencao ? pronto.desgaste : pronto.Combustivel) * 100f);
                ShowWorldNotice(manutencao
                    ? L($"Serviced · Wear {percentual}%", $"Revisão feita · Desgaste {percentual}%")
                    : L($"Refueled · Tank {percentual}%", $"Abastecido · Tanque {percentual}%"));
            }
            else if (jobs.Credits < preco)
            {
                string falta = Money(preco - jobs.Credits);
                ShowWorldNotice(L($"Cash short by {falta}", $"Faltam {falta} em dinheiro"));
            }
            else
                ShowWorldNotice(L("Could not save the service", "Não foi possível salvar o serviço"));
            return true;
        }
    }
}
