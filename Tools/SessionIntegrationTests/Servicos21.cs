using System;
using UnityEngine;
using FaseServico21 = CostaLivre.CostaServicos21.Fase;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarServicos21()
        {
            var tr = new CostaServicos21.Trabalho();
            Vector3 on = CostaServicos21.Base(CostaServicos21.Mecanica, 1);
            Verificar(!tr.Iniciar(CostaServicos21.Mecanica, 0, on + Vector3.up * 3f, 0f, 0f, 10f) &&
                !tr.Iniciar(CostaServicos21.Mecanica, 0, on, 3f, 0f, 10f), "não aceita andar errado ou em movimento");
            Verificar(tr.Iniciar(CostaServicos21.Mecanica, 0, on, 0f, 0f, 10f), "vaga B de Vértice abre diagnóstico");
            Verificar(!tr.Interagir(0, 0, true, on, 0f), "inspeção requer estabilidade");
            float agora = 10f;
            Rodar(tr, on, 0f, 0f, 1f);
            Verificar(!tr.Interagir(1, 0, true, on, 0f) && !tr.Interagir(0, 1, true, on, 0f)
                && tr.Interagir(0, 0, true, on, 0f), "estágio e veículo não podem ser falsificados");
            for (int i = 1; i <= 2; ++i)
            {
                var alvo = CostaServicos21.Alvo(tr.Tipo, tr.Rota, i);
                Rodar(tr, alvo, 16f, 0f, .4f);
                Verificar(tr.Etapa == i, "velocidade acima do diagnóstico não vale");
                Rodar(tr, alvo, 7f, 0f, .4f);
                Verificar(tr.Etapa == i + 1, "cronômetro conta com carro em velocidade de teste");
            }
            Rodar(tr, on, 0f, 0f, 1f);
            Verificar(tr.Interagir(3, 0, true, on, 0f) && tr.Estado == FaseServico21.Pagando &&
                !tr.Interagir(3, 0, true, on, 0f), "revisão entra em pagamento só uma vez");
            tr.Cancelar();
            Verificar(tr.Estado == FaseServico21.Pagando, "cancelamento não perde pagamento");
            tr.Confirmar();

            var res = new CostaServicos21.Trabalho();
            var dr = CostaServicos21.Base(CostaServicos21.Emergencia);
            Verificar(res.Iniciar(CostaServicos21.Emergencia, 0, dr, 0f, 0f, agora), "contrato no hospital");
            var cena = CostaServicos21.Alvo(res.Tipo, res.Rota, 0);
            Rodar(res, cena, 0f, 0f, 1.6f);
            Verificar(res.Interagir(0, 0, true, cena, 0f) && !res.Interagir(1, 0, true, cena, 0f), "embarque tem segunda janela");
            Rodar(res, cena, 0f, 0f, 1f);
            Verificar(res.Interagir(1, 0, true, cena, 0f), "paciente embarcado");
            Rodar(res, dr, 0f, .35f, .2f);
            Verificar(res.Estado == FaseServico21.Falhou && res.Saida == CostaServicos21.Motivo.Conducao,
                "resgate falha por dano durante o transporte mesmo no hospital");
            Verificar(res.Iniciar(CostaServicos21.Emergencia, 0, dr, 0f, 0f, agora) && res.Rota == 1,
                "novo chamado alterna região");
            Rodar(res, dr, 0f, 0f, 11f, carro: 2);
            Verificar(res.Estado == FaseServico21.Falhou && res.Saida == CostaServicos21.Motivo.Veiculo,
                "perde o serviço depois de trocar o veículo");
            Console.WriteLine("  Profissões: rota regional, estabilidade, janela de uso, reserva de veículo e condução segura.");

            void Rodar(CostaServicos21.Trabalho servico, Vector3 posicao, float velocidade, float dano, float segundos, int carro = 0)
            {
                int passos = (int)Math.Ceiling(segundos * 20);
                for (int i = 0; i < passos; ++i)
                    servico.Atualizar(carro, true, posicao, velocidade, dano, agora += .05f);
            }
        }

        private static void TestarEmprestimoAmbulancia21(RedeKcp rede)
        {
            using var l = new Laboratorio(2, rede: rede, transito: true, profissoes: true);
            var cliente = l.salas[1];
            var peer = l.Par(1);
            int id = AmbulanciaDoPlantao21;
            var ambulancia = l.Host.hostCars[id];
            int saldo = peer.Account.cash, posse = peer.Account.ownedVehicles;
            Vector3 acesso = ambulancia.pos;
            Verificar((acesso - CostaServicos21.VagaDaAmbulancia21).sqrMagnitude < .04f &&
                CostaServicos21.NaBaseDoHospital(acesso), "vaga demarcada de empréstimo alcança início do plantão");
            l.Posicionar(1, acesso + Vector3.forward * 49f);
            cliente.Request("prof_ambulancia_pegar", 0);
            for (int i = 0; i < 14; ++i) l.Passo();
            Verificar(ambulancia.driver == 0 && cliente.Local.vehicle < 0, "empréstimo distante não atribui carro");
            l.Posicionar(1, acesso + Vector3.left * 2f);
            cliente.Request("prof_ambulancia_pegar", 0);
            l.Esperar(() => cliente.Local.vehicle == id && cliente.Local.seatIndex == 0 &&
                cliente.Local.doorTime == 0 && ambulancia.driver == cliente.Local.id,
                "pedido só atribui a ambulância dedicada, não o identificador de carro arbitrário");
            cliente.Request("prof_servico_iniciar", CostaServicos21.Emergencia);
            l.Esperar(() => cliente.Servico21Recebido is { EmCurso: true, t: CostaServicos21.Emergencia } &&
                l.Par(1).Servico21.Veiculo == id, "plantão aceita a ambulância de serviço");
            Verificar(peer.Account.cash == saldo && peer.Account.ownedVehicles == posse &&
                !CostaPostosVeiculares.Civil(id), "empréstimo sem cobrança, compra nem alteração da frota civil");

            for (int i = 0; i < 3; ++i)
            {
                // A física fornece estas poses ao host em Player; o fixture
                // fixa apenas esse estado para percorrer o fluxo real de Use.
                int etapa = i;
                Vector3 ponto = CostaServicos21.Alvo(CostaServicos21.Emergencia, peer.Servico21.Rota, etapa);
                ambulancia.pos = peer.Pose.pos = ponto;
                ambulancia.speed = 0f;
                l.Host.sceneVehicles[id].SetAuthoritativePose(ponto, ambulancia.yaw);
                peer.Pose.revision++;
                l.Esperar(() => cliente.Servico21Recebido is { a: 1 } vista && vista.e == etapa &&
                    cliente.CarRelevant(id), "ambulância recebe a etapa " + etapa, prepararPose: ManterHost);
                cliente.Request("prof_servico_usar", etapa);
                l.Esperar(() => cliente.Servico21Recebido.e > etapa, "host confirma a etapa " + etapa,
                    prepararPose: ManterHost);
            }
            l.Esperar(() => cliente.Servico21Recebido.f == (int)FaseServico21.Concluida,
                "ambulância conclui a entrega hospitalar", prepararPose: ManterHost);
            var reaberta = new CostaLedger(l.caminho).Get(peer.Account.key);
            Verificar(reaberta.cash == saldo + CostaServicos21.PremioEmergencia && reaberta.ownedVehicles == posse &&
                ambulancia.driver == cliente.Local.id, "pagamento do plantão sem compra ou reassento");

            static void ManterHost(int i, Avatar pose) { if (i == 1) pose.revision = -1; }

        }

        private static void TestarServico21NaSala(RedeKcp rede)
        {
            using var l = new Laboratorio(2, rede: rede, transito: true);
            var cliente = l.salas[1];
            var peer = l.Par(1);
            var conta = peer.Account;
            const int carroId = 0;
            var veiculo = l.Host.hostCars[carroId];
            var guiche = CostaEnderecos.Guiche(0);
            l.Host.sceneVehicles[carroId].Customizable = true;
            conta.ownedVehicles |= 1 << carroId;
            l.Host.ledger.RegistrarCondicaoVeicular(conta, carroId, new() { desgaste = .45f, combustivelConsumido = .20f });
            l.Posicionar(1, guiche);
            int pedido = cliente.GarageSummonRequest(carroId, oficina: true);
            l.Esperar(() => cliente.ResultadoDaOficina(carroId, pedido) == 1 && cliente.Local.vehicle == carroId,
                "mecânico entra pelo fluxo real da oficina");

            var vaga = CostaServicos21.Base(CostaServicos21.Mecanica);
            var pos = vaga + Vector3.right * 8f;
            ForcarPoseDeTeste(pos, 0);
            cliente.Request("prof_servico_iniciar", CostaServicos21.Mecanica);
            for (int i = 0; i < 24; ++i) l.Passo(.05f, ManterHost);
            Verificar(peer.Servico21 == null, "host recusa serviço fora da vaga");
            ForcarPoseDeTeste(vaga, 0f);
            cliente.Request("prof_servico_iniciar", CostaServicos21.Mecanica);
            l.Esperar(() => cliente.Servico21Recebido is { EmCurso: true, a: 1 }, "inspeção parada validada no host", prepararPose: ManterHost);
            Verificar(l.Host.Servico21Recebido == null, "contrato não aparece a outro perfil");
            cliente.Request("prof_servico_usar", 3);
            for (int i = 0; i < 24; ++i) l.Passo(.05f, ManterHost);
            Verificar(peer.Servico21.Etapa == 0, "pedido não salta etapas");
            cliente.Request("prof_servico_usar", 0);
            l.Esperar(() => cliente.Servico21Recebido.e == 1, "diagnóstico concluído", prepararPose: ManterHost);
            for (int i = 1; i <= 2; ++i)
            {
                int etapa = i;
                ForcarPoseDeTeste(CostaServicos21.Alvo(CostaServicos21.Mecanica, 0, i), 6f);
                l.Esperar(() => cliente.Servico21Recebido.e > etapa, "rodagem validada em ponto " + i, prepararPose: ManterHost);
            }
            ForcarPoseDeTeste(vaga, 0);
            l.Esperar(() => cliente.Servico21Recebido is { e: 3, a: 1 }, "carro voltou à vaga", prepararPose: ManterHost);
            int saldo = conta.cash;
            l.gravacoesRestantes = 0;
            cliente.Request("prof_servico_usar", 3);
            l.Esperar(() => cliente.Servico21Recebido.f == (int)FaseServico21.Pagando && l.errosDeDisco > 0,
                "erro remarca o pagamento sem reexecutar a revisão", prepararPose: ManterHost);
            Verificar(conta.cash == saldo && CostaLedger.EstadoDaFrota(conta, carroId).desgaste >= .45f,
                "falha não cria prêmio nem limpa desgaste");
            l.gravacoesRestantes = int.MaxValue;
            cliente.Request("prof_servico_usar", 3);
            l.Esperar(() => cliente.Servico21Recebido.f == (int)FaseServico21.Concluida, "revisão recupera pagamento", prepararPose: ManterHost);
            var lido = new CostaLedger(l.caminho).Get(conta.key);
            var condicao = CostaLedger.EstadoDaFrota(lido, carroId);
            Verificar(lido.cash == saldo + CostaServicos21.PremioMecanica && condicao.desgaste == 0 &&
                condicao.combustivelConsumido >= .19f, "um pagamento e revisão persistidos sem abastecimento grátis");
            for (int i = 0; i < 185; ++i) l.Passo(.05f, ManterHost);
            cliente.Request("prof_servico_iniciar", CostaServicos21.Mecanica);
            for (int i = 0; i < 24; ++i) l.Passo(.05f, ManterHost);
            Verificar(peer.Servico21.Estado == FaseServico21.Concluida, "veículo revisado não rende diagnósticos infinitos");

            ForcarPoseDeTeste(CostaServicos21.Base(CostaServicos21.Emergencia), 0);
            cliente.Request("prof_servico_iniciar", CostaServicos21.Emergencia);
            l.Esperar(() => cliente.Servico21Recebido is { t: CostaServicos21.Emergencia, e: 0 }, "plantão despachado", prepararPose: ManterHost);
            for (int i = 0; i < 3; ++i)
            {
                int etapa = i;
                ForcarPoseDeTeste(CostaServicos21.Alvo(CostaServicos21.Emergencia, 0, etapa), 0);
                l.Esperar(() => cliente.Servico21Recebido is { a: 1 } vista && vista.e == etapa, "paciente: etapa " + etapa, prepararPose: ManterHost);
                cliente.Request("prof_servico_usar", etapa);
                l.Esperar(() => cliente.Servico21Recebido.e > etapa, "entrega de etapa " + etapa, prepararPose: ManterHost);
            }
            l.Esperar(() => cliente.Servico21Recebido.f == (int)FaseServico21.Concluida, "socorro gravado", prepararPose: ManterHost);
            Verificar(new CostaLedger(l.caminho).Get(conta.key).cash == saldo + CostaServicos21.PremioMecanica + CostaServicos21.PremioEmergencia,
                "saldo do plantão gravado no anfitrião");
            l.Cair(1);
            l.Voltar(1);
            l.Esperar(() => cliente.Servico21Recebido?.f == (int)FaseServico21.Concluida,
                "reconexão preserva resultado do plantão");
            cliente.Request("prof_servico_usar", 2);
            for (int i = 0; i < 24; ++i) l.Passo();
            Verificar(new CostaLedger(l.caminho).Get(conta.key).cash == saldo + CostaServicos21.PremioMecanica + CostaServicos21.PremioEmergencia,
                "não paga de novo após reconexão");


            // A bancada usa poses do anfitrião para isolar estas regras da física Unity.
            static void ManterHost(int i, Avatar pose) { if (i == 1) pose.revision = -1; }
            void ForcarPoseDeTeste(Vector3 nova, float velocidade)
            {
                veiculo.pos = peer.Pose.pos = nova;
                veiculo.speed = velocidade;
                l.Host.sceneVehicles[carroId].SetAuthoritativePose(nova, veiculo.yaw);
                peer.Pose.revision++;
                l.Esperar(() => cliente.Local.revision == peer.Pose.revision, "posição do anfitrião replicada", prepararPose: ManterHost);
            }
        }
    }
}
