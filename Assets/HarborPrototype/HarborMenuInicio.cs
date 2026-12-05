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
        private Action abrirCampanha, abrirLivre, continuarSlot;
        private CostaCampaign campanhaDosSlots;
        private string avisoDosSlots = "";
        private int slotNaCapa = -1;

        internal void ConfigurarInicio(Func<int, bool> selecionar, Action campanha, Action livre, Action continuar, Func<bool> disponivel)
        {
            trocarSlot = selecionar;
            abrirCampanha = campanha;
            abrirLivre = livre;
            continuarSlot = continuar;
            podeTrocarSlot = disponivel;
            pageChanged = Time.unscaledTime;
        }

        internal void AvisarNoInicio(string mensagem) => avisoDosSlots = mensagem ?? "";

        private void RetomarSlotExibido(CostaJobs jobs, int slot, CostaSlots.Retomada modo)
        {
            // O clique retoma o mesmo slot anunciado na interface, nunca outro save.
            if (CostaSlots.Atual != slot || !jobs.Ledger.Disponivel || podeTrocarSlot?.Invoke() != true ||
                CostaSlots.Continuacao(jobs.Account).Modo != modo)
            {
                AvisarNoInicio(L("The active save changed. Review the slot and try again.",
                    "A partida ativa mudou. Confira o espaço e tente novamente."));
                return;
            }

            if (modo == CostaSlots.Retomada.Nenhuma)
                abrirCampanha?.Invoke();
            else
                continuarSlot?.Invoke();
        }

        private void DesenharInicio(MenuFrame frame, float x, float y, CostaJobs jobs, Action futebol)
        {
            float width = Mathf.Min(frame.Width - x - 24, 532);
            int slotAtivo = CostaSlots.Atual;
            if (slotAtivo != slotNaCapa)
            {
                if (slotNaCapa >= 0)
                    avisoDosSlots = "";
                slotNaCapa = slotAtivo;
            }
            var conta = jobs.Account;
            var retomada = CostaSlots.Continuacao(conta);
            var checkpoint = retomada.Ponto;
            int regiao = checkpoint != null ? CostaCity.RegionAt(checkpoint.position) : -1;
            Color tinta = TintasDaCosta[regiao is >= 0 and <= 2 ? regiao + 1 : 0];
            float entrada = Mathf.SmoothStep(0, 1, (Time.unscaledTime - pageChanged) / .42f);
            float deslize = (1 - entrada) * 10;
            Fill(new Rect(x, y + 8, Mathf.Lerp(22, 86, entrada), 3), tinta);
            string cidade = checkpoint == null ? "Santa Luz" : CostaCity.RegionName(checkpoint.position);
            Text(new Rect(x, y + 17 + deslize, width, 22), cidade, label, tinta);
            DesenharLogotipo(x, y + 35 + deslize, width, tinta);

            bool temRetomada = retomada.Modo != CostaSlots.Retomada.Nenhuma;
            string modo = retomada.Modo switch
            {
                CostaSlots.Retomada.Livre => L("Free roam", "Modo livre"),
                CostaSlots.Retomada.Frete => L("Last Delivery", "Último Frete"),
                _ => L("Campaign", "Campanha")
            };
            if (temRetomada)
            {
                string local = checkpoint != null ? cidade : retomada.Modo == CostaSlots.Retomada.Frete
                    ? "Santa Luz" : L("Location unavailable", "Local indisponível");
                string missao = "";
                if (retomada.Modo == CostaSlots.Retomada.Campanha)
                {
                    campanhaDosSlots ??= CostaCampaign.Load();
                    var atual = campanhaDosSlots.Current(conta.campaign);
                    // Uma campanha antiga com nó desconhecido não deve exibir a primeira missão como se fosse o save.
                    if (atual != null && atual.id == (conta.campaign?.node ?? checkpoint?.node))
                        missao = atual.Title;
                }
                else if (retomada.Modo == CostaSlots.Retomada.Frete)
                    missao = L("Last Delivery", "Último Frete");

                Fill(new Rect(x, y + 102, width, 49), Carbon);
                Text(new Rect(x + 9, y + 101, width - 18, 18), L($"Slot {slotAtivo + 1:00}  ·  {local}  ·  {modo}", $"Espaço {slotAtivo + 1:00}  ·  {local}  ·  {modo}"), label, Paper);
                if (missao.Length > 0 && missao != modo)
                    Text(new Rect(x + 9, y + 117, width - 18, 18), missao, label, Paper);
                Text(new Rect(x + 9, missao.Length > 0 && missao != modo ? y + 133 : y + 124, width - 18, 18),
                    CostaSlots.TempoDesdeGravacao(retomada.Utc, DateTimeOffset.UtcNow.ToUnixTimeSeconds()), label, Grey);
            }
            else if (!jobs.Ledger.Disponivel)
                Text(new Rect(x, y + 118, width, 26), L("Could not read this save", "Não foi possível ler esta partida"), label, Coral);
            bool podeJogar = podeTrocarSlot?.Invoke() == true;
            bool habilitado = GUI.enabled;
            GUI.enabled &= podeJogar && jobs.Ledger.Disponivel;
            if (MenuButton(new Rect(x, y + 155, width, 47), temRetomada ? L("Continue", "Continuar") : L("New campaign", "Nova campanha"), true, foco: 2430))
                RetomarSlotExibido(jobs, slotAtivo, retomada.Modo);
            float metade = (width - 8) * .5f;
            if (MenuButton(new Rect(x, y + 210, metade, 43), L("Free roam", "Modo livre"), false, foco: 2431))
                abrirLivre?.Invoke();
            GUI.enabled = habilitado && podeJogar;
            if (futebol != null && MenuButton(new Rect(x, y + 258, metade, 42), L("Beach football", "Futebol de areia"), false, foco: 2432))
                futebol();
            int slot = slotAtivo + 1;
            if (MenuButton(new Rect(x + metade + 8, y + 258, metade, 42),
                    L($"Saved games · {slot:00}", $"Partidas salvas · {slot:00}"), false, foco: 2433))
                AbrirSlots(jobs);
            GUI.enabled = habilitado;
            if (MenuButton(new Rect(x + metade + 8, y + 210, metade, 43), "Multiplayer", false, foco: 2434))
                ShowOnline();
            if (avisoDosSlots.Length > 0)
                Text(new Rect(x, y + 303, width, 25), avisoDosSlots, label, Coral);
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
                    : L("Could not read this save", "Não foi possível ler esta partida");
                if (previasDosSlots[i] != null)
                    UnityEngine.Object.Destroy(previasDosSlots[i]);
                previasDosSlots[i] = conta != null && banco.Disponivel ? CostaSlots.LerPrevia(i, CostaSlots.Continuacao(conta).Ponto) : null;
            }
            avisoDosSlots = "";
            OpenPage(ScreenPage.Saves);
        }

        private void DesenharSlots(float x, float top, float altura)
        {
            float width = Mathf.Min(MenuFrame.Current.Width - x - 24, 650);
            top = Mathf.Min(top, altura - 360);
            Text(new Rect(x, top, width, 62), L("Saved games", "Partidas salvas"), headline, Paper);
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
                string titulo = atual ? L($"Slot {i + 1:00} · Active", $"Espaço {i + 1:00} · Ativo") : L($"Slot {i + 1:00}", $"Espaço {i + 1:00}");
                Text(new Rect(textoX, y + 6, width - (textoX - x) - 154, 28), titulo, subhead, Paper);
                float disponivel = width - (textoX - x) - 154;
                Text(new Rect(textoX, y + 33, disponivel, 27),
                    AjustarLinha(resumosDosSlots[i], label, disponivel), label, Grey);
                if (!slotsDisponiveis[i])
                    continue;
                bool habilitado = GUI.enabled;
                GUI.enabled &= podeTrocarSlot?.Invoke() == true;
                bool escolhido = MenuButton(new Rect(x + width - 143, y + 12, 132, 43),
                    atual ? L("Return", "Voltar") : L("Select", "Selecionar"), atual, true, foco: 2440 + i);
                if (!escolhido && MenuAndroid && CostaUi.TouchPointer)
                    escolhido = CostaUi.Pick(cartao);
                GUI.enabled = habilitado;
                if (escolhido)
                {
                    if (trocarSlot(i))
                        ShowDeploy();
                    else
                        avisoDosSlots = L("Could not switch saves. Try again.", "Não foi possível trocar de partida. Tente de novo.");
                }
            }
            if (MenuButton(new Rect(x, top + 303, 126, 40), L("Back", "Voltar"), false, foco: 2449))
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
