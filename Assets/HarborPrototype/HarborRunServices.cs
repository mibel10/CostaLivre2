using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int bankingAmount = 250;
        private int bankingRecipient;
        private string bankingMessage;
        private GUIStyle serviceButton;
        private Matrix4x4 savedServiceMatrix;

        private GUIStyle tituloServico, dicaServico;
        private readonly GUIContent nomeServico = new();

        private Rect DrawServiceFrame(string title, float frameHeight, Action fechar = null, bool rodape = false,
            bool voltarPagina = false, bool temaPausa = false)
        {
            Rect visivel = SafeAreaFitter.AreaDaTela;
            bool celular = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android;
            bool tv = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            var painel = new CostaInterfaceNativa.Painel(visivel.width, visivel.height, frameHeight, celular, tv,
                rodape, CostaTvSettings.EscalaHud);
            savedServiceMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(visivel.xMin + painel.X, Screen.height - visivel.yMax + painel.Y, 0),
                Quaternion.identity, new Vector3(painel.Escala, painel.Escala, 1f));
            Rect frame = new(0, 0, CostaInterfaceNativa.Painel.Largura, frameHeight);
            if (serviceButton == null)
            {
                serviceButton = new GUIStyle
                {
                    fontSize = tv ? 16 : 15, alignment = TextAnchor.MiddleCenter, wordWrap = true,
                    clipping = TextClipping.Clip, padding = new RectOffset(4, 4, 0, 0)
                };
                serviceButton.normal.textColor = serviceButton.hover.textColor = serviceButton.active.textColor = Color.white;
                tituloServico = new GUIStyle(serviceButton)
                {
                    fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false
                };
                dicaServico = new GUIStyle(tituloServico) { fontSize = tv ? 16 : 14 };
            }

            string voltar = CostaInterfaceNativa.RotuloVoltar(voltarPagina || paineisAnteriores.Count > 0);
            if (Event.current.type == EventType.Repaint)
            {
                bool contraste = CostaTvSettings.ContrasteNaTv;
                Color fundo = contraste ? Color.black : new Color(.024f,.069f,.111f,.985f);
                Color marca = contraste ? Color.white : new Color(.38f, .94f, .8f);
                Color original = GUI.color;
                GUI.color = Color.white;
                float raio = celular ? 16f : tv ? 4f : 8f;
                Rect moldura = new(0, 0, frame.width, frame.height + painel.Rodape);
                if (temaPausa) menu.GaragemCartao(moldura, painelPrincipal: true);
                else GUI.DrawTexture(moldura, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fundo, 0, raio);
                GUI.color = marca;
                if (celular)
                    GUI.DrawTexture(new Rect(278, 4, 60, 3), Texture2D.whiteTexture);
                else if (tv)
                    GUI.DrawTexture(new Rect(18, 0, 96, 4), Texture2D.whiteTexture);
                else
                    GUI.DrawTexture(new Rect(0, 10, 4, 26), Texture2D.whiteTexture);
                GUI.color = contraste ? Color.white : new Color(.16f,.31f,.38f);
                GUI.DrawTexture(new Rect(16, 43, 584, 1), Texture2D.whiteTexture);
                GUI.color = Color.white;
                nomeServico.text = title;
                tituloServico.fontSize = tv ? 22 : celular ? 19 : 18;
                float medida = tituloServico.CalcSize(nomeServico).x;
                if (medida > 454)
                    tituloServico.fontSize = Mathf.Max(12, Mathf.FloorToInt(tituloServico.fontSize * 454 / medida));
                GUI.Label(new Rect(14, 6, 458, 35), nomeServico, tituloServico);
                if (painel.Rodape > 0)
                {
                    float y = frame.height;
                    GUI.color = contraste ? Color.white : new Color(.16f,.31f,.38f);
                    GUI.DrawTexture(new Rect(16, y, 584, 1), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    if (tv)
                    {
                        CostaPadBindings.DesenharIcone(new Rect(18, y + 9, 25, 25), "A", dicaServico);
                        GUI.Label(new Rect(47, y, 117, 43), L("Select", "Selecionar"), dicaServico);
                        CostaPadBindings.DesenharIcone(new Rect(173, y + 9, 25, 25), "B", dicaServico);
                        GUI.Label(new Rect(202, y, 94, 43), voltar, dicaServico);
                        GUI.Label(new Rect(299, y, 307, 43),
                            L("Right stick ↑↓ · Browse", "Analógico direito ↑↓ · Percorrer"), dicaServico);
                    }
                    else
                    {
                        GUI.color = marca;
                        string atalhos = CostaUi.DicasDeControle && CostaUi.MenuPad != null
                            ? padBindings.NavegacaoDoPainel
                            : L("Tab / Shift+Tab · Browse     Home / End · Edges     Enter · Select",
                                "Tab / Shift+Tab · Percorrer     Home / End · Extremos     Enter · Selecionar");
                        GUI.Label(new Rect(14, y, 590, 32), atalhos, dicaServico);
                    }
                }
                GUI.color = original;
            }
            CostaUi.EstiloDeServico = serviceButton;
            GUI.BeginGroup(frame);
            Rect retorno = new(475, 4, 131, 38);
            if (temaPausa ? menu.GaragemBotao(retorno, voltar, 0x3D0000, centralizar: true) :
                CostaUi.Button(retorno, voltar, serviceButton, focusId: 0x3D0000))
                (fechar ?? VoltarPainel)();
            return frame;
        }

        private void EndServiceFrame()
        {
            GUI.EndGroup();
            CostaUi.EstiloDeServico = null;
            GUI.matrix = savedServiceMatrix;
        }

        private CostaLedger.Entry[] drawnBankHistory;
        private bool drawnBankLanguage;
        private readonly (string Hora, string Operacao, string Valor, string Referencia)[] bankRows =
            new (string Hora, string Operacao, string Valor, string Referencia)[7];
        private int totalDeLinhasDoExtrato;
        private GUIStyle cifraDoExtrato;

        private void CacheBankRows(CostaLedger.Entry[] history)
        {
            if (ReferenceEquals(history, drawnBankHistory) && drawnBankLanguage == Portuguese)
                return;
            drawnBankHistory = history;
            drawnBankLanguage = Portuguese;
            totalDeLinhasDoExtrato = 0;
            Array.Clear(bankRows, 0, bankRows.Length);
            if (history == null) return;
            for (int i = history.Length - 1; i >= 0 && totalDeLinhasDoExtrato < bankRows.Length; i--)
            {
                var entry = history[i];
                if (entry == null || string.IsNullOrEmpty(entry.id) || entry.utc is < 0 or > 253402300799L)
                    continue;
                bankRows[totalDeLinhasDoExtrato++] = (DateTimeOffset.FromUnixTimeSeconds(entry.utc).ToLocalTime().ToString("HH:mm"),
                    BankLabel(entry.operation), $"${entry.amount:N0}", entry.id.Substring(0, Math.Min(7, entry.id.Length)));
            }
        }

        private void MostrarExtrato(CostaLedger.Entry[] history, bool temCofre)
        {
            if (Event.current.type != EventType.Repaint) return;
            CacheBankRows(history);
            float cabecalho = temCofre ? 266f : 245f;
            float baseDaLista = temCofre ? 290f : 274f;
            menu.GaragemTexto(new Rect(18, cabecalho, 365, 22), L("Recent transactions", "Transações recentes"), destaque: true);
            if (totalDeLinhasDoExtrato == 0)
            {
                menu.GaragemTexto(new Rect(18, baseDaLista, 575, 24), L("No recent transactions.", "Nenhuma transação recente."));
                return;
            }
            cifraDoExtrato ??= new GUIStyle(serviceButton)
            {
                alignment = TextAnchor.MiddleRight, wordWrap = false, padding = new RectOffset(0, 1, 0, 0)
            };
            GUI.Label(new Rect(389, cabecalho, 105, 22), L("Amount", "Valor"), cifraDoExtrato);
            menu.GaragemTexto(new Rect(515, cabecalho, 78, 22), "Ref.");
            for (int i = 0; i < totalDeLinhasDoExtrato; i++)
            {
                var linha = bankRows[i];
                float y = baseDaLista + i * 19f;
                if ((i & 1) == 0) menu.GaragemCartao(new Rect(14, y, 583, 19));
                menu.GaragemTexto(new Rect(20, y, 66, 19), linha.Hora);
                menu.GaragemTexto(new Rect(96, y, 282, 19), linha.Operacao);
                GUI.Label(new Rect(389, y, 105, 19), linha.Valor, cifraDoExtrato);
                menu.GaragemTexto(new Rect(515, y, 78, 19), linha.Referencia);
            }
        }

        private void DrawBank()
        {
            DrawServiceFrame(L("COASTAL BANK","BANCO COSTEIRO"),434);
            bool online = session.Online;
            var account = online ? null : jobs.Account;
            int personal = online ? session.BankPersonal : account.personal;
            int business = online ? session.BankBusiness : account.business;
            GUI.Label(new Rect(18,54,575,24), L("CASH","ESPÉCIE") + $"  ${CurrentCash:N0}     " +
                L("PERSONAL","PESSOAL")+$"  ${personal:N0}     "+L("BUSINESS","EMPRESARIAL")+$"  ${business:N0}");
            if (CostaUi.Button(new Rect(18,88,68,31),"− 250",serviceButton))
                bankingAmount = Mathf.Max(1, bankingAmount - 250);
            if (CostaUi.Button(new Rect(91,88,55,31),"− 1",serviceButton))
                bankingAmount = Mathf.Max(1, bankingAmount - 1);
            GUI.Label(new Rect(158,90,111,30),$"${bankingAmount:N0}");
            if (CostaUi.Button(new Rect(272,88,55,31),"+ 1",serviceButton))
                bankingAmount = Mathf.Min(CostaLedger.Limit, bankingAmount + 1);
            if (CostaUi.Button(new Rect(333,88,75,31),"+ 250",serviceButton))
                bankingAmount = Mathf.Min(CostaLedger.Limit, bankingAmount + 250);
            if (CostaUi.Button(new Rect(414,88,89,31),"+ 1.000",serviceButton))
                bankingAmount = Mathf.Min(CostaLedger.Limit, bankingAmount + 1000);

            if (CostaUi.Button(new Rect(18,132,137,34),L("Deposit","Depositar"),serviceButton))
                BankAction(CostaLedger.Operation.Deposit);
            if (CostaUi.Button(new Rect(164,132,137,34),L("Withdraw","Sacar"),serviceButton))
                BankAction(CostaLedger.Operation.Withdraw);
            if (CostaUi.Button(new Rect(310,132,137,34),L("To business","P/ empresa"),serviceButton))
                BankAction(CostaLedger.Operation.ToBusiness);
            if (CostaUi.Button(new Rect(456,132,137,34),L("To personal","P/ pessoal"),serviceButton))
                BankAction(CostaLedger.Operation.ToPersonal);
            if (online && session.TryBankRecipient(bankingRecipient, out var recipient, out int count))
            {
                if (CostaUi.Button(new Rect(18,178,290,30),recipient.name+"   ▸",serviceButton))
                    bankingRecipient = (bankingRecipient+1)%count;
                if (CostaUi.Button(new Rect(319,178,274,30),L("Send from personal","Transferir da conta pessoal"),serviceButton))
                    BankAction(CostaLedger.Operation.Transfer,recipient.id);
            }
            if (!online && jobs.DailyPropertyCost > 0)
            {
                string automatic = account.autoProperty ? L("Auto-pay on","Débito automático ligado")
                    : L("Auto-pay off","Débito automático desligado");
                if (CostaUi.Button(new Rect(18,178,575,30),automatic+$" · ${jobs.DailyPropertyCost}/{L("day","dia")}",serviceButton))
                    if (!jobs.Ledger.PropertyBilling(account,0,CostaJobs.BankDay,!account.autoProperty))
                        bankingMessage = L("Transaction declined","Transação recusada");
            }
            int vault = online ? session.TerritoryVault : account.territoryVault;
            if (vault > 0)
            {
                if (CostaUi.Button(new Rect(18, 210, 575, 28),
                    L($"Collect Territory Vault (+${vault:N0})", $"Coletar Cofre dos Territórios (+${vault:N0})"), serviceButton))
                    CollectTerritoryVault();
            }
            GUI.Label(new Rect(18, vault > 0 ? 240 : 214, 575, 24), online ? session.CurrentNotice : bankingMessage ?? "");
            MostrarExtrato(online ? session.BankHistory : account.history, vault > 0);
            EndServiceFrame();
        }

        private static string BankLabel(CostaLedger.Operation op) => op switch
        {
            CostaLedger.Operation.Deposit => L("Deposit","Depósito"),
            CostaLedger.Operation.Withdraw => L("Withdrawal","Saque"),
            CostaLedger.Operation.Transfer => L("Transfer","Transferência"),
            CostaLedger.Operation.ToBusiness => L("To business","Para empresa"),
            CostaLedger.Operation.ToPersonal => L("To personal","Para conta pessoal"),
            CostaLedger.Operation.Reward => L("Reward","Recompensa"),
            CostaLedger.Operation.Payroll => L("Salary","Salário"),
            CostaLedger.Operation.PropertyFee => L("Property fee","Taxa de imóvel"),
            CostaLedger.Operation.Workshop => L("Workshop","Oficina"),
            CostaLedger.Operation.Dealer => L("Dealership","Concessionária"),
            CostaLedger.Operation.TerritoryIncome => L("Territory income","Renda de território"),
            CostaLedger.Operation.DirtyGain => L("Illicit proceeds","Dinheiro sujo"),
            CostaLedger.Operation.EnterpriseBuy => L("Business acquisition","Compra de empresa"),
            CostaLedger.Operation.EnterpriseUpgrade => L("Business upgrade","Melhoria de empresa"),
            CostaLedger.Operation.Launder => L("Cash conversion","Conversão de dinheiro"),
            CostaLedger.Operation.PhoneService => L("Phone service","Serviço pelo celular"),
            CostaLedger.Operation.CrewAction => L("Crew activity","Atividade da equipe"),
            CostaLedger.Operation.MotelStay => L("Motel stay","Diária do motel"),
            CostaLedger.Operation.ArmoredLoot => L("Armored truck loot","Saque do carro-forte"),
            CostaLedger.Operation.ViralBounty => L("Viral bounty","Recompensa viral"),
            CostaLedger.Operation.Purchase => L("Purchase","Compra"),
            _ => L("Transaction","Transação")
        };

        private void BankAction(CostaLedger.Operation op,int recipient = 0)
        {
            if (session.Online)
            {
                session.BankRequest(op,bankingAmount,recipient);
                return;
            }
            if (jobs.Ledger.BankWritePending)
                return;
            bool accepted = jobs.Ledger.BeginBank(jobs.Account,op,bankingAmount,0,null,success =>
                bankingMessage = success ? L("Transaction complete","Transação concluída")
                    : L("Transaction declined","Transação recusada"));
            bankingMessage = accepted ? L("Saving transaction…","Salvando transação…")
                : L("Transaction declined","Transação recusada");
        }

        private float nextPropertyCheck;
        private void UpdatePropertyBilling()
        {
            if (!session.Online && jobs.AtualizarPremiosPendentes())
                effects.Play(CostaEffects.Cue.Reward);
            float now = Time.unscaledTime;
            if (now<nextPropertyCheck || session.Online || jobs.Ledger.BankWritePending) return;
            nextPropertyCheck=now+30;
            if(jobs.DailyPropertyCost>0 && jobs.Ledger.PropertyBilling(jobs.Account,jobs.DailyPropertyCost,CostaJobs.BankDay))
                bankingMessage=L("Property fee paid","Taxa de imóvel paga");
        }

        private void BuildAtms()
        {
            foreach (Vector3 p in CostaSession.Terminals)
            {
                Color shell = new(.15f,.29f,.31f);
                harbor.Box("ATM pedestal",p+new Vector3(0,.60f,.78f),new(.81f,1.20f,.49f),shell,true);
                harbor.Box("ATM screen",p+new Vector3(0,1.13f,.51f),new(.51f,.33f,.057f),new(.30f,.61f,.59f));
                harbor.Box("ATM keypad",p+new Vector3(0,.86f,.47f),new(.23f,.082f,.11f),new(.52f,.54f,.55f));
                harbor.Sign("BANCO",p+new Vector3(0,1.47f,.70f),.087f,new(.83f,.93f,.83f));
            }
        }
    }
}
