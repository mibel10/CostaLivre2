using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private readonly CostaDiretorEventos diretorEventosHost = new CostaDiretorEventos();
        internal CostaEventoCidadeFrame EventoCidadeRecebido { get; private set; }
        private float intensidadeTemporalEventoHost;
        private float proximoPedidoEventoLocal;

        // A chave é a da conta autenticada pelo anfitrião, não a conexão temporária.
        // Recibos do evento ativo sobrevivem à troca de Peer e à expiração da retomada.
        private readonly HashSet<string> recibosDoEvento = new();
        private readonly HashSet<string> abordadosNaBlitz = new();
        private readonly HashSet<string> visitantesDaBlitz = new();
        private int sequenciaDosRecibos;
        internal int SinalEventoRecebido { get; private set; }
        // Carimbos expiram no fim da atividade e podem acompanhar uma retomada.
        // A conexão antiga nunca transfere tempo parcial de permanência.
        private readonly Dictionary<string, (CostaRondaUrbana rota, float instante)> carimbos = new();

        private int SinalDoEvento(Peer peer)
        {
            if (HostUsesChaosRounds || !CostaRondaUrbana.Suporta(diretorEventosHost.Tipo)
                || string.IsNullOrEmpty(peer.ResumeKey)) return 0;
            if (recibosDoEvento.Contains(peer.ResumeKey))
                return ledger.TemPagamentoServico(peer.Account, evento: true)
                    ? CostaRondaUrbana.Entregue : CostaRondaUrbana.Recebido;
            return carimbos.TryGetValue(peer.ResumeKey, out var registro)
                ? registro.rota.Sinal(diretorEventosHost.Tipo) : 0;
        }

        private void PercorrerEvento(Peer peer, float now, float dt)
        {
            var avatar = peer.Pose;
            var tipo = diretorEventosHost.Tipo;
            string chave = peer.ResumeKey;
            if (recibosDoEvento.Contains(chave)) return;
            bool iniciado = carimbos.TryGetValue(chave, out var registro);
            if (registro.rota.Completa)
            {
                if (now >= peer.PedidoEventoAte) RegistrarRonda(peer, now);
                return;
            }
            if (now - registro.instante > .35f)
                registro.rota.Interromper();
            bool ativo = avatar.health > 0 && avatar.seat < 0 && avatar.lift < 0
                && peer.Football == null && now >= peer.DoorUntil && now >= peer.HeldUntil &&
                peer.LastPose <= now && now - peer.LastPose <= .35f;
            bool aPe = ativo && avatar.vehicle < 0;
            var carro = ativo && avatar.vehicle >= 0 && avatar.vehicle < hostCars.Length
                ? hostCars[avatar.vehicle] : null;
            bool conduz = carro != null && !carro.wrecked && avatar.seatIndex == 0 &&
                avatar.id > 0 && carro.driver == avatar.id;
            Vector3 ponto = conduz ? carro.pos : avatar.pos;
            registro.rota.Avancar(tipo, dt, ponto.x, ponto.y, ponto.z, aPe, conduz, conduz ? carro.speed : 0f);
            // Sem entrada na área não alocar uma posição no dicionário para cada espectador.
            if (iniciado || registro.rota.Iniciada)
                carimbos[chave] = (registro.rota, now);
            if (registro.rota.Completa) RegistrarRonda(peer, now);
        }

        private void RegistrarRonda(Peer peer, float now)
        {
            // Não perder o último carimbo se o evento acabar antes de uma ida
            // e volta de rede. Uma operação de gravação pendente já tem recibo.
            peer.PedidoEventoAte = ConfirmarObjetivoDoEvento(peer) ? 0f : now + .5f;
        }

        private void InterromperRonda(string chave)
        {
            if (string.IsNullOrEmpty(chave) || !carimbos.TryGetValue(chave, out var registro)) return;
            registro.rota.Interromper();
            carimbos[chave] = registro;
        }

        private void SincronizarRecibosDoEvento()
        {
            int sequencia = diretorEventosHost.Tipo == TipoEventoCidade.Nenhum ? 0 : diretorEventosHost.Sequencia;
            if (sequenciaDosRecibos == sequencia) return;
            sequenciaDosRecibos = sequencia;
            recibosDoEvento.Clear();
            abordadosNaBlitz.Clear();
            visitantesDaBlitz.Clear();
            carimbos.Clear();
            foreach (Peer peer in peers)
                peer.PedidoEventoAte = 0f;
        }

        private void ResetEventosBridge()
        {
            diretorEventosHost.Reset();
            SincronizarRecibosDoEvento();
            EventoCidadeRecebido = null;
            SinalEventoRecebido = 0;
            intensidadeTemporalEventoHost = 0f;
            proximoPedidoEventoLocal = 0f;
        }

        private void TickEventosHost(float now, float delta)
        {
            if (HostUsesChaosRounds)
            {
                intensidadeTemporalEventoHost = 0f;
                return;
            }

            diretorEventosHost.Atualizar(delta, false, Mathf.RoundToInt(now * 100f));
            SincronizarRecibosDoEvento();
            intensidadeTemporalEventoHost = diretorEventosHost.Tipo == TipoEventoCidade.TemporalOrla ? 1f : 0f;

            bool blitz = diretorEventosHost.Tipo == TipoEventoCidade.BlitzPolicial;
            bool percurso = CostaRondaUrbana.Suporta(diretorEventosHost.Tipo);
            if (!blitz && !percurso && diretorEventosHost.Tipo != TipoEventoCidade.CarnavalOrla)
                return;

            Vector3 centro = new Vector3(diretorEventosHost.X, diretorEventosHost.Y, diretorEventosHost.Z);
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || peer.Pose == null || !peer.Pose.playing
                    || string.IsNullOrEmpty(peer.ResumeKey))
                    continue;

                if (percurso)
                {
                    if (peer.RondasUrbanas) PercorrerEvento(peer, now, delta);
                    continue;
                }
                if (peer.PedidoEventoAte > 0f && (now >= peer.PedidoEventoAte || ConfirmarObjetivoDoEvento(peer)))
                    peer.PedidoEventoAte = 0f;
                if (!blitz || peer.Pose.health <= 0 || now < peer.HeldUntil)
                    continue;

                float dist = Vector3.Distance(peer.Pose.pos, centro);
                if (dist <= CostaEventosCidadeRegras.RaioBlitz)
                    visitantesDaBlitz.Add(peer.ResumeKey);
                if (abordadosNaBlitz.Contains(peer.ResumeKey))
                    continue;
                float vel = peer.Pose.vehicle >= 0 && peer.Pose.vehicle < hostCars.Length
                    ? Mathf.Abs(hostCars[peer.Pose.vehicle].speed)
                    : 0f;

                if (CostaEventosCidadeRegras.BlitzDisparaPerseguicao(dist, peer.Pose.wantedLevel, vel))
                {
                    abordadosNaBlitz.Add(peer.ResumeKey);
                    RaiseHeat(peer, now, false);
                }
            }
        }

        private CostaEventoCidadeFrame CaptureEventoCidade()
        {
            if (HostUsesChaosRounds)
                return null;
            return diretorEventosHost.CapturarQuadro();
        }

        private void ApplyEventoCidade(CostaEventoCidadeFrame frame)
        {
            if (frame == null)
            {
                EventoCidadeRecebido = null;
                return;
            }

            if (!CostaEventosCidadeRegras.ValidarQuadro(frame))
                return;

            EventoCidadeRecebido = frame;
        }

        internal void PedirRecompensaEvento(int sequencia)
        {
            if (!Online || sequencia <= 0 || Time.realtimeSinceStartup < proximoPedidoEventoLocal)
                return;

            proximoPedidoEventoLocal = Time.realtimeSinceStartup + 0.5f;
            Send(new Frame { type = "evento_recompensa", index = sequencia });
        }

        private bool ComandoDeEvento(Peer peer, Frame msg, float agora)
        {
            if (msg.type != "evento_recompensa")
                return false;

            SincronizarRecibosDoEvento();
            if (HostUsesChaosRounds || !peer.Ready || peer.Pose == null || !peer.Pose.playing
                || diretorEventosHost.Tipo == TipoEventoCidade.Nenhum
                || msg.index != diretorEventosHost.Sequencia
                || string.IsNullOrEmpty(peer.ResumeKey) || recibosDoEvento.Contains(peer.ResumeKey))
            {
                return true;
            }

            // Só o último carimbo no Tick do anfitrião dispara o prêmio.
            if (CostaRondaUrbana.Suporta(diretorEventosHost.Tipo)) return true;

            // O pedido único pode preceder a pose que confirma a entrada ou
            // saída da área. Só o host valida o objetivo; uma cópia do pedido
            // não prolonga a janela, nem uma conexão nova herda a intenção.
            if (agora >= peer.PedidoEventoAte)
            {
                peer.PedidoEventoAte = !ConfirmarObjetivoDoEvento(peer) &&
                    diretorEventosHost.Tipo != TipoEventoCidade.TemporalOrla ? agora + .75f : 0f;
            }
            return true;
        }

        private bool ConfirmarObjetivoDoEvento(Peer peer)
        {
            bool valido;
            switch (diretorEventosHost.Tipo)
            {
                case TipoEventoCidade.CorreioDoClube:
                case TipoEventoCidade.RitmoDaLinha:
                    valido = peer.RondasUrbanas && SinalDoEvento(peer) == CostaRondaUrbana.Entregue;
                    break;
                case TipoEventoCidade.CarnavalOrla:
                {
                    Vector3 centro = new Vector3(diretorEventosHost.X, diretorEventosHost.Y, diretorEventosHost.Z);
                    float raioSq = CostaEventosCidadeRegras.RaioCarnaval * CostaEventosCidadeRegras.RaioCarnaval;
                    valido = (peer.Pose.pos - centro).sqrMagnitude <= raioSq;
                    break;
                }
                case TipoEventoCidade.TemporalOrla:
                    valido = diretorEventosHost.Restante <= 6f;
                    break;
                case TipoEventoCidade.BlitzPolicial:
                {
                    Vector3 centro = new Vector3(diretorEventosHost.X, diretorEventosHost.Y, diretorEventosHost.Z);
                    valido = CostaEventosCidadeRegras.BlitzConcluida(Vector3.Distance(peer.Pose.pos, centro),
                        diretorEventosHost.Restante, peer.Pose.wantedLevel, visitantesDaBlitz.Contains(peer.ResumeKey),
                        abordadosNaBlitz.Contains(peer.ResumeKey));
                    break;
                }
                default:
                    valido = false;
                    break;
            }

            if (!valido) return false;
            if (recibosDoEvento.Contains(peer.ResumeKey)) return true;
            int bonus = CostaEventosCidadeRegras.BonusPorEvento(diretorEventosHost.Tipo);
            // O ledger retenta o pagamento mesmo se o jogador sair depois da confirmação.
            if (bonus <= 0 || ledger?.RegistrarServico(peer.Account, bonus, Time.unscaledTime, evento: true) == null)
                return false;
            recibosDoEvento.Add(peer.ResumeKey);
            return true;
        }
    }
}
