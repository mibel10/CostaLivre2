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
        private int sequenciaDosRecibos;

        private void SincronizarRecibosDoEvento()
        {
            int sequencia = diretorEventosHost.Tipo == TipoEventoCidade.Nenhum ? 0 : diretorEventosHost.Sequencia;
            if (sequenciaDosRecibos == sequencia) return;
            sequenciaDosRecibos = sequencia;
            recibosDoEvento.Clear();
            abordadosNaBlitz.Clear();
        }

        private void ResetEventosBridge()
        {
            diretorEventosHost.Reset();
            SincronizarRecibosDoEvento();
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
            SincronizarRecibosDoEvento();
            intensidadeTemporalEventoHost = diretorEventosHost.Tipo == TipoEventoCidade.TemporalOrla ? 1f : 0f;

            if (diretorEventosHost.Tipo != TipoEventoCidade.BlitzPolicial)
                return;

            Vector3 centro = new Vector3(diretorEventosHost.X, diretorEventosHost.Y, diretorEventosHost.Z);
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || peer.Pose == null || !peer.Pose.playing
                    || string.IsNullOrEmpty(peer.ResumeKey) || abordadosNaBlitz.Contains(peer.ResumeKey))
                {
                    continue;
                }

                float dist = Vector3.Distance(peer.Pose.pos, centro);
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
                        (abordadosNaBlitz.Contains(peer.ResumeKey) && peer.Pose.wantedLevel == 0);
                    break;
                default:
                    valido = false;
                    break;
            }

            if (valido)
            {
                int bonus = CostaEventosCidadeRegras.BonusPorEvento(diretorEventosHost.Tipo);
                // O próprio ledger retenta se estiver ocupado, mesmo se o Peer sair.
                if (bonus > 0 && ledger?.RegistrarServico(peer.Account, bonus, Time.unscaledTime, evento: true) != null)
                    recibosDoEvento.Add(peer.ResumeKey);
            }

            return true;
        }
    }
}
