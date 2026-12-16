using UnityEngine;
using static CostaLivre.CostaText;
using Tipo = CostaLivre.CostaChamados.Tipo;
using Resposta = CostaLivre.CostaChamados.Resposta;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaChamados chamado = new();
        private readonly Vector3[] pontosChamado = new Vector3[3];
        private readonly RaycastHit[] pontosDeValidacaoChamado = new RaycastHit[8];
        private int ultimoChamado = -1;
        private uint sorteioChamado;
        private GameObject batedorChamado;
        private HarborCharacter civilDoChamado;
        private CostaVehicle carroDoChamado;
        private float pagarChamadoApos;
        private Collider[] folgasDoPatio;
        private int primeiraVagaAnterior = -1;
        private float reverVagaApos;
        private bool vagaOcupada, avisouErroDePremio;

        private static Vector3 PatioDaProva(int regiao)
        {
            var ponto = CostaEnderecos.Postos[regiao].InicioDaProva;
            return new Vector3(ponto.X, 0f, ponto.Z);
        }

        private bool NoPatioDaProva(int regiao, Vector3 posicao) =>
            (PatioDaProva(regiao) - posicao).sqrMagnitude <=
                CostaLugares.Posto.RaioDaProva * CostaLugares.Posto.RaioDaProva;

        private bool PodeOferecerEstacionamento => CheckpointDaProva == null && CheckpointDaTemporada == null;
        private bool CarroDisponivelParaEstacionar => CanUseDrivingControls && !car.IsBike && !car.Wrecked &&
            !car.FuelBurning && !car.AcrobaciaPendente && !vehicleMotion.Active && car.Speed <= CostaChamados.VelocidadeNaVaga;

        private bool AreaDaVagaLivre(float x, float y, float z, float meiaX, float meiaZ)
        {
            folgasDoPatio ??= new Collider[12];
            int n = Physics.OverlapBoxNonAlloc(new Vector3(x, y+1.16f, z), new Vector3(meiaX, 1.10f, meiaZ),
                folgasDoPatio, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool livre = n < folgasDoPatio.Length;
            for (int i = 0; i < n; i++)
            {
                var col = folgasDoPatio[i];
                folgasDoPatio[i] = null;
                if (col != null && col != player && !col.transform.IsChildOf(car.Root)) livre = false;
            }
            return livre;
        }

        private bool PisoDoPatio(float x, float z, out float altura)
        {
            altura = 0f;
            if (!Physics.Raycast(new Vector3(x, .65f, z), Vector3.down, out var piso, .96f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                piso.normal.y < .88f || Mathf.Abs(piso.point.y) > .20f) return false;
            altura = piso.point.y;
            return true;
        }

        private bool EstacionamentoNoPatio(int regiao)
        {
            var patio = CostaEnderecos.Postos[regiao];
            var inicio = patio.InicioDaProva;
            var dimensoes = car.MeiasDimensoes;
            if (!CostaChamados.CabeNaVaga(0f, 0f, 0f, 1f, 0f, dimensoes.x+.015f, dimensoes.z+.015f))
            {
                ShowWorldNotice(L("This car is too large for the bays.", "Este carro é grande demais para as vagas."));
                return true;
            }
            int encontradas = 0, primeira = -1;
            const float largura = CostaLugares.Posto.LarguraVagaExterna * .5f;
            const float comprimento = CostaLugares.Posto.ComprimentoVagaExterna * .5f;
            // Vagas e corredor são da planta existente. Valide piso e folga da
            // vaga até o acesso; não teleporte carros nem ofereça alternativa falsa.
            for (int i = 0; i < patio.Externas.Length && encontradas < 2; i++)
            {
                int indice = (primeiraVagaAnterior + 1 + i) % patio.Externas.Length;
                var vaga = patio.Externas[indice];
                if (!PisoDoPatio(vaga.X, vaga.Z, out float altura) ||
                    !PisoDoPatio(vaga.X-comprimento+.22f, vaga.Z, out float oeste) ||
                    !PisoDoPatio(vaga.X+comprimento-.22f, vaga.Z, out float leste) ||
                    Mathf.Abs(altura-oeste) > .12f || Mathf.Abs(altura-leste) > .12f ||
                    !AreaDaVagaLivre((vaga.X+inicio.X)*.5f, altura, vaga.Z,
                        (inicio.X-vaga.X)*.5f+comprimento, largura-.05f) ||
                    !AreaDaVagaLivre(inicio.X, altura, (vaga.Z+inicio.Z)*.5f, comprimento,
                        Mathf.Abs(vaga.Z-inicio.Z)*.5f+largura)) continue;
                if (encontradas == 0) primeira = indice;
                pontosChamado[encontradas++] = new Vector3(vaga.X, altura, vaga.Z);
            }
            if (encontradas != 2)
            {
                ShowWorldNotice(L("Two clear bays are needed. Try again when the lot clears.",
                    "São necessárias duas vagas livres. Tente quando o pátio desocupar."));
                return true;
            }
            primeiraVagaAnterior = primeira;
            reverVagaApos = 0f;
            vagaOcupada = avisouErroDePremio = false;
            chamado.Iniciar(Tipo.Estacionamento, 0f);
            carroDoChamado = car;
            pagarChamadoApos = 0f;
            ShowWorldNotice(L("Precision parking · Stop inside two marked bays", "Estacionamento de precisão · Pare em duas vagas marcadas"));
            return true;
        }

        internal static Vector3 BalcaoChamados(int regiao)
        {
            int id = Mathf.Clamp(regiao, 0, CostaCity.Districts.Length - 1);
            return new Vector3(-44f, .13f, CostaCity.Districts[id].Center + 6f);
        }

        internal static string AvisoDoPremioEstacionamento(int premio)
        {
            string valor = Money(premio);
            return L($"Precision parking complete · +{valor}", $"Estacionamento de precisão concluído · +{valor}");
        }

        private string NomeChamado(Tipo tipo) => tipo switch
        {
            Tipo.Entrega => L("City dispatch · Delivery", "Chamado · Entrega"),
            Tipo.Resgate => L("City dispatch · Rescue", "Chamado · Resgate"),
            Tipo.Perseguicao => L("City dispatch · Pursuit", "Chamado · Perseguição"),
            Tipo.Investigacao => L("City dispatch · Investigation", "Chamado · Investigação"),
            Tipo.Corrida => L("City dispatch · Timed race", "Chamado · Corrida"),
            Tipo.Estacionamento => L("Precision parking", "Estacionamento de precisão"),
            _ => L("City dispatch · Escort", "Chamado · Proteção")
        };

        private Vector3? DestinoChamado => chamado.Ativo && !chamado.Pagar
            ? chamado.Movel
                ? Vector3.Lerp(pontosChamado[0], pontosChamado[2], chamado.RotaMovel)
                : pontosChamado[Mathf.Clamp(chamado.Etapa, 0, 2)]
            : null;

        private Vector3? VagaDaProva => chamado.Trabalho == Tipo.Estacionamento ? DestinoChamado : null;

        private string ObjetivoChamado()
        {
            if (chamado.Pagar) return L("Confirming dispatch payment…", "Confirmando pagamento do chamado…");
            if (chamado.Trabalho == Tipo.Resgate && (!CanUseDrivingControls || carroDoChamado != car))
                return L("Return to the vehicle assigned to this rescue", "Volte ao veículo usado neste resgate");
            return chamado.Trabalho switch
            {
                Tipo.Entrega => chamado.Etapa == 0 ? L("Pick up the parcel", "Recolha a encomenda") :
                    L("Hand the parcel over at the marked point", "Entregue a encomenda no ponto marcado"),
                Tipo.Resgate => chamado.Etapa == 0 ? L("Stop beside the stranded resident and use the action button",
                    "Pare junto ao morador e toque em Usar") : L("Stop at the safe point and press Use to drop off the resident", "Pare no ponto seguro e toque em Usar para deixar o morador"),
                Tipo.Perseguicao => L("Stay close to the fleeing car for two seconds", "Fique perto do carro em fuga por dois segundos"),
                Tipo.Investigacao => L($"Inspect clue {chamado.Etapa + 1}/3", $"Examine a pista {chamado.Etapa + 1}/3"),
                Tipo.Corrida => L($"Drive through checkpoint {chamado.Etapa + 1}/3", $"Passe de carro pelo checkpoint {chamado.Etapa + 1}/3"),
                Tipo.Estacionamento => chamado.PosicaoNaVaga switch
                {
                    CostaChamados.Vaga.Alinhar => L("Align the entire car inside the lines", "Alinhe o carro inteiro dentro das faixas"),
                    CostaChamados.Vaga.Frear => L("Brake inside the marked bay", "Freie dentro da vaga marcada"),
                    CostaChamados.Vaga.Ocupada => L("Bay occupied · Wait for it to clear", "Vaga ocupada · Aguarde até liberar"),
                    CostaChamados.Vaga.Manter => L("Keep the car still until the bay counts", "Fique parado até validar a vaga"),
                    _ => chamado.Etapa == 0 ? L("Drive to bay 1 of 2", "Vá até a vaga 1 de 2") : L("Drive to bay 2 of 2", "Vá até a vaga 2 de 2")
                },
                _ => chamado.Perigo ? L("Danger on the route · get close and use to guide the resident",
                    "Perigo na rota · aproxime-se e use para orientar o morador") :
                    L("Escort the resident · stay close", "Escolte o morador · fique por perto"),
            };
        }

        private bool PodeIniciarChamado()
        {
            return IsSinglePlayer && secondPlayer == null && !pursuit && wantedLevel == 0 && !FreteAtivo &&
                !harborJob && !jobs.InProgress && !encounter.Active && sideJobs?.Active != true &&
                suspendedCampaign == null && !AberturaAtiva && minigames?.BlocksWorld != true;
        }

        private bool RotaChamado(int regiao, Tipo tipo, float sinal, Vector3? evento)
        {
            float centro = CostaCity.Districts[regiao].Center;
            bool veiculo = tipo is Tipo.Resgate or Tipo.Perseguicao or Tipo.Corrida;
            float z = centro + (veiculo ? -2.8f : 6.5f);
            float origem = -45f + (evento.HasValue ? Mathf.Clamp(evento.Value.x + 45f, -5f, 5f) : 0f);
            float trecho = tipo == Tipo.Protecao ? 18f : veiculo ? 17f : 13f;
            for (int i = 0; i < 3; i++)
            {
                float x = Mathf.Clamp(origem + i * trecho * sinal, -96f, 15f);
                var p = new Vector3(x, .02f, z);
                if (!Physics.Raycast(p + Vector3.up * .6f, Vector3.down, out RaycastHit piso, 1.2f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y < .74f)
                    return false;
                pontosChamado[i] = piso.point;
                if (i == 0) continue;
                Vector3 direcao = pontosChamado[i] - pontosChamado[i - 1];
                if (direcao.sqrMagnitude < 64f) return false;
                int n = Physics.RaycastNonAlloc(pontosChamado[i - 1] + Vector3.up * .62f, direcao.normalized,
                    pontosDeValidacaoChamado, direcao.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (n >= pontosDeValidacaoChamado.Length) return false;
                for (int j = 0; j < n; j++)
                {
                    Collider col = pontosDeValidacaoChamado[j].collider;
                    if (col != null && col != player && (car == null || !col.transform.IsChildOf(car.Root)))
                        return false;
                }
            }
            if (tipo is Tipo.Entrega or Tipo.Resgate) pontosChamado[1] = pontosChamado[2];
            return true;
        }

        private void PrepararVisualChamado()
        {
            // Não vincule o morador ao fallback do cupê. Com o catálogo CLM2
            // disponível, a saída antecipada deixava todos os chamados sem civil.
            if (chamado.Trabalho is Tipo.Resgate or Tipo.Protecao)
            {
                if (civilDoChamado?.Root != null) return;
                civilDoChamado = harbor.Person("Morador do chamado", transform, Vector3.zero, HarborBlockout.Amber);
                harbor.VestirCena(civilDoChamado, "Faroleiro", HarborBlockout.Amber);
                civilDoChamado.Root.gameObject.SetActive(false);
                return;
            }
            if (chamado.Trabalho != Tipo.Perseguicao || batedorChamado != null) return;
            batedorChamado = new GameObject("Cupê do chamado");
            batedorChamado.transform.SetParent(transform, false);
            var cobre = new Color(.68f,.25f,.135f);
            if (harbor.ExporAtelie(batedorChamado.transform, "Chamados", "Batedor", cobre))
            {
                batedorChamado.SetActive(false);
                return;
            }
            var vidro = new Color(.18f,.31f,.34f);
            void Peca(PrimitiveType forma, string nome, Vector3 posicao, Vector3 tamanho, Color cor)
            {
                var parte = harbor.Part(batedorChamado.transform, forma, nome, posicao, tamanho, cor);
                if (parte.GetComponent<Collider>() is { } c) c.enabled = false;
            }
            Peca(PrimitiveType.Cube, "Carroceria", new(0,.52f,0), new(3.65f,.59f,1.63f), cobre);
            Peca(PrimitiveType.Cube, "Vidros", new(-.35f,1.04f,0), new(1.54f,.46f,1.35f), vidro);
            Peca(PrimitiveType.Cube, "Teto", new(-.39f,1.29f,0), new(1.29f,.08f,1.32f), cobre);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Peca(PrimitiveType.Sphere, "Pneu", new(x*1.19f,.30f,z*.77f), new(.65f,.65f,.26f), new(.055f,.057f,.06f));
            batedorChamado.SetActive(false);
        }

        private void CancelarChamado()
        {
            chamado.Cancelar();
            carroDoChamado = null;
            if (batedorChamado != null) batedorChamado.SetActive(false);
            if (civilDoChamado?.Root != null) civilDoChamado.Root.gameObject.SetActive(false);
        }

        private bool AtualizarChamado(bool usar, Vector3 posicao)
        {
            if (!IsSinglePlayer || secondPlayer != null || session.Hosting || session.Connecting)
            {
                if (chamado.Ativo) CancelarChamado();
                return false;
            }
            if (!chamado.Ativo)
            {
                int regiao = CostaCity.RegionAt(posicao);
                if (!usar || regiao < 0 || regiao >= CostaCity.Districts.Length || !PodeIniciarChamado())
                    return false;
                if (CarroDisponivelParaEstacionar && PodeOferecerEstacionamento && NoPatioDaProva(regiao, posicao))
                    return EstacionamentoNoPatio(regiao);
                if ((BalcaoChamados(regiao) - posicao).sqrMagnitude > 3.2f * 3.2f) return false;
                sorteioChamado = unchecked(sorteioChamado * 1664525u + 1013904223u + (uint)jobs.Account.history.Length);
                int escolha = CostaChamados.Proximo(ultimoChamado, sorteioChamado, 0);
                int apoio = worldInteractive?.ApoioDeBairro(posicao) ?? 0;
                if (CostaCampaignConsequences.ReputacaoComApoio(jobs.Account.campaign, regiao, apoio) < 0)
                    escolha = ultimoChamado == (int)Tipo.Protecao ? (int)Tipo.Entrega : (int)Tipo.Protecao;
                Vector3? evento = livingWorld?.ActiveEventPoint;
                if (evento.HasValue && CostaCity.RegionAt(evento.Value) != regiao) evento = null;
                if (evento.HasValue && livingWorld.CurrentEvent == CostaLivingWorld.EventType.LostPackage && ultimoChamado != (int)Tipo.Investigacao)
                    escolha = (int)Tipo.Investigacao;
                for (int i = 0; i < 6; i++)
                {
                    Tipo tipo = (Tipo)((escolha + i) % 6);
                    if ((int)tipo == ultimoChamado || tipo is Tipo.Resgate or Tipo.Perseguicao or Tipo.Corrida &&
                        (!CanUseDrivingControls || car.IsBike)) continue;
                    float sinal = (sorteioChamado & 16) == 0 ? -1 : 1;
                    if (!RotaChamado(regiao, tipo, sinal, evento) && !RotaChamado(regiao, tipo, -sinal, evento)) continue;
                    ultimoChamado = (int)tipo;
                    chamado.Iniciar(tipo, Vector3.Distance(pontosChamado[0], pontosChamado[2]));
                    carroDoChamado = chamado.Volante ? car : null;
                    pagarChamadoApos = 0f;
                    PrepararVisualChamado();
                    ShowWorldNotice(NomeChamado(tipo));
                    return true;
                }
                ShowWorldNotice(L("No free dispatch route. Try again when the street clears.", "Sem rota livre. Tente quando a rua desocupar."));
                return true;
            }

            Vector3 alvo = DestinoChamado ?? posicao;
            float distancia = Vector3.Distance(posicao, alvo);
            bool estacionamento = chamado.Trabalho == Tipo.Estacionamento;
            if (!chamado.Pagar && (FreteAtivo || harborJob || jobs.InProgress || encounter.Active ||
                estacionamento && !PodeOferecerEstacionamento))
            {
                CancelarChamado();
                ShowWorldNotice(L("Dispatch cancelled · another operation has started", "Chamado cancelado · outra operação começou"));
                return false;
            }
            if (!chamado.Pagar && chamado.Volante && carroDoChamado?.Wrecked == true)
            {
                CancelarChamado();
                ShowWorldNotice(L("Dispatch failed · vehicle disabled", "Chamado falhou · veículo inutilizado"));
                return false;
            }
            bool piloto = carroDoChamado == car && car != null && CanUseDrivingControls;
            bool alinhado = false;
            if (estacionamento && piloto && !chamado.Pagar && !car.AcrobaciaPendente && !car.FuelBurning)
            {
                Quaternion rotacao = car.RotacaoDeColisao;
                Vector3 raiz = car.Root.position;
                Vector3 desvio = raiz + rotacao * car.CentroDeColisao - alvo;
                Vector3 rumo = rotacao * Vector3.forward;
                Vector3 dimensoes = car.MeiasDimensoes;
                alinhado = CostaChamados.CabeNaVaga(desvio.x, raiz.y-alvo.y, desvio.z, rumo.x, rumo.z,
                    dimensoes.x+.015f, dimensoes.z+.015f);
                if (alinhado && car.Speed <= CostaChamados.VelocidadeNaVaga)
                {
                    float agora = Time.unscaledTime;
                    if (agora >= reverVagaApos || chamado.VaiValidarVaga(Time.deltaTime))
                    {
                        // Só consulte a vizinhança de um carro parado e alinhado;
                        // sempre reconfirme a folga no quadro que fecharia a vaga.
                        vagaOcupada = !AreaDaVagaLivre(alvo.x, alvo.y, alvo.z,
                            CostaLugares.Posto.ComprimentoVagaExterna*.5f-.05f,
                            CostaLugares.Posto.LarguraVagaExterna*.5f-.05f);
                        reverVagaApos = agora + .20f;
                    }
                }
                else reverVagaApos = 0f;
            }
            Resposta r = chamado.Passar(Time.deltaTime, distancia, piloto, Mathf.Abs(car?.Speed ?? 0), usar, alinhado, vagaOcupada);
            bool civil = chamado.Ativo && !chamado.Pagar &&
                (chamado.Trabalho == Tipo.Protecao || chamado.Trabalho == Tipo.Resgate && chamado.Etapa == 0);
            if (civilDoChamado?.Root != null && civilDoChamado.Root.gameObject.activeSelf != civil)
                civilDoChamado.Root.gameObject.SetActive(civil);
            if (civil && civilDoChamado?.Root != null)
            {
                civilDoChamado.Root.position = DestinoChamado ?? alvo;
                civilDoChamado.AnimateDistance(chamado.Trabalho == Tipo.Protecao && distancia < 6.5f && !chamado.Perigo
                    ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle, distancia * distancia);
            }
            bool movel = chamado.Ativo && !chamado.Pagar && chamado.Trabalho == Tipo.Perseguicao;
            if (batedorChamado != null && batedorChamado.activeSelf != movel) batedorChamado.SetActive(movel);
            if (movel && batedorChamado != null)
                batedorChamado.transform.SetPositionAndRotation(DestinoChamado ?? alvo,
                    Quaternion.Euler(0, pontosChamado[2].x < pontosChamado[0].x ? 180f : 0f, 0f));
            if (r == Resposta.Falhou)
            {
                CancelarChamado();
                ShowWorldNotice(!estacionamento ? L("Dispatch failed", "Chamado falhou") : !piloto ?
                    L("Parking challenge failed · You left the original car", "Prova de estacionamento falhou · Você saiu do carro") :
                    L("Parking challenge failed · Time expired", "Prova de estacionamento falhou · Tempo esgotado"));
            }
            else if (estacionamento && r == Resposta.MudouEtapa)
            {
                reverVagaApos = 0f;
                ShowWorldNotice(L("First bay accepted · Drive to the next one", "Primeira vaga validada · Siga para a próxima"));
            }
            if (r == Resposta.Pagamento && Time.unscaledTime >= pagarChamadoApos)
            {
                pagarChamadoApos = Time.unscaledTime + 1.5f;
                int premio = chamado.Premio(Mathf.RoundToInt(Vector3.Distance(pontosChamado[0],
                    pontosChamado[estacionamento ? 1 : 2])));
                if (jobs.Account.cash > CostaLedger.Limit - premio)
                {
                    ShowWorldNotice(L("Dispatch payment on hold · make room in your wallet",
                        "Pagamento pendente · libere espaço na carteira"));
                    return false;
                }
                if (chamado.ConfirmarPagamento(premio, (livro: jobs.Ledger, conta: jobs.Account),
                    static (p, valor) => p.livro.Apply(p.conta, CostaLedger.Operation.Reward, valor)))
                {
                    if (chamado.Trabalho is Tipo.Entrega or Tipo.Resgate or Tipo.Protecao)
                        worldInteractive?.AddReputation(pontosChamado[0], chamado.Trabalho == Tipo.Entrega ? 20 : 35);
                    CancelarChamado();
                    ShowWorldNotice(estacionamento
                        ? AvisoDoPremioEstacionamento(premio)
                        : L($"Dispatch complete · +${premio}", $"Chamado concluído · +${premio}"));
                }
                else if (estacionamento && !avisouErroDePremio)
                {
                    avisouErroDePremio = true;
                    ShowWorldNotice(L("Could not save the parking prize. Retrying…", "Não foi possível salvar o prêmio. Tentando de novo…"));
                }
            }
            return usar && r is Resposta.MudouEtapa or Resposta.ConsumiuAcao or Resposta.Pagamento;
        }

        private string PromptChamado(Vector3 posicao, string usar)
        {
            if (!IsSinglePlayer) return "";
            if (chamado.Ativo)
                return DestinoChamado is Vector3 ponto && (posicao - ponto).sqrMagnitude < 4.2f * 4.2f &&
                    chamado.Trabalho is not (Tipo.Corrida or Tipo.Perseguicao or Tipo.Estacionamento) &&
                    (chamado.Trabalho != Tipo.Protecao || chamado.Perigo) ? $"{usar} · {ObjetivoChamado()}" : "";
            int regiao = CostaCity.RegionAt(posicao);
            if (regiao < 0 || regiao >= CostaCity.Districts.Length || !PodeIniciarChamado()) return "";
            if (PodeOferecerEstacionamento && NoPatioDaProva(regiao, posicao))
            {
                if (CarroDisponivelParaEstacionar)
                    return L($"{usar} · Precision parking", $"{usar} · Estacionamento de precisão");
                if (car == null)
                    return L("Park a car here to start the challenge", "Pare um carro aqui para iniciar a prova");
            }
            return (posicao - BalcaoChamados(regiao)).sqrMagnitude <= 3.2f * 3.2f
                ? L($"{usar} Get city dispatch", $"{usar} Pegar chamado da cidade") : "";
        }
    }
}
