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
        internal static Vector3 BalcaoChamados(int regiao)
        {
            int id = Mathf.Clamp(regiao, 0, CostaCity.Districts.Length - 1);
            return new Vector3(-44f, .13f, CostaCity.Districts[id].Center + 6f);
        }

        private string NomeChamado(Tipo tipo) => tipo switch
        {
            Tipo.Entrega => L("City dispatch · Delivery", "Chamado · Entrega"),
            Tipo.Resgate => L("City dispatch · Rescue", "Chamado · Resgate"),
            Tipo.Perseguicao => L("City dispatch · Pursuit", "Chamado · Perseguição"),
            Tipo.Investigacao => L("City dispatch · Investigation", "Chamado · Investigação"),
            Tipo.Corrida => L("City dispatch · Timed race", "Chamado · Corrida"),
            _ => L("City dispatch · Escort", "Chamado · Proteção")
        };

        private Vector3? DestinoChamado => chamado.Ativo && !chamado.Pagar
            ? chamado.Movel
                ? Vector3.Lerp(pontosChamado[0], pontosChamado[2], chamado.RotaMovel)
                : pontosChamado[Mathf.Clamp(chamado.Etapa, 0, 2)]
            : null;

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
                if (!usar || regiao < 0 || regiao >= CostaCity.Districts.Length ||
                    (BalcaoChamados(regiao) - posicao).sqrMagnitude > 3.2f * 3.2f || !PodeIniciarChamado())
                    return false;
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
            if (!chamado.Pagar && (FreteAtivo || harborJob || jobs.InProgress || encounter.Active))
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
            Resposta r = chamado.Passar(Time.deltaTime, distancia, carroDoChamado == car && car != null && CanUseDrivingControls,
                Mathf.Abs(car?.Speed ?? 0), usar);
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
                ShowWorldNotice(L("Dispatch failed", "Chamado falhou"));
            }
            if (r == Resposta.Pagamento && Time.unscaledTime >= pagarChamadoApos)
            {
                pagarChamadoApos = Time.unscaledTime + 1.5f;
                int premio = chamado.Premio(Mathf.RoundToInt(Vector3.Distance(pontosChamado[0], pontosChamado[2])));
                if (jobs.Account.cash > CostaLedger.Limit - premio)
                {
                    ShowWorldNotice(L("Dispatch payment on hold · make room in your wallet",
                        "Pagamento pendente · libere espaço na carteira"));
                    return false;
                }
                if (jobs.Ledger.Apply(jobs.Account, CostaLedger.Operation.Reward, premio))
                {
                    if (chamado.Trabalho is Tipo.Entrega or Tipo.Resgate or Tipo.Protecao)
                        worldInteractive?.AddReputation(pontosChamado[0], chamado.Trabalho == Tipo.Entrega ? 20 : 35);
                    CancelarChamado();
                    ShowWorldNotice(L($"Dispatch complete · +${premio}", $"Chamado concluído · +${premio}"));
                }
            }
            return usar && r is Resposta.MudouEtapa or Resposta.ConsumiuAcao or Resposta.Pagamento;
        }

        private string PromptChamado(Vector3 posicao, string usar)
        {
            if (!IsSinglePlayer) return "";
            if (chamado.Ativo)
                return DestinoChamado is Vector3 ponto && (posicao - ponto).sqrMagnitude < 4.2f * 4.2f &&
                    chamado.Trabalho is not (Tipo.Corrida or Tipo.Perseguicao) &&
                    (chamado.Trabalho != Tipo.Protecao || chamado.Perigo) ? $"{usar} · {ObjetivoChamado()}" : "";
            int regiao = CostaCity.RegionAt(posicao);
            return regiao >= 0 && regiao < CostaCity.Districts.Length && PodeIniciarChamado() &&
                (posicao - BalcaoChamados(regiao)).sqrMagnitude <= 3.2f * 3.2f
                ? L($"{usar} Get city dispatch", $"{usar} Pegar chamado da cidade") : "";
        }
    }
}
