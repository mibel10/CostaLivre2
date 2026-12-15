using UnityEngine;
using System.Linq;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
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
