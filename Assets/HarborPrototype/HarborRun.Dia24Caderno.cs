using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int paginaDosAchados24;
        private readonly GameObject[] visuaisDosAchados24 = new GameObject[CostaLedger.TotalSegredos24];
        private float revisarAchadosApos24;
        private bool mostravaAchados24;

        private bool PodeConsultarAchados24 => ContextoCriativo23 &&
            !MissaoCriada23Ativa && !CorridaCriada23Ativa && jobs?.Account != null;
        private bool PodeColetarAchados24 => PodeConsultarAchados24 &&
            !inMenu && overlay == FieldOverlay.None && !pausedForFocus && !aplicativoSuspenso &&
            !photoActive && !vehicleMotion.Active && CurrentLift < 0 && CurrentSeat < 0 &&
            car == null && grounded && !ParkourActive;

        private void AtualizarVisuaisDosAchados24()
        {
            bool mostrar = PodeConsultarAchados24;
            if (!mostrar && !mostravaAchados24) return;
            float agora = Time.unscaledTime;
            if (mostrar == mostravaAchados24 && agora < revisarAchadosApos24) return;
            mostravaAchados24 = mostrar;
            revisarAchadosApos24 = agora + .35f;
            int mascara = mostrar ? jobs.Account.segredos24 : 0;
            var catalogo = CostaSegredos24.Todos;
            for (int i = 0; i < catalogo.Length; i++)
            {
                bool perto = mostrar && (mascara & (1 << i)) == 0 &&
                    (catalogo[i].Posicao - player.transform.position).sqrMagnitude <= 65f * 65f;
                var visual = visuaisDosAchados24[i];
                if (perto && visual == null)
                {
                    // Encaixe curto no piso real, sem reordenar pontos nem sorte.
                    if (!AssentarAchado24(catalogo[i].Posicao, out var chao)) continue;
                    visual = visuaisDosAchados24[i] = CostaSegredos24.CriarVisual(harbor, transform, i);
                    visual.transform.position = chao;
                }
                if (visual != null && visual.activeSelf != perto) visual.SetActive(perto);
            }
        }

        private bool AssentarAchado24(Vector3 origem, out Vector3 chao)
        {
            for (int i = 0; i < 17; i++)
            {
                float angulo = ((i - 1) % 8) * (Mathf.PI * .25f);
                float raio = i == 0 ? 0f : i <= 8 ? 1.25f : 2.5f;
                Vector3 p = origem + new Vector3(Mathf.Cos(angulo) * raio, .30f, Mathf.Sin(angulo) * raio);
                if (!TemPisoDeRetomada(p, out var piso) || piso.collider.attachedRigidbody != null ||
                    Mathf.Abs(piso.point.y - origem.y) > .65f ||
                    !TemEspacoDeRetomada(piso.point + Vector3.up * .025f))
                    continue;
                chao = piso.point;
                return true;
            }
            chao = default;
            return false;
        }

        private int AchadoAoAlcance24(Vector3 pessoa)
        {
            if (!PodeColetarAchados24) return -1;
            var lugares = CostaSegredos24.Todos;
            int jaVistos = jobs.Account.segredos24;
            float limite = 2.05f * 2.05f;
            int melhor = -1;
            for (int i = 0; i < lugares.Length; i++)
            {
                if ((jaVistos & (1 << i)) != 0) continue;
                var visual = visuaisDosAchados24[i];
                if (visual == null || !visual.activeInHierarchy) continue;
                var local = visual.transform.position;
                float dist = (local - pessoa).sqrMagnitude;
                if (dist > limite || Mathf.Abs(local.y - pessoa.y) > .85f) continue;
                // Uma caixa que estiver atrás de parede não captura a ação do jogador.
                if (Physics.Linecast(pessoa + Vector3.up * .85f, local + Vector3.up * .43f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                melhor = i;
                limite = dist;
            }
            return melhor;
        }

        private bool TentarColetarAchado24()
        {
            int i = AchadoAoAlcance24(player.transform.position);
            if (i < 0) return false;
            var local = CostaSegredos24.Todos[i];
            bool novoCarro = local.Veiculo >= 0 && (jobs.Account.ownedVehicles & (1 << local.Veiculo)) == 0;
            if (!jobs.Ledger.ResgatarSegredo24(jobs.Account, i, local.Premio, local.Veiculo))
            {
                ShowWorldNotice(L("Could not confirm the save. The cache remains here.",
                    "Não deu pra confirmar o salvamento. O achado continua aqui."));
                return true;
            }

            visuaisDosAchados24[i]?.SetActive(false);
            effects.Play(CostaEffects.Cue.Loot);
            string nome = L(local.NomeEn, local.NomePt);
            ShowWorldNotice(novoCarro
                ? L($"Found: {nome} · +${local.Premio:N0} · Vehicle added to garage",
                    $"Achado: {nome} · +${local.Premio:N0} · Veículo na garagem")
                : L($"Found: {nome} · +${local.Premio:N0}", $"Achado: {nome} · +${local.Premio:N0}"));
            return true;
        }

        private string DicaDoAchado24(Vector3 pessoa, string usar) => AchadoAoAlcance24(pessoa) >= 0
            ? textoConducao.Acao(usar, L("Inspect hidden cache", "Investigar esconderijo")) : "";

        private void AbrirCadernoDosAchados24()
        {
            if (PodeConsultarAchados24) OpenOverlay(FieldOverlay.Achados24);
        }

        private GUIStyle pistaDosAchados24;
        private readonly GUIContent conteudoDaPista24 = new();
        private readonly (string Texto, int FonteBase, int FonteAjustada)[] medidasDasPistas24 = new (string, int, int)[5];

        private void MostrarPistaDosAchados24(int linha, Rect area, string pista)
        {
            if (Event.current.type != EventType.Repaint) return;
            pistaDosAchados24 ??= new GUIStyle(serviceButton)
            {
                alignment = TextAnchor.MiddleLeft, wordWrap = true, padding = new RectOffset(),
                fontStyle = FontStyle.Normal
            };
            pistaDosAchados24.normal.textColor = CostaTvSettings.ContrasteNaTv ? Color.white : HarborHud.Muted;
            conteudoDaPista24.text = pista;
            int fonteBase = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ? 16 : 15;
            ref var medida = ref medidasDasPistas24[linha];
            if (medida.Texto != pista || medida.FonteBase != fonteBase)
            {
                int fonte = fonteBase;
                pistaDosAchados24.fontSize = fonte;
                while (fonte > 12 && pistaDosAchados24.CalcHeight(conteudoDaPista24, area.width) > area.height)
                    pistaDosAchados24.fontSize = --fonte;
                medida = (pista, fonteBase, fonte);
            }
            pistaDosAchados24.fontSize = medida.FonteAjustada;
            GUI.Label(area, conteudoDaPista24, pistaDosAchados24);
        }

        private void DesenharCadernoDosAchados24()
        {
            DrawServiceFrame(L("WATERFRONT FIELD NOTES", "CADERNO DE ACHADOS DA COSTA"), 420, rodape: true, temaPausa: true);
            try
            {
                if (overlay != FieldOverlay.Achados24 || !PodeConsultarAchados24) return;
                const int porPagina = 5;
                var locais = CostaSegredos24.Todos;
                int mascara = jobs.Account.segredos24, encontrados = 0;
                for (int i = 0; i < locais.Length; i++)
                    if ((mascara & (1 << i)) != 0) encontrados++;
                int paginas = (locais.Length + porPagina - 1) / porPagina;
                paginaDosAchados24 = Mathf.Clamp(paginaDosAchados24, 0, paginas - 1);
                menu.GaragemTexto(new Rect(20, 50, 568, 24),
                    L($"{encontrados}/{locais.Length} discoveries · clues without exact GPS pins",
                        $"{encontrados}/{locais.Length} achados · pistas, sem marcar o local exato"), destaque: true);
                for (int linha = 0; linha < porPagina; linha++)
                {
                    int i = paginaDosAchados24 * porPagina + linha;
                    if (i >= locais.Length) break;
                    var lugar = locais[i];
                    bool achado = (mascara & (1 << i)) != 0;
                    float y = 81 + 55 * linha;
                    menu.GaragemCartao(new Rect(14, y, 588, 54));
                    string nome = achado ? L(lugar.NomeEn, lugar.NomePt) :
                        lugar.Veiculo >= 0 ? L("Vehicle rumor", "Rumor de veículo") : L("Coastal cache", "Esconderijo da costa");
                    menu.GaragemTexto(new Rect(25, y + 1, 566, 23), $"{i + 1:D2} · {nome}", destaque: true);
                    MostrarPistaDosAchados24(linha, new Rect(25, y + 24, 566, 29), achado
                        ? L("Discovered and saved", "Descoberto e salvo") : L(lugar.PistaEn, lugar.PistaPt));
                }
                if (menu.GaragemBotao(new Rect(16, 365, 160, 40), L("Previous", "Anterior"), 24101, centralizar: true))
                    paginaDosAchados24 = (paginaDosAchados24 + paginas - 1) % paginas;
                menu.GaragemTexto(new Rect(241, 373, 150, 26),
                    L($"Page {paginaDosAchados24 + 1}/{paginas}", $"Página {paginaDosAchados24 + 1}/{paginas}"));
                if (menu.GaragemBotao(new Rect(440, 365, 160, 40), L("Next", "Próxima"), 24102, centralizar: true))
                    paginaDosAchados24 = (paginaDosAchados24 + 1) % paginas;
            }
            finally { EndServiceFrame(); }
        }
    }
}
