using System;
using System.Collections.Generic;
using System.Linq;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarOrdemHost08()
        {
            using var sala = new Laboratorio(4);
            var anfitriao = sala.Host;

            void VerificarRodada(int jogadores)
            {
                var primeiros = new HashSet<Peer>();
                for (int passo = 0; passo < jogadores; passo++)
                {
                    var leitura = anfitriao.PrepararLeituraDoHost();
                    Verificar(leitura.total == jogadores && leitura.primeiro >= 0 && leitura.primeiro < jogadores,
                        "somente conexões ativas no giro");
                    var vistos = new HashSet<Peer>();
                    for (int vez = 0; vez < leitura.total; vez++)
                    {
                        var par = anfitriao.paresDesteQuadro[IndiceDaVez(leitura.primeiro, vez, leitura.total)];
                        Verificar(par?.Ready == true && vistos.Add(par), "cada conexão tem exatamente uma vez");
                        if (vez == 0) Verificar(primeiros.Add(par), "cada jogador começa uma vez por giro");
                    }
                    anfitriao.EncerrarLeituraDoHost(leitura.total);
                    Verificar(anfitriao.paresDesteQuadro.All(p => p == null), "fila não segura conexões fora do quadro");
                }
                Verificar(primeiros.Count == jogadores, "sem prioridade fixa de entrada");
            }

            VerificarRodada(4);
            sala.Cair(2);
            VerificarRodada(3);
            sala.Voltar(2);
            VerificarRodada(4);

            // Mensagens normais atravessam as quatro conexões, inclusive o
            // anfitrião local, que usa a mesma entrada que o resto da sala.
            for (int i = 0; i < sala.salas.Length; i++)
                sala.salas[i].Send(new Frame { type = "outfit", index = 11 + i });
            sala.Esperar(() => sala.salas.All(s => Enumerable.Range(0, sala.salas.Length).All(i =>
                s.Players.Any(p => p.id == sala.Id(i) && p.outfit == 11 + i))),
                "estado confirmado pelo host é publicado para todos após uma saída/retomada");
        }
    }
}
