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
        private string capituloDoHack;
        private int etapaDoHack;

        private bool TentarHackDaCampanha()
        {
            var capitulo = CampanhaAtual?.Current(CampaignProgress);
            int etapa = session.Online ? session.CampaignAuthorityView?.stage ?? -1 : campaignRunner.EtapaEmExecucao;
            if (car != null || CurrentSeat >= 0 || CurrentLift >= 0 || etapa < 0 || capitulo?.stages == null ||
                etapa >= capitulo.stages.Length || !capitulo.stages[etapa].terminal ||
                !CostaCampaign.StagePoint(capitulo, capitulo.stages[etapa], out Vector3 ponto) ||
                (player.transform.position - ponto).sqrMagnitude > 1.25f * 1.25f)
                return false;

            capituloDoHack = capitulo.id;
            etapaDoHack = etapa;
            hackDaCampanha = new CostaHackingMinigame(capituloDoHack, etapaDoHack);
            SetCursor(false);
            return true;
        }

        private bool AtualizarHackDaCampanha()
        {
            if (hackDaCampanha == null) return false;
            var capitulo = CampanhaAtual?.Current(CampaignProgress);
            var autoridade = session.Online ? session.CampaignAuthorityView : null;
            int etapa = session.Online ? autoridade?.stage ?? -1 : campaignRunner.EtapaEmExecucao;
            if (capitulo?.id != capituloDoHack || etapa != etapaDoHack || inMenu ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                CancelarHackDaCampanha();
                return true;
            }
            hackDaCampanha.Atualizar();
            int codigo = hackDaCampanha.Resultado;
            if (codigo == 0) return true;
            CancelarHackDaCampanha();
            if (session.Online)
                session.CampaignAuthorityUse(autoridade, codigo);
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
