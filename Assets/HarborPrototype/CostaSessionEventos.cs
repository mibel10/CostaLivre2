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
            foreach (Peer peer in peers)
                peer.PedidoEventoAte = 0f;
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

            bool blitz = diretorEventosHost.Tipo == TipoEventoCidade.BlitzPolicial;
            if (!blitz && diretorEventosHost.Tipo != TipoEventoCidade.CarnavalOrla)
                return;

            Vector3 centro = new Vector3(diretorEventosHost.X, diretorEventosHost.Y, diretorEventosHost.Z);
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || peer.Pose == null || !peer.Pose.playing
                    || string.IsNullOrEmpty(peer.ResumeKey))
                    continue;

                if (peer.PedidoEventoAte > 0f && (now >= peer.PedidoEventoAte || ConfirmarObjetivoDoEvento(peer)))
                    peer.PedidoEventoAte = 0f;
                if (!blitz || abordadosNaBlitz.Contains(peer.ResumeKey))
                    continue;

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
                        diretorEventosHost.Restante, peer.Pose.wantedLevel, abordadosNaBlitz.Contains(peer.ResumeKey));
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
