using UnityEngine;
using UnityEngine.SceneManagement;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class HarborHud
    {
        internal enum Mode { Full, Contextual, Minimal }
        private float mapVisibility = 1, kitVisibility;
        private CostaHudDinamico hudDinamico;
        private float inclinacaoMinimapaSuave;
        private float proximaLeituraPreferenciaHud = -1f;
        private bool hudSempreVisivelCache;
        internal float InclinacaoMinimapaAtual { get; private set; }
        internal int AlturaAlvoAtual { get; private set; }
        private float equipmentUntil;
        private bool navegacaoAdaptada = true;
        private CostaRadar.Exploracao exploracao;
        private float ultimoOlharMinimapa;
        private float atalhosAte;
        private (int slot, int loaded) lastEquipment;

        internal static readonly Color Panel = new(0.023f, 0.072f, 0.116f, 0.91f);
        internal static readonly Color Edge = new(0.26f, 0.43f, 0.51f, 0.78f);
        internal static readonly Color Muted = new(0.69f, 0.82f, 0.87f);
        internal static readonly Color Paper = new(0.96f, 0.98f, 1f);
        internal static readonly Color Danger = new(1f, .49f, .39f);
        private static readonly Color MissionOverlay = new(0.03f, 0.045f, 0.046f, 0.58f);
        private static readonly Color ResultOverlay = new(0.03f, 0.045f, 0.046f, 0.71f);
        private static bool fadeKnown;
        private static int fadeKey;
        private static float fadeValue;
        private static float FadeDamping
        {
            get
            {
                float arg = -Mathf.Min(Time.unscaledDeltaTime, .08f) * 15f;
                int key = System.BitConverter.SingleToInt32Bits(arg);
                if (!fadeKnown || key != fadeKey)
                {
                    fadeKnown = true;
                    fadeKey = key;
                    fadeValue = 1f - Mathf.Exp(arg);
                }
                return fadeValue;
            }
        }

        private readonly CostaMap map;
        private readonly CostaHudMeters meters;
        private GUIStyle title;
        private GUIStyle small;
        private GUIStyle centered;
        private int minutoExibido = -1;
        private string horaExibida;
        private GUIStyle marcadorCompacto, iconeDoDestino;
        private GUIStyle textoComQuebra;
        private GUIStyle resultTitle;
        private readonly GUIContent measure = new();
        private readonly string[] slotLabels = new string[3];
        private (int Heavy, bool HeavyOwned, bool PistolOwned, bool Portuguese, bool Keys)? slotState;
        private CostaHudProcura procuraHud, procuraDuplaHud;
        private (int Weapon, int Loaded, int Capacity, bool Reloading, bool Portuguese)? ammoState;
        private string weaponTitle, ammoText;
        private CostaHudSaldo saldo;
        private int cachedDirtyCash = -1;
        private bool cachedDirtyPt;
        private string cachedDirtyText;
        private string cachedDespachoTexto;
        private bool cachedDespachoPt;
        private string cachedDespachoRotulo;
        private int bannerTimer = int.MinValue;
        internal static readonly Color Foam = new(.38f, .94f, .8f);
        private string timerChipText;
        private int lastWantedLevel;
        private float wantedFlashAt;
        private GUIStyle missionButton;
        private CostaTouchIcons promptTouchIcons;
        private (string raw, CostaUi.Origem origin) parsedPrompt;
        private string promptAction, promptButton;
        private bool promptTouch;
        private (int meters, int level, int offscreen) markerState = (-1, 0, 0);
        private string markerText;
        private float sampleOcclusionAfter, markerOpacity = 1f;
        private bool behindGeometry;
        private Vector3 lastOcclusionTarget;

        internal HarborHud(CostaMap map, Scene scene)
        {
            this.map = map;
            meters = new CostaHudMeters(scene);
        }

        internal void HideMeters()
        {
            meters.Hide();
            atalhosAte = 0;
        }
        internal void Release()
        {
            meters.Release();
            promptTouchIcons?.Release();
        }

        internal void UpdateMeters(float speed, float stamina, int health, int armor, Mode mode,
            bool danger, bool touch, int velocimetro, int limitePasseio=0)
        {
            float damping = FadeDamping;
            bool adaptativo = CostaHudContexto.Adaptativo(mode);
            bool navegando = speed >= 0f || navegacaoAdaptada;
            bool mapa = CostaHudContexto.Mostrar(adaptativo || mode == Mode.Contextual,
                mode == Mode.Full, mode == Mode.Contextual && (navegando || danger), HudFixo.Mapa);
            mapVisibility = Approach(mapVisibility, mapa, damping);
            bool fixarMedidores = adaptativo && CostaHudContexto.Fixado(HudFixo.Medidores);
            meters.Update(speed,stamina,health,armor,mode,danger,touch,mapVisibility,damping,velocimetro,fixarMedidores,
                limitePasseio, hudDinamico.OpacidadeBarras);
        }

        private GUIStyle fonteDiagnostico;
        private int janelaDoDiagnostico;
        private float larguraDiagnostico;

        private GUIStyle FonteDaLeitura(CostaDiagnosticoHud d, float largura)
        {
            if (janelaDoDiagnostico == d.Janela && larguraDiagnostico == largura && fonteDiagnostico != null)
                return fonteDiagnostico;
            janelaDoDiagnostico = d.Janela;
            larguraDiagnostico = largura;
            fonteDiagnostico ??= new GUIStyle(centered);
            float maximo = Mathf.Max(TextWidth(d.Ritmo, 360f), TextWidth(d.Custo, 360f));
            maximo = Mathf.Max(maximo, TextWidth(d.Imagem, 360f));
            maximo = Mathf.Max(maximo, TextWidth(d.Trabalho, 360f));
            maximo = Mathf.Max(maximo, TextWidth(d.Contexto, 360f));
            fonteDiagnostico.fontSize = Mathf.Clamp(Mathf.FloorToInt(centered.fontSize * largura / maximo), 9, centered.fontSize);
            return fonteDiagnostico;
        }

        internal void DesenharDiagnostico(CostaDiagnosticoHud d, bool dividido)
        {
            var layout = CostaHudLayout.Current;
            var safe = layout.Safe;
            var mapa = layout.MiniMapa(1f);
            float esquerda = safe.TopLeft.x, largura = safe.Area.width, topo = safe.TopLeft.y, escala = safe.Scale;
            float limite = layout.Android ? CostaHudLayout.FaixaAndroid : safe.Height;
            if (dividido)
            {
                var p1 = CostaFaixasHud.RecorteDupla(false, HarborMenu.DuplaLadoALado, Screen.width, Screen.height,
                    esquerda, topo, largura, safe.Area.height, escala);
                if (p1.Escala <= 0) return;
                esquerda = p1.Esquerda;
                largura = p1.Largura;
                topo = p1.Topo;
                escala = p1.Escala;
                limite = p1.Altura / escala;
            }
            var r = CostaDiagnosticoHud.Posicao(dividido, layout.Xbox, largura / escala, limite,
                mapa.x, mapa.yMax, mapa.width);
            if (r.Linha <= 0) return;
            Matrix4x4 antiga = GUI.matrix;
            try
            {
                Begin(safe);
                if (dividido)
                    GUI.matrix = Matrix4x4.TRS(new Vector3(esquerda, topo, 0), Quaternion.identity,
                        new Vector3(escala, escala, 1f));
                Box(new Rect(r.X, r.Y, r.Largura, 5f * r.Linha), Panel);
                GUIStyle fonte = FonteDaLeitura(d, r.Largura);
                Rect linha = new(r.X, r.Y, r.Largura, r.Linha);
                Label(linha, d.Ritmo, fonte, Foam);
                linha.y += r.Linha;
                Label(linha, d.Custo, fonte, Paper);
                linha.y += r.Linha;
                Label(linha, d.Imagem, fonte, Paper);
                linha.y += r.Linha;
                Label(linha, d.Trabalho, fonte, Muted);
                linha.y += r.Linha;
                Label(linha, d.Contexto, fonte, Muted);
            }
            finally { GUI.matrix = antiga; }
        }

        internal void DrawBossHealth(int health, int maximum)
        {
            Matrix4x4 previous = GUI.matrix;
            var layout = CostaHudLayout.Current;
            SafeAreaFitter safe = Begin(layout.Safe);
            // Fora da coluna reservada para o objetivo e sua próxima curva.
            // No toque, o estado do jogador já ocupa a parte alta dessa coluna.
            float width = layout.Android ? CostaHudLayout.LarguraMedidor : layout.Xbox ? 208f : 178f;
            float x = layout.Android ? layout.ColunaDireita : safe.Width - width - 18f;
            float y = layout.Android ? Mathf.Min(175f, 54f + meters.StackHeight) : layout.Xbox ? 77f : 54f;
            Box(new Rect(x, y, width, 34f), Panel);
            Label(new Rect(x, y, width, 23f), L("Armored target", "Alvo blindado"), centered, Paper);
            Box(new Rect(x + 6f, y + 24f, width - 12f, 5f), Edge);
            Box(new Rect(x + 6f, y + 24f, (width - 12f) * Mathf.Clamp01(health / (float)Mathf.Max(1, maximum)), 5f), Danger);
            GUI.matrix = previous;
        }

        internal bool MiniMapPressed()
        {
            Event input = Event.current;
            if (mapVisibility <= .3f || !Application.isFocused || !GUI.enabled ||
                input.type != EventType.MouseDown && input.type != EventType.Repaint)
                return false;

            Matrix4x4 previous = GUI.matrix;
            var layout = CostaHudLayout.Current;
            Begin(layout.Safe);
            Rect area = layout.MiniMapa(mapVisibility);
            area.yMin -= 19;
            bool pressed = input.type == EventType.Repaint
                ? CostaEntradaMapa.TocouMiniMapa(area)
                : input.button == 0 && (!CostaTouch.Available || input.pointerType != PointerType.Touch) &&
                    area.Contains(input.mousePosition);
            GUI.matrix = previous;
            if (pressed && input.type == EventType.MouseDown)
                input.Use();
            return pressed;
        }

        private struct LeituraLocal
        {
            internal int Vida, Saldo;
            internal bool Portugues;
            internal string TextoVida, TextoSaldo;

            internal void Atualizar(int vida, int saldo)
            {
                if (TextoVida == null || Vida != vida || Portugues != Portuguese)
                {
                    Vida = vida;
                    TextoVida = L("HP ", "Vida ") + vida;
                }
                if (TextoSaldo == null || Saldo != saldo || Portugues != Portuguese)
                {
                    Saldo = saldo;
                    TextoSaldo = Money(saldo);
                }
                Portugues = Portuguese;
            }
        }

        private LeituraLocal jogadorUm, jogadorDois;

        internal void DesenharMetade(bool segundo, int vida, int maximo, string equipamento, int saldo,
            Vector3 local, Vector3 parceiro, float rumo, float olhar, bool veiculo, int busca, FaseProcura faseDaBusca,
            (Vector3? Principal, Vector3? Secundario, bool Gps) navegacao, Mode modo, bool reduzirMovimento, float escalaHud)
        {
            var safe = new CostaHudLayout(CostaHudLayout.Atual, Screen.safeArea, Screen.width, Screen.height,
                escalaHud, CostaTvSettings.AreaSegura).Safe;
            var faixa = CostaFaixasHud.RecorteDupla(segundo, HarborMenu.DuplaLadoALado,
                Screen.width, Screen.height, safe.TopLeft.x, safe.TopLeft.y, safe.Area.width, safe.Area.height, safe.Scale);
            if (faixa.Escala <= 0f) return;
            Matrix4x4 antiga = GUI.matrix;
            try
            {
                Begin(safe);
                var origem = new Vector3(faixa.Esquerda, faixa.Topo, 0);
                float escalaStatus = CostaFaixasHud.EscalaStatusDupla(faixa.Largura, faixa.Altura, safe.Scale, faixa.Escala);
                GUI.matrix = Matrix4x4.TRS(origem, Quaternion.identity, new Vector3(escalaStatus, escalaStatus, 1));
                ref LeituraLocal leitura = ref (segundo ? ref jogadorDois : ref jogadorUm);
                leitura.Atualizar(vida, saldo);
                float cheio = Mathf.Clamp01(vida / (float)Mathf.Max(1, maximo));
                Color tinta = segundo ? HarborBlockout.Amber : Foam;
                float direita = faixa.Largura / escalaStatus - 12f;
                Box(new Rect(12f, 8f, 282f, 34f), Panel);
                Box(new Rect(15f, 11f, 36f, 28f), tinta);
                Label(new Rect(15f, 11f, 36f, 28f), segundo ? "P2" : "P1", centered, Color.black);
                Label(new Rect(55f, 9f, 78f, 24f), leitura.TextoVida, centered, cheio <= .25f ? Danger : Paper);
                Box(new Rect(57f, 33f, 74f, 3f), Edge);
                Box(new Rect(57f, 33f, 74f * cheio, 3f), cheio <= .25f ? Danger : tinta);
                Box(new Rect(140f, 15f, 1f, 20f), Edge);
                Label(new Rect(146f, 8f, 140f, 34f), equipamento, centered, Paper);
                Box(new Rect(direita - 132f, 8f, 132f, 34f), Panel);
                Label(new Rect(direita - 128f, 8f, 124f, 34f), leitura.TextoSaldo, centered, Paper);

                // Volta à escala já usada pelo radar e pelos símbolos de busca.
                GUI.matrix = Matrix4x4.TRS(origem, Quaternion.identity, new Vector3(faixa.Escala, faixa.Escala, 1f));
                float topoMapa = CostaFaixasHud.ReservaMapaDupla(escalaStatus, faixa.Escala, busca > 0);
                if (busca > 0)
                    DesenharProcura(12f, topoMapa - 23f, 142f, 19f, busca, PerfilProcurado.MaxSolo,
                        faseDaBusca, 0f, ref procuraDuplaHud);
                // O parceiro é um destino útil mesmo sem GPS. O modo mínimo
                // só exibe o mapa quando ele foi explicitamente fixado.
                if (modo != Mode.Minimal || CostaHudContexto.Fixado(HudFixo.Mapa))
                {
                    float alturaLivre = faixa.Altura / faixa.Escala - topoMapa - 6f;
                    bool alto = alturaLivre >= 125f;
                    map.DrawMini(new Rect(12f, topoMapa, alto ? 160f : 142f, alto ? 116f : Mathf.Min(96f, alturaLivre)),
                        local, rumo, olhar, navegacao, busca, faixa.Escala, veiculo, reduzirMovimento, segundo, parceiro);
                }
            }
            finally { GUI.matrix = antiga; }
        }

        private void DesenharProcura(float x, float y, float largura, float altura, int nivel, int teto,
            FaseProcura fase, float flash, ref CostaHudProcura rotulo)
        {
            Color cor = fase is FaseProcura.Aviso or FaseProcura.Busca or FaseProcura.Refugio
                ? HarborBlockout.Amber : Danger;
            cor = Color.Lerp(cor, Color.white, flash * .65f);
            Box(new Rect(x, y, largura, altura), Panel);
            Label(new Rect(x + 4, y, largura - 8, altura - 5), rotulo.Rotulo(nivel, teto, fase, Portuguese), centered, cor);
            float passo = (largura - 12f) / teto;
            for (int i = 0; i < teto; i++)
                Box(new Rect(x + 7 + passo * i, y + altura - 5, passo - 2, 3), i < nivel ? cor : Edge);
        }

        internal void DrawRun(Camera view, Vector3 player, float heading,
            (Vector3? Principal, Vector3? Secundario, bool Gps) navegacao, Vector3 viewport, float side,
            string objective, float timer, int wantedLevel, string notice, string prompt, float arrest, bool driving,
            HarborArsenal arsenal, bool touch, bool gamepad, Mode mode, bool aiming, int cash = -1,
            (string mapa, string mochila, string pausa) atalhosTv = default, string fps = null, float hora = 0f,
            bool reduzirMovimento = false, int dirtyCash = 0, bool procuraOnline = false,
            FaseProcura faseDaBusca = FaseProcura.Nenhuma,
            CostaPerseguicaoCinema.Tom beatDaCampanha = CostaPerseguicaoCinema.Tom.Nenhum,
            bool avisoUrgente = false,
            float velocidadeVeiculo = 0f,
            string despachoPolicial = null,
            string faixaContrato = null,
            float progressoContrato = -1f,
            bool destaqueContrato = false)
        {
            Matrix4x4 old = GUI.matrix;
            var layout = CostaHudLayout.Current;
            SafeAreaFitter safe = Begin(layout.Safe);
            float width = safe.Width;
            float height = safe.Height;
            prompt ??= "";
            notice = PresentNotice(notice, avisoUrgente);
            if (avisoUrgente && layout.Android)
            {
                // A faixa estreita acima dos controles reserva espaço ao
                // perigo em vez de perder o cartão atrás de um objetivo longo.
                objective = "";
                timer = -1f;
                prompt = "";
                beatDaCampanha = CostaPerseguicaoCinema.Tom.Nenhum;
            }
            Vector3? destination = navegacao.Principal;
            Rect mapa = layout.MiniMapa(mapVisibility);
            float statusMaxW = layout.Android ? CostaHudLayout.LarguraMedidor : layout.Xbox ? 208f : 178f;
            float statusX = layout.Android ? layout.ColunaDireita : width - statusMaxW - 18f;
            var canal = new CostaFaixasHud.Canal(width, mapa.xMax, statusX);

            Color color = GUI.color;
            bool full = mode == Mode.Full;
            bool contextual = mode == Mode.Contextual;
            bool danger = wantedLevel > 0 || arrest > 0 || aiming;
            float agoraSaldo = Time.unscaledTime;
            bool compraRecente = cash >= 0 && saldo.Restante(agoraSaldo) > 0f;
            if (proximaLeituraPreferenciaHud < 0f || agoraSaldo >= proximaLeituraPreferenciaHud)
            {
                proximaLeituraPreferenciaHud = agoraSaldo + 0.5f;
                hudSempreVisivelCache = CostaPreferencias.GetInt("CostaHudSempreVisivel", 0) != 0;
            }
            hudDinamico.SempreVisivel = hudSempreVisivelCache;
            hudDinamico.Atualizar(danger || compraRecente || arsenal.Reloading || Time.unscaledTime < equipmentUntil, Time.unscaledDeltaTime);
            float alvoInclinacao = driving && !reduzirMovimento ? CostaRadar.Inclinacao3D(velocidadeVeiculo) : 0f;
            inclinacaoMinimapaSuave = Mathf.Lerp(inclinacaoMinimapaSuave, alvoInclinacao, FadeDamping);
            InclinacaoMinimapaAtual = inclinacaoMinimapaSuave;
            AlturaAlvoAtual = destination.HasValue ? CostaRadar.IndicadorDeAltura(destination.Value.y - player.y) : 0;
            bool adaptativo = CostaHudContexto.Adaptativo(mode);
            navegacaoAdaptada = exploracao.EmCurso(player.x, player.z, Time.unscaledTimeAsDouble) ||
                destination.HasValue || driving;
            // Uma amostra para o arco e a bússola. Uma câmera quase vertical
            // conserva o último rumo válido em vez de saltar para norte.
            if (view != null)
                ultimoOlharMinimapa = CostaMarcadorJogador.Angulo(view.transform.forward, ultimoOlharMinimapa);
            if (view != null && CostaHudContexto.Mostrar(adaptativo, mode != Mode.Minimal, contextual && (navegacaoAdaptada || danger), HudFixo.Bussola))
            {
                float compassWidth = Mathf.Min(canal.Largura, layout.Xbox ? 330f : layout.Android ? 255f : 280f);
                float compassCenter = canal.Centro;
                map.DrawCompass(new Rect(compassCenter - compassWidth * .5f, 4f, compassWidth, layout.Xbox ? 20f : 16f),
                    view, ultimoOlharMinimapa, player, destination, navegacao.Gps);
            }
            float damping = FadeDamping;
            var equipment = (arsenal.Slot, arsenal.Loaded);
            if (equipment != lastEquipment)
            {
                lastEquipment = equipment;
                equipmentUntil = Time.unscaledTime + 2.6f;
            }

            bool destaqueEquipamento = arsenal.Reloading || (contextual && (danger || Time.unscaledTime < equipmentUntil));
            bool mostrarEquipamento = CostaHudContexto.Mostrar(adaptativo, full || destaqueEquipamento,
                arsenal.Reloading || contextual && arsenal.Armed && (danger || Time.unscaledTime < equipmentUntil), HudFixo.Equipamento);
            kitVisibility = Approach(kitVisibility, (!driving && mostrarEquipamento) ||
                (driving && aiming && arsenal.HasFirearm), damping);

            if (mapVisibility > 0)
            {
                GUI.color = Fade(color, mapVisibility);
                map.DrawMini(mapa, player, heading,
                    view != null ? ultimoOlharMinimapa : heading, navegacao, wantedLevel, safe.Scale,
                    driving, reduzirMovimento, inclinacao3D: InclinacaoMinimapaAtual);
                if (AlturaAlvoAtual != 0)
                {
                    Label(new Rect(mapa.xMax - 22f, mapa.y + 4f, 18f, 18f),
                        AlturaAlvoAtual > 0 ? "↑" : "↓", centered, Paper);
                }
                GUI.color = color;
            }

            float statusY = layout.Xbox ? 36f : 22f;
            int minuto = Mathf.FloorToInt(Mathf.Repeat(hora, 24f) * 60f);
            if (minutoExibido != minuto)
            {
                minutoExibido = minuto;
                horaExibida = Relogio(minuto);
            }
            // O relógio e a telemetria ocupam um único trilho. Não aplicar a
            // margem de texto multilinha a dígitos de uma linha em TVs.
            bool telemetria = !string.IsNullOrEmpty(fps);
            float fim = statusX + statusMaxW;
            float faixa = telemetria ? statusMaxW : layout.Xbox ? 82f : 64f;
            float alturaRelogio = layout.Xbox ? 26f : 18f;
            Box(new Rect(fim - faixa, 2f, faixa, alturaRelogio), Panel);
            float colunaHora = telemetria ? faixa * .43f : faixa;
            Label(new Rect(fim - faixa, 2f, colunaHora, alturaRelogio), horaExibida, centered, Paper);
            if (telemetria)
            {
                float divisor = fim - faixa + colunaHora;
                Box(new Rect(divisor, 5f, 1f, alturaRelogio - 6f), Edge);
                Label(new Rect(divisor + 1f, 2f, faixa - colunaHora - 1f, alturaRelogio), fps, centered, Foam);
            }
            if (wantedLevel > 0)
            {
                if (wantedLevel > lastWantedLevel)
                    wantedFlashAt = Time.unscaledTime;
                else if (wantedLevel < lastWantedLevel)
                    wantedFlashAt = float.NegativeInfinity;
                lastWantedLevel = wantedLevel;
                float flash = CostaTvSettings.ReduzirClaroes || reduzirMovimento ? 0 : Mathf.Clamp01(1f - (Time.unscaledTime - wantedFlashAt) / .72f);
                float h = layout.Xbox ? 33f : 26f;
                DesenharProcura(statusX, statusY, statusMaxW, h, wantedLevel,
                    procuraOnline ? PerfilProcurado.MaxSala : PerfilProcurado.MaxSolo,
                    faseDaBusca, flash, ref procuraHud);
                statusY += h + 5f;
            }
            else
                lastWantedLevel = 0;
            if (!string.IsNullOrEmpty(despachoPolicial) && mode != Mode.Minimal && !aiming && !avisoUrgente)
            {
                float hDesp = layout.Xbox ? 36f : 30f;
                float wDesp = layout.Android ? statusMaxW : Mathf.Max(statusMaxW, 240f);
                float xDesp = layout.Android ? statusX : width - wDesp - 18f;
                Color fundoDesp = CostaTvSettings.ContrasteNaTv ? Color.black : Panel;
                Color acentoDesp = wantedLevel >= 4 ? Danger : new Color(.35f, .72f, .98f);
                Rect rDesp = new(xDesp, statusY, wDesp, hDesp);
                Box(rDesp, fundoDesp);
                Box(new Rect(rDesp.x + 2f, rDesp.y + 4f, 3f, rDesp.height - 8f), acentoDesp);
                if (!ReferenceEquals(cachedDespachoTexto, despachoPolicial) || cachedDespachoPt != Portuguese)
                {
                    cachedDespachoTexto = despachoPolicial;
                    cachedDespachoPt = Portuguese;
                    cachedDespachoRotulo = L("DISPATCH · ", "RÁDIO PM · ") + despachoPolicial;
                }
                Label(new Rect(rDesp.x + 9f, rDesp.y + 2f, rDesp.width - 13f, rDesp.height - 4f),
                    cachedDespachoRotulo, textoComQuebra ?? small, CostaTvSettings.ContrasteNaTv ? Color.white : Paper);
                statusY += hDesp + 5f;
            }
            if (!string.IsNullOrEmpty(faixaContrato) && mode != Mode.Minimal && !aiming && !avisoUrgente)
            {
                float hCt = layout.Xbox ? 34f : 28f;
                float wCt = layout.Android ? statusMaxW : Mathf.Max(statusMaxW, 250f);
                float xCt = layout.Android ? statusX : width - wCt - 18f;
                Color fundoCt = CostaTvSettings.ContrasteNaTv ? Color.black : Panel;
                Color acentoCt = destaqueContrato ? new Color(0.98f, 0.78f, 0.26f) : Foam;
                Rect rCt = new(xCt, statusY, wCt, hCt);
                Box(rCt, fundoCt);
                Box(new Rect(rCt.x + 2f, rCt.y + 4f, 3f, rCt.height - 8f), acentoCt);
                Label(new Rect(rCt.x + 9f, rCt.y + 1f, rCt.width - 13f, rCt.height - (progressoContrato >= 0f ? 8f : 2f)),
                    faixaContrato, textoComQuebra ?? small, CostaTvSettings.ContrasteNaTv ? Color.white : Paper);
                if (progressoContrato >= 0f)
                {
                    float frac = Mathf.Clamp01(progressoContrato);
                    Box(new Rect(rCt.x + 9f, rCt.yMax - 6f, rCt.width - 15f, 3f), Edge);
                    Box(new Rect(rCt.x + 9f, rCt.yMax - 6f, (rCt.width - 15f) * frac, 3f),
                        destaqueContrato ? new Color(0.98f, 0.78f, 0.26f) : (frac < 0.45f ? Danger : Foam));
                }
                statusY += hCt + 5f;
            }
            float fimObjetivo = 0f;
            float faixaToque = layout.Android
                ? Mathf.Min(height - 24f, arrest > 0 ? 176f : CostaHudLayout.FaixaAndroid - 6f) : height;
            float topo = layout.Xbox ? 29f : 25f;
            int segundos = CostaFaixasHud.Segundos(timer);
            if (segundos != bannerTimer)
            {
                bannerTimer = segundos;
                timerChipText = segundos < 0 ? null : Relogio(segundos);
            }
            bool temTexto = !string.IsNullOrEmpty(objective);
            float relogio = segundos < 0 ? 0f : Mathf.Min(TextWidth(timerChipText, 108f) + 6f, canal.Largura * .44f);
            float guia = destination.HasValue ? 25f : 9f;
            var caixa = temTexto ? MedirTexto(objective, canal.Largura - relogio - guia, 32f, safe.Scale) : default;
            var acao = layout.Android && prompt.Length > 0 ? MedirAcao(prompt, canal.Largura, safe.Scale) : default;
            Color corRota = navegacao.Gps ? Foam : HarborBlockout.Amber;
            bool urgente = segundos >= 0 && segundos <= 10;
            Color corTempo = urgente ? Danger : Foam;

            // Uma linha de direção acoplada ao objetivo. A distância sem curva
            // permanece no mapa; o relógio não muda de coluna quando a via muda.
            if (!avisoUrgente && mode != Mode.Minimal && !aiming && destination is Vector3 destino &&
                CostaFaixasHud.CabeCurva(topo, layout.Android ? faixaToque : 118f,
                    temTexto ? caixa.Altura : segundos >= 0 ? 28f : 0f,
                    layout.Android && prompt.Length > 0, layout.Android && notice.Length > 0) &&
                (!layout.Android || prompt.Length == 0 || topo + 27f + caixa.Altura + 5f + acao.Caixa.Altura <= faixaToque) &&
                map.ProximaCurva(player, destino, out int curva, out int metros) && curva != 0)
            {
                var estado = (curva, metros, Portuguese);
                if (estadoRota != estado)
                {
                    estadoRota = estado;
                    textoRota = curva < 0 ? L($"‹ Left in {metros} m", $"‹ Esquerda em {metros} m")
                        : L($"› Right in {metros} m", $"› Direita em {metros} m");
                }
                float w = TextWidth(textoRota, canal.Largura);
                Box(new Rect(canal.Centro - w * .5f, topo, w, 24f), Panel);
                Label(new Rect(canal.Centro - w * .5f, topo, w, 24f), textoRota, centered, corRota);
                topo += 27f;
                fimObjetivo = topo;
            }
            if (temTexto)
            {
                float largura = caixa.Largura + relogio + guia;
                float inicio = canal.Centro - largura * .5f;
                float altura = layout.Android ? Mathf.Min(caixa.Altura, Mathf.Max(28f, faixaToque - topo -
                    (prompt.Length > 0 ? 5f + Mathf.Min(42f, acao.Caixa.Altura) : 0f))) : caixa.Altura;
                Box(new Rect(inicio, topo, largura, altura), Panel);
                Box(new Rect(inicio + 2f, topo + 4f, 3f, altura - 8f), urgente ? Danger : corRota);
                if (destination.HasValue)
                    map.DesenharSimbolo(new Vector2(inicio + 16f, topo + altura * .5f), corRota, 14f, navegacao.Gps);
                Rect corpo = caixa.Interior(inicio + guia - 1f, topo);
                corpo.height = Mathf.Min(corpo.height, Mathf.Max(1f, altura - 6f));
                Label(corpo, objective, caixa.Quebrar ? textoComQuebra : centered, Paper);
                if (relogio > 0)
                {
                    float borda = inicio + largura - relogio;
                    Box(new Rect(borda, topo + 5, 1, altura - 10), Edge);
                    Label(new Rect(borda, topo, relogio, altura), timerChipText, centered, corTempo);
                    if (urgente)
                        Box(new Rect(borda + 2f, topo + altura - 4f,
                            (relogio - 6f) * Mathf.Clamp01(timer * .1f), 2f), Danger);
                }
                fimObjetivo = topo + altura;
            }
            else if (relogio > 0f)
            {
                DrawChip(canal.Centro - relogio * .5f, topo, relogio, timerChipText, corTempo, 28f);
                fimObjetivo = topo + 28f;
            }

            // Uma faixa curta, sem ocupar a área de toque nem roubar a
            // mensagem de interação. Não muda câmera nem trava a direção.
            if (mode != Mode.Minimal && !aiming && beatDaCampanha != CostaPerseguicaoCinema.Tom.Nenhum &&
                fimObjetivo > 0f && CostaFaixasHud.CabeCurva(fimObjetivo + 5f,
                    layout.Android ? faixaToque : 140f, 0f, prompt.Length > 0, notice.Length > 0) &&
                (!layout.Android || prompt.Length == 0 || fimObjetivo + 34f + acao.Caixa.Altura <= faixaToque))
            {
                var titulo = CostaPerseguicaoCinema.Titulo(beatDaCampanha);
                string texto = L(titulo.En, titulo.Pt);
                float w = TextWidth(texto, canal.Largura);
                Rect local = new(canal.Centro - w * .5f, fimObjetivo + 5f, w, 24f);
                bool foraDeVista = beatDaCampanha is CostaPerseguicaoCinema.Tom.Busca or CostaPerseguicaoCinema.Tom.Refugio;
                Box(local, Panel);
                Label(local, texto, centered, foraDeVista ? Foam : HarborBlockout.Amber);
                fimObjetivo = local.yMax;
            }

            if (cash >= 0)
            {
                float agora = Time.unscaledTime;
                saldo.Atualizar(cash, agora);
                float restante = saldo.Restante(agora);
                bool cashAnim = restante > 0f;
                float opacidadeSaldo = cashAnim ? 1f : hudDinamico.OpacidadeBarras;
                if (opacidadeSaldo > 0.01f && CostaHudContexto.Mostrar(adaptativo, true, cashAnim, HudFixo.Dinheiro))
                {
                    GUI.color = Fade(color, opacidadeSaldo);
                    Rect cartao = layout.Saldo(touch, mapVisibility, meters.StackHeight);
                    if (cartao.width > 0f)
                    {
                        Box(cartao, Panel);
                        var cashColor = layout.Android && cashAnim && !saldo.Ganhou ? Danger : new Color(.46f, .88f, .56f);
                        Box(new Rect(cartao.x + 4f, cartao.y + 5f, 3f, 14f), cashColor);
                        // No toque, usar o mesmo espaço: primeiro a variação com sinal, depois o saldo.
                        bool deltaNoToque = layout.Android && restante > .75f;
                        Label(new Rect(cartao.x + 10f, cartao.y, cartao.width - 14f, cartao.height),
                            deltaNoToque ? saldo.Delta : saldo.Texto, centered, cashColor);
                        if (!layout.Android && cashAnim)
                        {
                            float age = 1f - restante / CostaHudSaldo.Duracao;
                            Color deltaColor = saldo.Ganhou
                                ? new Color(.46f, .88f, .56f, 1f - age * .75f)
                                : new Color(1f, .49f, .39f, 1f - age * .75f);
                            float deslocamento = reduzirMovimento ? 0f : age * 10f;
                            Rect deltaRect = layout.DeltaDoSaldo(cartao, touch, deslocamento);
                            if (deltaRect.width > 0f)
                                Label(deltaRect, saldo.Delta, small, deltaColor);
                        }
                        if (dirtyCash > 0)
                        {
                            if (cachedDirtyCash != dirtyCash || cachedDirtyPt != Portuguese)
                            {
                                cachedDirtyCash = dirtyCash;
                                cachedDirtyPt = Portuguese;
                                cachedDirtyText = L($"DIRTY ${dirtyCash:N0}", $"SUJO ${dirtyCash:N0}");
                            }
                            Rect sujoRect = new(cartao.x, cartao.yMax + 3f, cartao.width, 20f);
                            Box(sujoRect, Panel);
                            Box(new Rect(sujoRect.x + 4f, sujoRect.y + 4f, 3f, 12f), HarborBlockout.Amber);
                            Label(new Rect(sujoRect.x + 10f, sujoRect.y, sujoRect.width - 14f, sujoRect.height),
                                cachedDirtyText, small, HarborBlockout.Amber);
                        }
                    }
                    GUI.color = color;
                }
            }
            float kitAlfa = kitVisibility * hudDinamico.OpacidadeBarras;
            if (kitAlfa > 0.01f)
            {
                GUI.color = Fade(color, kitAlfa);
                DrawLoadout(width, height + (reduzirMovimento ? 0f : (1 - kitVisibility) * 8f), arsenal, touch, gamepad, Mathf.Max(44, statusY + 42), layout.Android);
            }
            GUI.color = color;
            var retorno = arsenal.RetornoDeAcao(reduzirMovimento);
            if (arsenal.Armed && ((!driving && full) || aiming || retorno.Tipo != CostaEcoDeAcao.Marca.Neutra))
            {
                Vector2 aim = safe.ViewportPoint(.5f, .5f);
                DrawCrosshair(aim.x, aim.y, retorno);
            }

            if (layout.Android)
            {
                float y = CostaFaixasHud.TopoDaAcao(fimObjetivo);
                float alturaAcao = CostaFaixasHud.AlturaDaAcao(y, faixaToque, acao.Caixa.Altura);
                if (alturaAcao >= 25f)
                {
                    DesenharAcao(canal.Centro, y, acao, alturaAcao);
                    y += alturaAcao + 5f;
                }
                if (notice.Length > 0)
                    DrawNotice(canal.Centro, y, canal.Largura, notice, safe.Scale, faixaToque);
            }
            else
            {
                if (notice.Length > 0)
                {
                    float yAviso = Mathf.Max(touch ? 171f : wantedLevel > 0 ? 91f : 61f, fimObjetivo + 7f);
                    DrawNotice(canal.Centro, yAviso, Mathf.Min(canal.Largura, 430f), notice, safe.Scale);
                }
                if (prompt.Length > 0)
                {
                    // Acima dos slots, entre a pilha de estado e o cartão de equipamento.
                    float rodape = layout.Xbox ? 35f : 8f;
                    if (!touch && kitVisibility > 0f) rodape = 65f;
                    float limite = touch ? width - 36 : Mathf.Clamp(width - 362, 150, 520);
                    DrawInputPrompt(width * .5f, touch ? height * .60f : height - rodape - 31,
                        limite, prompt, safe.Scale, height - rodape);
                }
                if (layout.Xbox && atalhosAte <= 0)
                    atalhosAte = Time.unscaledTime + 5f;
                if (layout.Xbox && atalhosTv.mapa != null &&
                    CostaHudContexto.Mostrar(adaptativo, true, contextual && prompt.Length == 0 && Time.unscaledTime < atalhosAte, HudFixo.Atalhos))
                {
                    float x = (width - 408f) * .5f;
                    AtalhoXbox(x, height - 30f, atalhosTv.mapa, L("Map", "Mapa"));
                    AtalhoXbox(x + 136f, height - 30f, atalhosTv.mochila, L("Bag", "Mochila"));
                    AtalhoXbox(x + 272f, height - 30f, atalhosTv.pausa, L("Pause", "Pausa"));
                }
            }

            if (arrest > 0)
            {
                float y = layout.Android ? 182f : height * .67f;
                float center = layout.Android ? layout.CentroAndroid : width * .5f;
                string texto = L("Arrest in progress", "Prisão em andamento");
                if (layout.Android)
                    AndroidChip(layout, y, 24, texto, Danger);
                else
                    CenterChip(width, y, texto, Danger, 258);
                Box(new Rect(center - 62, y + 25, 124, 3), Edge);
                Box(new Rect(center - 62, y + 25, 124 * Mathf.Clamp01(arrest), 3), Danger);
            }

            if (destination is Vector3 target && view != null && Event.current.type == EventType.Repaint)
            {
                // O ícone e a legenda ficam acima do alvo; não cortar a cabeça
                // do personagem nem o teto do veículo no terço inferior.
                Vector2 point = safe.ViewportPoint(viewport.x, viewport.y);
                Vector3 topoAtor = view.WorldToViewportPoint(player + Vector3.up * (driving ? 2.4f : 2.05f));
                Vector2 ator = topoAtor.z > 0f ? safe.ViewportPoint(topoAtor.x, topoAtor.y) : new(width*.5f, height*.54f);
                float margem = layout.Android ? layout.LimiteEsquerdoAndroid : layout.Xbox ? 222f : 179f;
                float topoDoSelo = layout.Android ? CostaHudLayout.FaixaAndroid + 3f : layout.Xbox ? 192f : 155f;
                var selo = CostaControlesHud.Farol(point.x, point.y, width, height, margem,
                    Mathf.Max(topoDoSelo, fimObjetivo + 8f), ator.x, ator.y, driving, viewport.z <= 0f, side < 0f);
                bool offscreen = selo.Seta != 0;
                UpdateMarkerVisibility(view, player, target, offscreen);
                var marker = (Mathf.CeilToInt(Vector3.Distance(player, target)),
                    CostaHudTexto.NivelRelativo(target.y - player.y), selo.Seta);
                if (markerState != marker)
                {
                    markerState = marker;
                    markerText = CostaHudTexto.DistanciaComNivel(marker.Item1, marker.Item2);
                }
                marcadorCompacto ??= new GUIStyle(centered) { fontSize = 12 };
                iconeDoDestino ??= new GUIStyle(centered) { fontSize = 15 };
                float cx = selo.X, cy = selo.Y;
                GUI.color = Fade(color, offscreen ? 1f : markerOpacity * Mathf.Lerp(.25f, 1f, Mathf.InverseLerp(2, 22, marker.Item1)));
                string icone = selo.Seta switch { -1 => "←", 1 => "→", -2 => "↑", 2 => "↓", _ => "◆" };
                Label(new Rect(cx - 11, cy + 1, 22, 18), icone, iconeDoDestino, Color.black);
                Label(new Rect(cx - 11, cy, 22, 18), icone, iconeDoDestino, corRota);
                measure.text = markerText;
                float placa = Mathf.Min(88f, marcadorCompacto.CalcSize(measure).x + 11f);
                Box(new Rect(cx - placa * .5f, cy + 16, placa, 18), Panel);
                Label(new Rect(cx - placa * .5f, cy + 16, placa, 18), markerText, marcadorCompacto, Paper);
                GUI.color = color;
            }
            GUI.matrix = old;
        }

        internal static string Relogio(int segundos) =>
            (segundos / 60).ToString("00") + ":" + (segundos % 60).ToString("00");

        private void UpdateMarkerVisibility(Camera view, Vector3 player, Vector3 target, bool offscreen)
        {
            float now = Time.unscaledTime;
            bool mudou = (lastOcclusionTarget - target).sqrMagnitude > 2.25f;
            if (offscreen || view == null)
            {
                behindGeometry = false;
                sampleOcclusionAfter = 0;
            }
            else if (mudou || now >= sampleOcclusionAfter)
            {
                sampleOcclusionAfter = now + .16f;
                lastOcclusionTarget = target;
                Vector3 start = view.transform.position;
                Vector3 delta = target + Vector3.up * 1.35f - start;
                float length = delta.magnitude;
                // A capped ray tests only the near, potentially covering geometry.
                // Avoid tracing transparent triggers or treating the nearby player as a wall.
                behindGeometry = length > 2.5f && Physics.Raycast(start, delta / length, out RaycastHit hit,
                    Mathf.Min(95f, length - .7f), view.cullingMask & Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && (hit.point - player).sqrMagnitude > 2.25f;
            }
            markerOpacity = Mathf.Lerp(markerOpacity, behindGeometry ? .62f : 1f, FadeDamping);
        }

        internal static float Approach(float value, bool visible, float damping)
        {
            float target = visible ? 1 : 0;
            float next = Mathf.Lerp(value, target, damping);
            return Mathf.Abs(target - next) < .005f ? target : next;
        }

        private static Color Fade(Color color, float visibility) =>
            new(color.r, color.g, color.b, color.a * visibility);

        private float TextWidth(string text, float maxWidth)
        {
            measure.text = text;
            return Mathf.Min(maxWidth, centered.CalcSize(measure).x + 12);
        }

        private CostaHudTexto.Caixa MedirTexto(string texto, float larguraMaxima, float alturaMinima,
            float escala, bool quebrar = true)
        {
            textoComQuebra ??= new GUIStyle(centered) { wordWrap = true };
            measure.text = texto;
            return CostaHudTexto.Medir(centered, quebrar ? textoComQuebra : null, measure, larguraMaxima, alturaMinima, escala);
        }

        private void MostrarTexto(float x, float y, CostaHudTexto.Caixa caixa, string texto, Color cor)
        {
            Box(new Rect(x, y, caixa.Largura, caixa.Altura), Panel);
            Label(caixa.Interior(x, y), texto, caixa.Quebrar ? textoComQuebra : centered, cor);
        }

        private GUIStyle wrappedCentered;

        private void AtalhoXbox(float x, float y, string botao, string acao)
        {
            Box(new Rect(x, y, 126, 28), Panel);
            CostaPadBindings.DesenharIcone(new Rect(x + 4, y + 2, CostaPadBindings.LarguraIcone(botao), 24), botao, centered);
            Label(new Rect(x + 51, y, 72, 28), acao, small, Paper);
        }

        private void DrawChip(float x, float y, float width, string text, Color color, float fixedHeight = 0)
        {
            wrappedCentered ??= new GUIStyle(centered) { wordWrap = true, padding = new RectOffset(6, 6, 3, 3) };
            measure.text = text;
            float h = fixedHeight > 0 ? fixedHeight : Mathf.Max(24f, wrappedCentered.CalcHeight(measure, width));
            Rect rect = new(x, y, width, h);
            Box(rect, Panel);
            Label(rect, text, wrappedCentered, color);
        }

        private void CenterChip(float width, float y, string text, Color color, float maxWidth)
        {
            float size = TextWidth(text, maxWidth);
            DrawChip((width - size) / 2, y, size, text, color);
        }

        private void AndroidChip(CostaHudLayout layout, float y, float height, string text, Color color)
        {
            var card = MedirTexto(text, layout.LarguraCentral, height, layout.Safe.Scale);
            MostrarTexto(layout.CentroAndroid - card.Largura * .5f, y, card, text, color);
        }

        private (int sentido, int distancia, bool pt)? estadoRota;
        private string textoRota;
        private CostaFaixasHud.Avisos avisos;
        private string noticePresented, ultimoAvisoRecebido;
        private int noticeFrame = -1, prioridadeRecebida;
        private bool noticeUrgenteNoFrame;
        private string lastNoticeStyle;
        private CostaHudTexto.TipoAviso noticeKind;

        private string PresentNotice(string incoming, bool urgente)
        {
            if (noticeFrame == Time.frameCount && noticeUrgenteNoFrame == urgente)
                return noticePresented ?? "";
            noticeFrame = Time.frameCount;
            noticeUrgenteNoFrame = urgente;
            if (incoming != ultimoAvisoRecebido)
            {
                ultimoAvisoRecebido = incoming;
                prioridadeRecebida = (int)CostaHudTexto.ClassificarAviso(incoming);
            }
            return noticePresented = avisos.Apresentar(incoming, prioridadeRecebida, Time.unscaledTimeAsDouble, urgente);
        }

        internal void LimparAvisos()
        {
            avisos = default;
            noticeFrame = -1;
            noticePresented = null;
        }

        private void DrawNotice(float middle, float y, float maxWidth, string notice, float scale, float bottom = float.PositiveInfinity)
        {
            if (!string.Equals(lastNoticeStyle, notice, System.StringComparison.Ordinal))
            {
                lastNoticeStyle = notice;
                noticeKind = CostaHudTexto.ClassificarAviso(notice);
            }
            Color ink = noticeKind == CostaHudTexto.TipoAviso.Erro ? Danger :
                noticeKind == CostaHudTexto.TipoAviso.Sucesso ? HarborBlockout.Mint : Paper;
            const float iconWidth = 24f;
            var card = MedirTexto(notice, maxWidth - iconWidth, 26f, scale);
            if (y + card.Altura > bottom)
                return;
            float width = card.Largura + iconWidth;
            float x = middle - width * .5f;
            Box(new Rect(x, y, width, card.Altura), Panel);
            Box(new Rect(x, y, 2f, card.Altura), ink);
            string sign = noticeKind == CostaHudTexto.TipoAviso.Erro ? "!" :
                noticeKind == CostaHudTexto.TipoAviso.Sucesso ? "✓" : "i";
            Label(new Rect(x + 4f, y, iconWidth - 5f, card.Altura), sign, centered, ink);
            Label(card.Interior(x + iconWidth, y), notice, card.Quebrar ? textoComQuebra : centered, Paper);
        }

        private readonly struct MedidaDeAcao
        {
            internal readonly CostaHudTexto.Caixa Caixa;
            internal readonly float Icone, Recuo;
            internal readonly bool Teclado;
            internal MedidaDeAcao(CostaHudTexto.Caixa caixa, float icone, float recuo, bool teclado) =>
                (Caixa, Icone, Recuo, Teclado) = (caixa, icone, recuo, teclado);
        }

        private MedidaDeAcao MedirAcao(string prompt, float maxWidth, float scale)
        {
            var state = (prompt, CostaUi.Entrada);
            if (state != parsedPrompt)
            {
                parsedPrompt = state;
                promptAction = prompt;
                promptButton = null;
                promptTouch = false;
                if (state.Item2 != CostaUi.Origem.Toque && prompt[0] == '[' &&
                    prompt.IndexOf(']') is > 1 and < 25)
                {
                    int end = prompt.IndexOf(']');
                    string action = prompt.Substring(end + 1).TrimStart();
                    if (action.Length > 0)
                    {
                        promptButton = prompt.Substring(1, end - 1);
                        promptAction = action;
                    }
                }
                else if (state.Item2 == CostaUi.Origem.Toque)
                {
                    // Same action glyph used by CostaTouch.Use. Avoid drawing a
                    // keyboard badge above a touch-only interaction.
                    string action = L("Use", "Usar");
                    if (prompt.StartsWith(action + " ", System.StringComparison.OrdinalIgnoreCase))
                    {
                        promptTouch = true;
                        promptAction = prompt.Substring(action.Length).TrimStart();
                    }
                }
            }
            bool teclado = state.Item2 != CostaUi.Origem.Controle && !promptTouch && promptButton != null;
            float glyphWidth = promptTouch ? 26f : teclado ? Mathf.Max(25f, TextWidth(promptButton, maxWidth * .42f))
                : promptButton != null ? Mathf.Min(52f, CostaPadBindings.LarguraIcone(promptButton)) : 0f;
            float gap = glyphWidth > 0f ? glyphWidth + 11f : 0f;
            return new MedidaDeAcao(MedirTexto(promptAction, maxWidth - gap, 30f, scale), glyphWidth, gap, teclado);
        }

        private void DrawInputPrompt(float middle, float y, float maxWidth, string prompt, float scale, float bottom)
        {
            var acao = MedirAcao(prompt, maxWidth, scale);
            float altura = Mathf.Min(bottom, acao.Caixa.Altura);
            if (altura < 25f) return;
            DesenharAcao(middle, Mathf.Clamp(y, 0f, bottom - altura), acao, altura);
        }

        private void DesenharAcao(float middle, float y, MedidaDeAcao acao, float altura)
        {
            var card = acao.Caixa;
            float width = card.Largura + acao.Recuo;
            float x = middle - width * .5f;
            Box(new Rect(x, y, width, altura), Panel);
            Rect badge = new(x + 5f, y + (altura - 23f) * .5f, acao.Icone, 23f);
            if (promptTouch && Event.current.type == EventType.Repaint)
            {
                promptTouchIcons ??= new CostaTouchIcons();
                Color old = GUI.color;
                GUI.color = old * HarborBlockout.Amber;
                GUI.DrawTexture(badge, promptTouchIcons.Rim);
                GUI.DrawTexture(badge, promptTouchIcons.Icon((int)CostaTouch.Control.Use));
                GUI.color = old;
            }
            else if (acao.Teclado)
            {
                Box(badge, Foam);
                Label(badge, promptButton, centered, Color.black);
            }
            else if (promptButton != null)
                CostaPadBindings.DesenharIcone(badge, promptButton, centered);
            Rect corpo = card.Interior(x + acao.Recuo, y);
            corpo.height = Mathf.Min(corpo.height, altura - 6f);
            Label(corpo, promptAction, card.Quebrar ? textoComQuebra : centered, Paper);
        }

        private void DrawLoadout(float width, float height, HarborArsenal arsenal, bool touch, bool gamepad,
            float touchTop, bool android)
        {
            float slotWidth = touch ? 90 : 114;
            float start = width - (touch ? 18 : 24) - slotWidth * 3;
            float slotsY = touch ? touchTop + 50 : height - 59;
            var equipment = (arsenal.Heavy, arsenal.Owned(arsenal.Heavy), arsenal.Owned(0), Portuguese, !touch && !gamepad);
            bool changed = slotState != equipment;
            slotState = equipment;
            for (int i = 0; !android && i < 3; i++)
            {
                int weapon = i == 0 ? 0 : i == 1 ? arsenal.Heavy : HarborArsenal.Knife;
                bool selected = weapon >= 0 && weapon == arsenal.Slot;
                Rect slot = new(start + i * slotWidth, slotsY, slotWidth - 3, 25);
                Box(slot, selected ? new Color(.055f, .24f, .255f, .97f) : Panel);
                bool owned = arsenal.Owned(weapon);
                Color edge = selected ? Foam : owned ? Edge : Color.clear;
                if (edge.a > 0)
                    Box(new Rect(slot.x, slot.y + slot.height - 2, slot.width, 2), edge);
                if (changed)
                {
                    string slotText = owned ? Weapon(weapon) : i == 0 ? L("Pistol —", "Pistola —") : L("Heavy —", "Pesada —");
                    slotLabels[i] = touch || gamepad ? slotText : $"{i + 1} {slotText}";
                }
                Label(slot, slotLabels[i], centered, selected ? Paper : Muted);
            }

            Rect card = android ? new(CostaHudLayout.MargemAndroid, 166, 134, 42)
                : new(touch ? start : width - 173, slotsY - 50, 146, 47);
            Box(card, Panel);
            if (arsenal.Armed && !arsenal.KnifeEquipped && arsenal.Capacity > 0)
            {
                float ammo = Mathf.Clamp01(arsenal.Loaded / (float)arsenal.Capacity);
                Box(new Rect(card.x + 6, card.yMax - 3, card.width - 12, 2), Edge);
                if (ammo > 0)
                    Box(new Rect(card.x + 6, card.yMax - 3, (card.width - 12) * ammo, 2), ammo < .25f ? Danger : Foam);
            }
            float larguraTexto = card.width - 16;
            float linha = android ? 16 : 18;
            if (!arsenal.Armed)
            {
                Label(new Rect(card.x + 8, card.y + 2, larguraTexto, 19), L("UNARMED", "DESARMADO"), small, Muted);
                Label(new Rect(card.x + 8, card.y + linha, larguraTexto, 25), L("Shop on map", "Armaria no mapa"), small, Paper);
                return;
            }

            var state = (arsenal.Slot, arsenal.Loaded, arsenal.Capacity, arsenal.Reloading, Portuguese);
            if (ammoState != state)
            {
                if (!ammoState.HasValue || ammoState.Value.Weapon != arsenal.Slot || ammoState.Value.Portuguese != Portuguese)
                    weaponTitle = Weapon(arsenal.Slot).ToUpperInvariant();
                ammoState = state;
                ammoText = arsenal.KnifeEquipped ? L("Melee", "Corpo a corpo")
                    : arsenal.Reloading ? L("Reloading…", "Recarregando…") : $"{arsenal.Loaded:00} / {arsenal.Capacity:00}";
            }
            Label(new Rect(card.x + 8, card.y + 2, larguraTexto, 19), weaponTitle, small, Muted);
            Label(new Rect(card.x + 8, card.y + linha, larguraTexto, 25), ammoText, title,
                arsenal.Loaded == 0 ? HarborBlockout.Amber : Paper);
        }

        internal static void DrawCrosshair(float x, float y, CostaEcoDeAcao.Quadro sinal)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (sinal.Tipo == CostaEcoDeAcao.Marca.Neutra)
            {
                Box(new Rect(x - 9, y - 1, 5, 2), Paper);
                Box(new Rect(x + 4, y - 1, 5, 2), Paper);
                Box(new Rect(x - 1, y - 9, 2, 5), Paper);
                Box(new Rect(x - 1, y + 4, 2, 5), Paper);
                return;
            }

            Matrix4x4 anterior = GUI.matrix;
            Color tinta = CostaTvSettings.ContrasteNaTv ? Color.white : sinal.Tipo switch
            {
                CostaEcoDeAcao.Marca.Acerto => Foam,
                CostaEcoDeAcao.Marca.Baixa => Danger,
                _ => HarborBlockout.Amber
            };
            tinta.a = sinal.Opacidade;
            Color contorno = new(0f, 0f, 0f, sinal.Opacidade);
            try
            {
                Vector2 centro = new(x, y);
                if (sinal.Escala > 1f)
                    GUIUtility.ScaleAroundPivot(new Vector2(sinal.Escala, sinal.Escala), centro);
                // A forma distingue inclusive em alto contraste ou sem animação.
                switch (sinal.Tipo)
                {
                    case CostaEcoDeAcao.Marca.Baixa:
                        GUIUtility.RotateAroundPivot(45f, centro);
                        Traco(-7f, -7f, 14f, 2f);
                        Traco(-7f, 5f, 14f, 2f);
                        Traco(-7f, -5f, 2f, 10f);
                        Traco(5f, -5f, 2f, 10f);
                        break;
                    case CostaEcoDeAcao.Marca.Acerto:
                        GUIUtility.RotateAroundPivot(45f, centro);
                        Traco(-12f, -1f, 7f, 2f);
                        Traco(5f, -1f, 7f, 2f);
                        Traco(-1f, -12f, 2f, 7f);
                        Traco(-1f, 5f, 2f, 7f);
                        break;
                    case CostaEcoDeAcao.Marca.Bloqueio:
                        Traco(-11f, -7f, 3f, 14f);
                        Traco(8f, -7f, 3f, 14f);
                        break;
                    case CostaEcoDeAcao.Marca.Cobertura:
                        Traco(-10f, -1.5f, 20f, 3f);
                        Traco(-10f, -7f, 2f, 5f);
                        Traco(8f, -7f, 2f, 5f);
                        break;
                    case CostaEcoDeAcao.Marca.Aguarde:
                        Traco(-8f, -1.5f, 3f, 3f);
                        Traco(-1.5f, -1.5f, 3f, 3f);
                        Traco(5f, -1.5f, 3f, 3f);
                        break;
                }
            }
            finally { GUI.matrix = anterior; }

            void Traco(float dx, float dy, float largura, float altura)
            {
                Box(new Rect(x + dx - 1, y + dy - 1, largura + 2, altura + 2), contorno);
                Box(new Rect(x + dx, y + dy, largura, altura), tinta);
            }
        }

        internal enum MissionChoice { None, Retry, Back }

        private GUIStyle motivoFalhaMissao, proximoPassoMissao;
        private string ultimoMotivoDaFalha;
        private int tamanhoMotivoDaFalha;

        private static int FonteDoMotivo(int preferida, float altura, System.Func<int, float> medir)
        {
            // Motivos longos ficam em duas linhas quando possível. Manter uma
            // fonte mínima evita trocar uma frase cortada por texto ilegível.
            const int minima = 13;
            int tamanho = System.Math.Max(minima, preferida);
            while (tamanho > minima && medir(tamanho) > altura)
                tamanho--;
            return tamanho;
        }

        private void MostrarMotivoDaFalha(Rect area, string texto)
        {
            motivoFalhaMissao ??= new GUIStyle(title) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
            if (ultimoMotivoDaFalha != texto || tamanhoMotivoDaFalha == 0)
            {
                ultimoMotivoDaFalha = texto;
                measure.text = texto;
                tamanhoMotivoDaFalha = FonteDoMotivo(title.fontSize, area.height, tamanho =>
                {
                    motivoFalhaMissao.fontSize = tamanho;
                    return motivoFalhaMissao.CalcHeight(measure, area.width);
                });
            }
            motivoFalhaMissao.fontSize = tamanhoMotivoDaFalha;
            Label(area, texto, motivoFalhaMissao, Muted);
        }

        internal MissionChoice DrawMissionResult(string heading, string message, Color accent)
        {
            Matrix4x4 old = GUI.matrix;
            SafeAreaFitter safe = Begin();
            float width = safe.Width;
            float height = safe.Height;
            Box(safe.FullScreenInHud, MissionOverlay);
            Rect card = new((width - 470) / 2, (height - 184) / 2, 470, 184);
            bool contraste = CostaTvSettings.ContrasteNaTv;
            Box(card, contraste ? Color.black : Panel);
            Box(new Rect(card.x, card.y, card.width, 3), contraste ? Color.white : accent);
            Label(new Rect(card.x + 24, card.y + 16, 422, 48), heading, resultTitle, Paper);
            MostrarMotivoDaFalha(new Rect(card.x + 24, card.y + 65f, 422f, 50f),
                string.IsNullOrWhiteSpace(message)
                    ? L("The current stage was interrupted.", "A etapa atual foi interrompida.")
                    : message);
            bool tentar = CostaUi.Button(new Rect(card.x + 24, card.yMax - 58, 205, 42),
                L("Try again", "Tentar novamente"), missionButton);
            bool voltar = CostaUi.Button(new Rect(card.x + 241, card.yMax - 58, 205, 42),
                L("Back to main menu", "Voltar ao menu principal"), missionButton);
            proximoPassoMissao ??= new GUIStyle(centered) { fontSize = 12 };
            Label(new Rect(card.x + 24f, card.yMax - 15f, 422f, 14f),
                L("Retry resumes the stage if a safe spot is available.",
                  "A etapa recomeça se houver um ponto seguro."), proximoPassoMissao, Muted);
            GUI.matrix = old;
            return tentar ? MissionChoice.Retry : voltar ? MissionChoice.Back : MissionChoice.None;
        }

        internal void DrawResult(string heading, string message, string retry, Color accent)
        {
            Matrix4x4 old = GUI.matrix;
            SafeAreaFitter safe = Begin();
            float width = safe.Width;
            float height = safe.Height;
            Box(safe.FullScreenInHud, ResultOverlay);
            Rect card = new((width - 450) / 2, (height - 148) / 2, 450, 148);
            Box(card, Panel);
            Box(new Rect(card.x, card.y, card.width, 2), accent);
            Label(new Rect(card.x + 22, card.y + 13, 406, 58), heading, resultTitle, Paper);
            Label(new Rect(card.x + 22, card.y + 73, 406, 25), message, title, Muted);
            Label(new Rect(card.x + 22, card.y + 108, 406, 21), retry, small, accent);
            GUI.matrix = old;
        }

        private SafeAreaFitter Begin(SafeAreaFitter? gameplay = null)
        {
            if (title == null)
            {
                bool tv = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
                title = MakeStyle(tv ? 20 : 17, FontStyle.Bold, TextAnchor.MiddleLeft);
                small = MakeStyle(tv ? 15 : 12, FontStyle.Bold, TextAnchor.MiddleLeft);
                centered = MakeStyle(tv ? 16 : 12, FontStyle.Bold, TextAnchor.MiddleCenter);
                resultTitle = MakeStyle(37, FontStyle.Bold, TextAnchor.MiddleLeft);
                missionButton = MakeStyle(14, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            SafeAreaFitter safe = gameplay ?? SafeAreaFitter.Current;
            Vector2 origin = safe.TopLeft;
            GUI.matrix = Matrix4x4.TRS(new Vector3(origin.x, origin.y, 0), Quaternion.identity,
                new Vector3(safe.Scale, safe.Scale, 1));
            return safe;
        }

        private static GUIStyle MakeStyle(int size, FontStyle font, TextAnchor alignment)
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = font,
                alignment = alignment,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset()
            };
        }

        private readonly System.Collections.Generic.Dictionary<GUIStyle, GUIStyle> fontesDaTela = new(5);

        internal static Rect PixelsDoHud(Rect r, float escala, float x, float y)
        {
            float esquerda = Mathf.Round(r.xMin * escala + x);
            float topo = Mathf.Round(r.yMin * escala + y);
            return Rect.MinMaxRect(esquerda, topo,
                Mathf.Max(esquerda + 1, Mathf.Round(r.xMax * escala + x)),
                Mathf.Max(topo + 1, Mathf.Round(r.yMax * escala + y)));
        }

        private void Label(Rect rect, string content, GUIStyle style, Color color)
        {
            Color tinta = CostaTvSettings.ContrasteNaTv && (color == Muted || color == Paper) ? Color.white : color;
            Matrix4x4 matriz = GUI.matrix;
            float escala = matriz.m00;
            // Texto corrido mantém a mesma quebra usada por MedirTexto. Não desfazer
            // uma rotação ou uma escala não uniforme de uma interface que nos chamou.
            bool alinhado = escala > 0f && escala == matriz.m11 && matriz.m01 == 0f && matriz.m10 == 0f;
            if (!alinhado || style.wordWrap || style.fontSize * escala < 8f)
            {
                style.normal.textColor = tinta;
                GUI.Label(rect, content, style);
                return;
            }

            // Rasteriza a fonte no tamanho final, depois da reconstrução da cena.
            // Usar a resolução da tela, nunca screen * renderScale. Reutilizar estilos.
            if (!fontesDaTela.TryGetValue(style, out GUIStyle fonte))
                fontesDaTela.Add(style, fonte = new GUIStyle(style));
            int pixels = Mathf.FloorToInt(style.fontSize * escala + .001f);
            if (fonte.fontSize != pixels) fonte.fontSize = pixels;
            Rect destino = PixelsDoHud(rect, escala, matriz.m03, matriz.m13);
            fonte.normal.textColor = tinta;
            GUI.matrix = Matrix4x4.identity;
            try { GUI.Label(destino, content, fonte); }
            finally { GUI.matrix = matriz; }
        }

#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX
        internal void ReferenciaDeNitidez(string texto)
        {
            Matrix4x4 anterior = GUI.matrix;
            try
            {
                var safe = Begin(CostaHudLayout.Current.Safe);
                float largura = Mathf.Min(safe.Width - 16f, TextWidth(texto, 310f) + 12f);
                Rect cartao = new(8f, safe.Height - 34f, largura, 26f);
                Box(cartao, Panel);
                Label(cartao, texto, centered, Paper);
            }
            finally { GUI.matrix = anterior; }
        }
#endif

        private static void Box(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0 || rect.height <= 0) return;
            Color originalColor = GUI.color;
            if (color == Panel && rect.height >= 18f)
            {
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                    CostaTvSettings.ContrasteNaTv ? Color.black : color, 0, 5);
                return;
            }
            GUI.color = originalColor * color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = originalColor;
        }
    }
}
