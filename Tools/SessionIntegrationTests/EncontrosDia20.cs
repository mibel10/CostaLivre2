using System;
using System.Linq;
using UnityEngine;
using Par = CostaLivre.CostaBuildTuning.Part;
using Tema = CostaLivre.CostaEncontros.Tema;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarEncontrosDia20()
        {
            int total = 0;
            foreach (Tema tema in Enum.GetValues<Tema>())
            {
                for (int aparencia = 0; aparencia < 4096; aparencia++)
                {
                    long mod = CostaBuildTuning.Change(0, Par.Color, (aparencia & 1) != 0 ? 0xda4538 : 0);
                    mod = CostaBuildTuning.Change(mod, Par.Paint, aparencia >> 1 & 3);
                    mod = CostaBuildTuning.Change(mod, Par.Stripe, aparencia >> 3 & 3);
                    mod = CostaBuildTuning.Change(mod, Par.Wheels, aparencia >> 5 & 3);
                    mod = CostaBuildTuning.Change(mod, Par.Underglow, aparencia >> 7 & 3);
                    mod = CostaBuildTuning.Change(mod, Par.Lights, aparencia >> 9 & 3);
                    var limpo = CostaEncontros.Julgar(tema, mod, 0, 0);
                    var avariado = CostaEncontros.Julgar(tema, mod, .25f, .5f, 1, 1);

                    Verificar(limpo.Identidade is >= 0 and <= 40 && limpo.Detalhes is >= 0 and <= 30 &&
                        limpo.Estado == 30 && limpo.Total is > 0 and <= 100, "nota visual permite no máximo cem pontos");
                    Verificar(avariado.Total < limpo.Total && limpo.Detalhes == avariado.Detalhes &&
                        limpo.Identidade == avariado.Identidade, "avaria só reduz a conservação");
                    Verificar(CostaEncontros.Classificacao(tema, avariado.Total) >= CostaEncontros.Classificacao(tema, limpo.Total),
                        "avaria não melhora a classificação");
                    total++;
                }
                for (int i = 0; i < CostaEncontros.Vitrine.Length; i++)
                    Verificar(CostaDealership.FindListing(CostaEncontros.Vitrine[i].Carro, out _) &&
                        CostaEncontros.NotaDaVitrine(tema, i).Total is > 0 and <= 100, "referência usa modelo real");
            }
            long noturno = CostaBuildTuning.Change(CostaBuildTuning.Change(0, Par.Underglow, 2), Par.Lights, 2);
            Verificar(CostaEncontros.Julgar(Tema.Original, 0, 0, 0).Total >
                CostaEncontros.Julgar(Tema.Original, noturno, 0, 0).Total &&
                CostaEncontros.Julgar(Tema.Noite, noturno, 0, 0).Total >
                CostaEncontros.Julgar(Tema.Noite, 0, 0, 0).Total, "os temas preferem escolhas diferentes");
            foreach (var item in CostaDealership.Catalog)
            {
                int dono = 1 << item.VehicleIndex;
                Verificar(CostaEncontros.Admite(item.VehicleIndex, dono, .5f, false) &&
                    !CostaEncontros.Admite(item.VehicleIndex, 0, 0, false) &&
                    !CostaEncontros.Admite(item.VehicleIndex, dono, -.51f, false) &&
                    !CostaEncontros.Admite(item.VehicleIndex, dono, 0, true), "posse, parada e integridade do catálogo inteiro");
            }
            foreach (int invalido in new[] { -1, 3, 28, 31, 32 })
                Verificar(!CostaEncontros.Admite(invalido, -1, 0, false), "não aceita polícia, missão, trânsito nem deslocamento inválido");
            Verificar(!CostaEncontros.Admite(0, 1, float.NaN, false), "velocidade não finita");
            Verificar(CostaEncontros.NoPatio(CostaEncontros.Ponto) &&
                !CostaEncontros.NoPatio(CostaEncontros.Ponto + Vector3.up * 2f), "outras alturas não abrem o pátio");
            Console.WriteLine($"  Pátio: {total} julgamentos offline, três temas e todos os veículos civis.");
            TestarEncontroDia20PelaRede(null);
            using var rede = new RedeKcp(60, 2, 5183);
            TestarEncontroDia20PelaRede(rede);
        }

        private static void TestarEncontroDia20PelaRede(RedeKcp rede)
        {
            using var l = new Laboratorio(3, transito: true, rede: rede);
            var host = l.Host;
            Vector3 ponto = CostaEncontros.Ponto;
            for (int i = 0; i < 3; i++) l.Posicionar(i, ponto);
            var a = l.salas[0];
            var b = l.salas[1];
            var c = l.salas[2];

            a.AbrirEncontro(false);
            l.Esperar(() => l.salas.All(s => s.EncontroAtual is { fase: 0 }), "encontro público visto por três perfis");
            int evento = a.EncontroAtual.id;
            void EmCarro(int pessoa, int carro, long preparo, bool dono)
            {
                var peer = l.Par(pessoa);
                peer.Pose.pos = ponto;
                peer.Pose.vehicle = carro;
                peer.Pose.seatIndex = 0;
                peer.Pose.revision++;
                if (dono) peer.Account.ownedVehicles |= 1 << carro;
                peer.Account.mods[carro] = preparo;
                host.hostCars[carro] = new Vehicle { pos = ponto, driver = peer.Pose.id, tune = preparo };
                l.Esperar(() => l.salas[pessoa].Local.vehicle == carro, "veículo reconhecido no snapshot");
            }
            const int carroA = 0, carroB = 27;
            long visual = CostaBuildTuning.Change(0, Par.Pingente, 1);
            EmCarro(0, carroA, 0, true);
            EmCarro(1, carroB, visual, false);
            b.InscreverNoEncontro(evento);
            for (int i = 0; i < 14; i++) l.Passo();
            Verificar(host.encontroHost.Lista.Count == 0, "proprietário é verificado na sessão");
            l.Par(1).Account.ownedVehicles |= 1 << carroB;
            a.InscreverNoEncontro(evento);
            b.InscreverNoEncontro(evento);
            l.Esperar(() => b.EncontroAtual is { inscrito: true, expositores.Length: 2 } &&
                a.EncontroAtual.inscrito, "exposição inclui também o veículo 27");
            var preparo = b.EncontroAtual.expositores.Single(x => x.carro == carroB).preparo;
            Verificar(preparo == visual, "vitrine recebe todos os 64 bits de preparação");
            b.InscreverNoEncontro(evento);
            host.encontroHost.Prazo = l.Agora + .15f;
            l.Esperar(() => l.salas.All(s => s.EncontroAtual is { fase: 1, expositores.Length: 2 }), "inscrição não duplica");

            b.VotarNoEncontro(evento, l.Id(1));
            l.Posicionar(2, ponto + Vector3.forward * 25f);
            c.VotarNoEncontro(evento, l.Id(0));
            for (int i = 0; i < 14; i++) l.Passo();
            Verificar(!b.EncontroAtual.votou && !c.EncontroAtual.votou, "sem voto próprio ou à distância");
            l.Posicionar(2, ponto);
            c.VotarNoEncontro(evento, l.Id(1));
            l.Esperar(() => c.EncontroAtual.votou && a.EncontroAtual.expositores.Single(x => x.carro == carroB).votos == 1,
                "voto presencial confirmado pelo anfitrião");
            c.VotarNoEncontro(evento, l.Id(0));
            for (int i = 0; i < 14; i++) l.Passo();
            Verificar(host.encontroHost.Lista.Sum(x => x.votos) == 1, "voto não pode repetir nem ser trocado");
            host.encontroHost.Prazo = l.Agora + .15f;
            l.Esperar(() => l.salas.All(s => s.EncontroAtual is { fase: 2 }), "placar comum");
            Verificar(b.EncontroAtual.expositores.Single(x => x.id == l.Id(1)).votos == 1, "resultado idêntico");
            host.encontroHost.Prazo = l.Agora + .15f;
            l.Esperar(() => l.salas.All(s => s.EncontroAtual == null), "prazo libera um novo encontro");
        }
    }
}
