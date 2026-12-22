using System;
using System.Collections.Generic;
using Salas = CostaLivre.CostaRoomBrowser;
using Anuncio = CostaLivre.CostaRoomBrowser.RoomEntry;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarBuscaDeSala()
        {
            const long agora = 100000;
            const string servidor = "https://rede.invalid";
            const string codigo = "ABCDEF0123";
            Anuncio Rede(string chave, int pessoas, int modo = 1) => new()
            {
                Key = chave, Protocol = Protocol, ModeId = modo, Players = pessoas,
                MaxPlayers = MaxPlayers, LastSeenMs = agora, Address = codigo,
                RelayEndpoint = servidor
            };
            Anuncio Localhost(string chave, int pessoas, int modo = 1)
            {
                var sala = Rede(chave, pessoas, modo);
                sala.IsLan = true;
                sala.Address = "127.0.0.1";
                sala.RelayEndpoint = null;
                return sala;
            }
            var lista = new List<Anuncio>();
            Anuncio Escolher(int modo = 0) => Salas.EscolherPartida(lista, modo, servidor, agora);
            var cheia = Localhost("lotada", MaxPlayers);
            var reserva = Localhost("privada", 7);
            reserva.Locked = true;
            var antiga = Rede("antiga", 10);
            antiga.Protocol = 0;
            var outraVersao = Rede("incompatível", 9);
            outraVersao.Protocol++;
            var obsoleta = Localhost("obsoleta", 13);
            obsoleta.LastSeenMs -= 5501;
            var externa = Rede("outra rede", 8);
            externa.RelayEndpoint = "https://outra.invalid";
            var futura = Rede("relógio recuou", 13);
            futura.LastSeenMs++;
            lista.AddRange(new[] { cheia, reserva, antiga, outraVersao, obsoleta, externa, futura, Rede("sem dados", -1) });
            Verificar(Escolher() == null, "não envia convite, senha ou tentativa inválida");
            Verificar(Salas.Revalidar(lista, antiga, agora) == antiga, "anúncio antigo continua manual");
            var rede = Rede("relay", 12, 2);
            var b = Localhost("b", 3);
            var a = Localhost("a", 3);
            lista.AddRange(new[] { rede, b, a });
            Verificar(Escolher() == a && Escolher(2) == rede && Escolher(3) == null, "modo, LAN e desempate");
            b.Players++;
            Verificar(Escolher() == b, "prioriza companhia");
            lista.Reverse();
            Verificar(Escolher() == b, "ordem de chegada não influencia a decisão");
            lista.Remove(b);
            Verificar(Salas.Revalidar(lista, b, agora) == null, "sala removida durante digitação");

            var mps = Rede("mps:1", 1, 2);
            mps.Address = "1";
            mps.LegacyCode = codigo;
            mps.LegacyRelay = "wss://REDE.invalid/";
            mps.RelayEndpoint = CostaMpsRooms.Service;
            mps.PulsoDoHostMps = agora;
            var indices = new Dictionary<(string, Uri), int>();
            lista.Clear();
            Salas.Mesclar(lista, new() { mps, mps }, new() { rede }, indices);
            Verificar(lista.Count == 1 && Escolher(2)?.Address == "1" && lista[0].Players == 12,
                "MPS + convidados pelo código sem duplicar");
            lista.Clear();
            rede.Locked = true;
            Salas.Mesclar(lista, new() { mps }, new() { rede }, indices);
            Verificar(Escolher() == null && !mps.Locked && mps.Players == 1, "senha não se perde nem altera cache MPS");
            lista.Clear();
            rede.Locked = false;
            rede.Protocol++;
            Salas.Mesclar(lista, new() { mps }, new() { rede }, indices);
            Verificar(Escolher() == null && lista[0].Incompativel, "anúncios contraditórios");

            mps.PulsoDoHostMps = agora - 45001;
            Verificar(!mps.ValidaEm(agora) && Salas.Revalidar(lista, mps, agora) == null,
                "nova consulta MPS não revalida pulso antigo do host");
            foreach (var (texto, valido) in new[] { ("55000", true), ("54999", false),
                ("115000", true), ("115001", false), ("", false), ("0", false), ("-1", false), ("6.5", false) })
                Verificar(CostaMpsRooms.TentarLerPulso(texto, agora, out _) == valido, "limites do pulso público MPS");
            mps.PulsoDoHostMps = agora;
            var antigaMps = Rede("mps:0", MaxPlayers, 2);
            antigaMps.Address = "0";
            antigaMps.LegacyCode = codigo.ToLowerInvariant();
            antigaMps.LegacyRelay = "https://rede.invalid";
            antigaMps.RelayEndpoint = CostaMpsRooms.Service;
            antigaMps.Locked = true;
            antigaMps.PulsoDoHostMps = agora - 4000;
            lista.Clear();
            Salas.Mesclar(lista, new() { antigaMps, mps }, new(), indices);
            Verificar(lista.Count == 1 && lista[0] == mps && Escolher(2) == mps,
                "transportes equivalentes escolhem o host mais recente, sem incorporar ocupação antiga");
            lista.Clear();
            rede.Protocol = Protocol;
            var duplicada = Rede("relay-duplicada", 13, 2);
            duplicada.LastSeenMs -= 2000;
            duplicada.RelayEndpoint = "wss://REDE.invalid/";
            Salas.Mesclar(lista, new(), new() { duplicada, rede, duplicada }, indices);
            Verificar(lista.Count == 1 && lista[0] == rede, "consulta repetida não duplica o mesmo relay");

            // A sala selecionada deve atravessar autenticação e produzir snapshots.
            using var l = new Laboratorio(2, rodada: true);
            var alvo = Localhost("rodada", 2, l.Host.ModoAnunciado);
            alvo.Port = l.Host.hostedTcpPort;
            lista.Add(alvo);
            var indicada = Escolher(3);
            Verificar(indicada == alvo, "modo de rodadas do anfitrião");
            PlayerPrefs.jogador = 2;
            using var terceiro = new CostaSession(new[] { new CostaVehicle(), new CostaVehicle() });
            terceiro.Start("Visitante", indicada.Address, indicada.Port, false);
            for (int i = 0; i < 180 && !(terceiro.Online && terceiro.HumanCount == 3); i++)
            {
                l.Passo();
                PlayerPrefs.jogador = 2;
                terceiro.Tick(null);
            }
            Verificar(terceiro.Online && terceiro.HumanCount == 3 && terceiro.UsesChaosRounds, "entrada no modo escolhido");
            Laboratorio.conexoes++;
        }
    }
}
