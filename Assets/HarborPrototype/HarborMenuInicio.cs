using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class HarborMenu
    {
        private static readonly Color[] TintasDaCosta =
        {
            new(.98f, .66f, .34f), new(.33f, .76f, .71f), new(.41f, .67f, .96f), new(.97f, .49f, .68f)
        };
        private readonly Texture2D[] previasDosSlots = new Texture2D[CostaSlots.Quantidade];
        private readonly string[] resumosDosSlots = new string[CostaSlots.Quantidade];
        private readonly bool[] slotsDisponiveis = new bool[CostaSlots.Quantidade];
        private Func<int, bool> trocarSlot;
        private Func<bool> podeTrocarSlot;
        private Action abrirCampanha, abrirLivre;
        private CostaCampaign campanhaDosSlots;
        private string avisoDosSlots = "";

        internal void ConfigurarInicio(Func<int, bool> selecionar, Action campanha, Action livre, Func<bool> disponivel)
        {
            trocarSlot = selecionar;
            abrirCampanha = campanha;
            abrirLivre = livre;
            podeTrocarSlot = disponivel;
            pageChanged = Time.unscaledTime;
        }

        private void DesenharInicio(MenuFrame frame, float x, float y, CostaJobs jobs, Action futebol)
        {
            float width = Mathf.Min(frame.Width - x - 24, 532);
            var conta = jobs.Account;
            var checkpoint = conta.retomadaLivre ?? conta.checkpoint;
            int regiao = checkpoint != null ? CostaCity.RegionAt(checkpoint.position) : -1;
            Color tinta = TintasDaCosta[regiao is >= 0 and <= 2 ? regiao + 1 : 0];
            float entrada = Mathf.SmoothStep(0, 1, (Time.unscaledTime - pageChanged) / .42f);
            float deslize = (1 - entrada) * 10;
            Fill(new Rect(x, y + 8, Mathf.Lerp(22, 86, entrada), 3), tinta);
            string cidade = checkpoint == null ? "Santa Luz" : CostaCity.RegionName(checkpoint.position);
            Text(new Rect(x, y + 17 + deslize, width, 22), cidade, label, tinta);
            DesenharLogotipo(x, y + 35 + deslize, width, tinta);

            string campanha = CostaSlots.TemCampanha(conta) || conta.ultimoFrete != 0
                ? L("Continue campaign", "Continuar campanha") : L("Start campaign", "Iniciar campanha");
            bool podeJogar = podeTrocarSlot?.Invoke() == true;
            bool habilitado = GUI.enabled;
            GUI.enabled &= podeJogar;
            if (MenuButton(new Rect(x, y + 125, width, 52), campanha, true))
                abrirCampanha();
            float metade = (width - 8) * .5f;
            if (MenuButton(new Rect(x, y + 188, metade, 43), L("Free roam", "Modo livre"), false))
                abrirLivre();
            if (futebol != null && MenuButton(new Rect(x, y + 239, metade, 42), L("Beach football", "Futebol de areia"), false))
                futebol();
            int slot = CostaSlots.Atual + 1;
            if (MenuButton(new Rect(x + metade + 8, y + 239, metade, 42),
                    L($"Saves · Slot {slot}", $"Saves · Slot {slot}"), false))
                AbrirSlots(jobs);
            GUI.enabled = habilitado;
            if (MenuButton(new Rect(x + metade + 8, y + 188, metade, 43), "Multiplayer", false))
                ShowOnline();
        }

        private void DesenharLogotipo(float x, float y, float width, Color tinta)
        {
            const string nome = "COSTA LIVRE";
            float posicao = width * .78f;
            int tamanho = hero.fontSize;
            hero.fontSize = Mathf.Min(tamanho, 64);
            MeasureContent.text = nome;
            float natural = hero.CalcSize(MeasureContent).x;
            if (natural > posicao)
                hero.fontSize = Mathf.FloorToInt(hero.fontSize * posicao / natural);
            float fim = hero.CalcSize(MeasureContent).x;
            Text(new Rect(x + 2, y + 2, width, 76), nome, hero, new Color(0, 0, 0, .64f));
            Text(new Rect(x, y, width, 76), nome, hero, Paper);
            Text(new Rect(x + fim + 12, y, width - fim - 12, 76), "2", hero, tinta);
            hero.fontSize = tamanho;
        }

        private void AbrirSlots(CostaJobs jobs)
        {
            if (podeTrocarSlot?.Invoke() != true)
                return;
            campanhaDosSlots ??= CostaCampaign.Load();
            for (int i = 0; i < CostaSlots.Quantidade; i++)
            {
                var banco = i == CostaSlots.Atual ? jobs.Ledger : new CostaLedger(CostaSlots.ArquivoDoSaldo(i));
                var conta = banco.ContaSoloExistente;
                slotsDisponiveis[i] = banco.Disponivel;
                resumosDosSlots[i] = banco.Disponivel ? CostaSlots.Resumir(conta, campanhaDosSlots)
                    : L("Save could not be read", "Não foi possível ler o save");
                if (previasDosSlots[i] != null)
                    UnityEngine.Object.Destroy(previasDosSlots[i]);
                previasDosSlots[i] = conta != null && banco.Disponivel ? CostaSlots.LerPrevia(i) : null;
            }
            avisoDosSlots = "";
            OpenPage(ScreenPage.Saves);
        }

        private void DesenharSlots(float x, float top, float altura)
        {
            float width = Mathf.Min(MenuFrame.Current.Width - x - 24, 650);
            top = Mathf.Min(top, altura - 360);
            Text(new Rect(x, top, width, 62), L("Saves", "Saves"), headline, Paper);
            for (int i = 0; i < CostaSlots.Quantidade; i++)
            {
                float y = top + 69 + i * 76;
                bool atual = CostaSlots.Atual == i;
                Rect cartao = new(x, y, width, 67);
                Fill(cartao, Carbon);
                Fill(new Rect(x, y, 3, 67), atual ? Copper : Line);
                float textoX = x + 16;
                if (previasDosSlots[i] != null)
                {
                    GUI.DrawTexture(new Rect(x + 8, y + 5, 103, 57), previasDosSlots[i], ScaleMode.ScaleToFit);
                    textoX = x + 122;
                }
                string titulo = atual ? L($"Slot {i + 1} · Active", $"Slot {i + 1} · Ativo") : $"Slot {i + 1}";
                Text(new Rect(textoX, y + 6, width - (textoX - x) - 154, 28), titulo, subhead, Paper);
                Text(new Rect(textoX, y + 33, width - (textoX - x) - 154, 27), resumosDosSlots[i], label, Grey);
                if (!slotsDisponiveis[i])
                    continue;
                bool habilitado = GUI.enabled;
                GUI.enabled &= podeTrocarSlot?.Invoke() == true;
                bool escolhido = MenuButton(new Rect(x + width - 143, y + 12, 132, 43),
                    atual ? L("Return", "Voltar") : L("Select", "Selecionar"), atual, true);
                if (!escolhido && MenuAndroid && CostaUi.TouchPointer)
                    escolhido = CostaUi.Pick(cartao);
                GUI.enabled = habilitado;
                if (escolhido)
                {
                    if (trocarSlot(i))
                        ShowDeploy();
                    else
                        avisoDosSlots = L("Could not switch saves. Try again.", "Não foi possível trocar de save. Tente de novo.");
                }
            }
            if (MenuButton(new Rect(x, top + 303, 126, 40), L("Back", "Voltar"), false))
                ShowDeploy();
            Text(new Rect(x + 140, top + 303, width - 140, 40), avisoDosSlots, label, Coral);
        }

        private void LiberarPrevias()
        {
            foreach (Texture2D previa in previasDosSlots)
                if (previa != null)
                    UnityEngine.Object.Destroy(previa);
        }
    }
}
