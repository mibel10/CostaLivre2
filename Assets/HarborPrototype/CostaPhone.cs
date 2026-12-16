using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Celular de Santa Luz: overlay não-bloqueante no canto inferior direito com 5 apps
    // (Contatos VIP, Comparsas, Império, Desmanche, Finanças), sem alocação por quadro.
    internal sealed class CostaPhone
    {
        internal enum App { Contacts, Crew, Empire, OrlaGram, Finance }

        internal bool Open { get; private set; }
        internal App CurrentApp { get; private set; }
        internal string StatusMessage { get; set; } = "";

        private GUIStyle panelStyle, titleStyle, btnStyle, labelStyle, smallStyle;

        internal void Toggle()
        {
            Open = !Open;
            if (Open) StatusMessage = "";
        }

        internal void Close() => Open = false;

        private static Rect Caixa(SafeAreaFitter safe) =>
            new(safe.Width - 280f, Mathf.Max(0f, safe.Height - 426f), 264f, 408f);

        internal static Rect AreaDeToque(SafeAreaFitter safe)
        {
            Rect r = Caixa(safe);
            return new Rect(safe.TopLeft.x + r.x * safe.Scale, safe.TopLeft.y + r.y * safe.Scale,
                r.width * safe.Scale, r.height * safe.Scale);
        }

        internal void Draw(
            CostaLedger.Account soloAccount,
            int cleanCash, int bankPersonal, int dirtyCash, int wantedLevel,
            CostaEmpireSave empire, CostaCrewSave crew, int activeRaidScheme,
            CostaOrlaGram orlaGram, CostaOrlaGramSave orlaGramSave,
            bool online,
            Action onDeliverCar,
            Action onBribeStars,
            Action onClearPlate,
            Action onMarkChopShop,
            Action<int> onHireCrew,
            Action<int> onToggleCrew,
            Action<int> onBuyScheme,
            Action<int, int> onUpgradeScheme,
            Action<int> onDepositDirty)
        {
            if (!Open) return;
            EnsureStyles();

            Rect caixa = Caixa(CostaHudLayout.Current.Safe);
            float x = caixa.x, y = caixa.y, w = caixa.width, h = caixa.height;
            GUI.Box(caixa, "", panelStyle);
            GUI.Label(new Rect(x + 12f, y + 8f, w - 56f, 22f), L("SANTA LUZ PHONE", "CELULAR SANTA LUZ"), titleStyle);
            if (CostaUi.Button(new Rect(x + w - 34f, y + 6f, 24f, 22f), "×", btnStyle, focusId: 8800))
                Open = false;

            // Barra de abas dos 5 apps
            float tabW = (w - 20f) / 5f;
            DrawTab(x + 10f + tabW * 0, y + 32f, tabW - 2f, App.Contacts, L("VIP", "VIP"));
            DrawTab(x + 10f + tabW * 1, y + 32f, tabW - 2f, App.Crew, L("Crew", "Equipe"));
            DrawTab(x + 10f + tabW * 2, y + 32f, tabW - 2f, App.Empire, L("Emp.", "Imp."));
            DrawTab(x + 10f + tabW * 3, y + 32f, tabW - 2f, App.OrlaGram, L("Social", "Orla"));
            DrawTab(x + 10f + tabW * 4, y + 32f, tabW - 2f, App.Finance, "$");

            float cy = y + 66f;
            float cw = w - 20f;
            float cx = x + 10f;

            switch (CurrentApp)
            {
                case App.Contacts:
                    DrawContacts(cx, cy, cw, wantedLevel, crew, onDeliverCar, onBribeStars, onClearPlate, onMarkChopShop);
                    break;
                case App.Crew:
                    DrawCrew(cx, cy, cw, crew, onHireCrew, onToggleCrew);
                    break;
                case App.Empire:
                    DrawEmpire(cx, cy, cw, empire, dirtyCash, activeRaidScheme, onBuyScheme, onUpgradeScheme, onDepositDirty);
                    break;
                case App.OrlaGram:
                    DrawOrlaGram(cx, cy, cw, orlaGram, orlaGramSave, soloAccount, online, onMarkChopShop);
                    break;
                case App.Finance:
                    DrawFinance(cx, cy, cw, cleanCash, bankPersonal, dirtyCash, empire, crew);
                    break;
            }

            if (!string.IsNullOrEmpty(StatusMessage))
                GUI.Label(new Rect(cx, y + h - 30f, cw, 22f), StatusMessage, smallStyle);
        }

        private void DrawTab(float x, float y, float w, App app, string label)
        {
            bool active = CurrentApp == app;
            Color prev = GUI.color;
            if (active) GUI.color = HarborBlockout.Amber;
            if (CostaUi.Button(new Rect(x, y, w, 24f), label, btnStyle, focusId: 8810 + (int)app))
            {
                CurrentApp = app;
                StatusMessage = "";
            }
            GUI.color = prev;
        }

        private void DrawContacts(float x, float y, float w, int wantedLevel, CostaCrewSave crew,
            Action onDeliverCar, Action onBribeStars, Action onClearPlate, Action onMarkChopShop)
        {
            GUI.Label(new Rect(x, y, w, 20f), L("Bento · Mechanic", "Bento · Mecânico"), labelStyle);
            if (CostaUi.Button(new Rect(x, y + 22f, w, 30f), L("Deliver Garage Vehicle", "Entregar Carro da Garagem"), btnStyle, focusId: 8820))
                onDeliverCar?.Invoke();

            bool hacker = CostaCrewSystem.HasActiveRole(crew, CostaCrewSystem.RoleHacker);
            int bribeCost = Mathf.Max(1, wantedLevel) * (hacker ? 450 : 600);
            GUI.Label(new Rect(x, y + 62f, w, 20f), L("Insp. Vasconcelos · Police", "Insp. Vasconcelos · Delegacia"), labelStyle);
            GUI.enabled = wantedLevel > 0;
            if (CostaUi.Button(new Rect(x, y + 84f, w, 30f),
                wantedLevel > 0 ? L($"Clear Stars (${bribeCost:N0})", $"Limpar Estrelas (${bribeCost:N0})") : L("No Wanted Stars", "Sem Estrelas"),
                btnStyle, focusId: 8821))
                onBribeStars?.Invoke();
            GUI.enabled = true;

            int plateCost = hacker ? 340 : 450;
            if (CostaUi.Button(new Rect(x, y + 120f, w, 28f),
                L($"Clear Vehicle Plate (${plateCost:N0})", $"Limpar Placa Atual (${plateCost:N0})"), btnStyle, focusId: 8822))
                onClearPlate?.Invoke();

            GUI.Label(new Rect(x, y + 160f, w, 20f), L("Dock Broker · Chop Shop", "Corretor · Desmanche"), labelStyle);
            if (CostaUi.Button(new Rect(x, y + 182f, w, 28f),
                L("Mark Chop Shop on GPS", "Marcar Desmanche no Mapa"), btnStyle, focusId: 8823))
                onMarkChopShop?.Invoke();
        }

        private void DrawCrew(float x, float y, float w, CostaCrewSave crew,
            Action<int> onHireCrew, Action<int> onToggleCrew)
        {
            if (crew?.members == null)
            {
                GUI.Label(new Rect(x, y, w, 24f), L("Crew unavailable", "Equipe indisponível"), labelStyle);
                return;
            }
            for (int i = 0; i < CostaCrewSave.MaxRoster; i++)
            {
                var m = crew.members[i];
                float ry = y + i * 74f;
                bool active = crew.activeSlot0 == i || crew.activeSlot1 == i;
                string header = m.hired
                    ? $"{CostaCrewSystem.RoleName(m.role)} · Nv{m.level}" + (active ? L(" [ACTIVE]", " [ATIVO]") : "")
                    : CostaCrewSystem.RoleName(m.role);
                GUI.Label(new Rect(x, ry, w, 18f), header, labelStyle);
                GUI.Label(new Rect(x, ry + 18f, w, 16f), CostaCrewSystem.RoleBonusText(m.role, m.level), smallStyle);
                if (!m.hired)
                {
                    if (CostaUi.Button(new Rect(x, ry + 36f, w, 26f),
                        L($"Hire · ${CostaCrewSystem.HirePrice(m.role):N0}", $"Contratar · ${CostaCrewSystem.HirePrice(m.role):N0}"),
                        btnStyle, focusId: 8830 + i))
                        onHireCrew?.Invoke(i);
                }
                else
                {
                    if (CostaUi.Button(new Rect(x, ry + 36f, w, 26f),
                        active ? L("Stand down", "Dispensar de campo") : L("Deploy to field", "Chamar a campo"),
                        btnStyle, focusId: 8830 + i))
                        onToggleCrew?.Invoke(i);
                }
            }
        }

        private void DrawEmpire(float x, float y, float w, CostaEmpireSave empire, int dirtyCash, int activeRaidScheme,
            Action<int> onBuyScheme, Action<int, int> onUpgradeScheme, Action<int> onDepositDirty)
        {
            if (empire == null)
            {
                GUI.Label(new Rect(x, y, w, 24f), L("Empire unavailable", "Império indisponível"), labelStyle);
                return;
            }
            if (activeRaidScheme >= 0)
                GUI.Label(new Rect(x, y, w, 18f),
                    L($"RAID: {CostaEmpireSystem.Schemes[activeRaidScheme].Name}!", $"INVASÃO: {CostaEmpireSystem.Schemes[activeRaidScheme].Name}!"),
                    smallStyle);

            for (int i = 0; i < CostaEmpireSave.SchemeCount; i++)
            {
                float sy = y + (activeRaidScheme >= 0 ? 20f : 0f) + i * 74f;
                var def = CostaEmpireSystem.Schemes[i];
                bool owned = CostaEmpireSystem.Owns(empire, i);
                GUI.Label(new Rect(x, sy, w, 18f), def.Name, labelStyle);
                if (!owned)
                {
                    if (CostaUi.Button(new Rect(x, sy + 20f, w, 26f),
                        L($"Buy · ${def.BuyPrice:N0}", $"Comprar · ${def.BuyPrice:N0}"), btnStyle, focusId: 8840 + i))
                        onBuyScheme?.Invoke(i);
                }
                else
                {
                    int cap = CostaEmpireSystem.MaxStock(i, empire.capacityLevel[i]);
                    GUI.Label(new Rect(x, sy + 17f, w, 16f),
                        L($"Stock ${empire.dirtyStock[i]:N0}/${cap:N0} · Sec {empire.securityLevel[i]}/3 · Lau {empire.launderLevel[i]}/3",
                          $"Est. ${empire.dirtyStock[i]:N0}/${cap:N0} · Seg {empire.securityLevel[i]}/3 · Lav {empire.launderLevel[i]}/3"),
                        smallStyle);
                    float bw = (w - 4f) / 3f;
                    GUI.enabled = dirtyCash > 0 && empire.dirtyStock[i] < cap;
                    if (CostaUi.Button(new Rect(x, sy + 36f, bw, 24f), L("Deposit", "Depositar"), btnStyle, focusId: 8850 + i * 3))
                        onDepositDirty?.Invoke(i);
                    GUI.enabled = empire.securityLevel[i] < 3;
                    if (CostaUi.Button(new Rect(x + bw + 2f, sy + 36f, bw, 24f), L("+Sec", "+Seg"), btnStyle, focusId: 8851 + i * 3))
                        onUpgradeScheme?.Invoke(i, 0);
                    GUI.enabled = empire.launderLevel[i] < 3;
                    if (CostaUi.Button(new Rect(x + (bw + 2f) * 2f, sy + 36f, bw, 24f), L("+Lau", "+Lav"), btnStyle, focusId: 8852 + i * 3))
                        onUpgradeScheme?.Invoke(i, 2);
                    GUI.enabled = true;
                }
            }
        }

        private void DrawOrlaGram(float x, float y, float w, CostaOrlaGram orlaGram, CostaOrlaGramSave save,
            CostaLedger.Account soloAccount, bool online, Action onMarkChopShop)
        {
            int fame = save?.viralFame ?? 0;
            GUI.Label(new Rect(x, y, w, 20f),
                L($"OrlaGram · Viral {fame}/100", $"OrlaGram · Fama {fame}/100") +
                (save?.bountyActive == true ? L(" [BOUNTY]", " [CAÇA]") : ""), labelStyle);

            if (orlaGram != null)
            {
                var posts = orlaGram.Feed;
                int max = Mathf.Min(3, posts.Count);
                for (int i = 0; i < max; i++)
                {
                    var p = posts[i];
                    float py = y + 24f + i * 58f;
                    GUI.Label(new Rect(x, py, w, 16f), p.Likes == 0 ? p.Author : $"{p.Author}  ♥ {p.Likes}", labelStyle);
                    GUI.Label(new Rect(x, py + 16f, w, 38f), p.Text, smallStyle);
                }
            }
            if (CostaUi.Button(new Rect(x, y + 206f, w, 26f),
                L("Chop Shop Orders & GPS", "Pedidos do Desmanche / GPS"), btnStyle, focusId: 8870))
                onMarkChopShop?.Invoke();
        }

        private void DrawFinance(float x, float y, float w, int cleanCash, int bankPersonal, int dirtyCash,
            CostaEmpireSave empire, CostaCrewSave crew)
        {
            GUI.Label(new Rect(x, y, w, 22f), L($"Pocket Cash: ${cleanCash:N0}", $"Bolso (Limpo): ${cleanCash:N0}"), labelStyle);
            GUI.Label(new Rect(x, y + 26f, w, 22f), L($"Personal Bank: ${bankPersonal:N0}", $"Banco Pessoal: ${bankPersonal:N0}"), labelStyle);
            GUI.Label(new Rect(x, y + 52f, w, 22f), L($"Dirty Cash: ${dirtyCash:N0}", $"Dinheiro Sujo: ${dirtyCash:N0}"), labelStyle);
            GUI.Label(new Rect(x, y + 84f, w, 22f),
                L($"Empire Heat: {empire?.heat ?? 0}%", $"Calor Fiscal: {empire?.heat ?? 0}%"), smallStyle);
            GUI.Label(new Rect(x, y + 108f, w, 22f),
                L($"Active Crew Cut: {CostaCrewSystem.CutPercent(crew)}%", $"Corte da Equipe: {CostaCrewSystem.CutPercent(crew)}%"), smallStyle);
        }

        private void EnsureStyles()
        {
            if (panelStyle != null) return;
            panelStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = Texture2D.whiteTexture }
            };
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = HarborBlockout.Amber }
            };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
                normal = { textColor = new Color(.78f, .86f, .88f) }
            };
            btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold
            };
        }
    }
}
