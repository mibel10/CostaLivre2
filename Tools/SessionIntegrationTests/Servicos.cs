using System;
using UnityEngine;
using Aviso = CostaLivre.CostaSideJobs.Notice;
using Tipo = CostaLivre.CostaSideJobs.JobType;

namespace CostaLivre
{
    // Só as chamadas nativas à Unity são substituídas. O sorteio pertence à
    // bancada e não altera o estado do RNG usado nos demais testes de sala.
    internal sealed partial class CostaSideJobs
    {
        private static class Random
        {
            private static readonly System.Random sorteio = new(48);
            internal static int Range(int inicio, int fim) => sorteio.Next(inicio, fim);
        }
        private static class Time
        {
            internal static float unscaledTime => CostaSession.RelogioDoServico;
            internal static float deltaTime => throw new InvalidOperationException("A bancada não desenha personagens.");
        }
    }

    internal sealed partial class CostaSession
    {
        internal static float RelogioDoServico => Time.unscaledTime;

        private static void TestarDicasDoServico()
        {
            bool idioma = CostaText.Portuguese;
            var exibicao = new CostaSideJobs();
            try
            {
                foreach (bool pt in new[] { true, false })
                {
                    CostaText.Language(pt);
                    var ponto = CostaSideJobs.TaxiStand;
                    foreach (string acao in new[] { "E", "[X]", pt ? "Usar" : "Use" })
                    {
                        string taxi = acao + (pt ? " Iniciar corrida de táxi" : " Start taxi ride");
                        string entrega = acao + (pt ? " Iniciar Entrega Rápida" : " Start Fast Delivery");
                        Verificar(exibicao.Prompt(ponto, true, acao, true) == taxi &&
                            exibicao.Prompt(CostaSideJobs.DeliveryHub, true, acao, true) == entrega &&
                            exibicao.Prompt(CostaSideJobs.DeliveryHub, false, acao) == entrega,
                            "tecla de uso, controle e toque nos dois serviços");
                        Verificar(exibicao.Prompt(ponto, false, acao, true) == "" &&
                            exibicao.Prompt(ponto, false, acao).Length > 0 &&
                            exibicao.Prompt(Vector3.zero, true, acao, true) == "",
                            "não esconde saída de moto, passageiro ou carro fora do ponto");
                    }
                    var vista = new CostaSideJobs.View { job = Tipo.Taxi };
                    exibicao.Present(vista, null);
                    var inicial = exibicao.HudStatus;
                    Verificar(exibicao.Prompt(ponto, true, "E", true) == "", "serviço ativo não oferece outro aceite");
                    vista.andando = true;
                    Verificar(exibicao.HudStatus == (pt ? "Táxi · Aguarde o passageiro" : "Taxi · Stay put for pickup"),
                        "aproximação replicada");
                    vista.andando = false;
                    vista.transicao = .2f;
                    Verificar(exibicao.HudStatus == (pt ? "Táxi · Aguarde o embarque" : "Taxi · Wait for boarding"),
                        "embarque replicado");
                    vista.boarded = true;
                    Verificar(exibicao.HudStatus == (pt ? "Táxi · Aguarde o desembarque" : "Taxi · Wait for drop-off"),
                        "desembarque replicado");
                    vista.paymentPending = true;
                    Verificar(exibicao.HudStatus == (pt ? "Confirmando pagamento…" : "Confirming payment…"),
                        "confirmação tem prioridade sobre a animação");
                    vista.paymentPending = vista.boarded = false;
                    vista.transicao = 0f;
                    Verificar(exibicao.HudStatus == inicial, "não conserva texto de transição");
                    exibicao.Cancel();
                }
            }
            finally { CostaText.Language(idioma); }
        }

