using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private readonly CostaDiretorEventos diretorEventosHost = new CostaDiretorEventos();
        internal CostaEventoCidadeFrame EventoCidadeRecebido { get; private set; }
        private float intensidadeTemporalEventoHost;
        private float proximoPedidoEventoLocal;

        private void ResetEventosBridge()
        {
            diretorEventosHost.Reset();
            EventoCidadeRecebido = null;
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
            intensidadeTemporalEventoHost = diretorEventosHost.Tipo == TipoEventoCidade.TemporalOrla ? 1f : 0f;

            if (diretorEventosHost.Tipo != TipoEventoCidade.BlitzPolicial)
                return;

            Vector3 centro = new Vector3(diretorEventosHost.X, diretorEventosHost.Y, diretorEventosHost.Z);
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || peer.Pose == null || !peer.Pose.playing
                    || peer.UltimaBlitzDisparada == diretorEventosHost.Sequencia)
                {
                    continue;
                }

                float dist = Vector3.Distance(peer.Pose.pos, centro);
                float vel = peer.Pose.vehicle >= 0 && peer.Pose.vehicle < hostCars.Length
                    ? Mathf.Abs(hostCars[peer.Pose.vehicle].speed)
                    : 0f;

                if (CostaEventosCidadeRegras.BlitzDisparaPerseguicao(dist, peer.Pose.wantedLevel, vel))
                {
                    peer.UltimaBlitzDisparada = diretorEventosHost.Sequencia;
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

            if (HostUsesChaosRounds || !peer.Ready || peer.Pose == null || !peer.Pose.playing
                || diretorEventosHost.Tipo == TipoEventoCidade.Nenhum
                || msg.index != diretorEventosHost.Sequencia
                || peer.UltimoEventoRecompensado == diretorEventosHost.Sequencia)
            {
                return true;
            }

            bool valido;
            switch (diretorEventosHost.Tipo)
            {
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
                    valido = diretorEventosHost.Restante <= 6f ||
                        (peer.UltimaBlitzDisparada == diretorEventosHost.Sequencia && peer.Pose.wantedLevel == 0);
                    break;
                default:
                    valido = false;
                    break;
            }

            if (valido)
            {
                int bonus = CostaEventosCidadeRegras.BonusPorEvento(diretorEventosHost.Tipo);
                if (bonus > 0 && Reward(peer, bonus))
                    peer.UltimoEventoRecompensado = diretorEventosHost.Sequencia;
            }

            return true;
        }
    }
}
