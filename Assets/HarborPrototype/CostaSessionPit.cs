using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private CostaPoliceSystem policiaDaSessao;
        private readonly CostaCooldownPit pitCooldownOnline = new CostaCooldownPit();
        private int sequenciaPolicia, ultimoAlvoDasViaturas;
        private CostaPoliceFrame quadroPoliciaRecebido, quadroPoliciaHost;
        private CostaDespachoPolicial despachoPoliciaHost;
        private bool temPitRecebido, temPitFxRecebido;
        private Vector3 pitDirecaoRecebida, pitFxPonto;
        private PitImpulso pitImpulsoRecebido;
        private float pitFxIntensidade;
        private float proximoPedidoPitLocal;

        internal CostaPoliceFrame PoliciaRecebida => quadroPoliciaRecebido;
        internal CostaDespachoNet DespachoPolicialAtual => Hosting
            ? despachoPoliciaHost.Atual
            : quadroPoliciaRecebido != null ? quadroPoliciaRecebido.despacho : default;

        internal void AttachPoliceSystem(CostaPoliceSystem police) => policiaDaSessao = police;

        private void ResetPoliceBridge()
        {
            sequenciaPolicia = ultimoAlvoDasViaturas = 0;
            quadroPoliciaRecebido = quadroPoliciaHost = null;
            despachoPoliciaHost.Reset();
            pitCooldownOnline.Limpar();
            temPitRecebido = false;
            temPitFxRecebido = false;
            pitDirecaoRecebida = default;
            pitFxPonto = default;
            pitImpulsoRecebido = default;
            pitFxIntensidade = 0f;
            proximoPedidoPitLocal = 0f;
        }

        private Peer SelecionarProcurado(float agora, int minimo = 1, int anterior = 0)
        {
            Peer alvo = null;
            int nivel = minimo - 1;
            bool emContato = false;
            foreach (Peer peer in peers)
            {
                var pose = peer.Pose;
                if (!peer.Ready || pose == null || !pose.playing || pose.police ||
                    agora < peer.HeldUntil || pose.wantedLevel < minimo || pose.wantedLevel < nivel)
                    continue;

                var fase = peer.Rastro.Fase(agora);
                if (fase is FaseProcura.Nenhuma or FaseProcura.Aviso)
                    continue;
                bool contato = fase == FaseProcura.Contato;
                if (alvo != null && pose.wantedLevel == nivel)
                {
                    // No empate de estrelas, contato confirmado vale mais que busca.
                    // Depois, manter a patrulha no alvo ou desempatar pelo ID da sala.
                    if (emContato && !contato) continue;
                    if (emContato == contato && pose.id != anterior &&
                        (alvo.Pose.id == anterior || pose.id >= alvo.Pose.id)) continue;
                }

                alvo = peer;
                nivel = pose.wantedLevel;
                emContato = contato;
            }
            return alvo;
        }

        // A malha visual de um carro remoto pode nem estar carregada no host.
        // O quadro autoritativo é lido uma vez e só durante contato.
        private Peer AlvoDaPatrulha(float now, out AlvoViatura veiculo)
        {
            veiculo = default;
            Peer alvo = SelecionarProcurado(now, anterior: ultimoAlvoDasViaturas);
            if (alvo == null || alvo.Rastro.Fase(now) != FaseProcura.Contato) return alvo;
            int indice = alvo.Pose.vehicle;
            if (indice >= 0 && indice < hostCars.Length && hostCars[indice] is { wrecked: false } carro)
            {
                var giro = Quaternion.Euler(0f, carro.yaw, 0f);
                veiculo = new AlvoViatura(carro.pos, giro * Vector3.forward, giro * Vector3.right, carro.speed);
            }
            return alvo;
        }

        private void TickPoliceHost(float now, float delta)
        {
            if (policiaDaSessao == null || HostUsesChaosRounds)
                return;

            Peer alvo = AlvoDaPatrulha(now, out AlvoViatura targetCar);
            ultimoAlvoDasViaturas = alvo?.Pose.id ?? 0;
            if (alvo == null)
            {
                despachoPoliciaHost.Atualizar(0, FaseProcura.Nenhuma, 4,
                    CategoriaVeiculoDespacho.APe, false, false, false, now);
                policiaDaSessao.TickOnlineHost(delta, now, Vector3.zero, default, 0, 0, default,
                    out _, out _, out _);
                return;
            }

            Vector2 planoAlvo = new(alvo.Pose.pos.x, alvo.Pose.pos.z);
            int regiaoAlvo = CostaArquipelago.Ilha.Contains(planoAlvo) || CostaArquipelago.Passarela.Contains(planoAlvo)
                ? 5
                : CostaCity.RegionAt(alvo.Pose.pos);
            CategoriaVeiculoDespacho catAlvo = alvo.Pose.vehicle >= 0 && alvo.Pose.vehicle < sceneVehicles.Length &&
                sceneVehicles[alvo.Pose.vehicle] != null
                ? CostaPoliceSystem.CategoriaDeEstilo(sceneVehicles[alvo.Pose.vehicle].VisualStyle)
                : CategoriaVeiculoDespacho.APe;
            bool armadoAlvo = alvo.Pose.equipped > 0;
            despachoPoliciaHost.Atualizar(alvo.Pose.wantedLevel, alvo.Rastro.Fase(now), regiaoAlvo,
                catAlvo, armadoAlvo, policiaDaSessao.SwatAtiva, policiaDaSessao.HelicopteroAtivo, now);

            if (policiaDaSessao.TickOnlineHost(delta, now, alvo.Pose.pos, targetCar, alvo.Pose.id,
                    alvo.Pose.wantedLevel, alvo.Rastro, out PitEvento ev,
                    out Vector3 pitDir, out PitImpulso pitImp))
            {
                AplicarPitAutorizadoNoHost(alvo, 0, pitDir, pitImp, ev.Ponto, ev.Intensidade, now);
            }
        }

        private CostaPoliceFrame CapturePolice(float now)
        {
            if (policiaDaSessao == null || HostUsesChaosRounds)
                return null;
            // TickHost serializa o mundo inteiro antes de enfileirar os bytes;
            // não se compartilha esta referência mutável com o transporte.
            quadroPoliciaHost ??= new CostaPoliceFrame();
            policiaDaSessao.PreencherQuadroDaPatrulha(quadroPoliciaHost, ++sequenciaPolicia);
            quadroPoliciaHost.despacho = despachoPoliciaHost.Atual;
            return quadroPoliciaHost;
        }

        private void ApplyPolice(CostaPoliceFrame frame)
        {
            if (Hosting || frame == null || !CostaPerseguicaoRegras.ValidarQuadroPolicial(frame))
                return;
            // A retomada em outra sessão limpa o quadro em ResetPoliceBridge.
            // Atraso grande na mesma sessão não é motivo para voltar no tempo.
            if (quadroPoliciaRecebido == null || unchecked(frame.sequence - quadroPoliciaRecebido.sequence) > 0)
                quadroPoliciaRecebido = frame;
        }

        internal void PedirPit(int alvoId)
        {
            float agora = Time.realtimeSinceStartup;
            if (!Online || agora < proximoPedidoPitLocal)
                return;
            proximoPedidoPitLocal = agora + 0.5f;
            Send(new Frame { type = "pit_pedido", id = alvoId });
        }

        private bool ComandoDePit(Peer peer, Frame msg, float agora)
        {
            if (msg.type != "pit_pedido")
                return false;
            if (HostUsesChaosRounds || !peer.Ready || peer.Pose == null || !peer.Pose.playing
                || !peer.Pose.police || peer.Pose.vehicle < 0 || peer.Pose.vehicle >= sceneVehicles.Length)
                return true;

            // Evite capturar a mensagem: até as poses passam por este filtro.
            Peer alvo = null;
            foreach (var p in peers)
                if (p.Ready && p.Pose != null && p.Pose.playing && p.Pose.id == msg.id)
                {
                    alvo = p;
                    break;
                }
            if (alvo == null || alvo == peer || alvo.Pose.vehicle < 0 || alvo.Pose.vehicle >= sceneVehicles.Length)
                return true;

            Vehicle vAgr = hostCars[peer.Pose.vehicle];
            Vehicle vAlvo = hostCars[alvo.Pose.vehicle];
            float dist = Vector3.Distance(vAgr.pos, vAlvo.pos);
            float angulo = Mathf.Abs(Mathf.DeltaAngle(vAgr.yaw, vAlvo.yaw));
            float velAgr = Mathf.Abs(vAgr.speed);
            float velAlvo = Mathf.Abs(vAlvo.speed);

            if (!CostaPerseguicaoRegras.PitDeJogadorValido(dist, angulo, velAgr, velAlvo,
                    peer.Pose.police, alvo.Pose.wantedLevel))
                return true;
            if (!pitCooldownOnline.Pode(peer.Pose.id, alvo.Pose.id, agora))
                return true;

            Vector3 alvoRight = Quaternion.Euler(0f, vAlvo.yaw, 0f) * Vector3.right;
            int side = Vector3.Dot(alvoRight, vAgr.pos - vAlvo.pos) >= 0f ? -1 : 1;
            PitImpulso imp = CostaPerseguicaoRegras.CalcularPit(velAlvo, velAgr, side, false);
            Vector3 dirLateral = alvoRight * side;
            AplicarPitAutorizadoNoHost(alvo, peer.Pose.id, dirLateral, imp, vAlvo.pos,
                Mathf.Clamp01(Mathf.Abs(imp.Giro) / 320f), agora);
            return true;
        }

        private void AplicarPitAutorizadoNoHost(Peer alvo, int agressorId, Vector3 dirLateral,
            PitImpulso imp, Vector3 ponto, float intensidade, float agora)
        {
            pitCooldownOnline.Registrar(agressorId, alvo.Pose.id, agora);
            imp = CostaHeistCoopRegras.AjustarPitParaPapel(imp, EhMotoristaEmFuga(alvo));
            alvo.PitRestante = imp.Duracao;
            alvo.PitGiro = imp.Giro;

            alvo.Wire.Send(JsonUtility.ToJson(new Frame
            {
                type = "pit",
                protocol = Protocol,
                id = agressorId,
                direction = dirLateral,
                point = ponto,
                amount = Mathf.RoundToInt(imp.Giro * 10f),
                index = Mathf.RoundToInt(imp.Duracao * 1000f),
                harmAmount = Mathf.RoundToInt(imp.Dano * 10f),
                option = Mathf.RoundToInt(imp.Lateral * 100f)
            }));

            string fxJson = JsonUtility.ToJson(new Frame
            {
                type = "pit_fx",
                protocol = Protocol,
                point = ponto,
                amount = Mathf.RoundToInt(intensidade * 100f)
            });
            foreach (Peer p in peers)
            {
                if (p.Ready && p.Pose != null && p.Pose.playing && (p.Pose.pos - ponto).sqrMagnitude < 62f * 62f)
                    p.Wire.Send(fxJson);
            }
        }

        private bool ReceberComandoPitCliente(Frame msg)
        {
            if (msg.type == "pit")
            {
                if (!PosicaoFinita(msg.direction) || !PosicaoFinita(msg.point) || msg.index <= 0)
                    return true;
                pitDirecaoRecebida = msg.direction;
                pitFxPonto = msg.point;
                pitImpulsoRecebido = new PitImpulso(
                    msg.option / 100f,
                    msg.amount / 10f,
                    Mathf.Min(CostaPerseguicaoRegras.PitDuracaoMax, msg.index / 1000f),
                    msg.harmAmount / 10f);
                temPitRecebido = true;
                return true;
            }

            if (msg.type == "pit_fx")
            {
                if (!PosicaoFinita(msg.point))
                    return true;
                pitFxPonto = msg.point;
                pitFxIntensidade = Mathf.Clamp01(msg.amount / 100f);
                temPitFxRecebido = true;
                return true;
            }

            return false;
        }

        internal bool TryConsumirPitRecebido(out Vector3 direcao, out PitImpulso impulso, out Vector3 ponto)
        {
            if (!temPitRecebido)
            {
                direcao = default;
                impulso = default;
                ponto = default;
                return false;
            }
            direcao = pitDirecaoRecebida;
            impulso = pitImpulsoRecebido;
            ponto = pitFxPonto;
            temPitRecebido = false;
            return true;
        }

        internal bool TryConsumirPitFxRecebido(out Vector3 ponto, out float intensidade)
        {
            if (!temPitFxRecebido)
            {
                ponto = default;
                intensidade = 0f;
                return false;
            }
            ponto = pitFxPonto;
            intensidade = pitFxIntensidade;
            temPitFxRecebido = false;
            return true;
        }
    }
}
