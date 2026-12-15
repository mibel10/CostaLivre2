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
            public CostaHeistRun plano;
            public int membro, recebivel;
            public int tempoCena, votosCena;
            public CostaHeistConsequences.Estado consequencias;
        }

        [Serializable]
        internal sealed class ProjetoVista
        {
            public int entregas, segundos;
            public bool festa;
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
                new Vector3(-31f, 0f, 165f), new Vector3(-40f, 0f, 144f), new Vector3(-30f, 0f, 105f), 4600),
            new(new(-72, 0, 726), new(-61, 0, 721), new(-78, 0, 734), new(-66, 0, 738), new(-30, 0, 653), 8200),
            new(new(45, 0, 273), new(18, 0, 265), new(58, .3f, 289), new(46, 0, 295), new(-30, 0, 203), 6800)
        };
        internal static readonly Vector3 PracaDaOrla = new(18f, 0f, 34f);
        internal static readonly Vector3[] CaixasDaFesta = { new(16f, 0f, 52f), new(11f, 0f, 29f) };
        internal const int MetaDaFesta = 6;
        private const int GolpePago = 49, GolpeEncerrado = 50, GolpeEmEspera = 51, FestaConcluida = 52, GolpeEquipeInsuficiente = 53;

        private readonly Dictionary<int, CostaHeistRun> golpes = new();
        private readonly List<int> golpesEncerrados = new();
        private readonly Dictionary<string, float> caixasEntregues = new();
        private ProjetoVista projetoHost;
        private float projetoAte, proximoProjeto;
        internal GolpeVista GolpeAtual { get; private set; }
        internal ProjetoVista ProjetoAtual { get; private set; }
        internal bool LevandoCaixa { get; private set; }
        internal bool AtividadesDisponiveis { get; private set; }

        internal static string NomeGolpe(int id) => id switch
        {
            0 => L("Quay transfer", "Transferência no cais"),
            1 => L("Warehouse diversion", "Desvio no galpão"),
            2 => L("Lookout Casino", "Cassino do Mirante"),
            3 => L("Operation Black Sea", "Operação Mar Negro"),
            _ => ""
        };

        internal static Vector3 Contratante(int id) => RotasDeGolpe[id].Ponto(0, 0);

        internal void PedirGolpe(int id) => Request("golpe_iniciar", id);
        internal void UsarGolpe() => ComandarGolpe(CostaHeistPlan.Acao.Objetivo);
        internal void UsarProjeto() => Request("projeto_usar");

        private void IniciarGolpe(Peer lider, int id, float now)
        {
            CriarPlanoDeGolpe(lider, id, now);
        }

        private static bool AtividadeAPe(Peer peer, float now) => CanCarryCargo(peer, now) &&
            peer.Football == null && peer.Pose.vehicle < 0 && peer.Pose.seat < 0 && peer.Pose.lift < 0 &&
            now >= peer.DoorUntil && !peer.Pose.sliding;

        private static bool NaMarca(Vector3 pos, Vector3 target, float radius) =>
            Mathf.Abs(pos.y - target.y) <= 1.25f && CostaJobs.Near(pos, target, radius);

        private void InteragirGolpe(Peer peer, float now)
        {
            // O comando legado sem run/revisão não constitui prova de uma ação.
            SetNotice(peer, 37);
        }

        private void AtualizarGolpes(float now)
        {
            AtualizarPlanosDeGolpe(now);
        }

        private void NotificarGolpe(CostaHeistRun golpe, int notice)
        {
            foreach (var member in golpe.membros)
            {
                var peer = EncontrarMembroDoGolpe(member.chave);
                if (peer?.Wire == null)
                    continue;
                peer.Wire.Send(JsonUtility.ToJson(new Frame
                {
                    type = "notice", protocol = Protocol, notice = notice,
                    index = golpe.alvo, amount = (int)golpe.fase, evidence = golpe.objetivos
                }));
            }
        }

        private static string ResumoGolpe(Frame frame)
        {
            string nome = NomeGolpe(frame.index);
            if (frame.notice == GolpePago)
                return L($"{nome} · Result saved. Credits queued safely.", $"{nome} · Resultado salvo. Créditos registrados com segurança.");
            if (frame.notice == GolpeEmEspera)
                return L($"{nome} · Paused for 60s.", $"{nome} · Pausa de até 60s.");
            int fase = Mathf.Clamp(frame.amount, 0, 2);
            string ponto = fase == 0 ? L("recon", "reconhecimento") : fase == 1 ? L("execution", "execução") : L("escape", "fuga");
            return L($"{nome} · Ended during {ponto}. Regroup to retry.", $"{nome} · Encerrado durante {ponto}. Reúna o esquadrão.");
        }

        private GolpeVista VistaGolpe(Peer peer, float now)
        {
            return CriarVistaDoPlano(peer, now);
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
