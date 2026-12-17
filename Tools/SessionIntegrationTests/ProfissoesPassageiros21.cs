using System;
using UnityEngine;
using Aviso = CostaLivre.CostaSideJobs.Notice;
using Tipo = CostaLivre.CostaSideJobs.JobType;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarProfissoesPassageiros21()
        {
            using var l = new Laboratorio(2);
            var livro = l.Host.ledger;
            var conta = l.Par(1).Account;
            var carro = new CostaVehicle();
            int saldo = conta.cash;

            var entrega = new CostaSideJobs();
            Verificar(entrega.TryStart(CostaSideJobs.DeliveryHub, false, true, 0f, false) == Aviso.None,
                "passageiro não retira encomenda pelo motorista");
            Verificar(entrega.TryStart(CostaSideJobs.DeliveryHub, false) == Aviso.DeliveryStarted && entrega.LevandoEncomenda,
                "balcão entrega a encomenda a quem está a pé");
            var alvo = entrega.Destination.Value;
            for (int i = 0; i < 20; ++i)
                Verificar(entrega.Update(.05f, alvo, true, false, i % 2 == 0 ? 2f : 0f, livro, conta,
                    podeEntregar: i % 2 == 0).notice == Aviso.None, "sem entrega em movimento nem como passageiro");
            Verificar(entrega.Update(.05f, alvo, false, false, 0f, livro, conta).notice == Aviso.None,
                "um toque no espaço da entrega não basta");
            Verificar(entrega.Update(.05f, alvo + Vector3.right * 7f, false, false, 0f, livro, conta).notice == Aviso.None,
                "sair da área reinicia a entrega");
            for (int i = 0; i < 5; ++i)
                Verificar(entrega.Update(.10f, alvo, false, false, 0f, livro, conta).notice == Aviso.None, "parada de entrega");
            var recebido = entrega.Update(.06f, alvo, false, false, 0f, livro, conta);
            Verificar(recebido.notice == Aviso.Paid && recebido.pay > 0 && conta.cash == saldo + recebido.pay &&
                entrega.Current.streak == 1 && entrega.Destination != alvo, "entrega a pé paga uma única vez e avança");

            var particular = new CostaSideJobs();
            Verificar(particular.TryStart(CostaSideJobs.PrivateStand, false) == Aviso.None,
                "particular exige direção de um carro");
            void Embarcar()
            {
                Verificar(particular.TryStart(CostaSideJobs.PrivateStand, true, true) == Aviso.PrivateStarted &&
                    particular.Current.job == Tipo.PrivateDriver && particular.Current.conforto == 100,
                    "inicia plantão com cliente e nota integral");
                var pickup = particular.Destination.Value;
                for (int i = 0; i < 120 && !particular.Current.boarded; ++i)
                    particular.Update(.05f, pickup + Vector3.right * 2f, true, true, 0f, livro, conta, carro);
                Verificar(particular.Current.boarded && particular.Timer >= 57f && particular.Destination != pickup,
                    "embarque físico muda a corrida particular para uma rota mais longa");
            }

            Embarcar();
            var longe = particular.Destination.Value + Vector3.right * 20f;
            for (int i = 0; i < 30; ++i)
                particular.Update(.1f, longe, true, true, 15f, livro, conta, carro);
            Verificar(particular.Current.conforto == 100, "velocidade urbana estável conserva avaliação");
            for (int i = 0; i < 12; ++i)
                particular.Update(.1f, longe, true, true, i % 2 == 0 ? 31f : 10f, livro, conta, carro);
            Verificar(particular.Current.conforto is > 0 and < 100, "oscilação e velocidade excessiva reduzem avaliação");
            int antes = conta.cash;
            var resultado = default((Aviso notice, int pay));
            for (int i = 0; i < 240 && particular.Active; ++i)
                resultado = particular.Update(.1f, longe, true, true, 50f, livro, conta, carro);
            Verificar(!particular.Active && resultado.notice == Aviso.PassengerCancelled && conta.cash == antes,
                "condução desconfortável encerra sem crédito");
            Embarcar();
            alvo = particular.Destination.Value;
            resultado = default;
            for (int i = 0; i < 50 && resultado.notice != Aviso.Paid; ++i)
                resultado = particular.Update(.05f, alvo, true, true, 0f, livro, conta, carro);
            Verificar(resultado.notice == Aviso.Paid && resultado.pay >= 1000 &&
                conta.cash == antes + resultado.pay && particular.Current.streak == 1 &&
                !particular.Current.boarded && particular.Current.conforto == 100, "rota suave rende nova chamada e gorjeta");
            var relido = new CostaLedger(l.caminho).Get(conta.key);
            Verificar(relido.cash == conta.cash && relido.history.Length == 2,
                "somente entrega e particular concluídos ficam gravados");
        }

        private static void TestarMotoristaParticularNaSala21(RedeKcp rede = null)
        {
            using var l = new Laboratorio(2, rede: rede);
            var cliente = l.salas[1];
            var conta = l.Par(1).Account;
            int saldo = conta.cash;
            var posto = CostaSideJobs.PrivateStand;
            var estadoCarro = l.Host.hostCars[0];
            estadoCarro.pos = posto;
            l.Posicionar(1, posto + Vector3.right * 2.1f);
            cliente.Send(new Frame {type = "side_job_start", index = 180, amount = 100000});
            for (int i = 0; i < 20; ++i) l.Passo();
            Verificar(l.Par(1).SideJob?.Active != true && conta.cash == saldo, "pedido remoto não substitui o volante");

            OcuparBancoNoEnsaio(l, 1, 0, posicionar: false);
            cliente.Request("side_job_start");
            l.Esperar(() => cliente.SideJob?.job == Tipo.PrivateDriver &&
                cliente.CarRelevant(0) && cliente.Cars[0].corrida?.job == Tipo.PrivateDriver,
                "anfitrião abre e replica serviço no veículo correto");
            Verificar(l.Host.SeatOccupied(0, 1) && cliente.SideJob.conforto == 100, "bloqueia banco do NPC e replica nota");
            var pickup = cliente.SideJob.target;
            void PosicionarCarro(Vector3 nova)
            {
                // A bancada move apenas no servidor; pedidos reais via transporte.
                estadoCarro.pos = nova;
                l.Par(1).Pose.pos = nova;
                estadoCarro.speed = 0f;
            }
            PosicionarCarro(pickup + Vector3.right * 2f);
            l.Esperar(() => cliente.SideJob is {boarded: true, job: Tipo.PrivateDriver} && cliente.SideJob.target != pickup,
                "embarque sincronizado e objetivo novo", limite: 250);
            var destino = cliente.SideJob.target;
            PosicionarCarro(destino);
            l.Esperar(() => cliente.SideJob?.streak == 1 && cliente.Cash > saldo, "solo remunerado pelo host", limite: 220);
            int pago = cliente.Cash;
            cliente.Request("side_job_cancel");
            l.Esperar(() => cliente.SideJob?.job == Tipo.None && !l.Host.SeatOccupied(0, 1), "cancelamento libera assento");
            for (int i = 0; i < 24; ++i) l.Passo();
            var disco = new CostaLedger(l.caminho).Get(conta.key);
            Verificar(pago == conta.cash && disco.cash == pago && disco.history.Length == 1,
                "a corrida particular de rede persiste uma única remuneração");
        }
    }
}