        private static void TestarPrazoDoTaxi()
        {
            TestarDicasDoServico();
            using var l = new Laboratorio(2);
            var livro = l.Host.ledger;
            var conta = l.Par(1).Account;
            int saldo = conta.cash;
            var corrida = new CostaSideJobs();
            var carro = new CostaVehicle();
            (Aviso notice, int pay) Passo(float dt, Vector3 ponto, float velocidade = 0f) =>
                corrida.Update(dt, ponto, true, true, velocidade, livro, conta, carro);

            void Embarcar()
            {
                Verificar(corrida.TryStart(CostaSideJobs.TaxiStand, false) == Aviso.None, "não abre táxi a pé");
                Verificar(corrida.TryStart(CostaSideJobs.TaxiStand, true) == Aviso.TaxiStarted, "aceite no ponto");
                var origem = corrida.Current.target;
                for (int i = 0; i < 120 && !corrida.Current.boarded; i++) Passo(.05f, origem + Vector3.right * 2f);
                Verificar(corrida.Current.boarded && corrida.Timer > 0 && corrida.Current.target != origem, "embarque e prazo");
            }

            Verificar(corrida.TryStart(CostaSideJobs.TaxiStand, true, true, 2f) == Aviso.None,
                "não aceita táxi em movimento");
            Verificar(corrida.TryStart(CostaSideJobs.TaxiStand, true) == Aviso.TaxiStarted &&
                Passo(corrida.Timer + .01f, corrida.Current.target + Vector3.right * 12f).notice == Aviso.TimedOut &&
                !corrida.Active && conta.cash == saldo, "passageiro não espera indefinidamente");
            Embarcar();
            Verificar(Passo(corrida.Timer + .01f, corrida.Current.target).notice == Aviso.TimedOut &&
                !corrida.Active && conta.cash == saldo, "chegada atrasada não pode abrir a porta nem pagar");
            Embarcar();
            var ponto = corrida.Current.target;
            Passo(corrida.Timer - .25f, ponto + Vector3.right * 7f);
            Passo(.05f, ponto);
            Passo(.15f, ponto);
            Verificar(corrida.Current.transicao > 0, "porta abrindo no prazo");
            carro.portaBloqueada = 2;
            Verificar(Passo(.1f, ponto).notice == Aviso.TimedOut && !corrida.Active && conta.cash == saldo,
                "interromper o desembarque cobra o tempo da manobra");
            carro.portaBloqueada = 0;
            Embarcar();
            ponto = corrida.Current.target;
            Passo(corrida.Timer - .01f, ponto);
            Verificar(corrida.Current.transicao > 0 && corrida.Timer is > 0f and < .02f,
                "último quadro antes do prazo conta como chegada");
            var fim = Passo(CostaVehicleMotion.ExitTime + .01f, ponto);
            Verificar(fim.notice == Aviso.Paid && fim.pay > 0 && conta.cash == saldo + fim.pay &&
                corrida.Current.streak == 1 && !corrida.Current.boarded && corrida.Timer is > 0f and <= 50f,
                "não desconta a animação obrigatória nem repete o pagamento");
            Verificar(Passo(.1f, ponto).notice == Aviso.None && conta.cash == saldo + fim.pay,
                "parado no destino anterior não duplica prêmio");
        }

        private static void TestarEntregaRapida()
        {
            using var l = new Laboratorio(2);
            var entrega = new CostaSideJobs();
            var conta = l.Par(1).Account;
            int saldo = conta.cash;
            var livro = l.Host.ledger;
            Verificar(entrega.TryStart(CostaSideJobs.DeliveryHub, false) == Aviso.DeliveryStarted, "início da entrega");
            var alvo = entrega.Current.target;
            (Aviso notice, int pay) Passo(float dt, Vector3 p, float v = 0f) =>
                entrega.Update(dt, p, true, false, v, livro, conta);
            var prazo = entrega.Timer;
            Verificar(Passo(0f, alvo).notice == Aviso.None && entrega.Timer == prazo, "pausa não paga");
            foreach (var invalido in new[] { float.NaN, float.NegativeInfinity, float.PositiveInfinity })
            {
                Verificar(Passo(.1f, new Vector3(invalido, alvo.y, alvo.z)).notice == Aviso.None &&
                    Passo(.1f, alvo, invalido).notice == Aviso.None && conta.cash == saldo && entrega.Current.target == alvo,
                    "amostra inválida não entrega, não paga, não sorteia rota");
            }
            Verificar(Passo(.1f, alvo, -5f).notice == Aviso.None && entrega.Timer < prazo - .6f, "ré veloz não entrega nem congela prazo");
            Verificar(Passo(entrega.Timer, alvo).notice == Aviso.TimedOut && !entrega.Active && conta.cash == saldo,
                "prazo esgotado no marcador não paga");
        }

        private static void TestarReciboDoEstacionamento(CostaLugares.Posto patio)
        {
            using var l = new Laboratorio(2);
            var par = l.Par(1);
            var prova = new CostaChamados();
            int saldo = par.Account.cash;
            var origem = patio.Externas[0];
            var destino = patio.Externas[2];
            int distancia = Mathf.RoundToInt(Mathf.Sqrt(origem.Distancia2(destino.X, destino.Z)));
            prova.Iniciar(CostaChamados.Tipo.Estacionamento, distancia);
            for (int i = 0; i < 5; i++) prova.Passar(.25f, .3f, true, 0f, false, true);
            Verificar(!prova.Pagar && prova.Etapa == 1 && par.Account.cash == saldo, "a primeira vaga não paga");
            for (int i = 0; i < 5; i++) prova.Passar(.25f, .3f, true, 0f, false, true);
            int premio = prova.Premio(distancia);
            Verificar(prova.Pagar && prova.Etapa == 2, "habilita o pagamento após a segunda vaga");
            bool Confirmar() => prova.ConfirmarPagamento(premio, (livro: l.Host.ledger, conta: par.Account),
                static (p, valor) => p.livro.Apply(p.conta, CostaLedger.Operation.Reward, valor));
            l.gravacoesRestantes = 0;
            Verificar(!Confirmar() && l.errosDeDisco > 0 && prova.Pagar && par.Account.cash == saldo,
                "falha de escrita não adianta o prêmio");
            l.gravacoesRestantes = int.MaxValue;
            Verificar(Confirmar() && !prova.Ativo && par.Account.cash == saldo + premio, "crédito confirmado");
            for (int i = 0; i < 20; i++)
                Verificar(!Confirmar(), "não repete o crédito após gravar");
            var conta = new CostaLedger(l.caminho).Get(par.ResumeKey);
            Verificar(conta.cash == saldo+premio && conta.history.Length == 1 && conta.history[0].amount == premio,
                "único prêmio ao reabrir o mesmo livro");
            int valorGravado = conta.history[0].amount;
            bool idioma = CostaText.Portuguese;
            try
            {
                CostaText.Language(true);
                Verificar(HarborRun.AvisoDoPremioEstacionamento(valorGravado) ==
                    $"Estacionamento de precisão concluído · +R$ {valorGravado}", "prêmio confirmado em reais no aviso PT");
                CostaText.Language(false);
                Verificar(HarborRun.AvisoDoPremioEstacionamento(valorGravado) ==
                    $"Precision parking complete · +R$ {valorGravado}", "prêmio confirmado em reais no aviso EN");
            }
            finally { CostaText.Language(idioma); }
        }

