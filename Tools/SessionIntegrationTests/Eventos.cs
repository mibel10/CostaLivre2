using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarVisitaBlitz31(RedeKcp rede = null)
        {
            using var lab = new Laboratorio(2, rede: rede);
            var host = lab.Host;
            var visitante = lab.salas[1];
            var participante = lab.Par(1);
            var diretor = host.diretorEventosHost;
            int saldo = visitante.Cash;
            diretor.Forcar(TipoEventoCidade.BlitzPolicial, 4f);
            var centro = new Vector3(diretor.X, diretor.Y, diretor.Z);
            var fora = centro + Vector3.right * 33f;
            lab.Posicionar(0, centro + Vector3.left * 33f);
            lab.Posicionar(1, fora);
            lab.Esperar(() => visitante.EventoCidadeRecebido?.sequence == diretor.Sequencia, "ocorrência recebida");
            Verificar(!host.ConfirmarObjetivoDoEvento(participante) && visitante.Cash == saldo,
                "ficar longe não completa a ocorrência");
            lab.Posicionar(1, centro);
            lab.Esperar(() => host.visitantesDaBlitz.Contains(participante.ResumeKey), "presença gravada pelo anfitrião");
            Verificar(!host.ConfirmarObjetivoDoEvento(participante), "presença sozinha não termina a ocorrência");
            lab.Posicionar(1, fora);
            visitante.PedirRecompensaEvento(diretor.Sequencia);
            lab.Esperar(() => visitante.Cash == saldo + CostaEventosCidadeRegras.BonusBlitz, "visita e saída pagas");
            Verificar(host.ConfirmarObjetivoDoEvento(participante) &&
                participante.Account.cash == saldo + CostaEventosCidadeRegras.BonusBlitz,
                "prêmio não se repete");
            diretor.Forcar(TipoEventoCidade.BlitzPolicial, 4f);
            lab.Esperar(() => visitante.EventoCidadeRecebido?.sequence == diretor.Sequencia, "ocorrência seguinte recebida");
            Verificar(!host.ConfirmarObjetivoDoEvento(participante), "a visita não vaza entre eventos");
        }

        // Transporte, comandos, snapshots e ledger reais. Os pontos são
        // precondições da cena do laboratório, não simulação de caminhada.
        private static void TestarRondas(RedeKcp rede = null)
        {
            using var l = new Laboratorio(2, rede: rede);
            var host = l.Host;
            var cliente = l.salas[1];
            int caixa = l.Par(1).Credits, caixaHost = l.Par(0).Credits;
            var diretor = host.diretorEventosHost;
            var tipo = TipoEventoCidade.CorreioDoClube;
            Verificar(l.Par(1).RondasUrbanas && l.Par(0).RondasUrbanas, "capacidade de ronda negociada");
            diretor.Forcar(tipo);
            int seq = diretor.Sequencia;
            l.Esperar(() => cliente.EventoCidadeRecebido?.sequence == seq && host.EventoCidadeRecebido?.sequence == seq,
                "início nas duas pontas");
            cliente.PedirRecompensaEvento(seq);
            var feira = CostaOrlaPorto.Feira;
            l.Posicionar(1, new Vector3(feira.X, 0f, feira.Z));
            for (int i = 0; i < 30; i++) l.Passo();
            Verificar(cliente.SinalEventoRecebido == 0 && l.Par(1).Credits == caixa, "feira sozinha não pontua");
            for (int i = 0; i < CostaRondaUrbana.Etapas; i++)
            {
                if (i == 2 && rede == null) l.gravacoesRestantes = 0;
                var ponto = CostaRondaUrbana.Alvo(tipo, i);
                l.Posicionar(1, new Vector3(ponto.X, 0f, ponto.Z));
                l.Esperar(() => cliente.SinalEventoRecebido >= 100 * (i + 1), "carimbo " + i, 240);
                Verificar(host.SinalEventoRecebido == 0 && l.Par(0).Credits == caixaHost, "progresso individual");
                if (i != 0 || rede != null) continue;
                l.Cair(1);
                l.Voltar(1);
                l.Esperar(() => cliente.SinalEventoRecebido == 100, "primeiro carimbo após retomada");
            }
            int pago = caixa + CostaEventosCidadeRegras.BonusCorreio;
            if (rede == null)
            {
                Verificar(l.errosDeDisco > 0 && cliente.SinalEventoRecebido == CostaRondaUrbana.Entregue &&
                    l.Par(1).Credits == caixa && cliente.Cash == caixa, "disco ocupado não confirma nem antecipa dinheiro");
                l.gravacoesRestantes = int.MaxValue;
            }
            l.Esperar(() => cliente.SinalEventoRecebido == CostaRondaUrbana.Recebido &&
                l.Par(1).Credits == pago && cliente.Cash == pago, "crédito sem pedido do cliente");
            cliente.PedirRecompensaEvento(seq);
            for (int i = 0; i < 30; i++) l.Passo();
            var conta = new CostaLedger(l.caminho).Get(l.Par(1).ResumeKey);
            Verificar(l.Par(1).Credits == pago && conta.cash == pago && conta.history.Length == 1 &&
                conta.history[0].amount == CostaEventosCidadeRegras.BonusCorreio, "um único crédito ao reabrir o ledger");

            // Hello anterior não tem a capacidade. O formato anterior de
            // estado também não tinha o campo de progresso individual.
            var hello = JsonUtility.FromJson<Frame>("{\"type\":\"hello\",\"atividadesDaSala\":true}");
            Verificar(!hello.rondasUrbanas, "capacidade opcional desligada");
            l.Par(1).RondasUrbanas = hello.rondasUrbanas;
            diretor.Forcar(TipoEventoCidade.RitmoDaLinha);
            l.Esperar(() => cliente.EventoCidadeRecebido == null && cliente.SinalEventoRecebido == 0
                && host.EventoCidadeRecebido?.tipo == (int)TipoEventoCidade.RitmoDaLinha,
                "sala nova oculta a ronda somente para o cliente antigo");
            diretor.Forcar(TipoEventoCidade.CarnavalOrla);
            l.Esperar(() => cliente.EventoCidadeRecebido?.tipo == (int)TipoEventoCidade.CarnavalOrla,
                "cliente antigo ainda vê carnaval");
            var antigo = JsonUtility.FromJson<Frame>("{\"type\":\"state\",\"eventoCidade\":{\"tipo\":3,\"sequence\":2,\"restante\":8,\"recompensa\":220}}");
            cliente.ApplyEventoCidade(antigo.eventoCidade);
            Verificar(antigo.sinalEvento == 0 && cliente.EventoCidadeRecebido?.sequence == 2 && cliente.Online,
                "cliente novo recebe evento do formato anterior");
            diretor.Forcar(TipoEventoCidade.Nenhum);
            l.Esperar(() => host.carimbos.Count == 0 && cliente.EventoCidadeRecebido == null,
                "fim libera carimbos e marcador");
        }
    }
}
