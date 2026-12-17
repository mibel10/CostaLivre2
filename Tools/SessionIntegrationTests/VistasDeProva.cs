using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarProvaNaSala(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            var criador = l.salas[1];
            var atleta = l.salas[2];
            criador.Request("prova_nova", (int)CostaProvas.Modo.Parkour);
            l.Esperar(() => criador.ProvaRecebida?.criador == l.Id(1), "autor da prova");
            Vector3 Ponto(int i) => new(-60 + 10 * i, 0, 24);
            for (int i = 0; i < 3; ++i)
            {
                l.Posicionar(1, Ponto(i));
                criador.Request("prova_ponto");
                l.Esperar(() => criador.ProvaRecebida.gravados == i + 1, "ponto confirmado pelo host");
            }
            criador.Request("prova_publicar");
            l.Esperar(() => l.salas.All(s => s.ProvaRecebida.publicado), "prova publicada");
            criador.Request("prova_convidar", l.Id(2));
            l.Esperar(() => atleta.ProvaRecebida.convite, "convite do piloto");
            Verificar(!l.Host.ProvaRecebida.convite && !criador.ProvaRecebida.convite, "convite individual");
            l.Posicionar(2, Ponto(0));
            atleta.Request("prova_iniciar", l.Id(1));
            l.Esperar(() => atleta.ProvaRecebida is { inscrito: true, proximo: 1, convite: false } &&
                l.Host.ProvaRecebida.pilotoEmProva == l.Id(2) && criador.ProvaRecebida.pilotoEmProva == l.Id(2),
                "piloto para os espectadores");
            l.Posicionar(2, Ponto(1));
            l.Esperar(() => atleta.ProvaRecebida.proximo == 2 && l.Host.ProvaRecebida.portaoAssistido == Ponto(2),
                "mudança do portão assistido");
            atleta.Request("temporada_inscrever", 4);
            l.Esperar(() => atleta.TemporadaRecebida.ativo && !atleta.ProvaRecebida.inscrito &&
                l.salas.All(s => s.ProvaRecebida.pilotoEmProva == 0 && s.ProvaRecebida.portaoAssistido == Vector3.zero),
                "troca de modalidade sem alvo anterior");
            Verificar(!l.Host.TemporadaRecebida.ativo && !criador.TemporadaRecebida.ativo,
                "inscrição na temporada é individual");
            l.Cair(2);
            l.Voltar(2);
            l.Esperar(() => !atleta.TemporadaRecebida.ativo && atleta.ProvaRecebida.publicado,
                "retorno sem inscrição obsoleta");
            l.Cair(1);
            l.Esperar(() => !atleta.ProvaRecebida.publicado && !atleta.ProvaRecebida.convite &&
                atleta.ProvaRecebida.criador == 0 && atleta.ProvaRecebida.alvo == Vector3.zero,
                "saída do criador volta à vista vazia");
        }

        // A mesma instância de Peer guarda o seu retrato entre envios. Compare-o
        // com as vistas independentes e inclua as trocas de piloto no hash.
        private static void MedirVistasDeProva()
        {
            using var host = new CostaSession(Array.Empty<CostaVehicle>());
            var pose = new Frame { type = "pose", protocol = Protocol };
            for (int i = 0; i < MaxPlayers; ++i)
                host.peers.Add(new Peer { Ready = true, Wire = new CostaWire(), ResumeKey = "perfil" + i,
                    Pose = new Avatar { id = i + 1, name = "Pessoa " + i, playing = true, health = 100,
                        seat = -1, lift = -1, vehicle = -1, pos = new Vector3(i * 5, 0, 20) } });
            var primeiro = host.peers[0];
            var segundo = host.peers[1];
            var piloto = host.peers[2];
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            void Preparar()
            {
                host.AtualizarProvas(15);
                foreach (var p in host.peers)
                {
                    pose.pose = p.Pose;
                    Verificar(!host.ComandoDeProva(p, pose, 15), "pose não é comando de prova");
                    host.EscreverProvas(p, 15);
                }
            }
            void Conferir()
            {
                Preparar();
                foreach (var p in host.peers)
                {
                    string prova = JsonUtility.ToJson(p.Snapshot.provaCriada);
                    string temporada = JsonUtility.ToJson(p.Snapshot.temporada);
                    Verificar(prova == JsonUtility.ToJson(host.criadorHost.Para(p.Pose.id, 15, host.donoNaPista, host.convidadoNaPista)) &&
                        temporada == JsonUtility.ToJson(host.temporadaHost.Para(p.ResumeKey, 15)), "vista nova e reutilizada");
                    digest.AppendData(Encoding.UTF8.GetBytes(prova));
                    digest.AppendData(Encoding.UTF8.GetBytes(temporada));
                }
            }

            Conferir();
            MedirCiclosDeVista("Sem prova", Preparar);
            host.criadorHost.Novo(1, CostaProvas.Modo.Parkour);
            foreach (var v in new[] { primeiro.Pose.pos, new Vector3(0, 0, 35), new Vector3(0, 0, 50) })
                host.criadorHost.Editar(1, v, false);
            host.criadorHost.Publicar(1);
            host.criadorHost.Convidar(1, 2, 5);
            host.criadorHost.Iniciar(1, 10);
            host.criadorHost.Atualizar(1, primeiro.Pose.pos, 10);
            host.temporadaHost.Inscrever(piloto.ResumeKey, piloto.Pose.name, 0);
            host.temporadaHost.Avancar(piloto.ResumeKey, host.temporadaHost.Para(piloto.ResumeKey, 7).alvo, 7);
            Conferir();
            MedirCiclosDeVista("Prova e temporada", Preparar);
            Verificar(segundo.Snapshot.provaCriada is { convite: true, pilotoEmProva: 1 } &&
                piloto.Snapshot.temporada is { ativo: true, proximo: 1, tempo: 8 }, "vista de inscrição e tempo");
            host.criadorHost.Iniciar(2, 12);
            host.criadorHost.Atualizar(2, primeiro.Pose.pos, 12);
            host.criadorHost.Cancelar(1);
            host.temporadaHost.Cancelar(piloto.ResumeKey);
            Conferir();
            Verificar(primeiro.Snapshot.provaCriada.pilotoEmProva == 2 && !segundo.Snapshot.provaCriada.convite &&
                !piloto.Snapshot.temporada.ativo && piloto.Snapshot.temporada.tempo == 0, "novo piloto e saída da temporada");
            host.criadorHost = new CostaProvas.Criador();
            Conferir();
            Console.WriteLine($"  JSON das vistas: {Convert.ToHexString(digest.GetHashAndReset())}");
        }
    }
}
