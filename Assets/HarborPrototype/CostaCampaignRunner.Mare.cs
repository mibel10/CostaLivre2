using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaCampaignRunner
    {
        // Estados breves pertencem à tentativa, não ao save nem à sala. O marco
        // de embarque já concluído reaproveita o veículo do checkpoint existente.
        private enum SinalMare { Nenhum, Medindo, Gerando, Estacionando, Erguendo, SinalBaixo, SinalAlto, Exposto, Livre, Procurado, Embarcando, Desembarcando, PrecisaCarro }
        private SinalMare sinalMare;
        private float tempoLocalMare;
        private int veiculoResgate = -1, carroParadoMare = -1;

        private CostaWorldBeacon segundoPortaoMare;
        internal (CostaVehicle carro, Vector3 local, float rumo)? PortaoRecenteMare { get; private set; }

        // TrySaveStage roda antes de Step e pode demorar mais de um segundo.
        // Memorize a passagem, não a pose que o carro terá ao gravar.
        private void RegistrarPortaoMare()
        {
            if (emReplay || IsReplica ||
                (!CostaMareDeVirada.Pertence(nodeId) && nodeId != CostaCampaignDefinition.OndaCurta)) return;
            int id = CurrentVehicle?.Invoke() ?? -1;
            var frota = Vehicles?.Invoke();
            if (id < 0 || frota == null || id >= frota.Length || frota[id]?.Root == null || frota[id].Wrecked)
                return;
            var carro = frota[id];
            PortaoRecenteMare = (carro, carro.Root.position, carro.Root.eulerAngles.y);
        }

        private int luzesDaPonte;
        internal int LuzesDaPonte => nodeId == "mare_14" ? (stageIndex >= 2 ? 3 : luzesDaPonte) : 0;
        private Vector3 PontoDeUsoMare(Vector3 padrao) => nodeId == "mare_14" && stageIndex == 1
            ? CostaMareDeVirada.PosteDaPonte(luzesDaPonte) : padrao;
        internal float AberturaDaCancela => sinalMare == SinalMare.Erguendo
            ? Mathf.SmoothStep(0f, 1f, tempoLocalMare / 1.35f) : 0f;
        internal bool MesaNoVerde => Active && nodeId == "mare_12" && stageIndex == 2 && Mathf.Repeat(elapsed, 4f) >= 1.6f;

        private Vector3? DesvioLiberado(CostaCampaign.Stage etapa) =>
            (etapa.alternateFlag == 0 || ((progress?.Invoke()?.flags ?? 0) & etapa.alternateFlag) != 0) &&
            CostaCampaign.TryPoint(etapa.transfer, out Vector3 desvio) ? desvio : null;

        private void MostrarSegundoPortao(Vector3 principal, Vector3 outro)
        {
            // O GPS segue a opção mais próxima; o outro portão não deve sumir.
            if (root == null) return;
            segundoPortaoMare ??= new CostaWorldBeacon(root);
            segundoPortaoMare.Set(Objective is Vector3 gps && gps.Equals(outro) ? principal : outro);
            segundoPortaoMare.Update(Time.unscaledTime);
        }

        private void LimparTrechoMare()
        {
            segundoPortaoMare?.Set(null);
            PortaoRecenteMare = null;
            luzesDaPonte = 0;
            EncerrarPerseguicaoMare();
            tempoLocalMare = 0f;
            sinalMare = SinalMare.Nenhum;
            veiculoResgate = carroParadoMare = -1;
        }

        private string AvisoEspecialMare()
        {
            if (nodeId == "mare_08" && stageIndex == 2)
            {
                var transporte = CarroDeSocorro(veiculoResgate);
                if (transporte == null)
                    return L("Pick up the resident again by the marina", "Busque o morador de novo na marina");
                if (CurrentVehicle?.Invoke() != veiculoResgate)
                    return L("Return to the resident's car", "Volte ao carro do morador");
            }
            if (nodeId == "mare_13" && stageIndex == 1 && sinalMare == SinalMare.Nenhum)
                return UsaContatoAlternativo(Current.stages[0])
                    ? L("The driver has the gate · open it now", "O piloto segura o portão · abra agora")
                    : L("Open the gate while the inspector looks away", "Abra o portão quando o fiscal se virar");
            if (nodeId == "mare_14" && stageIndex == 1)
                return luzesDaPonte switch
                {
                    0 => L("Bridge lights · switch on the first", "Luzes da ponte · acenda a primeira"),
                    1 => L("1/3 · follow the road south", "1/3 · siga a estrada para o sul"),
                    _ => L("2/3 · switch on the last one", "2/3 · acenda a última")
                };
            return sinalMare switch
            {
                SinalMare.Gerando => L("Starting up · stay by the generator", "Ligando · fique junto ao gerador"),
                SinalMare.Estacionando => L("Keep the car still in the bay", "Mantenha o carro parado na vaga"),
                SinalMare.Erguendo => L("Raising barrier · stay by the switch", "Erguendo cancela · fique junto ao comando"),
                SinalMare.SinalBaixo => L("Signal weak · wait for green", "Sinal fraco · espere o verde"),
                SinalMare.SinalAlto => L("Signal stable · go live now", "Sinal estável · entre no ar agora"),
                SinalMare.Medindo => L("Measuring the water · stay by the gauge", "Medindo a água · fique junto à régua"),
                SinalMare.Exposto => L("In view · step back or take cover", "À vista · recue ou procure cobertura"),
                SinalMare.Livre => L("Clear · open the exit now", "Passagem livre · abra a saída agora"),
                SinalMare.Procurado => L("Lose the police before opening the exit", "Despiste a polícia antes de abrir a saída"),
                SinalMare.Embarcando => L("Boarding · keep the car still", "Embarque · mantenha o carro parado"),
                SinalMare.Desembarcando => L("Unloading · keep the car still", "Desembarque · mantenha o carro parado"),
                SinalMare.PrecisaCarro => L("Bring a car, not a bike", "Traga um carro, não uma moto"),
                _ => null
            };
        }

        private Vector3? ObjetivoEspecialMare()
        {
            if (nodeId == "mare_14" && stageIndex == 1)
                return CostaMareDeVirada.PosteDaPonte(luzesDaPonte);
            if (nodeId == "mare_15" && stageIndex == 0)
            {
                var etapa = Current.stages[0];
                int id = CurrentVehicle?.Invoke() ?? -1;
                if (id >= 0 && Vehicles?.Invoke() is { } frota && id < frota.Length && frota[id]?.Root != null &&
                    DesvioLiberado(etapa) is Vector3 atalho && CostaCampaign.TryPoint(etapa.anchor, out var normal))
                {
                    Vector3 carro = frota[id].Root.position;
                    return (atalho - carro).sqrMagnitude < (normal - carro).sqrMagnitude ? atalho : normal;
                }
            }
            if (nodeId == "mare_15" && stageIndex == 1 && !placaConfirmada)
                return fugaAtiva ? compactoDaMare.Root.position : SaidaDoCompacto;
            if (nodeId != "mare_08" || stageIndex != 2) return null;
            var transporte = CarroDeSocorro(veiculoResgate);
            if (transporte == null)
                return CostaCampaign.TryPoint("mare_embarque", out var ponto) ? ponto : null;
            return CurrentVehicle?.Invoke() != veiculoResgate ? transporte.Root.position : null;
        }

        // null: etapa convencional. Um bool segue o contrato de Step e diz se
        // esta ação foi consumida, não se a etapa já foi vencida.
        private bool? ResolverEtapaMare(CostaCampaign.Stage etapa, Vector3 jogador, Vector3 ponto, bool perto,
            bool dirigindo, float velocidade, bool usar, int procurado, float delta)
        {
            // Um hitch ou volta do menu não equivale a permanecer no local.
            float dt = float.IsFinite(delta) ? Mathf.Clamp(delta, 0f, .12f) : 0f;
            if (nodeId == "mare_05" && stageIndex == 2)
                return OperarPainel(perto && !dirigindo, usar, dt, SinalMare.Medindo);
            if (stageIndex == 1 && (nodeId == "mare_06" ||
                nodeId == "mare_13" && !UsaContatoAlternativo(Current.stages[0])))
                return AbrirSaidaDiscreta(etapa, jogador, ponto, perto, dirigindo, usar, procurado, dt);
            if (nodeId == "mare_08" && stageIndex is 1 or 2)
                return SocorrerNaMarina(jogador, ponto, dirigindo, velocidade, dt);
            if (nodeId == "mare_11" && stageIndex is 1 or 2)
                return OperarPainel(perto && !dirigindo, usar, dt, SinalMare.Erguendo);
            if (nodeId == "mare_12" && stageIndex == 2)
                return TransmitirNoVerde(perto && !dirigindo, usar);
            if (nodeId == "mare_13" && stageIndex == 2)
                return OperarPainel(perto && !dirigindo, usar, dt, SinalMare.Gerando);
            if (nodeId == "mare_14" && stageIndex == 1)
            {
                if (dirigindo || !perto || !usar) return false;
                if (++luzesDaPonte == 3)
                {
                    CompleteStage();
                    notice?.Invoke(L("All three lights are on. Take the lower road.",
                        "Três luzes acesas. Pegue o acesso baixo."));
                }
                else
                    notice?.Invoke(AvisoEspecialMare());
                return true;
            }
            if (nodeId == "mare_15" && stageIndex == 1)
            {
                MoverCompacto(jogador, dt);
                if (!placaConfirmada)
                {
                    AcompanharCompacto(jogador, dirigindo, dt);
                    return false;
                }
            }
            if (nodeId == "mare_16" && stageIndex == 1)
                return EstacionarNoPier(jogador, ponto, dirigindo, velocidade, dt);
            return null;
        }

        private bool EstacionarNoPier(Vector3 jogador, Vector3 ponto, bool dirigindo, float velocidade, float dt)
        {
            int id = dirigindo ? CurrentVehicle?.Invoke() ?? -1 : -1;
            bool naVaga = Mathf.Abs(jogador.y - ponto.y) <= 1.5f && CostaJobs.Near(jogador, ponto, 3.6f);
            bool valido = naVaga && CarroDeSocorro(id) != null;
            if (!valido || id != carroParadoMare || !(velocidade is >= 0f and <= .65f))
                tempoLocalMare = 0f;
            carroParadoMare = id;
            sinalMare = naVaga && dirigindo && !valido ? SinalMare.PrecisaCarro : SinalMare.Nenhum;
            if (!valido || !(velocidade is >= 0f and <= .65f)) return false;
            sinalMare = SinalMare.Estacionando;
            tempoLocalMare += dt;
            if (tempoLocalMare >= .9f)
            {
                CompleteStage();
                notice?.Invoke(L("Look at the pier. The power is back!", "Olhe o píer. A luz voltou!"));
            }
            return false;
        }

        private bool TransmitirNoVerde(bool perto, bool usar)
        {
            sinalMare = !perto ? SinalMare.Nenhum : MesaNoVerde ? SinalMare.SinalAlto : SinalMare.SinalBaixo;
            if (!perto || !usar) return false;
            if (!MesaNoVerde)
                notice?.Invoke(AvisoEspecialMare());
            else
            {
                CompleteStage();
                notice?.Invoke(L("Live from Santa Luz. The report is public.",
                    "Ao vivo de Santa Luz. Agora todo mundo conhece a vistoria."));
            }
            return true;
        }

        private bool OperarPainel(bool perto, bool usar, float dt, SinalMare operacao)
        {
            if (!perto)
            {
                tempoLocalMare = 0f;
                sinalMare = SinalMare.Nenhum;
                return false;
            }
            if (sinalMare != operacao)
            {
                if (usar) sinalMare = operacao;
                return usar;
            }
            tempoLocalMare += dt;
            if (tempoLocalMare >= 1.35f)
            {
                CompleteStage();
                notice?.Invoke(operacao == SinalMare.Medindo
                    ? L("Water above the red line. Report copied for the residents.",
                        "Água acima da faixa vermelha. Relatório copiado para os moradores.")
                    : operacao == SinalMare.Gerando
                    ? L("Power restored. Return to the dock crew.", "Energia restabelecida. Volte à equipe do cais.")
                    : stageIndex == 2 ? L("North gate clear. Head south.", "Norte livre. Vá para o sul.")
                    : L("Corridor clear. Tell Célia at the station.", "Corredor livre. Avise a Célia na estação."));
            }
            return usar;
        }

        private bool AbrirSaidaDiscreta(CostaCampaign.Stage etapa, Vector3 jogador, Vector3 ponto, bool perto,
            bool dirigindo, bool usar, int procurado, float dt)
        {
            // É um fiscal civil, sem combate. Não crie um detector invisível
            // se não foi possível encontrar um piso para o personagem.
            bool naArea = !dirigindo && Mathf.Abs(jogador.y - ponto.y) <= 1.5f && CostaJobs.Near(jogador, ponto, 8f);
            if (worldContact == null && CostaJobs.Near(jogador, ponto, 32f))
                ApresentarContato(etapa, ponto + Vector3.back * 5.5f, jogador);
            bool visto = false;
            if (worldContact?.Root != null && CostaJobs.Near(jogador, ponto, 40f))
            {
                var fiscal = worldContact.Root;
                Vector3 rumo = ponto - fiscal.position;
                rumo.y = 0f;
                rumo = rumo.normalized;
                float fase = Mathf.Repeat(elapsed, 8f);
                float giro = Mathf.PI * (Mathf.SmoothStep(0f, 1f, (fase - 2.3f) / .85f) -
                    Mathf.SmoothStep(0f, 1f, (fase - 6.8f) / 1.2f));
                Vector3 olhar = rumo * Mathf.Cos(giro) + Vector3.Cross(Vector3.up, rumo) * Mathf.Sin(giro);
                if (olhar.sqrMagnitude > .1f)
                    fiscal.rotation = Quaternion.LookRotation(olhar);
                Vector3 ateJogador = jogador - fiscal.position;
                ateJogador.y = 0f;
                // Partir do jogador evita que o próprio controlador obstrua o raio.
                visto = naArea && (ateJogador.sqrMagnitude < 1f || Vector3.Dot(olhar, ateJogador.normalized) > .57f) &&
                    !Physics.Linecast(jogador + Vector3.up * (protegidoNaCobertura ? .88f : 1.28f),
                        fiscal.position + Vector3.up * 1.56f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            tempoLocalMare = visto ? tempoLocalMare + dt : 0f;
            sinalMare = !naArea ? SinalMare.Nenhum : procurado > 0 ? SinalMare.Procurado :
                visto ? SinalMare.Exposto : perto ? SinalMare.Livre : SinalMare.Nenhum;
            if (tempoLocalMare >= 1.65f)
            {
                Fail(L("The inspector saw you. Wait for them to turn away.",
                    "O fiscal viu você. Espere ele se virar."));
                return usar && perto;
            }
            if (!perto || dirigindo || !usar) return false;
            if (sinalMare == SinalMare.Livre)
            {
                CompleteStage();
                notice?.Invoke(nodeId == "mare_13"
                    ? L("Gate Four is open. Start the generator.", "Portão 4 aberto. Ligue o gerador.")
                    : L("The crew is out. Meet them by the warehouse.",
                        "A equipe saiu. Encontre o pessoal junto ao galpão."));
            }
            else
                notice?.Invoke(AvisoEspecialMare());
            return true;
        }

        private CostaVehicle CarroDeSocorro(int id)
        {
            if (id < 0) return null;
            var frota = Vehicles?.Invoke();
            if (frota == null || id >= frota.Length) return null;
            var auto = frota[id];
            return auto == null || auto.Root == null || auto.Wrecked || auto.IsBike ? null : auto;
        }

        private bool SocorrerNaMarina(Vector3 jogador, Vector3 ponto,
            bool dirigindo, float velocidade, float dt)
        {
            bool buscar = stageIndex == 1 || CarroDeSocorro(veiculoResgate) == null;
            if (buscar)
            {
                if (stageIndex == 2 && !CostaCampaign.TryPoint("mare_embarque", out ponto)) return false;
                if (CostaJobs.Near(jogador, ponto, 32f))
                    ApresentarContato(Current.stages[1], ponto + new Vector3(4.7f, 0f, .4f), jogador);
            }
            int id = dirigindo ? CurrentVehicle?.Invoke() ?? -1 : -1;
            bool perto = Mathf.Abs(jogador.y - ponto.y) <= 1.5f && CostaJobs.Near(jogador, ponto, 5.5f);
            var carro = CarroDeSocorro(id);
            if (!perto || carro == null || !(velocidade is >= 0f and <= .8f) || !buscar && id != veiculoResgate)
            {
                tempoLocalMare = 0f;
                sinalMare = perto && dirigindo && carro == null ? SinalMare.PrecisaCarro : SinalMare.Nenhum;
                return false;
            }
            if (id != carroParadoMare)
            {
                tempoLocalMare = 0f;
                carroParadoMare = id;
            }
            sinalMare = buscar ? SinalMare.Embarcando : SinalMare.Desembarcando;
            tempoLocalMare += dt;
            if (tempoLocalMare < 1.15f) return false;
            if (buscar)
            {
                if (stageIndex == 1) CompleteStage();
                else ClearScene(); // carro perdido: novo embarque, sem voltar etapas nem dar prêmio.
                veiculoResgate = id;
                notice?.Invoke(L("Everyone aboard. Go to the shelter in this car.",
                    "Todo mundo a bordo. Siga até o abrigo neste carro."));
            }
            else
            {
                CompleteStage();
                notice?.Invoke(L("Everyone is safe. Get out to speak to the shelter crew.",
                    "Todos em segurança. Desça para falar com a equipe do abrigo."));
            }
            return false;
        }
    }
}
