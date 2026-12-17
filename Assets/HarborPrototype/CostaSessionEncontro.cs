using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal const int LimiteExposicao = 6;

        [Serializable]
        internal sealed class Expositor
        {
            public int id, carro, votos;
            public string nome;
            public long preparo;
            [NonSerialized] internal string chave;
        }

        [Serializable]
        internal sealed class VistaEncontro
        {
            public int id, fase, segundos;
            public bool inscrito, votou;
            public Expositor[] expositores;
        }

        private sealed class Encontro
        {
            internal int Id, Grupo, Fase;
            internal float Prazo;
            internal readonly List<Expositor> Lista = new(LimiteExposicao);
            internal Expositor[] Enviados = Array.Empty<Expositor>();
            internal readonly HashSet<string> Votantes = new(MaxPlayers);
        }

        private Encontro encontroHost;
        private int idEncontro;
        internal VistaEncontro EncontroAtual { get; private set; }
        internal bool EncontroDisponivel { get; private set; }
        internal bool GuiaDoEncontro { get; private set; }
        internal void AlternarGuiaEncontro() => GuiaDoEncontro = !GuiaDoEncontro;
        internal void AbrirEncontro(bool privado) => Request("meet_open", privado ? 1 : 0);
        internal void InscreverNoEncontro(int id) => Request("meet_enter", id);
        internal void VotarNoEncontro(int id, int candidato) =>
            Send(new Frame { type = "meet_vote", index = id, amount = candidato });

        private void EncerrarEncontroSemEquipe()
        {
            // Reservas de reconexão contam como presença; encontros públicos não têm equipe.
            if (encontroHost is { Grupo: > 0 } evento && !EsquadraoOcupado(evento.Grupo))
                encontroHost = null;
        }

        private void TickEncontro(float agora)
        {
            EncerrarEncontroSemEquipe();
            if (encontroHost is not { } evento || agora < evento.Prazo)
                return;
            if ((evento.Fase == 0 && evento.Lista.Count < 2) || evento.Fase == 2)
            {
                encontroHost = null;
                return;
            }
            evento.Fase++;
            evento.Prazo = agora + (evento.Fase == 1 ? 45 : 20);
        }

        private bool ComandoEncontro(Peer peer, Frame msg, float agora)
        {
            if (msg.type is not ("meet_open" or "meet_enter" or "meet_vote"))
                return false;
            // A votação é uma atividade no mundo, não aceita posição nem build fornecidas pelo cliente.
            if (HostUsesChaosRounds || !PodeCompetir(peer, agora) || string.IsNullOrEmpty(peer.ResumeKey) ||
                !Near(peer.Pose.pos, CostaBuildTuning.CityWorkshop, 10f))
                return true;
            if (msg.type == "meet_open")
            {
                EncerrarEncontroSemEquipe();
                if (encontroHost == null && (msg.index == 0 && peer.Pose.id == identity ||
                    msg.index == 1 && peer.Pose.squad > 0 && LiderDoEsquadrao(peer.Pose.squad) == peer.Pose.id))
                    encontroHost = new Encontro { Id = ++idEncontro, Grupo = msg.index == 1 ? peer.Pose.squad : 0,
                        Prazo = agora + 70f };
                return true;
            }

            if (encontroHost is not { } evento || evento.Id != msg.index || agora >= evento.Prazo ||
                evento.Grupo > 0 && evento.Grupo != peer.Pose.squad)
                return true;
            if (msg.type == "meet_enter")
            {
                int indice = peer.Pose.vehicle;
                if (evento.Fase != 0 || evento.Lista.Count >= LimiteExposicao || peer.Pose.seatIndex != 0 ||
                    peer.Account?.mods == null || hostCars == null || indice < 0 || indice >= hostCars.Length ||
                    indice >= CostaVehicle.NetworkGarageSize || indice >= peer.Account.mods.Length)
                    return true;
                foreach (var expositor in evento.Lista)
                    if (expositor.chave == peer.ResumeKey || expositor.carro == indice)
                        return true;
                Vehicle carro = hostCars[indice];
                if (carro == null || carro.driver != peer.Pose.id ||
                    !CostaEncontros.Admite(indice, peer.Account.ownedVehicles, carro.speed, carro.wrecked || carro.fuelBurning) ||
                    !Near(carro.pos, CostaBuildTuning.CityWorkshop, 10f) || peer.Account.mods[indice] != carro.tune)
                    return true;
                evento.Lista.Add(new Expositor { id = peer.Pose.id, chave = peer.ResumeKey,
                    carro = indice, nome = peer.Pose.name, preparo = carro.tune });
                Copy(evento.Lista, ref evento.Enviados);
            }
            else if (evento.Fase == 1 && evento.Votantes.Count < MaxPlayers)
            {
                foreach (Expositor carro in evento.Lista)
                    if (carro.id == msg.amount && carro.chave != peer.ResumeKey)
                    {
                        if (evento.Votantes.Add(peer.ResumeKey))
                            carro.votos++;
                        break;
                    }
            }
            return true;
        }

        private VistaEncontro SnapshotEncontro(Peer peer, float agora)
        {
            if (encontroHost is not { } evento || evento.Grupo != 0 && evento.Grupo != peer.Pose.squad)
                return null;
            var vista = peer.Snapshot.encontro ?? new VistaEncontro();
            vista.id = evento.Id;
            vista.fase = evento.Fase;
            vista.segundos = Mathf.Max(0, Mathf.CeilToInt(evento.Prazo - agora));
            vista.expositores = evento.Enviados;
            vista.inscrito = false;
            foreach (var expositor in evento.Lista)
                if (expositor.chave == peer.ResumeKey)
                {
                    vista.inscrito = true;
                    break;
                }
            vista.votou = evento.Votantes.Contains(peer.ResumeKey);
            return vista;
        }

        private void LerEncontro(VistaEncontro vista)
        {
            EncontroAtual = vista is { id: > 0, fase: >= 0 and <= 2, segundos: >= 0 and <= 70,
                expositores: { Length: <= LimiteExposicao } } ? vista : null;
        }
    }
}
