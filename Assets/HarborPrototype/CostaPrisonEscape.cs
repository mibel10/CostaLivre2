using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaPrisonEscape
    {
        internal static readonly Vector3 Cela = CostaCity.Station + new Vector3(0f, 0f, 11.5f);
        private static readonly Vector3 Painel = CostaCity.Station + new Vector3(3.7f, 0f, 17f);
        private static readonly Vector3 Patio = CostaCity.Station + new Vector3(0f, 0f, 19f);
        private readonly GameObject bloco, porta, portao;
        private readonly HarborCharacter guarda;
        private readonly CostaAlaDaPrisaoVisual alaVisual;
        private int etapa;
        private bool salaOnline;
        private float alerta, atacarEm;
        private CostaHackingMinigame fechadura;
        internal bool HackAtivo => fechadura != null;
        internal int DanoDoGuarda { get; private set; }
        internal Vector3 PosicaoDoGuarda => guarda.Root.position;
        internal bool Ativa => etapa > 0;
        internal CostaVehicle Carro { get; }

        internal CostaPrisonEscape(HarborBlockout arte, Transform pai)
        {
            bloco = new GameObject("Ala de detenção");
            bloco.transform.SetParent(pai, false);
            Color concreto = new(.37f, .40f, .43f), aco = new(.24f, .29f, .33f);
            Peca("Piso da detenção", Cela + new Vector3(0f, -.13f, 3.3f), new(10f, .25f, 9.6f), concreto);
            Peca("Parede da delegacia", Cela + new Vector3(0f, 1.6f, -1.6f), new(10f, 3.2f, .22f), concreto);
            Peca("Muro oeste", Cela + new Vector3(-5f, 1.6f, 3f), new(.24f, 3.2f, 9.2f), concreto);
            Peca("Muro leste", Cela + new Vector3(5f, 1.6f, 3f), new(.24f, 3.2f, 9.2f), concreto);
            var divisoriaOeste = Peca("Divisória da cela oeste", Cela + new Vector3(-1.6f, 1.45f, .2f), new(.16f, 2.9f, 3.4f), aco);
            var divisoriaLeste = Peca("Divisória da cela leste", Cela + new Vector3(1.6f, 1.45f, .2f), new(.16f, 2.9f, 3.4f), aco);
            porta = Peca("Porta da cela", Cela + new Vector3(0f, 1.42f, 1.9f), new(3.2f, 2.85f, .19f), aco);
            // A fechadura é sólida. Ao abrir a cela ou entrar na sala online,
            // remover o colisor junto da porta para deixar livre o centro da saída.
            var fechaduraFisica = Peca("Fechadura", porta.transform.position + new Vector3(0f, -.43f, -.11f), new(.25f, .30f, .07f), Color.yellow);
            fechaduraFisica.transform.SetParent(porta.transform, true);
            if (fechaduraFisica.TryGetComponent<Renderer>(out var renderFechadura)) renderFechadura.enabled = false;
            Peca("Muro do portão oeste", Patio + new Vector3(-3.2f, 1.6f, 0f), new(3.6f, 3.2f, .22f), concreto);
            Peca("Muro do portão leste", Patio + new Vector3(3.2f, 1.6f, 0f), new(3.6f, 3.2f, .22f), concreto);
            portao = Peca("Portão do pátio", Patio + Vector3.up * 1.5f, new(2.8f, 3f, .18f), aco);
            var painelFisico = Peca("Painel de segurança", Painel + Vector3.up, new(.38f, .48f, .20f), new(.27f, .62f, .48f));
            if (painelFisico.TryGetComponent<Renderer>(out var renderPainel)) renderPainel.enabled = false;
            alaVisual = new CostaAlaDaPrisaoVisual(arte, bloco.transform, Cela, Patio, Painel,
                porta, portao, divisoriaOeste, divisoriaLeste);
            guarda = arte.Person("Guarda do pátio", bloco.transform, Patio + new Vector3(-3.8f, 0f, -2.8f), aco);
            arte.PoliceUniform(guarda);
            Carro = new CostaVehicle(arte, pai, Patio + new Vector3(4f, 0f, 2f), 90f,
                new Color(.19f, .33f, .39f), style: CostaVehicle.Style.Compact);
            Encerrar();

            GameObject Peca(string nome, Vector3 centro, Vector3 tamanho, Color material)
            {
                GameObject peca = arte.Box(nome, centro, tamanho, material, solid: true, bake: false);
                peca.transform.SetParent(bloco.transform, true);
                return peca;
            }
        }

        internal Vector3 Iniciar()
        {
            bloco.SetActive(true);
            porta.SetActive(true);
            portao.SetActive(true);
            alaVisual.Atualizar(porta, portao);
            Carro.Root.gameObject.SetActive(true);
            Carro.ResetCombat();
            Carro.SetDamage(Vector2.zero);
            Carro.RecolocarNaOrigem();
            etapa = 1;
            alerta = atacarEm = 0f;
            fechadura = null;
            return Cela;
        }

        internal void Encerrar()
        {
            etapa = 0;
            fechadura = null;
            bloco.SetActive(salaOnline);
        }

        internal void ModoDaSala(bool online)
        {
            if (salaOnline == online) return;
            salaOnline = online;
            Encerrar();
            if (online)
            {
                porta.SetActive(false);
                portao.SetActive(false);
                alaVisual.Atualizar(porta, portao);
            }
        }

        internal void DesenharHack() => fechadura?.Desenhar();

        internal bool AtualizarFechadura(out string aviso)
        {
            aviso = null;
            if (fechadura == null) return false;
            fechadura.Atualizar();
            if (fechadura.Resultado == 0) return false;
            bool abriu = fechadura.Resultado == CostaHackingMinigame.Codigo("prisao", 0);
            fechadura = null;
            if (abriu)
            {
                porta.SetActive(false);
                alaVisual.Atualizar(porta, portao);
                etapa = 2;
                aviso = L("Reach the security panel in the yard.", "Chegue ao painel de segurança no pátio.");
            }
            else
            {
                alerta = .65f;
                aviso = L("The lock alarm sounded. Try the sequence again.", "O alarme da cela disparou. Tente a sequência de novo.");
            }
            return true;
        }

        internal bool Atualizar(Vector3 jogador, CostaVehicle veiculo, bool usar, out string aviso)
        {
            aviso = null;
            DanoDoGuarda = 0;
            if (!Ativa) return false;
            Vector3 antes = guarda.Root.position;
            Vector3 vigia = Patio + new Vector3(Mathf.PingPong(Time.time * 1.15f, 7.6f) - 3.8f, 0f, -2.8f);
            guarda.Root.position = vigia;
            if (Mathf.Abs(vigia.x - antes.x) > .001f)
                guarda.Root.rotation = Quaternion.Euler(0f, vigia.x > antes.x ? 90f : -90f, 0f);
            guarda.Animate(HarborCharacter.Motion.Walk);

            Vector3 origem = vigia + Vector3.up * 1.52f;
            Vector3 rumo = jogador + Vector3.up - origem;
            bool visivel = etapa >= 2 && rumo.sqrMagnitude < 9f * 9f &&
                Vector3.Dot(guarda.Root.forward, rumo.normalized) > .20f &&
                !Physics.Linecast(origem, jogador + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            alerta = Mathf.MoveTowards(alerta, visivel ? 1f : 0f, Time.deltaTime * (visivel ? 1.4f : .8f));
            if (visivel && alerta >= .9f && Time.time >= atacarEm)
            {
                atacarEm = Time.time + 1.05f;
                DanoDoGuarda = 9;
                guarda.Root.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(rumo, Vector3.up));
                guarda.HoldWeapon(true, 0f, true);
                aviso = L("The guard spotted you.", "O guarda avistou você.");
            }

            if (etapa == 1 && usar && (jogador - (Cela + Vector3.forward)).sqrMagnitude < 2.8f)
            {
                fechadura = new CostaHackingMinigame("prisao", 0);
                return true;
            }
            if (etapa == 2 && usar && (jogador - Painel).sqrMagnitude < 3.1f)
            {
                portao.SetActive(false);
                alaVisual.Atualizar(porta, portao);
                etapa++;
                aviso = L("Take the getaway car outside the gate.", "Pegue o carro de fuga do lado de fora.");
                return true;
            }
            if (etapa == 3 && veiculo == Carro && (jogador - Patio).sqrMagnitude > 32f * 32f)
            {
                Encerrar();
                aviso = L("Prison escape complete.", "Fuga da prisão concluída.");
            }
            return false;
        }
    }

    public sealed partial class HarborRun
    {
        private CostaPrisonEscape prisao;

        private void IniciarFugaDaPrisao()
        {
            if (prisao == null)
            {
                EndRun(RunState.Caught);
                return;
            }
            RegistrarFalhaBanco();
            if (jobs.Bag.Count > 0) jobs.ConfiscateLoot();
            if (car != null)
            {
                car.StopForBoarding();
                car = null;
                vehicleMotion.Clear();
                ApplyVehiclePresentation();
            }
            ResetFootMotion();
            playerModel.gameObject.SetActive(true);
            arsenal.SetVisible(true);
            policeSystem.ResetAll();
            wantedLevel = 0;
            pursuit = false;
            arrestProgress = 0;
            state = RunState.FindCargo;
            Vector3 ponto = prisao.Iniciar();
            player.enabled = false;
            player.transform.position = ponto;
            player.enabled = true;
            groundVelocity = knockbackVelocity = Vector3.zero;
            verticalSpeed = knockbackTimer = 0f;
            grounded = true;
            airbornePeak = ponto.y;
            yaw = pitch = 0f;
            arsenal.CancelarRecarga();
            PositionCamera(false, true);
            ShowWorldNotice(L("Escape the prison · use the cell lock", "Fuja da prisão · use a fechadura da cela"));
        }

        private bool AtualizarFugaDaPrisao(bool usar)
        {
            if (prisao?.Ativa != true) return false;
            bool consumiu = prisao.Atualizar(player.transform.position, car, usar, out string aviso);
            if (prisao.HackAtivo) SetCursor(false);
            if (prisao.DanoDoGuarda > 0)
            {
                encounter.TakeDamage(prisao.DanoDoGuarda,FonteDanoSolo.Prisao);
                effects.CombatFeedback(prisao.PosicaoDoGuarda, prisao.DanoDoGuarda);
                if (encounter.Health <= 0) TriggerSoloDeath(fromContract: false);
            }
            if (!string.IsNullOrEmpty(aviso)) ShowWorldNotice(aviso);
            return consumiu;
        }
    }
}
