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
        private string[] sinal;
        private bool foraDeSintonia;
        private GUIStyle radioTitulo, radioTexto, radioBotao;
        internal int Resultado { get; private set; }
        internal bool Radio { get; }

        internal CostaHackingMinigame(string capitulo, int etapa, string execucao = null)
        {
            Radio = CostaCampaignExecution.RadioDoGrandeGolpe(capitulo, etapa);
            esperado = Radio ? CostaCampaignExecution.SequenciaDoRadio(execucao) : Codigo(capitulo, etapa);
            if (Radio) sinal = new[] { "▲", "●", "◆", "■" };
        }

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
            if (!Radio && Resultado == 0 && Time.unscaledTime - inicio >= 12f) Resultado = -1;
            var teclado = Keyboard.current;
            var controle = CostaUi.MenuPad;
            if (teclado?.digit1Key.wasPressedThisFrame == true || controle?.dpad.up.wasPressedThisFrame == true) Digitar(1);
            if (teclado?.digit2Key.wasPressedThisFrame == true || controle?.dpad.right.wasPressedThisFrame == true) Digitar(2);
            if (teclado?.digit3Key.wasPressedThisFrame == true || controle?.dpad.down.wasPressedThisFrame == true) Digitar(3);
            if (teclado?.digit4Key.wasPressedThisFrame == true || controle?.dpad.left.wasPressedThisFrame == true) Digitar(4);
        }

        private void Digitar(int no)
        {
            if (Resultado != 0 || !Radio && Time.unscaledTime < inicio + 2f) return;
            if (Radio)
            {
                int divisor = entradas switch { 0 => 1000, 1 => 100, 2 => 10, _ => 1 };
                foraDeSintonia = (esperado / divisor) % 10 != no;
                if (foraDeSintonia)
                {
                    entradas = digitado = 0;
                    return;
                }
            }
            digitado = digitado * 10 + no;
            if (++entradas == 4) Resultado = digitado;
        }

        internal void Desenhar()
        {
            if (Radio) { DesenharRadio(); return; }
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
        private void DesenharRadio()
        {
            Rect segura = SafeAreaFitter.AreaDaTela;
            const float largura = 486f, altura = 234f;
            float escala = Mathf.Min(1.65f, Mathf.Min((segura.width - 16f) / largura, (segura.height - 16f) / altura));
            if (escala <= 0f) return;
            Matrix4x4 anterior = GUI.matrix;
            Color cor = GUI.color;
            GUI.matrix = Matrix4x4.TRS(new Vector3(segura.center.x - largura * escala * .5f,
                Screen.height - segura.center.y - altura * escala * .5f, 0), Quaternion.identity, new(escala, escala, 1f));
            if (radioTitulo == null)
            {
                radioTitulo = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold };
                radioTitulo.normal.textColor = Color.white;
                radioTexto = new GUIStyle(radioTitulo) { fontSize = 16, fontStyle = FontStyle.Normal };
                radioBotao = new GUIStyle(GUI.skin.button) { fontSize = 16, fontStyle = FontStyle.Bold };
            }
            if (Event.current.type == EventType.Repaint)
            {
                GUI.color = new(.035f, .094f, .125f, .99f);
                GUI.DrawTexture(new Rect(0, 0, largura, altura), Texture2D.whiteTexture);
                GUI.color = new(.34f, .91f, .78f);
                GUI.DrawTexture(new Rect(0, 0, largura, 3), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(17, 13, 452, 36), L("BIG SCORE · CREW RADIO", "GRANDE GOLPE · RÁDIO DA EQUIPE"), radioTitulo);
                GUI.Label(new Rect(17, 50, 452, 30), L("Match Duda’s four signals.", "Combine os quatro sinais de Duda."), radioTexto);
                for (int i = 0; i < 4; i++)
                {
                    int divisor = i switch { 0 => 1000, 1 => 100, 2 => 10, _ => 1 };
                    int digito = (esperado / divisor) % 10;
                    GUI.color = i < entradas ? new(.36f, .94f, .80f) : Color.white;
                    GUI.Label(new Rect(20f + i * 68f, 84, 65, 34), $"{digito} · {sinal[digito - 1]}", radioTitulo);
                }
            }
            GUI.color = Color.white;
            for (int i = 1; i <= 4; i++)
                if (CostaUi.Button(new Rect(17 + (i - 1) * 115f, 123, 106, 48),
                    $"{i} · {sinal[i - 1]}", radioBotao, focusId: 0x5A5200 + i)) Digitar(i);
            string status = foraDeSintonia ? L("Not in sync. Try the sequence again.", "Fora de sintonia. Tente a sequência de novo.")
                : L($"{entradas}/4 · 1–4 or ↑ → ↓ ←", $"{entradas}/4 · 1–4 ou ↑ → ↓ ←");
            GUI.Label(new Rect(17, 183, 304, 39), status, radioTexto);
            if (CostaUi.Button(new Rect(333, 183, 128, 39), L("Back", "Voltar"), radioBotao, focusId: 0x5A5210))
                Resultado = -2;
            GUI.color = cor;
            GUI.matrix = anterior;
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
            return !inMenu && overlay == FieldOverlay.None && !pausedForFocus && Application.isFocused &&
                !FalhaDaCampanhaAtiva && car == null && CurrentSeat < 0 && CurrentLift < 0 &&
                !string.IsNullOrEmpty(execucao) && (session.Online
                    ? autoridade.node == capitulo && autoridade.outcome == CostaCampaignExecution.Outcome.Active &&
                        !autoridade.savePending && session.GrupoHistoria >= 0 && session.CenaHistoria == 0
                    : campaignRunner.NoEmExecucao == capitulo) &&
                CostaCampaignExecution.TerminalAoAlcance(no, etapa, player.transform.position, abrindo);
        }

        private bool TentarHackDaCampanha()
        {
            if (!TerminalDisponivel(true, out capituloDoHack, out etapaDoHack, out execucaoDoHack)) return false;
            if (CostaCampaignExecution.RadioDoGrandeGolpe(capituloDoHack, etapaDoHack) && !PodeOperarRadioDoGolpe())
            {
                ShowWorldNotice(L("The crew’s radio operator handles this stage.",
                    "Quem está no rádio da equipe faz esta etapa."));
                return true;
            }
            hackOnline = session.Online;
            hackDaCampanha = new CostaHackingMinigame(capituloDoHack, etapaDoHack, execucaoDoHack);
            SetCursor(false);
            return true;
        }

        private bool PodeOperarRadioDoGolpe() => !session.Online || session.GrupoHistoria < 2 ||
            (session.ResponsavelHistoria > 0 && session.Local?.id == session.ResponsavelHistoria);

        private bool AtualizarHackDaCampanha()
        {
            if (hackDaCampanha == null) return false;
            // Uma pausa, reconexão ou repetição pode preservar o índice da etapa,
            // mas não autoriza entregar o resultado antigo em outra execução.
            if (session.Online != hackOnline ||
                !TerminalDisponivel(false, out var capitulo, out var etapa, out var execucao) ||
                execucao != execucaoDoHack || capitulo != capituloDoHack || etapa != etapaDoHack ||
                (hackDaCampanha.Radio && !PodeOperarRadioDoGolpe()) ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                CostaUi.MenuPad?.buttonEast.wasPressedThisFrame == true)
            {
                CancelarHackDaCampanha();
                return true;
            }
            bool radio = hackDaCampanha.Radio;
            if (radio) CostaUi.Update(false, confirmTouchOnRelease: true, scope: 15005, permitirTeclado: true);
            hackDaCampanha.Atualizar();
            int codigo = hackDaCampanha.Resultado;
            if (codigo == 0) return true;
            CancelarHackDaCampanha();
            if (codigo == -2) return true;
            if (session.Online)
                session.CampaignAuthorityUse(session.CampaignAuthorityView, codigo);
            else if (radio)
            {
                if (campaignRunner.ResolverRadioDoGrandeGolpe(player.transform.position, execucaoDoHack, codigo))
                    TrySaveStage(fronteira: true);
            }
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
