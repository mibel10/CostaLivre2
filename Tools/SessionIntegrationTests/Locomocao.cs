using UnityEngine;
using System.Linq;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarImpulsosDaSala()
        {
            using var l = new Laboratorio(2);
            Vector3 inicio = new(-4, 0, -20);
            l.Posicionar(1, inicio);
            var cliente = l.salas[1];
            var jogador = l.Par(1);
            cliente.nextPose = l.Agora + 20f;
            for (int i = 0; i < 6; i++) l.Passo();
            int revisao = cliente.Local.revision;
            float energia = jogador.Stamina;
            Avatar Comando(CostaParkour.Move tipo, Vector3 ponto) => new()
            {
                revision = cliente.Local.revision, pos = ponto, playing = true,
                parkourStart = jogador.Pose.pos, parkourDirection = Vector3.forward,
                aiming = tipo == CostaParkour.Move.Dive, parkour = tipo,
                parkourProgress = tipo == CostaParkour.Move.None ? 0f : .2f
            };
            void Enviar(Avatar pose) => cliente.Send(new Frame { type = "pose", pose = pose });
            bool Confirmado(CostaParkour.Move tipo) => l.salas.All(s => s.Players.Any(a =>
                a.id == l.Id(1) && a.parkour == tipo && a.revision == revisao));
            // TCP real com piso livre. Não há colisores verticais: escalada e gancho
            // só exercitam a triagem anterior ao raycast neste primeiro bloco.
            Vector3 meio = inicio + Vector3.forward * .66f;
            Enviar(Comando(CostaParkour.Move.Dash, meio));
            l.Esperar(() => Confirmado(CostaParkour.Move.Dash), "dash nas duas réplicas");
            Verificar(jogador.Pose.pos == meio && jogador.EsquivaAte > jogador.LastPose &&
                jogador.EsquivaAte <= jogador.LastPose + CostaParkour.JanelaDeEsquiva &&
                Mathf.Abs(energia - jogador.Stamina - CostaParkour.Custo(CostaParkour.Move.Dash)) < .001f,
                "custo e janela única de esquiva");
            Enviar(Comando(CostaParkour.Move.None, meio));
            l.Esperar(() => Confirmado(CostaParkour.Move.None), "saída do dash");
            float recarga = jogador.Travessia.ParkourReady;
            Verificar(l.Agora < recarga, "janela de recarga presente");
            Enviar(Comando(CostaParkour.Move.Dive, meio));
            l.Esperar(() => cliente.Local.revision != revisao, "correção durante a recarga");
            revisao = cliente.Local.revision;
            Verificar(jogador.Travessia.ParkourReady == recarga && jogador.Pose.pos == meio &&
                jogador.Pose.parkour == CostaParkour.Move.None, "correção preservou a recarga");
            while (l.Agora < recarga + .1f) l.Passo();
            Enviar(Comando(CostaParkour.Move.Dive, meio + Vector3.forward * .52f));
            l.Esperar(() => Confirmado(CostaParkour.Move.Dive), "mergulho após recarga");
            Verificar(cliente.Local.aiming, "mira durante o mergulho");
            Enviar(Comando(CostaParkour.Move.None, jogador.Pose.pos));
            l.Esperar(() => Confirmado(CostaParkour.Move.None), "fim do mergulho");
            foreach (var tipo in System.Enum.GetValues<CostaParkour.Move>())
                Verificar(PoseRecebivel(Comando(tipo, inicio)), "triagem rejeitou " + tipo);
            Verificar(!PoseRecebivel(Comando((CostaParkour.Move)99, inicio)) &&
                !PoseRecebivel(Comando((CostaParkour.Move)(-1), inicio)), "enum não definido");
        }

        private static void TestarAutoridadeAPe()
        {
            // Testes de limite puros: nenhum quadro inválido é transmitido.
            var pose = new Avatar();
            Verificar(PoseRecebivel(pose), "pose inicial");
            pose.jumpPose = 1f;
            Verificar(PoseRecebivel(pose), "fim do pouso");
            pose.jumpPose = float.NaN;
            Verificar(!PoseRecebivel(pose), "fase precisa ser finita");
            pose.jumpPose = -1f;
            pose.parkour = CostaParkour.Move.WallRun;
            pose.parkourDirection = Vector3.forward;
            pose.parkourProgress = 1f;
            Verificar(PoseRecebivel(pose), "último quadro da travessia");
            pose.parkourProgress = 1.01f;
            Verificar(!PoseRecebivel(pose), "limite de progresso da travessia");

            var correndo = new Avatar { running = true };
            var andando = new Avatar();
            float passo = FootSpeed(andando, false, correndo.equipped);
            float corrida = FootSpeed(correndo, true, correndo.equipped);
            Verificar(TempoDeCorrida(correndo, andando, false, true, false, .1f * passo, .1f) == 0f,
                "passo de caminhada não gasta fôlego");
            Verificar(Mathf.Abs(TempoDeCorrida(correndo, andando, false, true, false,
                .05f * (passo + corrida), .1f) - .05f) < .0001f, "consumo proporcional na frenagem");
            Verificar(TempoDeCorrida(correndo, andando, false, true, true, .1f * corrida, .1f) == 0f,
                "manobra já tarifada não consome corrida");
            andando.aiming = true;
            Verificar(FootSpeed(andando, false, correndo.equipped) < passo, "cadência da postura precisa");

            using var l = new Laboratorio(2);
            l.Posicionar(1, new Vector3(-4, 0, -20));
            var jogador = l.Par(1);
            var host = l.Host;
            var convidado = l.salas[1];
            float agora = l.Agora;
            Verificar(PodeAplicarPose(jogador, agora) && !PodeAplicarPose(jogador, jogador.LastPose - .01f),
                "relógio monotônico do anfitrião");
            var voo = jogador.Travessia;
            Verificar(host.ValidFootHeight(in voo, 0f, 1.45f, agora, .4f, false) &&
                !host.ValidFootHeight(in voo, 0f, 1.46f, agora, .4f, false),
                "teto da decolagem sem apoio");
            // Ao sondar a saída da parede, não alterar o estado vivo antes de
            // confirmar o orçamento. A bancada não simula a geometria da parede.
            voo.ParkourLast = CostaParkour.Move.WallRun;
            voo.AirborneSince = agora - .2f;
            var teste = new Peer { Pose = new Avatar(), Travessia = voo, TravelSlack = .25f };
            var candidato = teste.Travessia;
            Verificar(host.ValidateParkour(teste, new Avatar(), agora, .1f, false, ref candidato, out _) &&
                candidato.ParkourLast == CostaParkour.Move.None &&
                teste.Travessia.ParkourLast == CostaParkour.Move.WallRun &&
                teste.AirborneSince == voo.AirborneSince, "reserva da travessia ainda isolada");
            host.CorrectPose(teste, agora);
            Verificar(teste.TravelSlack == .25f && teste.Pose.revision == 1 &&
                teste.Travessia.ParkourLast == CostaParkour.Move.None && teste.AirborneSince == voo.AirborneSince,
                "corrigir sem conceder nova distância ou reiniciar o voo");

            // O último trecho de caminhada ao abrir o menu vem sem animação
            // local. O host deve publicar o movimento antes de publicar o repouso.
            convidado.nextPose = agora + 20f;
            for (int i = 0; i < 5; i++) l.Passo();
            int revisao = convidado.Local.revision;
            var fim = convidado.Local.pos + Vector3.forward * .23f;
            void Emitir() => convidado.Send(new Frame { type = "pose", pose = new Avatar
            {
                revision = revisao, pos = fim, playing = true, yaw = 0f
            } });
            bool Todos(bool movendo) => l.salas.All(s => s.Players.Any(a => a.id == l.Id(1) &&
                a.revision == revisao && a.moving == movendo && (a.pos - fim).sqrMagnitude < .0001f));
            Emitir();
            l.Esperar(() => Todos(true), "passada confirmada pelos dois clientes");
            Emitir();
            l.Esperar(() => Todos(false), "repouso confirmado pelos dois clientes");
            Verificar(jogador.ViolationStreak == 0 && jogador.Pose.standing && !jogador.Pose.running,
                "revisão e postura normais no repouso");
        }

        // Piso plano da bancada. Só a pose de saída é injetada; o transporte,
        // o orçamento de deslocamento, a aceitação e as réplicas são reais.
        private static void TestarDeslocamentoAPe(RedeKcp rede)
        {
            using var l = new Laboratorio(2, rede: rede);
            var origem = new[] { new Vector3(-4, 0, -20), new Vector3(4, 0, -20) };
            var alvo = (Vector3[])origem.Clone();
            for (int i = 0; i < 2; i++) l.Posicionar(i, origem[i]);
            var revisao = new[] { l.Par(0).Pose.revision, l.Par(1).Pose.revision };
            var passos = new CostaLocomocao.Passo[2];
            var correu = new bool[2];
            var agachou = new bool[2];
            int fase = 0;

            void Emitir(int i, Avatar pose)
            {
                // O anfitrião integra a 30 Hz e o convidado a 120 Hz. A sala
                // recebe a mesma cadência de amostragem para ambos (100 ms).
                int n = i == 0 ? 3 : 12;
                var p = passos[i];
                float lado = i == 0 ? -1f : 1f;
                pose.running = fase == 1;
                pose.crouched = fase == 3;
                pose.standing = !pose.crouched;
                float limite = FootSpeed(pose, pose.running, l.salas[i].Local.equipped);
                float x = fase == 2 ? lado : fase == 3 ? -lado : 0f;
                float z = fase < 2 ? 1f : 0f;
                for (int j = 0; j < n; j++)
                {
                    p = CostaLocomocao.Integrar(p.Vx, p.Vz, x * limite, z * limite, limite,
                        32f, .1f / n, true, fase >= 2, false);
                    alvo[i] += new Vector3(p.X, 0, p.Z);
                }
                passos[i] = p;
                pose.pos = alvo[i];
                pose.moving = p.Vx != 0 || p.Vz != 0;
            }

            for (int quadro = 0; quadro < 70; quadro++)
            {
                fase = quadro / 10;
                l.Passo(.1f, Emitir);
                for (int i = 0; i < 2; i++)
                {
                    var a = l.Par(i).Pose;
                    Verificar(a.revision == revisao[i], "correção indevida durante a locomoção");
                    correu[i] |= a.running;
                    agachou[i] |= a.crouched;
                }
            }
            for (int i = 0; i < 2; i++)
            {
                var a = l.Par(i);
                Verificar(correu[i] && agachou[i] && !a.Pose.running && !a.Pose.crouched &&
                    a.ViolationStreak == 0 && (a.Pose.pos - alvo[i]).sqrMagnitude < .0001f &&
                    a.Pose.pos.z - origem[i].z > 10, "host não confirmou o percurso completo");
                var replica = l.salas[1 - i].Players.Single(p => p.id == l.Id(i));
                Verificar((replica.pos - alvo[i]).sqrMagnitude < .0001f, "réplica não convergiu após frear");
            }
            Verificar(Mathf.Abs(alvo[0].x + alvo[1].x) < .005f && Mathf.Abs(alvo[0].z - alvo[1].z) < .005f,
                "taxas locais produziram percursos diferentes");
        }
    }
}
