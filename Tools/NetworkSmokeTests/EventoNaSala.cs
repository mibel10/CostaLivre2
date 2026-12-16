using System;
using System.Text.Json;
using UnityEngine;

// O comando, a confirmação, a blitz, o diretor e o transporte são os de produção.
// O teste substitui só os objetos da cena, o relógio e a persistência do saldo.
namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        internal const int Limit = 1000000000;
        internal enum Operation { Reward }
        internal sealed class Account { internal int saldo; }
        internal bool BankWritePending, falhar;
        internal enum EstadoOperacao { NaoTentada, BancoOcupado, RegraInvalida, LimiteEconomico, TentouGravar }
        internal readonly struct DiagnosticoOperacao
        {
            internal readonly EstadoOperacao Estado;
            internal readonly CostaArquivoTransacional.Gravacao Escrita;

            internal DiagnosticoOperacao(EstadoOperacao estado,
                CostaArquivoTransacional.Gravacao escrita = CostaArquivoTransacional.Gravacao.NaoTentada) =>
                (Estado, Escrita) = (estado, escrita);
        }

        private bool AplicarComDiagnostico(Account conta, Operation op, int valor, out DiagnosticoOperacao diagnostico)
        {
            if (BankWritePending)
            {
                diagnostico = new(EstadoOperacao.BancoOcupado);
                return false;
            }
            if (conta == null || op != Operation.Reward || valor <= 0 || valor > Limit)
            {
                diagnostico = new(EstadoOperacao.RegraInvalida);
                return false;
            }
            if (conta.saldo > Limit - valor)
            {
                diagnostico = new(EstadoOperacao.LimiteEconomico);
                return false;
            }
            diagnostico = new(EstadoOperacao.TentouGravar, falhar
                ? CostaArquivoTransacional.Gravacao.FalhaAntesDaPublicacao
                : CostaArquivoTransacional.Gravacao.Confirmada);
            if (falhar) return false;
            conta.saldo += valor;
            return true;
        }
    }

    internal sealed partial class CostaSession
    {
        private bool Online => saida != null;
        private CostaWire saida;
        private void Send(Frame f) => saida.Send(JsonSerializer.Serialize(f));
        private readonly CostaLedger ledger = new();
        private int perseguicoes;
        private void RaiseHeat(Peer peer, float agora, bool policial) { perseguicoes++; peer.Pose.wantedLevel++; }
        internal static void TestarEventos(Action<bool> verificar)
        {
            using var origem = new CostaWire();
            using var chegada = new CostaWire();
            var cliente = new CostaSession { saida = origem };
            var host = new CostaSession();
            var diretor = host.diretorEventosHost;
            var a = new CostaLedger.Account();
            var b = new CostaLedger.Account();
            Peer Conectar(string conta)
            {
                var novo = new Peer { ResumeKey = conta, Account = conta == "a" ? a : b };
                novo.Pose.pos = new Vector3(diretor.X, diretor.Y, diretor.Z);
                host.peers.Clear();
                host.peers.Add(novo);
                return novo;
            }
            byte[] Pedir(int seq)
            {
                Time.realtimeSinceStartup += 1;
                cliente.PedirRecompensaEvento(seq);
                verificar(origem.TakeOutgoing(out byte[] pacote));
                return pacote;
            }
            void Receber(Peer p, byte[] pacote)
            {
                verificar(chegada.ReceiveDatagram(pacote, pacote.Length));
                verificar(chegada.Receive(out string texto));
                verificar(host.ComandoDeEvento(p, JsonSerializer.Deserialize<Frame>(texto), Time.realtimeSinceStartup));
            }

            diretor.Forcar(TipoEventoCidade.CarnavalOrla);
            var pedido = Pedir(diretor.Sequencia);
            Peer jogador = Conectar("a");
            host.ledger.falhar = true;
            Receber(jogador, pedido);
            var pendente = host.ledger.PagamentoServicoPendente(a, evento: true);
            verificar(a.saldo == 0 && pendente is { Pago: false, JaHouvePublicacaoIncerta: false } &&
                pendente.UltimaTentativa is { Estado: CostaLedger.EstadoOperacao.TentouGravar,
                    Escrita: CostaArquivoTransacional.Gravacao.FalhaAntesDaPublicacao });
            host.ledger.falhar = false;
            Receber(Conectar("a"), pedido); // Outra conexão, mesma conta e mesmo evento.
            host.ledger.ProcessarServicos(Time.unscaledTime + 1);
            verificar(a.saldo == 0);
            host.ledger.ProcessarServicos(Time.unscaledTime + 3);
            host.ledger.ProcessarServicos(Time.unscaledTime + 6);
            verificar(a.saldo == CostaEventosCidadeRegras.BonusCarnaval && !host.ledger.TemPagamentoServico(a, evento: true));
            Receber(Conectar("a"), pedido);
            verificar(a.saldo == CostaEventosCidadeRegras.BonusCarnaval);
            host.ledger.BankWritePending = true;
            var trabalho = host.ledger.RegistrarServico(b, 70, Time.unscaledTime);
            verificar(trabalho.UltimaTentativa is { Estado: CostaLedger.EstadoOperacao.BancoOcupado,
                Escrita: CostaArquivoTransacional.Gravacao.NaoTentada });
            Receber(Conectar("b"), pedido);
            verificar(b.saldo == 0 && host.ledger.TemPagamentoServico(b) && host.ledger.TemPagamentoServico(b, evento: true));
            host.ledger.BankWritePending = false;
            host.ledger.ProcessarServicos(Time.unscaledTime);
            host.ledger.ProcessarServicos(Time.unscaledTime);
            verificar(trabalho.Pago && trabalho.UltimaTentativa.Escrita == CostaArquivoTransacional.Gravacao.Confirmada &&
                b.saldo == CostaEventosCidadeRegras.BonusCarnaval + 70);
            diretor.Forcar(TipoEventoCidade.BlitzPolicial);
            jogador = Conectar("a");
            jogador.Pose.vehicle = 0;
            host.hostCars[0].speed = 14;
            host.TickEventosHost(1, .1f);
            verificar(host.perseguicoes == 1);
            jogador = Conectar("a");
            jogador.Pose.vehicle = 0;
            host.TickEventosHost(2, .1f);
            verificar(host.perseguicoes == 1);
            Receber(jogador, pedido); // Pedido atrasado do evento anterior.
            verificar(a.saldo == CostaEventosCidadeRegras.BonusCarnaval);
            Receber(jogador, Pedir(diretor.Sequencia));
            verificar(a.saldo == CostaEventosCidadeRegras.BonusCarnaval + CostaEventosCidadeRegras.BonusBlitz);
            host.ResetEventosBridge();
            diretor.Forcar(TipoEventoCidade.CarnavalOrla);
            Receber(Conectar("a"), Pedir(diretor.Sequencia));
            verificar(a.saldo == 2 * CostaEventosCidadeRegras.BonusCarnaval + CostaEventosCidadeRegras.BonusBlitz);

            // O comando pode chegar antes da pose de entrada. Sem reenvio
            // do cliente, o anfitrião ainda tem que confirmar a posição.
            int saldo = a.saldo;
            diretor.Forcar(TipoEventoCidade.CarnavalOrla);
            jogador = Conectar("a");
            Vector3 centro = jogador.Pose.pos;
            jogador.Pose.pos += Vector3.right * (CostaEventosCidadeRegras.RaioCarnaval + 1);
            pedido = Pedir(diretor.Sequencia);
            Receber(jogador, pedido);
            host.TickEventosHost(Time.realtimeSinceStartup + .03f, .03f);
            verificar(a.saldo == saldo);
            jogador.Pose.pos -= Vector3.right * 2f;
            host.TickEventosHost(Time.realtimeSinceStartup + .28f, .25f);
            saldo += CostaEventosCidadeRegras.BonusCarnaval;
            verificar(a.saldo == saldo);
            Receber(jogador, pedido);
            host.TickEventosHost(Time.realtimeSinceStartup + .40f, .12f);
            verificar(a.saldo == saldo);

            // Uma intenção vencida, ou de outro evento, nunca vale por si.
            diretor.Forcar(TipoEventoCidade.CarnavalOrla);
            jogador.Pose.pos = centro + Vector3.right * 43f;
            pedido = Pedir(diretor.Sequencia);
            Receber(jogador, pedido);
            Time.realtimeSinceStartup += .60f;
            Receber(jogador, pedido); // Não estende a janela original.
            jogador.Pose.pos = centro;
            host.TickEventosHost(Time.realtimeSinceStartup + .25f, .85f);
            verificar(a.saldo == saldo);
            jogador.Pose.pos = centro + Vector3.right * 43f;
            Receber(jogador, Pedir(diretor.Sequencia));
            diretor.Forcar(TipoEventoCidade.CarnavalOrla);
            jogador.Pose.pos = centro;
            host.TickEventosHost(Time.realtimeSinceStartup + .2f, .2f);
            verificar(a.saldo == saldo);

            // O fim da blitz só pontua fora da área, salvo se a perseguição
            // já terminou. Dentro do raio o relógio sozinho não basta.
            diretor.Forcar(TipoEventoCidade.BlitzPolicial, 4f);
            jogador = Conectar("a");
            Receber(jogador, Pedir(diretor.Sequencia));
            host.TickEventosHost(Time.realtimeSinceStartup + .1f, .1f);
            verificar(a.saldo == saldo);
            jogador.Pose.pos += Vector3.right * (CostaEventosCidadeRegras.RaioBlitz + 1);
            host.TickEventosHost(Time.realtimeSinceStartup + .35f, .25f);
            verificar(a.saldo == saldo + CostaEventosCidadeRegras.BonusBlitz);

            // O hospedeiro mede presença e velocidade. O cliente não manda
            // a etapa, o valor ou o carro que deve ser usado para a medição.
            saldo = a.saldo;
            diretor.Forcar(TipoEventoCidade.RitmoDaLinha);
            var carro = host.hostCars[0];
            jogador = Conectar("a");
            jogador.Pose.id = 34;
            jogador.Pose.vehicle = 0;
            carro.driver = jogador.Pose.id;
            void Trecho(int etapa, int ticks, float v, bool novaPose = true)
            {
                var alvo = CostaRondaUrbana.Alvo(diretor.Tipo, etapa);
                carro.speed = v;
                for (int i = 0; i < ticks; i++)
                {
                    float trecho = Math.Min(3f, i * v * .05f);
                    carro.pos = new Vector3(alvo.X + (etapa == 0 ? trecho : 0f), 0f, alvo.Z + (etapa == 1 ? trecho : 0f));
                    Time.realtimeSinceStartup += .05f;
                    if (novaPose) jogador.LastPose = Time.realtimeSinceStartup;
                    host.TickEventosHost(Time.realtimeSinceStartup, .05f);
                }
            }
            var premio = Pedir(diretor.Sequencia);
            Receber(jogador, premio);
            jogador.Pose.seatIndex = 1;
            Trecho(0, 10, 6);
            jogador.Pose.seatIndex = 0;
            carro.driver = 45;
            Trecho(0, 10, 6);
            carro.driver = jogador.Pose.id;
            carro.wrecked = true;
            Trecho(0, 10, 6);
            carro.wrecked = false;
            jogador.Pose.health = 0;
            Trecho(0, 10, 6);
            jogador.Pose.health = 100;
            Time.realtimeSinceStartup += 1f;
            Trecho(0, 10, 6, false);
            jogador.RondasUrbanas = false;
            Trecho(0, 10, 6);
            jogador.RondasUrbanas = true;
            verificar(host.SinalDoEvento(jogador) == 0 && a.saldo == saldo);
            Trecho(0, 2, 6);
            verificar(host.SinalDoEvento(jogador) is > 0 and < 100);
            host.InterromperRonda("a");
            verificar(host.SinalDoEvento(jogador) == 0);
            Trecho(0, 4, 6);
            verificar(host.SinalDoEvento(jogador) == 100);
            // Um salto à região seguinte não basta. Só o avanço durante
            // uma passagem válida confirma o segundo carimbo.
            Trecho(1, 28, 7);
            verificar(host.SinalDoEvento(jogador) < 200);
            Trecho(2, 5, 7);
            Trecho(1, 8, 7);
            verificar(host.SinalDoEvento(jogador) == 200);
            Trecho(2, 40, 4);
            Trecho(2, 29, 0);
            verificar(host.SinalDoEvento(jogador) is > 200 and < 300);
            Receber(jogador, premio);
            verificar(a.saldo == saldo);
            // Mesmo com o disco ocupado e sem outro pedido do participante,
            // o carimbo abre um único recibo e a fila retenta a gravação.
            host.ledger.BankWritePending = true;
            Trecho(2, 1, 0);
            verificar(host.SinalDoEvento(jogador) == CostaRondaUrbana.Entregue &&
                host.ledger.TemPagamentoServico(a, evento: true) && a.saldo == saldo);
            jogador = Conectar("b");
            verificar(host.SinalDoEvento(jogador) == 0);
            jogador = Conectar("a");
            Receber(jogador, premio);
            verificar(host.SinalDoEvento(jogador) == CostaRondaUrbana.Entregue);
            host.ledger.BankWritePending = false;
            host.ledger.ProcessarServicos(Time.unscaledTime);
            host.ledger.ProcessarServicos(Time.unscaledTime);
            verificar(host.SinalDoEvento(jogador) == CostaRondaUrbana.Recebido);
            saldo += CostaEventosCidadeRegras.BonusDaLinha;
            verificar(a.saldo == saldo && !host.ledger.TemPagamentoServico(a, evento: true));
            diretor.Forcar(TipoEventoCidade.RitmoDaLinha, .1f);
            Trecho(2, 3, 0);
            Receber(jogador, premio);
            verificar(a.saldo == saldo && host.carimbos.Count == 0 && host.SinalDoEvento(jogador) == 0);
        }
    }
}
