using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using E = CostaLivre.CostaCampaignExecution;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarRetratoDaHistoria(RedeKcp rede = null)
        {
            using var l = new Laboratorio(2, rede: rede);
            AbrirHistoria(l, "cl2_03");
            Verificar(CostaCampaign.TryPoint("galpao", out var local), "galpão no mapa");
            l.Posicionar(1, local);
            var cliente = l.salas[1];
            l.Esperar(() => cliente.CampaignAuthorityView?.guards.Length > 0, "guardas na visão do cliente");
            var antes = cliente.CampaignAuthorityView;
            string json = JsonUtility.ToJson(antes);
            var run = l.Host.GetCampaignAuthority(l.Par(1));
            Verificar(run.Execution.Data.runId == antes.runId && l.Host.CampaignAuthorityView.runId != antes.runId,
                "mesmo capítulo, execuções individuais");
            l.Cair(1);
            l.Voltar(1);
            l.Esperar(() => cliente.CampaignAuthorityView?.runId == antes.runId &&
                cliente.CampaignAuthorityView.guards.Length > 0, "retomada da mesma execução");
            Verificar(JsonUtility.ToJson(antes) == json && cliente.CampaignAuthorityView != antes,
                "o retrato anterior guardado pelo cliente não muda");
        }

        private static void TestarProjecaoDaHistoria(bool medir)
        {
            using var host = new CostaSession(Array.Empty<CostaVehicle>()) { Campaign = CostaCampaign.Load() };
            for (int i = 0; i < MaxPlayers; ++i)
            {
                var conta = new CostaLedger.Account { campaign = new CostaCampaign.Progress { node = "cl2_03" } };
                var par = new Peer { Ready = true, Wire = new CostaWire(), ResumeKey = "perfil" + i,
                    Pose = new Avatar { id = i + 1, playing = true }, Account = conta };
                var execucao = new E(host.Campaign.Current(conta.campaign));
                execucao.Data.runId = (i + 1).ToString("x32");
                host.campaignAuthorityRuns.Add(par.ResumeKey, new CampaignAuthorityRun { Execution = execucao });
                host.peers.Add(par);
            }
            var no = host.Campaign.Current(host.peers[0].Account.campaign);
            Verificar(CostaCampaign.StagePoint(no, no.stages[0], out var centro), "ponto de resgate");
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            void Preparar()
            {
                foreach (var par in host.peers)
                    par.Snapshot.campaignAuthority = host.CampaignAuthoritySnapshot(par);
            }
            void Conferir()
            {
                Preparar();
                foreach (var par in host.peers)
                {
                    var run = host.campaignAuthorityRuns[par.ResumeKey];
                    var origem = run.Execution.Data;
                    var destino = par.Snapshot.campaignAuthority;
                    var referencia = origem.Copy();
                    referencia.savePending = run.Execution.Dirty;
                    referencia.aliadoEmCena = run.MesmoContato ? run.Aliado : Vector3.zero;
                    string json = JsonUtility.ToJson(destino);
                    Verificar(E.Valid(destino, no) && json == JsonUtility.ToJson(referencia), "retrato da missão");
                    Verificar(origem != destino && (origem.guards.Length == 0 || origem.guards != destino.guards) &&
                        origem.guards.Zip(destino.guards).All(g => g.First != g.Second), "autoridade sem referências mutáveis da vista");
                    digest.AppendData(Encoding.UTF8.GetBytes(json));
                }
            }
            Conferir();
            if (medir) MedirCiclosDeVista("Retrato sem guardas", Preparar);
            foreach (var par in host.peers)
            {
                var run = host.campaignAuthorityRuns[par.ResumeKey];
                var d = run.Execution.Data;
                d.revision++;
                d.elapsed = par.Pose.id;
                d.deadlineUtc = 1900000000000L + par.Pose.id;
                d.guards = Enumerable.Range(0, 3).Select(i => new E.GuardState { id = i,
                    health = 62 + i, position = centro + E.Offsets[i], yaw = 15 * i }).ToArray();
                run.Aliado = centro;
                run.ExecucaoDoAliado = d.runId;
                run.EtapaDoAliado = d.stage;
                run.Execution.Saved();
            }
            Conferir();
            if (medir) MedirCiclosDeVista("Retrato com guardas", Preparar);
            foreach (var par in host.peers)
            {
                var run = host.campaignAuthorityRuns[par.ResumeKey];
                var d = run.Execution.Data;
                d.revision++;
                d.tempoLongeDoCombate = 1;
                d.guards[0].health = par.Pose.id;
                d.guards[1].yaw += 57;
                d.guards[2].position += Vector3.right;
                run.EtapaDoAliado = -1;
            }
            Conferir();
            foreach (var run in host.campaignAuthorityRuns.Values) run.Execution.Fail();
            Conferir();
            foreach (var par in host.peers)
            {
                var e = host.campaignAuthorityRuns[par.ResumeKey].Execution;
                Verificar(e.Retry(), "retentativa");
                e.Data.runId = (MaxPlayers + par.Pose.id).ToString("x32"); // hash reproduzível
            }
            Conferir();
            foreach (var run in host.campaignAuthorityRuns.Values) run.Execution.FinishStage();
            Conferir();
            foreach (var run in host.campaignAuthorityRuns.Values) run.Execution.Saved();
            Conferir();
            host.campaignAuthorityRuns.Clear();
            Preparar();
            Verificar(host.peers.All(p => p.Snapshot.campaignAuthority == null), "fim da autoridade limpa o retrato");
            Console.WriteLine($"  Retratos da campanha: {Convert.ToHexString(digest.GetHashAndReset())}");
        }
    }
}
