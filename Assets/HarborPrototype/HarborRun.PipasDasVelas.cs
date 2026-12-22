using UnityEngine;
using static CostaLivre.CostaText;
using Pipa = CostaLivre.CostaPipasDasVelas;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static readonly Vector3 PontoDasPipas = new(74.5f, 0f, 14.4f);
        private Pipa pipasDasVelas;
        private CostaLedger.Account contaDaPipa;
        private int slotDaPipa;
        private Transform modeloDaPipa;
        private Transform linhaDaPipa;
        private GUIStyle rotuloDaPipa;
        private string textoDaPipa;
        private bool portuguesDaPipa;
        private static readonly Color MentaDaPipa = new(.34f, .93f, .76f);

        private void MontarPlacaDasPipas()
        {
            Vector3 p = PontoDasPipas + new Vector3(.85f, 0f, -.65f);
            harbor.Part(transform, PrimitiveType.Cube, "Suporte das Pipas", p + Vector3.up * .60f,
                new(.09f, 1.2f, .09f), new Color(.18f, .25f, .28f));
            harbor.Part(transform, PrimitiveType.Cube, "Placa das Pipas", p + Vector3.up * 1.12f,
                new(1.15f, .40f, .09f), new Color(.08f, .25f, .28f));
            harbor.Sign("PIPAS DA PRAIA", p + new Vector3(0f, 1.12f, .05f), .076f,
                new Color(.96f, .91f, .72f), yaw: 180f);
        }

        private bool ContextoDasPipas => Lazer22Livre && LazerExclusivoDisponivel(LazerAtividade.Pipas) && !AberturaAtiva && !UsandoPlanoSolo && !photoActive &&
            cinematics?.Active != true && car == null && !EstouNaLancha && !usandoJet && !Sliding && !BecoAtivo &&
            !EventoSantaLuzAtivo && !circuitoDoMorro31.Ativo && !boliche22.Ativo && !ceu22.Ativo && copaDaMare == null &&
            !pursuit && wantedLevel == 0 && !trocandoSlot && !worldLoadFailed && jobs?.Account != null;

        private static bool PertoDasPipas(Vector3 p, float alcance) =>
            Mathf.Abs(p.y - PontoDasPipas.y) <= 1.4f &&
            (new Vector2(p.x - PontoDasPipas.x, p.z - PontoDasPipas.z)).sqrMagnitude <= alcance * alcance;

        private bool UsarPipas()
        {
            if (!ContextoDasPipas) return false;
            if (pipasDasVelas.Ativa)
            {
                if (!PertoDasPipas(player.transform.position, 3.1f))
                {
                    EncerrarPipas();
                    return false;
                }
                if (pipasDasVelas.VooLivre && crouching)
                {
                    EncerrarPipas();
                    ShowWorldNotice(L("Kite reeled in.", "Pipa recolhida."));
                    return true;
                }
                ResponderPipa(pipasDasVelas.Puxar());
                return true;
            }
            if (!grounded || !PertoDasPipas(player.transform.position, 1.75f)) return false;
            contaDaPipa = jobs.Account;
            slotDaPipa = CostaSlots.Atual;
            pipasDasVelas.Iniciar(vooLivre: crouching);
            AtualizarTextoDaPipa();
            if (modeloDaPipa == null) MontarModeloDaPipa();
            modeloDaPipa.gameObject.SetActive(true);
            linhaDaPipa.gameObject.SetActive(true);
            PosicionarPipa();
            ShowWorldNotice(pipasDasVelas.VooLivre
                ? L("Free flight · Stand up to change altitude, crouch to reel in.",
                    "Voo livre · Em pé, mude a altura; agache para recolher.")
                : L("Kite flying · Pull when the needle crosses the bright band.",
                    "Pipas da Praia · Puxe quando o cursor passar pela faixa clara."));
            return true;
        }

        private string DicaPipas(Vector3 local, string usar)
        {
            // A dica de puxar permanece visível enquanto a pipa estiver ativa;
            // só a de começar depende da posição e de estar no chão.
            bool ativa = pipasDasVelas.Ativa;
            if ((!ativa && (!grounded || !PertoDasPipas(local, 1.75f))) || !ContextoDasPipas) return "";
            string acao = ativa
                ? pipasDasVelas.VooLivre
                    ? crouching ? L("Reel in kite", "Recolher pipa") : L("Change kite altitude", "Mudar altura da pipa")
                    : L("Pull kite line", "Puxar a linha")
                : crouching ? L("Free kite flight", "Voo livre de pipa") :
                    L("Fly a kite · Crouch for free flight", "Soltar pipa · Agache para voo livre");
            return textoConducao.Acao(usar, acao);
        }

        private void AtualizarPipas()
        {
            if (!pipasDasVelas.Ativa) return;
            if (!ReferenceEquals(contaDaPipa, jobs?.Account) || slotDaPipa != CostaSlots.Atual)
            { EncerrarPipas(); return; }
            if ((inMenu && pauseMenu) || photoActive || pausedForFocus || aplicativoSuspenso || overlay == FieldOverlay.Map) return;
            if (!ContextoDasPipas || !PertoDasPipas(player.transform.position, 3.1f))
            {
                bool saiu = ContextoDasPipas;
                EncerrarPipas();
                if (saiu) ShowWorldNotice(L("Kite grounded · Stay near the sign.", "Pipa recolhida · Fique perto da placa."));
                return;
            }
            ResponderPipa(pipasDasVelas.Avancar(Time.deltaTime));
            if (pipasDasVelas.Ativa) PosicionarPipa();
        }

        private void ResponderPipa(Pipa.Resultado resultado)
        {
            if (resultado == Pipa.Resultado.Nenhum) return;
            if (resultado is Pipa.Resultado.Perfeita or Pipa.Resultado.Boa)
                effects?.Play(resultado == Pipa.Resultado.Perfeita ? CostaEffects.Cue.Discovery : CostaEffects.Cue.Lock, .35f);
            AtualizarTextoDaPipa();
            if (!pipasDasVelas.Terminou) return;
            int pontos = pipasDasVelas.Pontos;
            int premio = pipasDasVelas.Premio;
            EncerrarPipas();
            if (premio > 0)
                TryRewardWorldActivity(premio, L($"Kite flying · {pontos}/30 · +{Money(premio)}",
                    $"Pipas da Praia · {pontos}/30 · +{Money(premio)}"));
            else ShowWorldNotice(L($"Kite flying · {pontos}/30. Try again!",
                $"Pipas da Praia · {pontos}/30. Tente de novo!"));
        }

        private void EncerrarPipas()
        {
            pipasDasVelas.Cancelar();
            contaDaPipa = null;
            if (modeloDaPipa != null) modeloDaPipa.gameObject.SetActive(false);
            if (linhaDaPipa != null) linhaDaPipa.gameObject.SetActive(false);
        }

        private void MontarModeloDaPipa()
        {
            modeloDaPipa = new GameObject("Pipa das Velas").transform;
            modeloDaPipa.SetParent(transform, false);
            var vela = harbor.Part(modeloDaPipa, PrimitiveType.Cube, "Vela da pipa", Vector3.zero,
                new(.27f, .27f, .014f), MentaDaPipa);
            vela.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            harbor.Part(modeloDaPipa, PrimitiveType.Cube, "Vareta da pipa", Vector3.zero,
                new(.018f, .38f, .023f), new Color(.10f, .23f, .25f));
            var rabiola = harbor.Part(modeloDaPipa, PrimitiveType.Cube, "Rabiola da pipa", new(-.04f, -.32f, 0f),
                new(.026f, .29f, .022f), new Color(.98f, .54f, .24f));
            rabiola.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            linhaDaPipa = harbor.Part(transform, PrimitiveType.Cube, "Linha da pipa", Vector3.zero,
                Vector3.one * .018f, new Color(.63f, .75f, .72f)).transform;
        }

        private void PosicionarPipa()
        {
            float fase = Mathf.Max(0f, pipasDasVelas.Ponteiro);
            Vector3 ponta = PontoDasPipas + new Vector3(Mathf.Sin(fase * 8f + pipasDasVelas.Rajadas) * 1.4f,
                2.8f + pipasDasVelas.Pontos * .072f + fase * .75f, -6.6f);
            float rolamento = 16f * Mathf.Sin(fase * 8f);
            if (pipasDasVelas.VooLivre)
            {
                float onda = Mathf.Sin(pipasDasVelas.FaseDoVoo * 2f * Mathf.PI);
                ponta = PontoDasPipas + new Vector3(onda * 1.35f, 2.85f + pipasDasVelas.AlturaNoVoo * 1.65f + .12f * onda, -6.6f);
                rolamento = onda * 12f;
            }
            modeloDaPipa.SetPositionAndRotation(ponta, Quaternion.Euler(-16f, 0f, rolamento));
            Vector3 mao = player.transform.position + Vector3.up * 1.18f;
            Vector3 dir = ponta - mao;
            linhaDaPipa.SetPositionAndRotation(mao + dir * .5f, Quaternion.FromToRotation(Vector3.up, dir.normalized));
            linhaDaPipa.localScale = new Vector3(.015f, dir.magnitude, .015f);
        }

        private void AtualizarTextoDaPipa()
        {
            portuguesDaPipa = Portuguese;
            if (pipasDasVelas.VooLivre)
            {
                textoDaPipa = L($"Free flight · Altitude {pipasDasVelas.AlturaEscolhida + 1}/3",
                    $"Voo livre · Altura {pipasDasVelas.AlturaEscolhida + 1}/3");
                return;
            }
            int proxima = Mathf.Min(Pipa.Total, pipasDasVelas.Rajadas + 1);
            string ult = pipasDasVelas.Ultima switch
            {
                Pipa.Resultado.Perfeita => L("Perfect!", "Perfeita!"),
                Pipa.Resultado.Boa => L("Good!", "Boa!"),
                Pipa.Resultado.Erro => L("Missed", "Errou"),
                _ => L("Time the pull", "Acerte o tempo")
            };
            textoDaPipa = L($"Gust {proxima}/{Pipa.Total}   ·   {pipasDasVelas.Pontos} pts   ·   {ult}",
                $"Rajada {proxima}/{Pipa.Total}   ·   {pipasDasVelas.Pontos} pts   ·   {ult}");
        }

        private void DesenharPipas()
        {
            if (!pipasDasVelas.Ativa || !ContextoDasPipas) return;
            if (portuguesDaPipa != Portuguese) AtualizarTextoDaPipa();
            Rect tela = Screen.safeArea;
            float escala = Mathf.Clamp(Mathf.Min(tela.width / 870f, tela.height / 480f), .68f, 1.32f);
            float largura = 242f * escala;
            var caixa = new Rect(tela.center.x - largura * .5f, Screen.height - tela.yMax + tela.height * .13f,
                largura, 47f * escala);
            if (CostaUi.DicasDeToque && !touch.EspacoLivreParaGuia(caixa, false, false))
            {
                float original = caixa.y;
                for (int i = 1; i <= 4 && !touch.EspacoLivreParaGuia(caixa, false, false); ++i)
                    caixa.y = original + 49f * escala * i;
                if (caixa.yMax > Screen.height - tela.yMin || !touch.EspacoLivreParaGuia(caixa, false, false))
                    caixa.y = original; // O desenho nunca consome o toque; o medidor precisa continuar legível.
            }
            var grafico = new Rect(caixa.x + 12f * escala, caixa.y + 28f * escala, largura - 24f * escala, 8f * escala);
            rotuloDaPipa ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            rotuloDaPipa.fontSize = Mathf.RoundToInt(13f * escala);
            var cor = GUI.color;
            GUI.color = Color.white;
            Bloco(caixa, new(.026f, .08f, .10f, .90f));
            GUI.Label(new Rect(caixa.x, caixa.y + 2f * escala, caixa.width, 25f * escala), textoDaPipa, rotuloDaPipa);
            float ponteiro = pipasDasVelas.Ponteiro;
            if (pipasDasVelas.VooLivre)
            {
                Bloco(grafico, new(.23f, .32f, .34f, 1f));
                Bloco(new Rect(grafico.x, grafico.y, grafico.width * (.20f + pipasDasVelas.AlturaNoVoo * .40f),
                    grafico.height), MentaDaPipa);
            }
            else if (ponteiro < 0f)
                GUI.Label(new Rect(grafico.x, caixa.y + 27f * escala, grafico.width, 18f * escala),
                    L("Wait for the next gust", "Aguarde a próxima rajada"), rotuloDaPipa);
            else
            {
                Bloco(grafico, new(.23f, .32f, .34f, 1f));
                float faixa = pipasDasVelas.Janela * grafico.width;
                float alvo = grafico.x + pipasDasVelas.Centro * grafico.width;
                Bloco(new Rect(alvo - faixa, grafico.y, faixa * 2f, grafico.height), MentaDaPipa);
                if (ponteiro >= 0f)
                {
                    float x = grafico.x + Mathf.Clamp01(ponteiro) * grafico.width;
                    Bloco(new Rect(x - escala, grafico.y - 2f * escala, 2f * escala, grafico.height + 4f * escala), Color.white);
                }
            }
            GUI.color = cor;

            static void Bloco(Rect r, Color c) => GUI.DrawTexture(r, Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0, c, 0, 2f);
        }
    }
}
