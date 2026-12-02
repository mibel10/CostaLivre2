using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        [Serializable]
        internal sealed class GolpeVista
        {
            public int id, fase, feitos, total, equipe, segundos;
            public bool pausa, participante, concluido;
            public Vector3 ponto, alternativa;
            public bool temAlternativa;
        }

        [Serializable]
        internal sealed class ProjetoVista
        {
            public int entregas, segundos;
            public bool festa;
        }

        private sealed class MembroGolpe
        {
            internal string Chave;
            internal Peer Presente;
            internal bool Participou;
            internal bool Saiu;
        }

        private sealed class Golpe
        {
            internal int Id, Fase, Pontos;
            internal float Ate, PausaAte, PausadoEm, ProximoPagamento;
            internal readonly List<MembroGolpe> Membros = new(4);
        }

        private readonly struct RotaGolpe
        {
            private readonly Vector3 entradaA, entradaB, cargaA, cargaB, fuga;
            internal readonly int Premio;

            internal RotaGolpe(Vector3 entradaA, Vector3 entradaB, Vector3 cargaA, Vector3 cargaB, Vector3 fuga, int premio)
            {
                this.entradaA = entradaA;
                this.entradaB = entradaB;
                this.cargaA = cargaA;
                this.cargaB = cargaB;
                this.fuga = fuga;
                Premio = premio;
            }

            internal Vector3 Ponto(int fase, int ponto) => fase switch
            {
                0 => ponto == 0 ? entradaA : entradaB,
                1 => ponto == 0 ? cargaA : cargaB,
                _ => fuga
            };
        }

        private static readonly RotaGolpe[] RotasDeGolpe =
        {
            new(new Vector3(15f, 0f, 4f), new Vector3(20f, 0f, 12f),
                new Vector3(-1f, 0f, 5.5f), new Vector3(19f, 0f, -13f), HarborBlockout.Safehouse, 4000),
            new(new Vector3(-30f, 0f, 140f), new Vector3(-34f, 0f, 153f),
                new Vector3(-31f, 0f, 165f), new Vector3(-40f, 0f, 144f), new Vector3(-30f, 0f, 105f), 4600)
        };
        internal static readonly Vector3 PracaDaOrla = new(18f, 0f, 34f);
        internal static readonly Vector3[] CaixasDaFesta = { new(16f, 0f, 52f), new(11f, 0f, 29f) };
        internal const int MetaDaFesta = 6;
        private const int GolpePago = 49, GolpeEncerrado = 50, GolpeEmEspera = 51, FestaConcluida = 52, GolpeEquipeInsuficiente = 53;

        private readonly Dictionary<int, Golpe> golpes = new();
        private readonly List<int> golpesEncerrados = new();
        private readonly Dictionary<string, float> caixasEntregues = new();
        private ProjetoVista projetoHost;
        private float projetoAte, proximoProjeto;
        internal GolpeVista GolpeAtual { get; private set; }
        internal ProjetoVista ProjetoAtual { get; private set; }
        internal bool LevandoCaixa { get; private set; }
        internal bool AtividadesDisponiveis { get; private set; }

        internal static string NomeGolpe(int id) => id == 0 ? L("Quay transfer", "Transferência no cais")
            : L("Warehouse diversion", "Desvio no galpão");

        internal void PedirGolpe(int id) => Request("golpe_iniciar", id);
        internal void UsarGolpe() => Request("golpe_usar");
        internal void UsarProjeto() => Request("projeto_usar");

        private void IniciarGolpe(Peer lider, int id, float now)
        {
            int squad = lider.Pose.squad;
            if (!lider.AtividadesDaSala || squad <= 0 || id < 0 || id >= RotasDeGolpe.Length || lider.Pose.police || golpes.ContainsKey(squad))
                return;

            var golpe = new Golpe { Id = id, Ate = now + 360f };
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || !peer.AtividadesDaSala || peer.Pose.squad != squad || peer.Pose.police || peer.Football != null ||
                    string.IsNullOrEmpty(peer.ResumeKey) || peer.Account == null)
                    continue;
                golpe.Membros.Add(new MembroGolpe { Chave = peer.ResumeKey, Presente = peer });
            }
            if (golpe.Membros.Count is < 2 or > 4)
            {
                SetNotice(lider, GolpeEquipeInsuficiente);
                return;
            }
            golpes.Add(squad, golpe);
        }

        private static MembroGolpe Participante(Golpe golpe, Peer peer)
        {
            foreach (var member in golpe.Membros)
                if (member.Chave == peer.ResumeKey)
                    return member;
            return null;
        }

        private static bool AtividadeAPe(Peer peer, float now) => CanCarryCargo(peer, now) &&
            peer.Football == null && peer.Pose.vehicle < 0 && peer.Pose.seat < 0 && peer.Pose.lift < 0 &&
            now >= peer.DoorUntil && !peer.Pose.sliding;

        private static bool NaMarca(Vector3 pos, Vector3 target, float radius) =>
            Mathf.Abs(pos.y - target.y) <= 1.25f && CostaJobs.Near(pos, target, radius);

        private void InteragirGolpe(Peer peer, float now)
        {
            if (!AtividadeAPe(peer, now) || !golpes.TryGetValue(peer.Pose.squad, out var golpe) ||
                golpe.PausaAte > 0f || now >= golpe.Ate || golpe.Fase > 2 ||
                Participante(golpe, peer) is not MembroGolpe member)
                return;

            int connected = 0;
            foreach (var colleague in golpe.Membros)
                if (colleague.Presente != null && colleague.Presente.Wire != null && colleague.Presente.Pose.squad == peer.Pose.squad)
                    connected++;
            if (connected < 2)
                return;

            RotaGolpe rota = RotasDeGolpe[golpe.Id];
            if (golpe.Fase == 2)
            {
                if (NaMarca(peer.Pose.pos, rota.Ponto(2, 0), 4.5f))
                {
                    member.Participou = true;
                    member.Saiu = true;
                }
                return;
            }

            for (int p = 0; p < 2; p++)
            {
                int bit = 1 << p;
                if ((golpe.Pontos & bit) != 0 || !NaMarca(peer.Pose.pos, rota.Ponto(golpe.Fase, p), 3.6f))
                    continue;

                member.Participou = true;
                golpe.Pontos |= bit;
                if (golpe.Pontos == 3)
                {
                    golpe.Fase++;
                    golpe.Pontos = 0;
                    if (golpe.Fase == 2)
                    {
                        foreach (var colleague in golpe.Membros)
                            if (colleague.Presente?.Pose.playing == true)
                                RaiseHeat(colleague.Presente, now, false);
                    }
                }
                return;
            }
        }

        private void AtualizarGolpes(float now)
        {
            golpesEncerrados.Clear();
            foreach (var entrada in golpes)
            {
                Golpe golpe = entrada.Value;
                int presentes = 0;
                foreach (var member in golpe.Membros)
                {
                    member.Presente = null;
                    foreach (Peer peer in peers)
                    {
                        if (!peer.Ready || !peer.AtividadesDaSala || peer.Wire == null || peer.Pose.squad != entrada.Key || peer.Pose.police ||
                            peer.ResumeKey != member.Chave || peer.Football != null)
                            continue;
                        member.Presente = peer;
                        presentes++;
                        break;
                    }
                }

                if (golpe.PausaAte > 0f && now >= golpe.PausaAte)
                {
                    NotificarGolpe(golpe, GolpeEncerrado);
                    golpesEncerrados.Add(entrada.Key);
                    continue;
                }
                if (presentes < 2)
                {
                    if (golpe.PausaAte <= 0f)
                    {
                        golpe.PausaAte = now + 60f;
                        golpe.PausadoEm = now;
                        NotificarGolpe(golpe, GolpeEmEspera);
                    }
                    continue;
                }
                if (golpe.PausaAte > 0f)
                {
                    golpe.Ate += now - golpe.PausadoEm;
                    golpe.PausaAte = 0f;
                }
                if (now >= golpe.Ate)
                {
                    NotificarGolpe(golpe, GolpeEncerrado);
                    golpesEncerrados.Add(entrada.Key);
                    continue;
                }
                if (golpe.Fase != 2 || now < golpe.ProximoPagamento)
                    continue;
                int escaparam = 0;
                bool aguardando = false;
                foreach (var member in golpe.Membros)
                {
                    bool vivo = member.Presente != null && CanCarryCargo(member.Presente, now);
                    if (vivo && !member.Saiu)
                        aguardando = true;
                    if (vivo && member.Saiu)
                        escaparam++;
                }
                if (aguardando || escaparam < 2)
                    continue;

                var contas = new List<CostaLedger.Account>(4);
                foreach (var member in golpe.Membros)
                    if (member.Saiu && member.Participou && member.Presente != null && CanCarryCargo(member.Presente, now))
                        contas.Add(member.Presente.Account);
                if (ledger == null || !ledger.RewardGroup(contas, RotasDeGolpe[golpe.Id].Premio))
                {
                    golpe.ProximoPagamento = now + 2f;
                    continue;
                }
                NotificarGolpe(golpe, GolpePago);
                golpesEncerrados.Add(entrada.Key);
            }
            foreach (int squad in golpesEncerrados)
                golpes.Remove(squad);
        }

        private static void NotificarGolpe(Golpe golpe, int notice)
        {
            foreach (var member in golpe.Membros)
            {
                if (member.Presente?.Wire == null)
                    continue;
                member.Presente.Wire.Send(JsonUtility.ToJson(new Frame
                {
                    type = "notice", protocol = Protocol, notice = notice,
                    index = golpe.Id, amount = golpe.Fase, evidence = golpe.Pontos
                }));
            }
        }

        private static string ResumoGolpe(Frame frame)
        {
            string nome = NomeGolpe(frame.index);
            if (frame.notice == GolpePago)
                return L($"{nome} · Escape confirmed. Reward paid.", $"{nome} · Fuga confirmada. Recompensa paga.");
            if (frame.notice == GolpeEmEspera)
                return L($"{nome} · Paused for 60s.", $"{nome} · Pausa de até 60s.");
            int fase = Mathf.Clamp(frame.amount, 0, 2);
            string ponto = fase == 0 ? L("recon", "reconhecimento") : fase == 1 ? L("execution", "execução") : L("escape", "fuga");
            return L($"{nome} · Ended during {ponto}. Regroup to retry.", $"{nome} · Encerrado durante {ponto}. Reúna o esquadrão.");
        }

        private GolpeVista VistaGolpe(Peer peer, float now)
        {
            if (!golpes.TryGetValue(peer.Pose.squad, out var golpe))
                return null;
            RotaGolpe rota = RotasDeGolpe[golpe.Id];
            int equipe = 0, feitos = 0, total = 0;
            foreach (var member in golpe.Membros)
            {
                if (member.Presente == null)
                    continue;
                equipe++;
                if (golpe.Fase == 2 && CanCarryCargo(member.Presente, now))
                {
                    total++;
                    if (member.Saiu) feitos++;
                }
            }
            if (golpe.Fase < 2)
            {
                feitos = ((golpe.Pontos & 1) != 0 ? 1 : 0) + ((golpe.Pontos & 2) != 0 ? 1 : 0);
                total = 2;
            }

            var participant = Participante(golpe, peer);
            int primeiro = (golpe.Pontos & 1) == 0 ? 0 : 1;
            bool pausa = golpe.PausaAte > 0f;
            return new GolpeVista
            {
                id = golpe.Id, fase = golpe.Fase, feitos = feitos, total = total, equipe = equipe,
                segundos = Mathf.Max(0, Mathf.CeilToInt((pausa ? golpe.PausaAte : golpe.Ate) - now)), pausa = pausa,
                ponto = rota.Ponto(golpe.Fase, primeiro), participante = participant != null,
                alternativa = rota.Ponto(golpe.Fase, 1), temAlternativa = golpe.Fase < 2 && golpe.Pontos == 0,
                concluido = participant?.Saiu == true
            };
        }

        private void AtualizarProjeto(float now)
        {
            if (CountPlayers() == 0)
            {
                projetoHost = null;
                proximoProjeto = 0f;
                return;
            }
            if (proximoProjeto == 0f)
                proximoProjeto = now + 35f;
            if (projetoHost == null)
            {
                if (now < proximoProjeto)
                    return;
                projetoHost = new ProjetoVista();
                projetoAte = now + 300f;
                caixasEntregues.Clear();
            }
            if (now >= projetoAte)
            {
                projetoHost = null;
                proximoProjeto = now + 95f;
                foreach (Peer peer in peers)
                    peer.CaixaFesta = false;
                return;
            }
            projetoHost.segundos = Mathf.Max(0, Mathf.CeilToInt(projetoAte - now));
            foreach (Peer peer in peers)
                if (peer.CaixaFesta && (!CanCarryCargo(peer, now) || now >= peer.PrazoCaixa))
                    peer.CaixaFesta = false;
        }

        private void InteragirProjeto(Peer peer, float now)
        {
            if (!peer.AtividadesDaSala || projetoHost == null || projetoHost.festa || now >= projetoAte || !AtividadeAPe(peer, now) ||
                string.IsNullOrEmpty(peer.ResumeKey))
                return;

            if (peer.CaixaFesta)
            {
                if (!NaMarca(peer.Pose.pos, PracaDaOrla, 4.2f))
                    return;
                peer.CaixaFesta = false;
                caixasEntregues[peer.ResumeKey] = now + 8f;
                projetoHost.entregas++;
                if (projetoHost.entregas < MetaDaFesta)
                    return;
                projetoHost.festa = true;
                projetoAte = now + 180f;
                foreach (Peer member in peers)
                {
                    member.CaixaFesta = false;
                    if (member.Ready) SetNotice(member, FestaConcluida);
                }
                return;
            }

            if (caixasEntregues.TryGetValue(peer.ResumeKey, out float allowed) && now < allowed)
                return;
            foreach (Vector3 caixa in CaixasDaFesta)
                if (NaMarca(peer.Pose.pos, caixa, 3.5f))
                {
                    peer.CaixaFesta = true;
                    peer.PrazoCaixa = now + 65f;
                    return;
                }
        }

        private void LimparAtividadesDaSala()
        {
            golpes.Clear();
            caixasEntregues.Clear();
            GolpeAtual = null;
            ProjetoAtual = projetoHost = null;
            LevandoCaixa = AtividadesDisponiveis = false;
            projetoAte = proximoProjeto = 0f;
        }
    }
}
