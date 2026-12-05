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

        private Texture2D imagemDaCapa;
        private CostaCheckpoint pontoDaImagem;
        private long dataDaImagem;
        private int slotDaImagem = -1;

        private void DesenharInicio(MenuFrame frame, float x, float y, CostaJobs jobs, Action futebol)
        {
            float width = Mathf.Min(frame.Width - x - 24f, frame.Portrait ? 650f : 525f);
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
            string cidade = checkpoint != null ? CostaCity.RegionName(checkpoint.position) : "Santa Luz";
            Color tinta = TintasDaCosta[regiao is >= 0 and <= 2 ? regiao + 1 : 0];
            bool temRetomada = retomada.Modo != CostaSlots.Retomada.Nenhuma;
            float entrada = Mathf.SmoothStep(0, 1, (Time.unscaledTime - pageChanged) / .32f);

            Fill(new Rect(x, y, Mathf.Lerp(31, 76, entrada), 3), tinta);
            Text(new Rect(x, y + 11, width, 25),
                L("ROUTE 02  /  BRAZILIAN COAST", "ROTA 02  /  LITORAL BRASILEIRO"), label, tinta);
            DesenharLogotipo(x, y + 34, width, tinta);
            string subtitulo = L("A road from Santa Luz to Vice City.", "De Santa Luz a Vice City, pela beira do mar.");
            Text(new Rect(x + 2, y + 105, width - 4, 23), subtitulo, label, Paper);

            string modo = retomada.Modo switch
            {
                CostaSlots.Retomada.Livre => L("Free roam", "Modo livre"),
                CostaSlots.Retomada.Frete => L("Last Delivery", "Último Frete"),
                CostaSlots.Retomada.Campanha => L("Campaign", "Campanha"),
                _ => L("Open to explore", "Tudo pronto pra explorar")
            };
            string espaco = L($"SLOT {slotAtivo + 1:00}", $"ESPAÇO {slotAtivo + 1:00}");
            var bandeja = new Rect(x, y + 142, width, 75);
            Fill(bandeja, new Color(.035f, .067f, .083f, .96f));
            Fill(new Rect(x, bandeja.y, 3, bandeja.height), tinta);
            Fill(new Rect(x + 3, bandeja.yMax - 1, width - 3, 1), Line);
            AtualizarImagemDaCapa(slotAtivo, checkpoint, jobs.Ledger.Disponivel);
            if (imagemDaCapa != null)
                GUI.DrawTexture(new Rect(bandeja.xMax - 118, bandeja.y + 4, 114, bandeja.height - 8),
                    imagemDaCapa, ScaleMode.ScaleAndCrop);
            float textoW = width - (imagemDaCapa != null ? 145 : 26);
            Text(new Rect(x + 15, bandeja.y + 4, textoW, 21), espaco, label, tinta);

            string local = checkpoint != null || retomada.Modo == CostaSlots.Retomada.Frete || !temRetomada
                ? cidade : L("Location unavailable", "Local indisponível");
            string localModo = jobs.Ledger.Disponivel ? local + "   /   " + modo
                : L("Could not read this save", "Não foi possível ler esta partida");
            Text(new Rect(x + 15, bandeja.y + 23, textoW, 23), AjustarLinha(localModo, subhead, textoW),
                subhead, jobs.Ledger.Disponivel ? Paper : Coral);
            string detalhe = CostaSlots.TempoDesdeGravacao(retomada.Utc, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            if (retomada.Modo == CostaSlots.Retomada.Campanha)
            {
                campanhaDosSlots ??= CostaCampaign.Load();
                var atual = campanhaDosSlots.Current(conta.campaign);
                // Um nó legado ausente não ganha o título da primeira missão por engano.
                if (atual != null && atual.id == (conta.campaign?.node ?? checkpoint?.node) && !string.IsNullOrEmpty(atual.Title))
                    detalhe = atual.Title + "  ·  " + detalhe;
            }
            if (temRetomada && jobs.Ledger.Disponivel)
                Text(new Rect(x + 15, bandeja.y + 48, textoW, 21), AjustarLinha(detalhe, label, textoW), label, Grey);

            bool podeJogar = podeTrocarSlot?.Invoke() == true;
            bool habilitado = GUI.enabled;
            GUI.enabled &= podeJogar && jobs.Ledger.Disponivel;
            Rect principal = new(x, y + 225, width, 53);
            if (BotaoDaCapa(principal, temRetomada ? L("Continue", "Continuar") : L("New campaign", "Nova campanha"), tinta, 2430))
                RetomarSlotExibido(jobs, slotAtivo, retomada.Modo);

            float intervalo = 6;
            int total = futebol != null ? 4 : 3;
            float coluna = (width - intervalo * (total - 1)) / total;
            float botaoX = x;
            float botaoY = y + 286;
            if (MenuButton(new Rect(botaoX, botaoY, coluna, 49), L("Free roam", "Modo livre"), false, true, 2431))
                abrirLivre?.Invoke();
            botaoX += coluna + intervalo;
            GUI.enabled = habilitado;
            if (MenuButton(new Rect(botaoX, botaoY, coluna, 49), "Multiplayer", false, true, 2434))
                ShowOnline();
            botaoX += coluna + intervalo;
            GUI.enabled = habilitado && podeJogar;
            if (futebol != null && MenuButton(new Rect(botaoX, botaoY, coluna, 49), L("Beach football", "Futebol de areia"), false, true, 2432))
                futebol();
            if (futebol != null)
                botaoX += coluna + intervalo;
            if (MenuButton(new Rect(botaoX, botaoY, coluna, 49), L("Saved games", "Partidas salvas"), false, true, 2433))
                AbrirSlots(jobs);
            GUI.enabled = habilitado;

            if (avisoDosSlots.Length > 0)
            {
                Fill(new Rect(x, y + 339f, width, 30f), Rail);
                Text(new Rect(x + 9, y + 340f, width - 18, 26), AjustarLinha(avisoDosSlots, label, width - 18), label, Coral);
            }
            if (!frame.Compact)
                DesenharRotaDaCosta(frame, tinta, regiao);
        }

        internal void NotificarPreviaPublicada(int slot, CostaCheckpoint ponto)
        {
            // A successful asynchronous write invalidates a cached miss for this exact save.
            if (slotDaImagem == slot && imagemDaCapa == null && ReferenceEquals(pontoDaImagem, ponto))
                slotDaImagem = -1;
        }

        private void AtualizarImagemDaCapa(int slot, CostaCheckpoint ponto, bool disponivel)
        {
            if (!disponivel)
                ponto = null;
            long data = ponto?.gravadoEmUtc ?? 0L;
            if (slotDaImagem == slot && dataDaImagem == data && ReferenceEquals(ponto, pontoDaImagem))
                return;
            slotDaImagem = slot;
            dataDaImagem = data;
            pontoDaImagem = ponto;
            if (imagemDaCapa != null)
                UnityEngine.Object.Destroy(imagemDaCapa);
            imagemDaCapa = data > 0 ? CostaSlots.LerPrevia(slot, ponto) : null;
        }

        private bool BotaoDaCapa(Rect bounds, string nome, Color tinta, int foco)
        {
            if (CostaTvSettings.ContrasteNaTv)
                return MenuButton(bounds, nome, true, foco: foco);
            bool hover = GUI.enabled && (bounds.Contains(Event.current.mousePosition) || CostaUi.Hovering(bounds));
            Color fundo = Color.Lerp(tinta, Paper, hover ? .24f : .07f);
            if (hover && CostaUi.PointerHeld)
                fundo = Color.Lerp(tinta, Rail, .17f);
            if (!GUI.enabled)
                fundo = Color.Lerp(tinta, Rail, .59f);
            Fill(bounds, fundo);
            Fill(new Rect(bounds.x, bounds.yMax - 2, bounds.width, 2), new Color(.02f, .05f, .069f, .28f));
            Color antes = GUI.contentColor;
            Color escuro = new(.025f, .054f, .074f);
            GUI.contentColor = GUI.enabled ? escuro : Paper;
            bool pressed = CostaUi.Button(bounds, nome, button, focusId: foco, animarEscala: false);
            GUI.contentColor = antes;
            Text(new Rect(bounds.xMax - 42, bounds.y, 30, bounds.height), "›", subhead, GUI.enabled ? escuro : Paper);
            return pressed;
        }

        private void DesenharLogotipo(float x, float y, float width, Color tinta)
        {
            const string nome = "COSTA LIVRE";
            int tamanho = hero.fontSize;
            hero.fontSize = MenuXbox ? 68 : 65;
            MeasureContent.text = nome;
            float natural = hero.CalcSize(MeasureContent).x;
            float alvo = width * .83f;
            if (natural > alvo)
                hero.fontSize = Mathf.Max(22, Mathf.FloorToInt(hero.fontSize * alvo / natural));
            float fim = hero.CalcSize(MeasureContent).x;
            Text(new Rect(x + 2, y + 3, width, 76), nome, hero, new Color(0f, 0f, 0f, .76f));
            Text(new Rect(x, y, width, 76), nome, hero, Paper);
            Text(new Rect(x + fim + 7, y - 1, width - fim - 7, 76), "2", hero, tinta);
            hero.fontSize = tamanho;
        }

        private void DesenharNavegacaoDaCapa(MenuFrame frame, Action sair)
        {
            if (frame.Compact)
            {
                DrawNavigation(frame, false, sair);
                return;
            }

            float x = 45, y = 24;
            float largura = frame.Width - x * 2f;
            Fill(new Rect(x, y, largura, 61), Rail);
            Fill(new Rect(x, y, largura, 1), Line);
            Fill(new Rect(x + 14, y + 18, 4, 27), Turquoise);
            Text(new Rect(x + 26, y + 9, 145, 43), "CL / 02", subhead, Paper);
            float gap = 4f;
            float tabWidth = Mathf.Clamp((largura - 231f) / 5f - gap, 90f, 132f);
            float pos = x + 125f;
            Tab(new Rect(pos, y + 10, tabWidth, 41), ScreenPage.Loadout, L("Loadout", "Equipamento"));
            pos += tabWidth + gap;
            Tab(new Rect(pos, y + 10, tabWidth, 41), ScreenPage.Jobs, L("Jobs", "Missões"));
            pos += tabWidth + gap;
            Tab(new Rect(pos, y + 10, tabWidth, 41), ScreenPage.Online, "Multiplayer");
            pos += tabWidth + gap;
            Tab(new Rect(pos, y + 10, tabWidth, 41), ScreenPage.Achievements, L("Achievements", "Conquistas"));
            pos += tabWidth + gap;
            Tab(new Rect(pos, y + 10, tabWidth, 41), ScreenPage.Options, L("Options", "Opções"));
            float direita = x + largura - 88f;
            if (MenuButton(new Rect(direita, y + 10, 76f, 41), L("Quit", "Sair"), false, true, 2429))
                sair?.Invoke();
        }

        private void DesenharRotaDaCosta(MenuFrame frame, Color tinta, int distrito)
        {
            const float largura = 302f;
            float x = frame.Width - largura - 45f;
            float y = frame.Height - 82f;
            Fill(new Rect(x, y, largura, 48), new Color(.025f, .045f, .062f, .88f));
            Text(new Rect(x + 12, y + 1, largura - 24, 18), L("COASTAL ROUTE", "ROTA COSTEIRA"), label, Paper);
            float começo = x + 16;
            Fill(new Rect(começo, y + 30, largura - 32, 1), Line);
            float extensao = CostaCity.HighwayEnd - CostaCity.HighwayStart;
            Fill(new Rect(começo - 2, y + 28, 5, 5), distrito is >= 0 and <= 2 ? Grey : tinta);
            for (int i = 0; i < CostaCity.Districts.Length; i++)
            {
                float avanço = (CostaCity.Districts[i].Center - CostaCity.HighwayStart) / extensao;
                float marca = começo + avanço * (largura - 32);
                Fill(new Rect(marca - 2, y + 28, 5, 5), i == distrito ? tinta : Grey);
            }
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
            if (imagemDaCapa != null)
                UnityEngine.Object.Destroy(imagemDaCapa);
            imagemDaCapa = null;
            pontoDaImagem = null;
            foreach (Texture2D previa in previasDosSlots)
                if (previa != null)
                    UnityEngine.Object.Destroy(previa);
        }
    }
}
