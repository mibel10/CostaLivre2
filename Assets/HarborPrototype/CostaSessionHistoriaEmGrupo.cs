using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // A equipe não é gravada no perfil. Só a etapa concluída pertence ao livro do
        // anfitrião. Sala nova não herda convites, votos, pausas nem posição de câmera.
        private sealed class GrupoDaHistoria
        {
            internal int Esquadrao, Votos, Eleitores;
            internal bool Encerrando;
            internal CostaLedger.Account[] Contas;
            internal Peer[] Presentes;
            internal float PausaAte, InicioCena, FimCena;
        }

        private readonly List<CampaignAuthorityRun> gruposDaHistoria = new();
        private const float EsperaDaHistoria = 45f;
        private const int EtapaHistoriaSalva = 202, PedidoHistoriaRecusado = 203, ConviteDaHistoria = 204, AcaoDeOutro = 205;
        internal Func<string, float> DuracaoDaAbertura;
        // 0: pessoal, 1: aguardando adesão, 2..4: grupo; negativo: falta um membro.
        internal int GrupoHistoria { get; private set; }
        internal int ResponsavelHistoria { get; private set; }
        internal int CenaHistoria { get; private set; } // milissegundos + 1; zero fora da cena
        internal bool VotouHistoria { get; private set; }
        internal void JogarHistoriaEmEquipe() => SendCampaignIntent(CampaignIntent.Reunir, CampaignAuthorityView);
        internal void SairDaHistoriaEmEquipe() => SendCampaignIntent(CampaignIntent.Separar, CampaignAuthorityView);
        internal void VotarNaHistoria() => SendCampaignIntent(CampaignIntent.PularCena, CampaignAuthorityView);

        private void LerHistoriaEmGrupo(Frame frame)
        {
            GrupoHistoria = CampaignAuthorityView != null && frame.grupoHistoria is >= -4 and <= 4 ? frame.grupoHistoria : 0;
            ResponsavelHistoria = GrupoHistoria >= 2 ? frame.atorHistoria : 0;
            CenaHistoria = Math.Abs(GrupoHistoria) >= 2 && frame.cenaHistoria is > 0 and <= 45001 ? frame.cenaHistoria : 0;
            VotouHistoria = CenaHistoria > 0 && frame.votoHistoria == 1;
        }

        private bool VinculoDaCampanha(Peer peer, int equipe) =>
            peer.ResumeKey != null && campaignAuthorityRuns.TryGetValue(peer.ResumeKey, out var run) &&
            run.Grupo is { } g && g.Esquadrao == equipe && (g.PausaAte == 0 || Time.realtimeSinceStartup < g.PausaAte) &&
            Array.IndexOf(g.Contas, peer.Account) >= 0;

        private static bool PedidoVigente(Peer peer, CampaignAuthorityRun run, float agora) =>
            run.PedidoGrupo > 0 && peer.Pose.squad == run.PedidoGrupo && agora < run.PedidoAte &&
            run.RevisaoPedido == run.Execution.Data.revision;

        private void EnviarHistoriaEmGrupo(Peer peer, PlayerSnapshot destino, float agora)
        {
            destino.grupoHistoria = destino.cenaHistoria = destino.votoHistoria = destino.atorHistoria = 0;
            if (destino.campaignAuthority == null || !campaignAuthorityRuns.TryGetValue(peer.ResumeKey, out var run)) return;
            var g = run.Grupo;
            if (g == null)
            {
                if (PedidoVigente(peer, run, agora)) destino.grupoHistoria = 1;
                return;
            }
            int i = Array.IndexOf(g.Contas, peer.Account);
            if (i < 0 || peer.Pose.squad != g.Esquadrao) return;
            destino.grupoHistoria = g.PausaAte > 0 ? -g.Contas.Length : g.Contas.Length;
            int papel = PapelDaEtapa(run);
            if (papel >= 0 && g.PausaAte == 0) destino.atorHistoria = g.Presentes[papel]?.Pose.id ?? 0;
            if (g.FimCena <= agora) return;
            destino.cenaHistoria = 1 + (int)(1000f * (agora - g.InicioCena));
            destino.votoHistoria = (g.Votos >> i) & 1;
        }

        // No Grande Golpe: chaves, rádio e livro-caixa. O motorista efetivo do
        // veículo marcado continua sendo validado pelo host, assim como o combate
        // de toda a equipe. A ordem permanece estável se uma conexão for refeita.
        private static int PapelDaEtapa(CampaignAuthorityRun run)
        {
            var dados = run.Execution.Data;
            if (run.Grupo == null || dados.node != "cl2_15" || dados.outcome != CostaCampaignExecution.Outcome.Active)
                return -1;
            return dados.stage switch
            {
                0 => 0,
                1 => 1,
                3 => Math.Min(run.Grupo.Contas.Length - 1, 2),
                _ => -1
            };
        }

        private bool PodeReunir(Peer peer, CampaignAuthorityRun run)
        {
            if (!CampaignActor(peer) || peer.Wire.Closed || peer.Pose.squad <= 0 || run == null ||
                run.Grupo != null || run.Execution.Dirty || run.Escolta.Active || peer.SideJob?.Active == true) return false;
            var d = run.Execution.Data;
            return d.node == peer.Account.campaign?.node && d.node.StartsWith("cl2_", StringComparison.Ordinal) &&
                PodeUnirEtapa(d);
        }

        internal static bool PodeUnirEtapa(CostaCampaignExecution.State d)
        {
            if (d == null || d.savePending || d.outcome != CostaCampaignExecution.Outcome.Active ||
                d.escapeStarted || d.deadlineUtc != 0 || d.resgatado != 0) return false;
            // O fim do capítulo 11 já fica dentro da área de ativação do 12. Não
            // descartar guardas feridos nem obrigar a vencer a primeira etapa separado.
            if (d.guards.Length > 0 && d.stage != 0) return false;
            foreach (var guarda in d.guards)
                if (guarda.health != (guarda.boss ? 245 : 70)) return false;
            return true;
        }

        private bool ComandoHistoriaEmGrupo(Peer peer, CampaignAuthorityRun run, CampaignIntent intent)
        {
            float agora = Time.realtimeSinceStartup;
            var g = run.Grupo;
            if (intent == CampaignIntent.Separar)
            {
                if (g != null) SepararHistoria(run, agora);
                else run.PedidoGrupo = 0;
                return true;
            }
            if (intent == CampaignIntent.PularCena)
            {
                if (g == null || g.Encerrando || g.FimCena <= agora || peer.Pose.squad != g.Esquadrao) return false;
                int i = Array.IndexOf(g.Presentes, peer);
                AtualizarEleitoresDaCena(g);
                if (i < 0 || (g.Eleitores & (1 << i)) == 0) return false;
                g.Votos |= 1 << i;
                if (g.Votos == g.Eleitores) g.FimCena = 0;
                return true;
            }
            if (!PodeReunir(peer, run)) return false;
            int equipe = peer.Pose.squad;
            int total = 0;
            var origem = run;
            bool confirmado = true;
            float maiorTempo = 0;
            var no = Campaign.Current(peer.Account.campaign);
            int etapa = run.Execution.Data.stage;
            foreach (var outro in peers)
            {
                if (!outro.Ready || outro.Wire.Closed || outro.Pose.squad != equipe || outro.Pose.police) continue;
                if (++total > 4 || !campaignAuthorityRuns.TryGetValue(outro.ResumeKey, out var r) ||
                    !PodeReunir(outro, r) || r.Execution.Data.stage != etapa || r.Execution.Data.node != no.id) return false;
                // Os contatos disponíveis dependem da história de cada um. Não sobrescrever
                // um caminho com o de outro jogador, nem pular uma conversa devida.
                for (int i = etapa; i < no.stages.Length; i++)
                    if (CostaCampaignExecution.Habilitada(no, no.stages[i], peer.Account.campaign) !=
                        CostaCampaignExecution.Habilitada(no, no.stages[i], outro.Account.campaign)) return false;
                if (r.Execution.Data.guards.Length > origem.Execution.Data.guards.Length) origem = r;
                maiorTempo = Math.Max(maiorTempo, r.Execution.Data.elapsed);
                if (peer != outro && !PedidoVigente(outro, r, agora)) confirmado = false;
            }
            if (total < 2) return false;
            if (!confirmado)
            {
                if (PedidoVigente(peer, run, agora)) return true;
                if (agora >= peer.ProximoAvisoHistoria)
                {
                    peer.ProximoAvisoHistoria = agora + EsperaDaHistoria;
                    foreach (var outro in peers)
                        if (outro.Ready && SquadMates(peer, outro) && !outro.Wire.Closed &&
                            !PedidoVigente(outro, campaignAuthorityRuns[outro.ResumeKey], agora))
                            SetNotice(outro, ConviteDaHistoria);
                }
                run.PedidoGrupo = equipe;
                run.RevisaoPedido = run.Execution.Data.revision;
                run.PedidoAte = agora + EsperaDaHistoria;
                return true;
            }
            g = new GrupoDaHistoria { Esquadrao = equipe, Presentes = new Peer[total], Contas = new CostaLedger.Account[total] };
            int n = 0;
            foreach (var outro in peers)
            {
                if (!outro.Ready || outro.Wire.Closed || outro.Pose.squad != equipe || outro.Pose.police) continue;
                g.Presentes[n] = outro;
                g.Contas[n++] = outro.Account;
            }
            if (n != total) return false; // conexão pode fechar entre os dois percursos
            var unido = new CampaignAuthorityRun { Grupo = g, LastSeen = agora, Execution = origem.Execution.CopyForIntent() };
            unido.Execution.Data.elapsed = maiorTempo;
            unido.Execution.MudarEscopo();
            if (!SaveCampaignAuthority(peer, unido, agora, true)) return false;
            foreach (var membro in g.Contas) campaignAuthorityRuns[membro.key] = unido;
            gruposDaHistoria.Add(unido);
            if (etapa == (no.id == "cl2_05" ? 1 : 0)) AbrirCenaDaEquipe(unido);
            return true;
        }

        private void AbrirCenaDaEquipe(CampaignAuthorityRun run)
        {
            var g = run.Grupo;
            if (DuracaoDaAbertura == null || run.Execution.Data.guards.Length > 0) return;
            foreach (var membro in g.Presentes)
                if (membro.Pose.vehicle >= 0 || membro.Pose.wantedLevel > 0) return;
            float duracao = DuracaoDaAbertura(run.Execution.Data.node);
            if (duracao is > 0f and <= 45f)
            {
                g.InicioCena = Time.realtimeSinceStartup;
                g.FimCena = g.InicioCena + duracao;
            }
        }

        private static void AtualizarEleitoresDaCena(GrupoDaHistoria g)
        {
            int presentes = 0;
            for (int i = 0; i < g.Presentes.Length; i++)
            {
                var p = g.Presentes[i];
                if (p?.Ready == true && p.Wire?.Closed == false && p.Pose.playing && p.Pose.squad == g.Esquadrao)
                    presentes |= 1 << i;
            }
            // A queda do último não votante não é consentimento. Também não manter
            // um voto anterior à volta de um colega. A UI volta a habilitar o botão.
            if (presentes == g.Eleitores) return;
            g.Eleitores = presentes;
            g.Votos = 0;
        }

        private bool EstaoPresentes(GrupoDaHistoria g)
        {
            foreach (var membro in g.Presentes)
                if (!CampaignActor(membro) || membro.Wire.Closed || membro.Pose.squad != g.Esquadrao) return false;
            return true;
        }

        private bool GrupoJogavel(CampaignAuthorityRun run) => !run.Grupo.Encerrando && run.Grupo.PausaAte == 0 &&
            run.Grupo.FimCena <= Time.realtimeSinceStartup && EstaoPresentes(run.Grupo);

        private void SepararHistoria(CampaignAuthorityRun run, float agora)
        {
            var g = run.Grupo;
            if (!g.Encerrando)
            {
                g.Encerrando = true;
                g.FimCena = 0;
                run.Execution.MudarEscopo();
                run.NextSave = 0;
            }
            if (!SaveCampaignAuthority(null, run, agora)) return;
            gruposDaHistoria.Remove(run);
            foreach (var conta in g.Contas)
            {
                if (!campaignAuthorityRuns.TryGetValue(conta.key, out var atual) || atual != run) continue;
                // A mesma gravação atômica já fechou o grupo. Cada titular passa a
                // operar sua cópia; o UUID do escopo coletivo foi invalidado acima.
                campaignAuthorityRuns[conta.key] = new CampaignAuthorityRun
                    { Execution = run.Execution.CopyForIntent(), LastSeen = agora, ConcluirPeloDiario = run.Execution.Ready };
            }
            run.Escolta.Cancel();
        }

        private void IniciarPerseguicaoDaHistoria(CampaignAuthorityRun run, Peer ator, int estrelas)
        {
            if (run.Grupo == null) { EscalateCampaignAuthority(ator, estrelas); return; }
            var no = Campaign.Current(ator.Account.campaign);
            var etapa = no.stages[run.Execution.Data.stage];
            foreach (var membro in run.Grupo.Presentes)
            {
                int pessoal = CostaCampaignConsequences.Wanted(no, etapa, membro.Account.campaign);
                // Só o host sabe por qual saída o carro da equipe passou. O
                // alerta alcança também quem não dirigia, sem apagar agravantes.
                EscalateCampaignAuthority(membro, (etapa.alertaPortaoPrincipal > 0 || etapa.alertaPortaoAlternativo > 0) ? Math.Max(pessoal, estrelas) : pessoal);
            }
        }

        private void AtualizarGruposDaHistoria(float dt, float agora)
        {
            for (int indice = gruposDaHistoria.Count - 1; indice >= 0; indice--)
            {
                var run = gruposDaHistoria[indice];
                var g = run.Grupo;
                run.LastSeen = agora;
                if (g.Encerrando) { SepararHistoria(run, agora); continue; }
                bool separar = false, aguardar = false;
                for (int i = 0; i < g.Contas.Length; i++)
                {
                    var conta = g.Contas[i];
                    Peer membro = null;
                    foreach (var outro in peers)
                        if (outro.Ready && outro.Account == conta && !outro.Wire.Closed) { membro = outro; break; }
                    g.Presentes[i] = membro;
                    if (membro == null) { aguardar = true; continue; }
                    if (membro.Pose.squad != g.Esquadrao || membro.Pose.police ||
                        membro.Account.campaign?.node != run.Execution.Data.node || TemGolpeAtivo(conta.key, emCampo: true))
                    { separar = true; break; }
                    if (membro.Pose.health <= 0 || agora < membro.HeldUntil)
                        run.Execution.Fail();
                    if (!CampaignActor(membro)) aguardar = true;
                    if (run.Execution.Data.outcome != CostaCampaignExecution.Outcome.Active) g.FimCena = 0;
                }
                if (separar || g.PausaAte > 0 && agora >= g.PausaAte)
                {
                    SepararHistoria(run, agora);
                    continue;
                }
                if (agora < g.FimCena) AtualizarEleitoresDaCena(g);
                if (aguardar)
                {
                    if (g.PausaAte == 0) g.PausaAte = agora + EsperaDaHistoria;
                    SaveCampaignAuthority(null, run, agora);
                    continue;
                }
                g.PausaAte = 0;
                if (agora < g.FimCena) continue;
                if (run.Execution.Dirty && g.Contas[0].campaign.stage != run.Execution.Data.stage &&
                    !SaveCampaignAuthority(null, run, agora)) continue;
                var ator = AtorDaEtapa(run);
                int etapaAnterior = run.Execution.Data.stage;
                if (ator != null) AvancarExecucao(ator, run, dt, agora);
                else SaveCampaignAuthority(null, run, agora);
                // Calado só se apresenta quando a equipe chega à cidade, nunca no mirante anterior.
                if (run.Execution.Data.node == "cl2_05" && etapaAnterior == 0 && run.Execution.Data.stage == 1)
                    AbrirCenaDaEquipe(run);
                // A última reunião exige todos no ponto. A resposta, confiança, dinheiro
                // e próximo capítulo só são confirmados pelo titular, em seu próprio diário.
                if (run.Execution.Ready && !run.Execution.Dirty) SepararHistoria(run, agora);
            }
        }

        private Peer AtorDaEtapa(CampaignAuthorityRun run)
        {
            var dados = run.Execution.Data;
            var membros = run.Grupo.Presentes;
            if (dados.outcome != CostaCampaignExecution.Outcome.Active) return null;
            var no = Campaign.Current(membros[0].Account.campaign);
            if (no?.stages == null || no.id != dados.node || dados.stage < 0 || dados.stage >= no.stages.Length) return null;
            var etapa = no.stages[dados.stage];
            if (!CostaCampaign.StagePoint(no, etapa, out var alvo)) return null;
            if (etapa.type == CostaCampaign.StageType.KeyChoice)
            {
                foreach (var membro in membros)
                    if (!Campaign.Checkpoint(membro.Account.campaign, membro.Pose.pos, membro.Pose.vehicle >= 0, membro.Bag)) return null;
                return membros[0];
            }
            if (CostaCampaignExecution.ConclusaoLimpaDaFuga(no, etapa))
            {
                Peer naRedacao = null;
                foreach (var membro in membros)
                {
                    var observacao = CampaignObservation(membro);
                    if (observacao.Wanted != 0) return null;
                    if (naRedacao == null && observacao.CanAct &&
                        CostaCampaignExecution.ChegouLimpoAoFechamento(no, etapa, observacao.Position, observacao.Vehicle < 0, observacao.Wanted))
                        naRedacao = membro;
                }
                return naRedacao;
            }
            Peer melhor = null;
            float menor = float.PositiveInfinity;
            int carro = CostaCampaignExecution.VeiculoDaEtapa(no, dados.stage);
            foreach (var membro in membros)
            {
                var a = CampaignObservation(membro);
                if (etapa.type == CostaCampaign.StageType.EscapePolice)
                {
                    // Um passageiro procurado não pode completar a fuga porque o motorista já fugiu.
                    if (melhor == null || a.Wanted > melhor.Pose.wantedLevel ||
                        a.Wanted == melhor.Pose.wantedLevel && a.CanAct) melhor = membro;
                    continue;
                }
                if (!a.CanAct) continue;
                if (carro >= 0 && a.Vehicle == carro) return membro;
                float distancia = (a.Position - alvo).sqrMagnitude;
                if (no.id == "cl2_07" && CostaCampaign.TryPoint(etapa.transfer, out var alternativa))
                    distancia = Math.Min(distancia, (a.Position - alternativa).sqrMagnitude);
                if (etapa.type == CostaCampaign.StageType.ReachLocation && a.Vehicle >= 0) continue;
                if (distancia >= menor) continue;
                menor = distancia;
                melhor = membro;
            }
            return melhor;
        }
    }
}
