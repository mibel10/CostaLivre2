using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaHackingMinigame
    {
        private readonly int esperado;
        private readonly float inicio = Time.unscaledTime;
        private int digitado, entradas;
        internal int Resultado { get; private set; }

        internal CostaHackingMinigame(string capitulo, int etapa) => esperado = Codigo(capitulo, etapa);

        internal static int Codigo(string capitulo, int etapa)
        {
            uint semente = (uint)(etapa + 1);
            foreach (char caractere in capitulo)
                semente = unchecked((semente ^ caractere) * 16777619u);
            return 1111 + (int)(semente & 3) * 1000 + (int)((semente >> 2) & 3) * 100
                + (int)((semente >> 4) & 3) * 10 + (int)((semente >> 6) & 3);
        }

        internal void Atualizar()
        {
            if (Resultado == 0 && Time.unscaledTime - inicio >= 12f) Resultado = -1;
            var teclado = Keyboard.current;
            var controle = CostaUi.MenuPad;
            if (teclado?.digit1Key.wasPressedThisFrame == true || controle?.dpad.up.wasPressedThisFrame == true) Digitar(1);
            if (teclado?.digit2Key.wasPressedThisFrame == true || controle?.dpad.right.wasPressedThisFrame == true) Digitar(2);
            if (teclado?.digit3Key.wasPressedThisFrame == true || controle?.dpad.down.wasPressedThisFrame == true) Digitar(3);
            if (teclado?.digit4Key.wasPressedThisFrame == true || controle?.dpad.left.wasPressedThisFrame == true) Digitar(4);
        }

        private void Digitar(int no)
        {
            if (Resultado != 0 || Time.unscaledTime < inicio + 2f) return;
            digitado = digitado * 10 + no;
            if (++entradas == 4) Resultado = digitado;
        }

        internal void Desenhar()
        {
            float idade = Time.unscaledTime - inicio;
            float largura = Mathf.Min(400f, Screen.width - 24f);
            Rect painel = new((Screen.width - largura) * .5f, (Screen.height - 178f) * .5f, largura, 178f);
            GUI.Box(painel, L("Security terminal", "Terminal de segurança"));
            string texto = idade < 2f ? L($"Memorize the nodes  ·  {esperado}", $"Memorize os nós  ·  {esperado}")
                : L("Repeat the sequence", "Repita a sequência");
            GUI.Label(new Rect(painel.x + 18f, painel.y + 37f, largura - 36f, 23f), texto);
            for (int i = 1; i <= 4; i++)
            {
                float passo = (largura - 32f) * .25f;
                if (GUI.Button(new Rect(painel.x + 16f + (i - 1) * passo, painel.y + 72f, passo - 5f, 40f), i.ToString()))
                    Digitar(i);
            }
            GUI.Label(new Rect(painel.x + 18f, painel.y + 125f, largura - 36f, 24f),
                $"{entradas}/4  ·  {Mathf.Max(0f, 12f - idade):0.0}s");
        }
    }

    public sealed partial class HarborRun
    {
        private CostaHackingMinigame hackDaCampanha;
        private string capituloDoHack, execucaoDoHack;
        private bool hackOnline;
        private int etapaDoHack;

        private bool TerminalDisponivel(bool abrindo, out string capitulo, out int etapa, out string execucao)
        {
            var no = CampanhaAtual?.Current(CampaignProgress);
            var autoridade = session.Online ? session.CampaignAuthorityView : null;
            capitulo = no?.id;
            etapa = session.Online ? autoridade?.stage ?? -1 : campaignRunner?.EtapaEmExecucao ?? -1;
            execucao = session.Online ? autoridade?.runId : campaignRunner?.ExecucaoSolo;
            return !inMenu && !FalhaDaCampanhaAtiva && car == null && CurrentSeat < 0 && CurrentLift < 0 &&
                !string.IsNullOrEmpty(execucao) && (session.Online
                    ? autoridade.node == capitulo && autoridade.outcome == CostaCampaignExecution.Outcome.Active &&
                        session.GrupoHistoria >= 0 && session.CenaHistoria == 0
                    : campaignRunner.NoEmExecucao == capitulo) &&
                CostaCampaignExecution.TerminalAoAlcance(no, etapa, player.transform.position, abrindo);
        }

        private bool TentarHackDaCampanha()
        {
            if (!TerminalDisponivel(true, out capituloDoHack, out etapaDoHack, out execucaoDoHack)) return false;
            hackOnline = session.Online;
            hackDaCampanha = new CostaHackingMinigame(capituloDoHack, etapaDoHack);
            SetCursor(false);
            return true;
        }

        private bool AtualizarHackDaCampanha()
        {
            if (hackDaCampanha == null) return false;
            // Uma pausa, reconexão ou repetição pode preservar o índice da etapa,
            // mas não autoriza entregar o resultado antigo em outra execução.
            if (session.Online != hackOnline ||
                !TerminalDisponivel(false, out var capitulo, out var etapa, out var execucao) ||
                execucao != execucaoDoHack || capitulo != capituloDoHack || etapa != etapaDoHack ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                CostaUi.MenuPad?.buttonEast.wasPressedThisFrame == true)
            {
                CancelarHackDaCampanha();
                return true;
            }
            hackDaCampanha.Atualizar();
            int codigo = hackDaCampanha.Resultado;
            if (codigo == 0) return true;
            CancelarHackDaCampanha();
            if (session.Online)
                session.CampaignAuthorityUse(session.CampaignAuthorityView, codigo);
            else
            {
                bool sucesso = codigo == CostaHackingMinigame.Codigo(capituloDoHack, etapaDoHack);
                if (campaignRunner.ResolverTerminal(player.transform.position, sucesso) && !sucesso)
                    AbrirFalhaDaCampanha();
                else
                    TrySaveStage(fronteira: true);
            }
            return true;
        }

        private void CancelarHackDaCampanha()
        {
            hackDaCampanha = null;
            if (!inMenu && !FalhaDaCampanhaAtiva) SetCursor(true);
        }
    }
}
