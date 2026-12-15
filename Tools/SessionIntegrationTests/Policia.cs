using System;
using System.Text;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarDetencaoNaSala()
        {
            using var l = new Laboratorio(2);
            var host = l.Host;
            var visitante = l.salas[1];
            host.Request("police");
            l.Esperar(() => host.Local.police, "assumir a patrulha");
            l.Posicionar(0, new Vector3(-4, 0, -20));
            l.Posicionar(1, new Vector3(-3, 0, -20));
            int original = visitante.Local.revision;
            host.Request("arrest", l.Id(1));
            l.Esperar(() => visitante.Local.arrestThreat > 0, "aviso de detenção");
            l.Esperar(() => visitante.Local.held > 0 && visitante.Local.revision > original, "entrada na cela");
            Verificar(visitante.Local.pos == Holding && visitante.Local.arrestProtected &&
                visitante.Local.held <= 7 && !visitante.Local.running && visitante.Local.vehicle < 0,
                "pose inicial da cela");
            int detida = visitante.Local.revision;
            for (int i = 0; i < 10; i++)
                l.Passo(.05f, (indice, pose) => { if (indice == 1) pose.pos += Vector3.forward * .2f; });
            Verificar(l.Par(1).Pose.pos == Holding && l.Par(1).Pose.revision == detida,
                "movimento aceito durante detenção");
            l.Cair(1);
            l.Voltar(1);
            Verificar(visitante.Local.pos == Holding && visitante.Local.held > 0, "retomada fora da cela");
            l.Esperar(() => visitante.Local.held == 0, "liberação pelo relógio do host");
            Verificar(visitante.Local.arrestProtected && l.Agora >= l.Par(1).HeldUntil,
                "sem período de proteção após saída");
            Vector3 destino = Holding + Vector3.forward * .26f;
            for (int i = 0; i < 18; i++)
                l.Passo(.05f, (indice, pose) => { if (indice == 1) pose.pos = destino; });
            Verificar(l.Par(1).Pose.pos == destino && visitante.Local.pos == destino,
                "controle não retornou após a pena");
        }

        private static void TestarViaturasDaSala()
        {
            using var lab = new Laboratorio(3);
            var host = lab.Host;
            Peer a = lab.Par(1), b = lab.Par(2);
            var cliente = lab.salas[1];
            // Cenas sem apresentação: injetar apenas os quadros da frota, com
            // a mesma fatia de jogador, serialização da bancada e socket da sala.
            host.nextSnapshot = lab.Agora + 30f;
            int marca = 9;
            void Enviar(int sequencia, bool ligada, bool vazio = false)
            {
                host.world.quadroDaSessao++;
                host.world.temporalDaOrla = ++marca;
                host.world.police = new CostaPoliceFrame
                {
                    sequence = sequencia,
                    cars = vazio ? Array.Empty<CostaPoliceCarNet>() : new[]
                    {
                        new CostaPoliceCarNet { active = true, siren = ligada, x = 3f, z = 9f, speed = -3f }
                    }
                };
                byte[] mundo = Encoding.UTF8.GetBytes(JsonUtility.ToJson(host.world));
                a.Wire.SendState(mundo, mundo.Length, JsonUtility.ToJson(a.Snapshot));
                lab.Esperar(() => cliente.TemporalDaOrla == marca / 32f, "quadro de apresentação por TCP");
            }

            Enviar(1500, true);
            Verificar(cliente.PoliciaRecebida?.cars.Length == 1 && cliente.PoliciaRecebida.cars[0].siren &&
                cliente.PoliciaRecebida.cars[0].speed == -3f, "ré e sirene no receptor");
            Enviar(1500, false);
            Enviar(2, false);
            Verificar(cliente.PoliciaRecebida.sequence == 1500 && cliente.PoliciaRecebida.cars[0].siren,
                "quadro repetido ou atrasado não volta no tempo");
            Enviar(1501, false);
            Verificar(!cliente.PoliciaRecebida.cars[0].siren, "retirada ainda visível, mas silenciosa");
            Enviar(int.MaxValue, true);
            Enviar(int.MinValue, false, true);
            Verificar(cliente.PoliciaRecebida.sequence == int.MinValue && cliente.PoliciaRecebida.cars.Length == 0,
                "quadro vazio após virada do contador");
            host.ApplyPolice(cliente.PoliciaRecebida);
            Verificar(host.PoliciaRecebida == null, "réplica não altera anfitrião");
            cliente.ResetPoliceBridge();
            Verificar(cliente.PoliciaRecebida == null, "reinício limpa foto antiga");
            Enviar(1, true);
            Verificar(cliente.PoliciaRecebida?.sequence == 1, "novo contador depois do reinício");

            // A seleção é da lógica do host, não da malha que o cliente vê.
            float agora = lab.Agora;
            var carro = host.hostCars[0];
            carro.pos = new Vector3(42f, 0f, -9f);
            carro.yaw = 90f;
            carro.speed = -7f;
            a.Pose.vehicle = 0;
            a.Pose.wantedLevel = 2;
            b.Pose.wantedLevel = 5;
            a.Rastro.Registrar(a.Pose.pos, 2, agora, 0f);
            a.Rastro.Observar(a.Pose.pos, 2, agora);
            b.Rastro.Registrar(b.Pose.pos, 5, agora, 2f);
            Verificar(host.AlvoDaPatrulha(agora, out var pose) == a && pose.Ativo &&
                pose.Local == null && pose.Posicao == carro.pos && pose.Speed == 7f &&
                (pose.Frente - Vector3.right).sqrMagnitude < .0001f &&
                (pose.Direita + Vector3.forward).sqrMagnitude < .0001f,
                "aviso pendente não substitui a viatura em contato; estado vem do servidor");
            carro.pos += Vector3.right * 12f;
            Verificar(pose.Posicao != carro.pos, "pose de simulação imutável");
            carro.wrecked = true;
            Verificar(host.AlvoDaPatrulha(agora, out pose) == a && !pose.Ativo, "não segue carro inutilizado");
            carro.wrecked = false;
            Verificar(host.AlvoDaPatrulha(agora + 1f, out pose) == a && !pose.Ativo,
                "a busca não recebe pose atual");
            Verificar(host.AlvoDaPatrulha(agora + 2f, out pose) == b && !pose.Ativo,
                "troca de alvo quando acaba o aviso");
            b.Pose.playing = false;
            Verificar(host.AlvoDaPatrulha(agora + 2f, out pose) == a, "retorno ao alvo na partida");
            a.Pose.wantedLevel = 0;
            Verificar(host.AlvoDaPatrulha(agora, out pose) == null && !pose.Ativo, "fim da ocorrência");
        }
    }
}