        private static void TestarCreditoDaTrilha()
        {
            using var l = new Laboratorio(2);
            var par = l.Par(1);
            var prova = new CostaChamados();
            int saldo = par.Account.cash;
            prova.Iniciar(CostaChamados.Tipo.TrilhaDaMare, 14);
            for (int i = 0; i < 7; i++) prova.Observar(.25f, true, true, true, true);
            Verificar(prova.Etapa == 1 && !prova.Pagar && par.Account.cash == saldo, "o mirante não libera prêmio sozinho");
            for (int i = 0; i < 7; i++) prova.Observar(.25f, true, true, true, false);
            Verificar(prova.Etapa == 1 && !prova.Pagar && par.Account.cash == saldo, "estaca ocluída não libera prêmio");
            for (int i = 0; i < 7; i++) prova.Observar(.25f, true, true, true, true);
            int premio = prova.Premio(14);
            bool Confirmar() => prova.ConfirmarPagamento(premio, (livro: l.Host.ledger, conta: par.Account),
                static (p, valor) => p.livro.Apply(p.conta, CostaLedger.Operation.Reward, valor));
            l.gravacoesRestantes = 0;
            Verificar(!Confirmar() && prova.Pagar && par.Account.cash == saldo, "falha de escrita não paga a trilha");
            l.gravacoesRestantes = int.MaxValue;
            Verificar(Confirmar() && !Confirmar() && par.Account.cash == saldo+premio, "uma confirmação da trilha");
            var relido = new CostaLedger(l.caminho).Get(par.ResumeKey);
            Verificar(relido.cash == saldo+premio && relido.history.Length == 1 && relido.history[0].amount == premio,
                "o prêmio usual persiste uma vez");
        }

        private static void TestarServicoNaSala()
        {
            TestarCreditoDaTrilha();
            foreach (var patio in CostaEnderecos.Postos)
                TestarReciboDoEstacionamento(patio);
            using var l = new Laboratorio(2);
            var cliente = l.salas[1];
            var par = l.Par(1);
            int saldo = cliente.Cash;
            l.Posicionar(1, CostaSideJobs.DeliveryHub);
            cliente.Request("side_job_start");
            l.Esperar(() => cliente.SideJob?.job == Tipo.Delivery, "entrega recebida do anfitrião");
            var destino = cliente.SideJob.target;
            Verificar(par.SideJob.Current.target == destino && par.SideJob.Timer > 0,
                "objetivo e prazo vêm do anfitrião");
            l.gravacoesRestantes = 0;
            l.Posicionar(1, destino);
            l.Esperar(() => cliente.SideJob.paymentPending, "aviso de gravação pendente");
            Verificar(l.errosDeDisco > 0 && par.Account.cash == saldo && cliente.Cash == saldo &&
                cliente.SideJob.streak == 0 && cliente.SideJob.target == destino, "sem adiantamento na falha");
            cliente.Request("side_job_start");
            for (int i = 0; i < 8; i++) l.Passo();
            Verificar(par.SideJob.Current.target == destino && par.Account.cash == saldo, "novo pedido não duplica");
            l.gravacoesRestantes = int.MaxValue;
            l.Esperar(() => cliente.SideJob.streak == 1 && cliente.Cash > saldo, "confirmação única e próximo destino");
            int pago = cliente.Cash;
            Verificar(cliente.SideJob.target != destino && par.Account.cash == pago, "replica próximo marcador e saldo");
            cliente.Request("side_job_cancel");
            l.Esperar(() => cliente.SideJob?.job == Tipo.None, "fim pelo menu");
            for (int i = 0; i < 60; i++) l.Passo();
            var persistido = new CostaLedger(l.caminho).Get(par.ResumeKey);
            Verificar(cliente.Cash == pago && persistido.cash == pago && persistido.history.Length == 1 &&
                persistido.history[0].amount == pago - saldo, "um único crédito ao reabrir");
        }
    }
}
