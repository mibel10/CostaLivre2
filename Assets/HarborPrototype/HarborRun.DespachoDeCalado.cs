using System;
using UnityEngine;
using static CostaLivre.CostaText;
using Despacho = CostaLivre.CostaDespachoDeCalado;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly Despacho despachoDeCalado = new();
        private CostaLedger.Account contaDoDespacho;
        private int slotDoDespacho;
        private Transform patioDoDespacho;
        private readonly Transform[] caixasDoDespacho = new Transform[Despacho.Caixas];
        private readonly Transform[] muretasDoDespacho = new Transform[Despacho.Caixas];
        private readonly Transform[] vagasDoDespacho = new Transform[Despacho.Caixas];
        private readonly Transform[,] rotulosDeCaixaDespacho = new Transform[Despacho.Caixas, 4];
        private readonly Transform[] rotulosDeVagaDespacho = new Transform[Despacho.Caixas];
        private Func<int, bool> celulaDoDespachoLivre, pagarDespacho;
        private string textoDoDespacho;
        private bool portuguesDoDespacho;
        private static readonly string[] LetrasDoDespacho = { "A", "B", "C" };
        private static readonly Color[] CoresDoDespacho =
        {
            new(.77f, .37f, .23f), new(.27f, .61f, .59f), new(.74f, .61f, .27f)
        };
        private const float EspacoDespacho = 1.15f;
        private static readonly Vector3 BalcaoDoDespacho = new(24.2f, .025f, CostaCity.PatioTerminalCalado.yMin + 2.45f);
        private static readonly Vector3 OrigemDoDespacho = new(26.9f, .025f, CostaCity.PatioTerminalCalado.yMin + .29f);
        private static Vector3 PontoDoDespacho(int cel) =>
            OrigemDoDespacho + new Vector3(cel % Despacho.Largura * EspacoDespacho, 0f, cel / Despacho.Largura * EspacoDespacho);
        private bool ContextoDoDespacho => Lazer22Livre && LazerExclusivoDisponivel(LazerAtividade.Despacho) && !AberturaAtiva && !UsandoPlanoSolo && !photoActive &&
            cinematics?.Active != true && car == null && !usandoJet && !BecoAtivo && !EventoSantaLuzAtivo &&
            !circuitoDoMorro31.Ativo && !mototaxiDaMare.Ativo && !pipasDasVelas.Ativa && !bandejaDoMorro.Ativa &&
            !mostrandoRegata && !boliche22.Ativo && !ceu22.Ativo && copaDaMare == null && !pursuit &&
            wantedLevel == 0 && !trocandoSlot && !worldLoadFailed && jobs?.Account != null && !carrilhaoDaBrisa.Ativo;

        private void MontarPlacaDoDespacho()
        {
            Vector3 p = BalcaoDoDespacho + new Vector3(-.73f, 1.18f, .58f);
            harbor.Part(transform, PrimitiveType.Cube, "Poste do Despacho", p - Vector3.up * .49f,
                new(.10f, .98f, .10f), new Color(.18f, .23f, .23f));
            harbor.Part(transform, PrimitiveType.Cube, "Placa do Despacho", p,
                new(1.95f, .42f, .08f), new Color(.09f, .27f, .30f));
            harbor.Sign("DESPACHO DE CALADO", p - Vector3.forward * .047f, .087f, new Color(.94f, .87f, .69f));
        }

        private void MontarPatioDoDespacho()
        {
            if (patioDoDespacho != null) return;
            patioDoDespacho = new GameObject("Despacho de Calado").transform;
            patioDoDespacho.SetParent(transform, false);
            for (int i = 0; i <= Despacho.Largura; ++i)
            {
                var p = OrigemDoDespacho + new Vector3((i - .5f) * EspacoDespacho, .009f, EspacoDespacho * 1.5f);
                harbor.Part(patioDoDespacho, PrimitiveType.Cube, "Traço vertical do pátio", p,
                    new(.033f, .01f, EspacoDespacho * Despacho.Fundo), new Color(.73f, .68f, .51f));
            }
            for (int i = 0; i <= Despacho.Fundo; ++i)
            {
                var p = OrigemDoDespacho + new Vector3(EspacoDespacho * 2.5f, .009f, (i - .5f) * EspacoDespacho);
                harbor.Part(patioDoDespacho, PrimitiveType.Cube, "Traço horizontal do pátio", p,
                    new(EspacoDespacho * Despacho.Largura, .01f, .033f), new Color(.73f, .68f, .51f));
            }
            for (int i = 0; i < Despacho.Caixas; ++i)
            {
                Color cor = CoresDoDespacho[i];
                caixasDoDespacho[i] = harbor.Part(patioDoDespacho, PrimitiveType.Cube, "Caixa " + LetrasDoDespacho[i],
                    Vector3.zero, new(.73f, .69f, .73f), cor, solid: true).transform;
                muretasDoDespacho[i] = harbor.Part(patioDoDespacho, PrimitiveType.Cube, "Pilarete industrial",
                    Vector3.zero, new(.51f, .66f, .51f), new Color(.31f, .34f, .31f), solid: true).transform;
                vagasDoDespacho[i] = harbor.Part(patioDoDespacho, PrimitiveType.Cube, "Vaga da caixa " + LetrasDoDespacho[i],
                    Vector3.zero, new(.85f, .019f, .85f), Color.Lerp(cor, Color.white, .27f)).transform;

                // Letras sobre as faces e a vaga também funcionam sem distinguir cor.
                for (int lado = 0; lado < 4; ++lado)
                {
                    var texto = harbor.Sign(LetrasDoDespacho[i], BalcaoDoDespacho, .145f,
                        new Color(.98f, .97f, .89f), 90f * lado);
                    if (texto == null) continue;
                    texto.transform.SetParent(patioDoDespacho, true);
                    rotulosDeCaixaDespacho[i, lado] = texto.transform;
                }
                var marca = harbor.Sign(LetrasDoDespacho[i], BalcaoDoDespacho, .21f, new Color(.07f, .13f, .16f));
                if (marca != null)
                {
                    marca.transform.SetParent(patioDoDespacho, true);
                    rotulosDeVagaDespacho[i] = marca.transform;
                }
            }
            patioDoDespacho.gameObject.SetActive(false);
        }

        private void PosicionarCaixaDoDespacho(int caixa)
        {
            Vector3 p = PontoDoDespacho(despachoDeCalado.Posicao(caixa)) + Vector3.up * .345f;
            caixasDoDespacho[caixa].position = p;
            for (int lado = 0; lado < 4; ++lado)
            {
                var rotulo = rotulosDeCaixaDespacho[caixa, lado];
                if (rotulo == null) continue;
                Quaternion giro = Quaternion.Euler(0f, 90f * lado, 0f);
                rotulo.SetPositionAndRotation(p + Vector3.up * .066f + giro * Vector3.back * .374f, giro);
            }
        }

        private void PosicionarPatioDoDespacho()
        {
            int n = despachoDeCalado.Nivel;
            for (int i = 0; i < Despacho.Caixas; ++i)
            {
                PosicionarCaixaDoDespacho(i);
                muretasDoDespacho[i].position = PontoDoDespacho(Despacho.Mureta(n, i)) + Vector3.up * .33f;
                vagasDoDespacho[i].position = PontoDoDespacho(Despacho.Alvo(n, i)) + Vector3.up * .025f;
                if (rotulosDeVagaDespacho[i] != null)
                    rotulosDeVagaDespacho[i].SetPositionAndRotation(vagasDoDespacho[i].position + Vector3.up * .018f,
                        Quaternion.Euler(90f, 0f, 0f));
            }
        }

        private bool CelulaDoDespachoLivre(int cel)
        {
            // Inclui folga sobre a base; nunca encostar a nova caixa no
            // próprio chão nem materializar sobre veículo, NPC ou jogador.
            Vector3 centro = PontoDoDespacho(cel) + Vector3.up * .40f;
            return !Physics.CheckBox(centro, new Vector3(.38f, .32f, .38f), Quaternion.identity,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private bool PodeMontarDespacho(int nivel)
        {
            for (int i = 0; i < Despacho.Caixas; ++i)
                if (!CelulaDoDespachoLivre(Despacho.Comeco(nivel, i)) || !CelulaDoDespachoLivre(Despacho.Mureta(nivel, i)))
                    return false;
            return true;
        }

        private static bool NaMesaDoDespacho(Vector3 p) => (p - BalcaoDoDespacho).sqrMagnitude <= 1.31f * 1.31f;
        private bool CaixaDoDespachoPerto(Vector3 p, out int caixa, out Despacho.Direcao dir)
        {
            caixa = -1; dir = default;
            if (despachoDeCalado.Estado != Despacho.Fase.Manobra) return false;
            float melhor = 1.09f * 1.09f;
            for (int i = 0; i < Despacho.Caixas; ++i)
            {
                Vector3 d = PontoDoDespacho(despachoDeCalado.Posicao(i)) - p;
                float x = Mathf.Abs(d.x), z = Mathf.Abs(d.z), d2 = d.x * d.x + d.z * d.z;
                if (Mathf.Abs(d.y) > .67f || d2 > melhor || d2 < .56f * .56f ||
                    Mathf.Min(x, z) > Mathf.Max(x, z) * .58f) continue;
                melhor = d2;
                caixa = i;
                dir = x > z ? d.x > 0 ? Despacho.Direcao.Leste : Despacho.Direcao.Oeste
                    : d.z > 0 ? Despacho.Direcao.Norte : Despacho.Direcao.Sul;
            }
            return caixa >= 0;
        }

        private string DicaDespacho(Vector3 p, string usar)
        {
            if ((p - BalcaoDoDespacho).sqrMagnitude > 11f * 11f || !ContextoDoDespacho ||
                !grounded || Sliding || rollClock > 0f) return "";
            if (NaMesaDoDespacho(p))
            {
                string acao = despachoDeCalado.Estado switch
                {
                    Despacho.Fase.Mesa => L("Open next dispatch", "Abrir próximo lote"),
                    Despacho.Fase.Premio => L("Collect dispatch reward", "Receber recompensa"),
                    Despacho.Fase.Manobra when despachoDeCalado.PodeDesfazer => L("Undo last push", "Desfazer último empurrão"),
                    Despacho.Fase.Manobra => L("Leave dispatch", "Encerrar despacho"),
                    _ => L("Start dispatch puzzle", "Começar despacho de caixas")
                };
                return textoConducao.Acao(usar, acao);
            }
            return CaixaDoDespachoPerto(p, out int caixa, out _) ? textoConducao.Acao(usar,
                L($"Push crate {LetrasDoDespacho[caixa]}", $"Empurrar caixa {LetrasDoDespacho[caixa]}")) : "";
        }

        private bool UsarDespacho()
        {
            var p = player.transform.position;
            if ((p - BalcaoDoDespacho).sqrMagnitude > 11f * 11f || !ContextoDoDespacho ||
                !grounded || Sliding || rollClock > 0f) return false;
            if (!NaMesaDoDespacho(p))
            {
                if (!CaixaDoDespachoPerto(p, out int caixa, out var dir)) return false;
                Physics.SyncTransforms();
                if (despachoDeCalado.Empurrar(caixa, dir, celulaDoDespachoLivre ??= CelulaDoDespachoLivre))
                {
                    PosicionarCaixaDoDespacho(caixa);
                    bool completo = despachoDeCalado.Estado != Despacho.Fase.Manobra;
                    effects?.Play(completo ? CostaEffects.Cue.Discovery : CostaEffects.Cue.Wood, .39f);
                    AtualizarTextoDoDespacho();
                    if (completo) ShowWorldNotice(L("Crates matched · Return to the desk.", "Caixas separadas · Volte ao balcão."));
                }
                else ShowWorldNotice(L("No room to push that crate.", "Sem espaço para empurrar essa caixa."));
                return true;
            }
            Physics.SyncTransforms();
            switch (despachoDeCalado.Estado)
            {
                case Despacho.Fase.Inativa:
                    if (!PodeMontarDespacho(0))
                    {
                        ShowWorldNotice(L("The dispatch area is occupied. Try again in a moment.",
                            "A área de despacho está ocupada. Tente de novo quando liberar."));
                        return true;
                    }
                    contaDoDespacho = jobs.Account;
                    slotDoDespacho = CostaSlots.Atual;
                    despachoDeCalado.Iniciar();
                    MontarPatioDoDespacho();
                    PosicionarPatioDoDespacho();
                    patioDoDespacho.gameObject.SetActive(true);
                    ShowWorldNotice(L("Walk behind each crate and push it onto its matching letter.",
                        "Vá atrás de cada caixa e empurre até a vaga com a mesma letra."));
                    break;
                case Despacho.Fase.Mesa:
                    patioDoDespacho.gameObject.SetActive(false);
                    if (PodeMontarDespacho(despachoDeCalado.Nivel + 1))
                    {
                        despachoDeCalado.Proximo();
                        PosicionarPatioDoDespacho();
                    }
                    else ShowWorldNotice(L("Waiting for the next lot to clear.", "Espere a área do próximo lote liberar."));
                    patioDoDespacho.gameObject.SetActive(true);
                    break;
                case Despacho.Fase.Premio:
                    if (despachoDeCalado.Creditar(pagarDespacho ??= GuardarDespacho)) EncerrarDespacho();
                    break;
                default:
                    if (!despachoDeCalado.PodeDesfazer) EncerrarDespacho();
                    else if (despachoDeCalado.Desfazer(celulaDoDespachoLivre ??= CelulaDoDespachoLivre)) PosicionarPatioDoDespacho();
                    else ShowWorldNotice(L("The original spot is occupied.", "O lugar anterior está ocupado."));
                    break;
            }
            AtualizarTextoDoDespacho();
            return true;
        }

        private bool GuardarDespacho(int valor)
        {
            string medalha = despachoDeCalado.Acoes <= Despacho.Otimo ? L("Gold", "Ouro") :
                despachoDeCalado.Acoes <= Despacho.Otimo + 8 ? L("Silver", "Prata") : L("Bronze", "Bronze");
            return TryRewardWorldActivity(valor,
                L($"Dispatch complete · {medalha} · +{Money(valor)}", $"Despacho concluído · {medalha} · +{Money(valor)}"));
        }

        private void AtualizarTextoDoDespacho()
        {
            portuguesDoDespacho = Portuguese;
            int n = despachoDeCalado.Nivel + 1, acoes = despachoDeCalado.Acoes;
            textoDoDespacho = despachoDeCalado.Estado switch
            {
                Despacho.Fase.Manobra => L($"Dispatch · Lot {n}/{Despacho.Total} · {acoes} moves", $"Despacho · Lote {n}/{Despacho.Total} · {acoes} movimentos"),
                Despacho.Fase.Mesa => L($"Next lot at the desk · {acoes} moves", $"Próximo lote no balcão · {acoes} movimentos"),
                Despacho.Fase.Premio => L($"Claim at the desk · {acoes} moves", $"Retire o prêmio no balcão · {acoes} movimentos"),
                _ => ""
            };
        }

        private string StatusDoDespacho()
        {
            if (portuguesDoDespacho != Portuguese) AtualizarTextoDoDespacho();
            return textoDoDespacho;
        }

        private void AtualizarDespacho()
        {
            if (!despachoDeCalado.Ativo) return;
            if (trocandoSlot || worldLoading || blockingWorldLoad || !enteredRun ||
                !ReferenceEquals(contaDoDespacho, jobs?.Account) || slotDoDespacho != CostaSlots.Atual)
            { EncerrarDespacho(); return; }
            if ((inMenu && pauseMenu) || photoActive || pausedForFocus || aplicativoSuspenso || overlay == FieldOverlay.Map)
                return;
            if (!ContextoDoDespacho || (player.transform.position - BalcaoDoDespacho).sqrMagnitude > 13f * 13f)
                EncerrarDespacho();
        }

        private void EncerrarDespacho()
        {
            despachoDeCalado.Encerrar();
            contaDoDespacho = null;
            if (patioDoDespacho != null) patioDoDespacho.gameObject.SetActive(false);
        }
    }
}
