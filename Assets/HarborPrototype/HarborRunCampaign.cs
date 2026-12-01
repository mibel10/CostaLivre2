using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private GUIStyle campaignProse;
        private CostaCampaign.Progress CampaignProgress => session.Online ? session.Narrative : jobs.Account.campaign;

        private bool CanOpenCampaign() => session.Campaign != null
            && (campaignRunner == null || campaignRunner.ReadyForChoice)
            && session.Campaign.Checkpoint(CampaignProgress, player.transform.position, car != null, CurrentBag,
                car?.Speed ?? 0);

        private void DrawCampaign()
        {
            var campaign = session.Campaign;
            if (campaign == null) return;
            var progress = CampaignProgress;
            var node = campaign.Current(progress);
            DrawServiceFrame(L("ACTION CAMPAIGN · SANTA LUZ", "CAMPANHA DE AÇÃO · SANTA LUZ"), 360);
            GUI.Label(new Rect(18, 51, 570, 25), $"{L("Mission", "Missão")} · {node.Title}   ·   {node.speaker}");
            campaignProse ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
            GUI.Label(new Rect(18, 89, 555, 75), CostaCampaign.Dialogue(node, progress), campaignProse);
            if (campaignRunner != null && node.ending == 0)
                GUI.Label(new Rect(18, 148, 570, 21), campaignRunner.Status);
            if (node.ending == 0)
            {
                bool atCheckpoint = CanOpenCampaign();
                var options = node.choices;
                if (options == null) return;
                for (int i = 0; i < options.Length; i++)
                {
                    GUI.enabled = atCheckpoint && CostaCampaign.Available(options[i], progress);
                    string title = options[i].Caption;
                    if (CostaUi.Button(new Rect(18, 172 + i * 44, 577, 38), title, serviceButton))
                    {
                        if (session.Online)
                            session.CampaignRequest(node.id, i);
                        else
                        {
                            CostaCheckpoint checkpoint = CaptureCheckpoint(node.id);
                            if (checkpoint == null)
                                ShowWorldNotice(L("Stop in a safe place to save the campaign.", "Pare em um lugar seguro para salvar a campanha."));
                            else if (campaign.TryAdvance(jobs.Ledger, jobs.Account, i, node.id, 0, player.transform.position,
                                car != null, CurrentBag, car?.Speed ?? 0, checkpoint))
                            {
                                CloseOverlay();
                            }
                            else
                                ShowWorldNotice(L("Campaign could not be saved.", "Não foi possível salvar a campanha."));
                        }
                    }
                    GUI.enabled = true;
                }
            }
            if (!session.Online && !jobs.InProgress && jobs.Account.checkpoint?.node == node.id &&
                CostaUi.Button(new Rect(400, 293, 195, 28), L("Restart stage", "Reiniciar etapa"), serviceButton))
            {
                campaignRunner?.Retry();
                CloseOverlay();
                RestoreCheckpoint();
            }
            EndServiceFrame();
        }
    }
}
