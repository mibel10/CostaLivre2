using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private const int TotalRascunhosMissao23 = 4;
        private CostaCriacaoMissoes23 criadorMissao23;
        private CostaWorldBeacon farolMissaoCriada23;
        private int rascunhoMissao23, objetivoSelecionado23, slotMissaoCarregado23 = -1;
        private float avisoMissaoCriadaAte23;
        private string avisoMissaoCriada23 = "";
        private CostaCriacaoMissoes23.Objetivo objetivoNovo23;

        private bool MissaoCriada23Ativa => criadorMissao23?.Ativa == true;
        private bool PodeUsarEditorMissoes23 => ContextoCriativo23 && !CorridaCriada23Ativa && car == null &&
            CurrentSeat < 0 && CurrentLift < 0 && !EstouNaLancha && !Mergulhando &&
            !ceu22.Ativo && !boliche22.Ativo && !usandoJet;

        private static Vector3 LugarDeMissao23(CostaCriacaoMissoes23.Marco m) => new(m.X, m.Y, m.Z);
        private Vector3? PontoMissaoCriada23 => MissaoCriada23Ativa
            ? LugarDeMissao23(criadorMissao23.Alvo) : null;

        private string ChaveRascunho23 =>
            CostaSlots.ChaveProgresso("CriacaoMissao-v1-" + rascunhoMissao23);
        private string LinhaDoMarco23(CostaCriacaoMissoes23.Marco m) => m.Tipo == CostaCriacaoMissoes23.Objetivo.Chegar
            ? L("Reach this point", "Chegar ao ponto")
            : L("Stay here for 3 s", "Ficar no ponto por 3 s");
        private string StatusMissaoCriada23
        {
            get
            {
                if (!MissaoCriada23Ativa) return "";
                var missao = criadorMissao23;
                string linha = $"#{missao.Proximo + 1}/{missao.TotalEmTeste} · {LinhaDoMarco23(missao.Alvo)}";
                if (missao.Alvo.Tipo == CostaCriacaoMissoes23.Objetivo.Observar)
                    linha += $" · {missao.SegundoDeObservacao}/3";
                return missao.LimiteEmTeste == 0 ? linha :
                    linha + $" · {Mathf.Max(0, Mathf.CeilToInt(missao.LimiteEmTeste - missao.Decorrido))}s";
            }
        }

        private void CarregarRascunhoMissao23()
        {
            slotMissaoCarregado23 = CostaSlots.Atual;
            string texto = CostaPreferencias.GetString(ChaveRascunho23);
            if (!CostaCriacaoMissoes23.TentarLer(texto, out criadorMissao23))
            {
                criadorMissao23 = new CostaCriacaoMissoes23();
                if (!string.IsNullOrEmpty(texto))
                    AvisoEditorMissao23(L("Invalid draft ignored. Other drafts are untouched.",
                        "Rascunho inválido ignorado. Os outros não foram alterados."));
            }
            objetivoSelecionado23 = 0;
        }

        private void SalvarRascunhoMissao23()
        {
            CostaPreferencias.SetString(ChaveRascunho23, criadorMissao23.Gravar());
            CostaPreferencias.Save();
        }

        private void AbrirEditorMissoes23()
        {
            if (!PodeUsarEditorMissoes23)
            {
                ShowWorldNotice(L("Mission editor: solo Free Roam, on foot and outside activities.",
                    "Editor de missões: Modo Livre solo, a pé e fora de atividades."));
                return;
            }
            if (criadorMissao23 == null || slotMissaoCarregado23 != CostaSlots.Atual)
                CarregarRascunhoMissao23();
            OpenOverlay(FieldOverlay.Missoes23);
        }

        private void AvisoEditorMissao23(string aviso)
        {
            avisoMissaoCriada23 = aviso;
            avisoMissaoCriadaAte23 = Time.unscaledTime + 6f;
        }

        private void GravarObjetivoDaMissao23()
        {
            var origem = player.transform.position;
            if (!grounded || !TemPisoDeRetomada(origem + Vector3.up * .15f, out var piso) ||
                Mathf.Abs(piso.point.y - origem.y) > .6f || piso.collider.attachedRigidbody != null)
            {
                AvisoEditorMissao23(L("Choose stable ground before recording.", "Pise em chão firme antes de gravar."));
                return;
            }
            var destino = piso.point;
            if (!criadorMissao23.Adicionar(new CostaCriacaoMissoes23.Marco(destino.x, destino.y, destino.z, objetivoNovo23)))
            {
                AvisoEditorMissao23(L("Use another point at least 6 m away, within the world.",
                    "Escolha outro ponto do mapa, a pelo menos 6 m dos anteriores."));
                return;
            }
            objetivoSelecionado23 = criadorMissao23.Quantidade - 1;
            SalvarRascunhoMissao23();
            CloseOverlay();
            ShowWorldNotice(L("Point saved. Move to the next spot and reopen the editor.",
                "Ponto gravado. Vá ao próximo lugar e reabra o editor."));
        }

        private void IniciarMissaoCriada23()
        {
            if (!PodeUsarEditorMissoes23 || !criadorMissao23.Comecar()) return;
            CloseOverlay();
            farolMissaoCriada23 ??= new CostaWorldBeacon(transform, new Color(.32f, .91f, .77f));
            farolMissaoCriada23.Set(PontoMissaoCriada23, 2.5f);
            ShowWorldNotice(L("Mission test started. Follow its markers on foot.",
                "Teste iniciado. Siga os marcadores da missão a pé."));
        }

        private void AtualizarMissaoCriada23()
        {
            if (!MissaoCriada23Ativa) return;
            if (!ContextoCriativo23 || slotMissaoCarregado23 != CostaSlots.Atual || deathScreen.BlocksGameplay)
            {
                CancelarMissaoCriada23();
                return;
            }
            if (inMenu || overlay != FieldOverlay.None || pausedForFocus || aplicativoSuspenso || photoActive)
            {
                farolMissaoCriada23?.Set(null);
                return;
            }
            var pos = player.transform.position;
            int totalNoTeste = criadorMissao23.TotalEmTeste;
            var resultado = criadorMissao23.Passo(Time.deltaTime, pos.x, pos.y, pos.z,
                car == null && grounded && CurrentSeat < 0 && !EstouNaLancha && !Mergulhando);
            farolMissaoCriada23?.Set(PontoMissaoCriada23, 2.5f);
            farolMissaoCriada23?.Update(Time.unscaledTime);
            if (resultado == CostaCriacaoMissoes23.Resultado.Concluida)
            {
                string msgMissao = L($"Created mission complete · {criadorMissao23.Decorrido:F1}s",
                    $"Missão criada concluída · {criadorMissao23.Decorrido:F1}s");
                ShowWorldNotice(msgMissao);
                ExibirCartaoMissaoConcluida(L("Mission complete", "Missão concluída"), msgMissao);
            }
            else if (resultado == CostaCriacaoMissoes23.Resultado.Esgotada)
                ShowWorldNotice(L($"Time up · {criadorMissao23.Proximo}/{totalNoTeste} objectives completed",
                    $"Tempo esgotado · {criadorMissao23.Proximo}/{totalNoTeste} objetivos concluídos"));
        }

        private void CancelarMissaoCriada23()
        {
            criadorMissao23?.Cancelar();
            farolMissaoCriada23?.Set(null);
        }

        private void LiberarMissaoCriada23()
        {
            CancelarMissaoCriada23();
            farolMissaoCriada23?.Dispose();
            farolMissaoCriada23 = null;
        }

        private void DesenharEditorMissoes23()
        {
            if (criadorMissao23 == null) return;
            DrawServiceFrame(L("MISSION EDITOR · LOCAL DRAFT", "EDITOR DE MISSÕES · RASCUNHO LOCAL"), 370, rodape: true);
            var draft = criadorMissao23;
            try
            {
                GUI.Label(new Rect(22, 50, 560, 29), L("Build an on-foot route. Saved locally for this game slot.",
                    "Monte um percurso a pé. Ele fica salvo neste slot do jogo."));
                if (MissaoCriada23Ativa)
                {
                    GUI.Label(new Rect(22, 96, 560, 35), StatusMissaoCriada23);
                    if (CostaUi.Button(new Rect(22, 147, 278, 45), L("Keep testing", "Continuar teste"), serviceButton))
                        CloseOverlay();
                    if (CostaUi.Button(new Rect(314, 147, 278, 45), L("Cancel test", "Cancelar teste"), serviceButton))
                        CancelarMissaoCriada23();
                    return;
                }
                if (CostaUi.Button(new Rect(22, 86, 276, 38), L($"Draft {rascunhoMissao23 + 1}/4 · switch",
                    $"Rascunho {rascunhoMissao23 + 1}/4 · trocar"), serviceButton))
                {
                    rascunhoMissao23 = (rascunhoMissao23 + 1) % TotalRascunhosMissao23;
                    CarregarRascunhoMissao23();
                    return;
                }
                if (CostaUi.Button(new Rect(313, 86, 279, 38), draft.Tempo == 0
                    ? L("Time: no limit", "Tempo: sem limite") : L($"Time: {draft.Tempo}s", $"Tempo: {draft.Tempo}s"), serviceButton))
                {
                    draft.CiclarTempo(); SalvarRascunhoMissao23();
                }
                if (CostaUi.Button(new Rect(22, 133, 276, 38),
                    objetivoNovo23 == CostaCriacaoMissoes23.Objetivo.Chegar
                    ? L("Next point: reach", "Novo objetivo: chegar")
                    : L("Next point: stay 3 s", "Novo objetivo: ficar 3 s"), serviceButton))
                    objetivoNovo23 = objetivoNovo23 == CostaCriacaoMissoes23.Objetivo.Chegar
                        ? CostaCriacaoMissoes23.Objetivo.Observar : CostaCriacaoMissoes23.Objetivo.Chegar;
                bool habilitado = GUI.enabled;
                try
                {
                    GUI.enabled = habilitado && draft.Quantidade < CostaCriacaoMissoes23.Maximo;
                    if (CostaUi.Button(new Rect(313, 133, 279, 38), L("Record my position", "Gravar minha posição"), serviceButton))
                    {
                        GravarObjetivoDaMissao23(); return;
                    }
                    GUI.enabled = habilitado && draft.Quantidade > 0;
                    if (CostaUi.Button(new Rect(22, 188, 132, 39), L("Select next", "Selecionar"), serviceButton))
                        objetivoSelecionado23 = (objetivoSelecionado23 + 1) % draft.Quantidade;
                    if (draft.Quantidade > 0)
                    {
                        var marco = draft.Este(objetivoSelecionado23);
                        GUI.Label(new Rect(169, 190, 420, 33), $"#{objetivoSelecionado23 + 1}/{draft.Quantidade} · {LinhaDoMarco23(marco)} ({marco.X:F0}, {marco.Z:F0})");
                    }
                    else GUI.Label(new Rect(169, 190, 420, 33), L("No objectives yet", "Nenhum objetivo gravado"));
                    GUI.enabled = habilitado && objetivoSelecionado23 > 0;
                    if (CostaUi.Button(new Rect(22, 234, 174, 38), L("Move earlier", "Mover antes"), serviceButton) &&
                        draft.Mover(objetivoSelecionado23, -1))
                    { objetivoSelecionado23--; SalvarRascunhoMissao23(); }
                    GUI.enabled = habilitado && objetivoSelecionado23 + 1 < draft.Quantidade;
                    if (CostaUi.Button(new Rect(207, 234, 174, 38), L("Move later", "Mover depois"), serviceButton) &&
                        draft.Mover(objetivoSelecionado23, 1))
                    { objetivoSelecionado23++; SalvarRascunhoMissao23(); }
                    GUI.enabled = habilitado && draft.Quantidade > 0;
                    if (CostaUi.Button(new Rect(392, 234, 200, 38), L("Remove selected", "Remover objetivo"), serviceButton) &&
                        draft.Remover(objetivoSelecionado23))
                    {
                        objetivoSelecionado23 = Mathf.Clamp(objetivoSelecionado23, 0, Mathf.Max(0, draft.Quantidade - 1));
                        SalvarRascunhoMissao23();
                    }
                    GUI.enabled = habilitado && draft.Quantidade >= CostaCriacaoMissoes23.Minimo && PodeUsarEditorMissoes23;
                    if (CostaUi.Button(new Rect(22, 286, 570, 41), L("Test mission in the world", "Testar missão no mapa"), serviceButton))
                        IniciarMissaoCriada23();
                }
                finally { GUI.enabled = habilitado; }
                string dica = Time.unscaledTime < avisoMissaoCriadaAte23 ? avisoMissaoCriada23 :
                    draft.Ultimo switch
                    {
                        CostaCriacaoMissoes23.Resultado.Concluida => L($"Last test: complete · {draft.Decorrido:F1}s", $"Último teste: concluído · {draft.Decorrido:F1}s"),
                        CostaCriacaoMissoes23.Resultado.Esgotada => L("Last test: time expired.", "Último teste: tempo esgotado."),
                        CostaCriacaoMissoes23.Resultado.Cancelada => L("Last test: cancelled.", "Último teste: cancelado."),
                        _ => L("Record at least 2 objectives, 6 m or more apart.", "Grave pelo menos 2 objetivos, a 6 m ou mais entre si.")
                    };
                if (CostaPreferencias.SomenteNestaSessao)
                    dica = L("Storage unavailable: edits will not survive this session.", "Armazenamento indisponível: alterações só nesta sessão.");
                GUI.Label(new Rect(22, 332, 570, 29), dica);
            }
            finally { EndServiceFrame(); }
        }
    }
}
