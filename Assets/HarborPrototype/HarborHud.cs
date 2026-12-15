using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class HarborHud
    {
        internal enum Mode { Full, Contextual, Minimal }
        private float mapVisibility = 1, kitVisibility;
        private float equipmentUntil;
        private bool navegacaoAdaptada = true;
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
        private static float FadeDamping => 1f - Mathf.Exp(-Mathf.Min(Time.unscaledDeltaTime, .08f) * 15f);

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
        private (int Level, bool Portuguese) wantedState;
        private string wantedText;
        private (int Weapon, int Loaded, int Capacity, bool Reloading, bool Portuguese)? ammoState;
        private string weaponTitle, ammoText;
        private int lastCash = -1;
        private string cashText;
        private int cashAnimAmount;
        private int cashDeltaAmount = int.MinValue;
        private string cashDeltaText;
        private float cashAnimUntil;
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
            bool danger, bool touch, int velocimetro)
        {
            float damping = FadeDamping;
            bool adaptativo = CostaHudContexto.Adaptativo(mode);
            bool navegando = speed >= 0f || navegacaoAdaptada;
            bool mapa = CostaHudContexto.Mostrar(adaptativo || mode == Mode.Contextual,
                mode == Mode.Full, mode == Mode.Contextual && (navegando || danger), HudFixo.Mapa);
            mapVisibility = Approach(mapVisibility, mapa, damping);
            bool fixarMedidores = adaptativo && CostaHudContexto.Fixado(HudFixo.Medidores);
            meters.Update(speed, stamina, health, armor, mode, danger, touch, mapVisibility, damping, velocimetro, fixarMedidores);
        }

        internal void DrawBossHealth(int health, int maximum)
        {
            Matrix4x4 previous = GUI.matrix;
            var layout = CostaHudLayout.Current;
            SafeAreaFitter safe = Begin(layout.Safe);
            float width = Mathf.Min(280f, safe.Width * .33f);
            float x = (layout.Android ? layout.CentroAndroid : safe.Width * .5f) - width * .5f;
            float deslocamento = layout.Android ? 42f : 0;
            Label(new Rect(x, 117 + deslocamento, width, 18), L("Armored target", "Alvo blindado"), centered, Paper);
            Box(new Rect(x, 137 + deslocamento, width, 8), Panel);
            Box(new Rect(x, 137 + deslocamento, width * health / maximum, 8), Danger);
            GUI.matrix = previous;
        }

        internal bool MiniMapPressed()
        {
            Event input = Event.current;
            if (mapVisibility <= .3f || !GUI.enabled ||
                input.type != EventType.MouseDown && input.type != EventType.Repaint)
                return false;

            Matrix4x4 previous = GUI.matrix;
            var layout = CostaHudLayout.Current;
            Begin(layout.Safe);
            Rect area = layout.MiniMapa(mapVisibility);
            area.yMin -= 19;
            bool pressed = input.type == EventType.MouseDown && input.button == 0 && area.Contains(input.mousePosition);
            if (input.type == EventType.Repaint && CostaTouch.Available && Touchscreen.current is { } screen)
            {
                foreach (var finger in screen.touches)
                {
                    if (finger.press.wasPressedThisFrame && area.Contains(GUIUtility.ScreenToGUIPoint(
                            CostaTouch.ScreenPoint(finger.position.ReadValue()))))
                    {
                        pressed = true;
                        break;
                    }
                }
            }
            GUI.matrix = previous;
            if (pressed && input.type == EventType.MouseDown)
                input.Use();
            return pressed;
        }

        internal void DrawRun(Camera view, Vector3 player, float heading, Vector3? destination, Vector3 viewport, float side,
            string objective, float timer, int wantedLevel, string notice, string prompt, float arrest, bool driving,
            HarborArsenal arsenal, bool touch, bool gamepad, Mode mode, bool aiming, int cash = -1,
            (string mapa, string mochila, string pausa) atalhosTv = default, string fps = null, float hora = 0f,
            bool reduzirMovimento = false)
        {
            Matrix4x4 old = GUI.matrix;
            var layout = CostaHudLayout.Current;
            SafeAreaFitter safe = Begin(layout.Safe);
            float width = safe.Width;
            float height = safe.Height;

            Color color = GUI.color;
            bool full = mode == Mode.Full;
            bool contextual = mode == Mode.Contextual;
            bool danger = wantedLevel > 0 || arrest > 0 || aiming;
            bool adaptativo = CostaHudContexto.Adaptativo(mode);
            navegacaoAdaptada = destination.HasValue || driving;
            if (view != null && CostaHudContexto.Mostrar(adaptativo, mode != Mode.Minimal, contextual && (navegacaoAdaptada || danger), HudFixo.Bussola))
            {
                float compassWidth = layout.Android ? Mathf.Min(layout.LarguraCentral, 255f)
                    : Mathf.Min(width * (layout.Xbox ? .38f : .32f), layout.Xbox ? 330f : 280f);
                float compassCenter = layout.Android ? layout.CentroAndroid : width * .5f;
                map.DrawCompass(new Rect(compassCenter - compassWidth * .5f, 4f, compassWidth, layout.Xbox ? 20f : 16f),
                    view, heading, player, destination);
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
                if (view != null)
                    ultimoOlharMinimapa = CostaMarcadorJogador.Angulo(view.transform.forward, ultimoOlharMinimapa);
                map.DrawMini(layout.MiniMapa(mapVisibility), player, heading,
                    view != null ? ultimoOlharMinimapa : heading, destination, wantedLevel, safe.Scale);
                GUI.color = color;
            }

            float statusMaxW = layout.Android ? CostaHudLayout.LarguraMedidor : layout.Xbox ? 208f : 178f;
            float statusX = layout.Android ? layout.ColunaDireita : width - statusMaxW - 18;
            float statusY = layout.Xbox ? 39f : 22f;
            int minuto = Mathf.FloorToInt(Mathf.Repeat(hora, 24f) * 60f);
            if (minutoExibido != minuto)
            {
                minutoExibido = minuto;
                horaExibida = Relogio(minuto);
            }
            DrawChip(width - 158f, 2f, 68f, horaExibida, Paper, 18f);
            if (!string.IsNullOrEmpty(fps))
                DrawChip(width - 84f, 2f, 66f, fps, Paper, 18f);
            if (wantedLevel > 0)
            {
                if (wantedLevel != lastWantedLevel)
                {
                    lastWantedLevel = wantedLevel;
                    wantedFlashAt = Time.unscaledTime;
                }
                var state = (wantedLevel, Portuguese);
                if (wantedState != state)
                {
                    wantedState = state;
                    wantedText = L("WANTED  ", "PROCURADO  ") + wantedLevel;
                }
                float flash = CostaTvSettings.ReduzirClaroes ? 0 : Mathf.Clamp01(1f - (Time.unscaledTime - wantedFlashAt) / .72f);
                Color corProcurado = Color.Lerp(Danger, Color.white, flash * .65f);
                float h = layout.Xbox ? 33f : 26f;
                Box(new Rect(statusX, statusY, statusMaxW, h), Panel);
                Label(new Rect(statusX + 4, statusY, statusMaxW - 8, h - 5), wantedText, centered, corProcurado);
                float passo = (statusMaxW - 12f) / CostaSession.MaxWanted;
                for (int i = 0; i < CostaSession.MaxWanted; i++)
                    Box(new Rect(statusX + 7 + passo * i, statusY + h - 6, passo - 2, 3),
                        i < wantedLevel ? corProcurado : Edge);
                statusY += h + 5f;
            }
            else
                lastWantedLevel = 0;
            float fimObjetivo = 0f;
            float faixaToque = layout.Android
                ? Mathf.Min(height - 24f, arrest > 0 ? 176f : CostaHudLayout.FaixaAndroid - 6f) : height;
            bool rotaEmDestaque = contextual && destination.HasValue;
            float yRota = layout.Android ? 25f : wantedLevel > 0 ? Mathf.Max(58f, statusY + 7f) : 27f;
            if (rotaEmDestaque && destination is Vector3 objetivoDaRota)
            {
                objetivoDaRota = map.Waypoint ?? objetivoDaRota;
                float limite = layout.Android ? layout.LarguraCentral : Mathf.Min(426f, width * .43f);
                float centro = layout.Android ? layout.CentroAndroid : width * .5f;
                // A distância exata já aparece sob o marcador. Só ocupar outra
                // faixa quando houver instrução de navegação.
                if (yRota + 26f <= faixaToque &&
                    map.ProximaCurva(player, objetivoDaRota, out int curva, out int metros) && curva != 0)
                {
                    (int sentido, int distancia, bool pt) estado = (curva, metros, Portuguese);
                    if (estadoRota != estado)
                    {
                        estadoRota = estado;
                        textoRota = estado.sentido switch
                        {
                            < 0 => L($"‹ Turn left in {metros} m", $"‹ Vire à esquerda em {metros} m"),
                            _ => L($"› Turn right in {metros} m", $"› Vire à direita em {metros} m"),
                        };
                    }
                    DrawChip(centro - limite * .5f, yRota, limite, textoRota, HarborBlockout.Amber, 26f);
                    fimObjetivo = yRota + 29f;
                }
            }
            int segundos = timer >= 0 ? Mathf.CeilToInt(timer) : -1;
            if (segundos != bannerTimer)
            {
                bannerTimer = segundos;
                timerChipText = segundos < 0 ? null : Relogio(segundos);
            }
            if (!string.IsNullOrEmpty(objective) || segundos >= 0)
            {
                float limite = layout.Android ? layout.LarguraCentral :
                    Mathf.Clamp(width - (layout.Xbox ? 444f : 358f), 130f, 560f);
                float topo = Mathf.Max(fimObjetivo + 4f,
                    layout.Android ? 26f : wantedLevel > 0 ? Mathf.Max(58f, statusY + 7f) : 28f);
                float centro = layout.Android ? layout.CentroAndroid : width * .5f;
                Color cor = segundos >= 0 && segundos <= 10 ? Danger : Foam;
                if (string.IsNullOrEmpty(objective))
                {
                    // O cronômetro avulso não disputa a coluna de vida e velocidade no toque.
                    float w = TextWidth(timerChipText, limite);
                    DrawChip(centro - w * .5f, topo, w, timerChipText, cor, 28f);
                    fimObjetivo = topo + 28;
                }
                else
                {
                    float relogio = segundos < 0 ? 0 : Mathf.Min(TextWidth(timerChipText, 108f) + 6f, limite * .44f);
                    var caixa = MedirTexto(objective, limite - relogio - 9, 32f, safe.Scale);
                    if (layout.Android && topo + caixa.Altura > faixaToque - (prompt.Length > 0 ? 35f : 0f))
                        caixa = MedirTexto(objective, limite - relogio - 9, 28f, safe.Scale, quebrar: false);
                    float largura = caixa.Largura + relogio + 9;
                    float inicio = centro - largura * .5f;
                    Box(new Rect(inicio, topo, largura, caixa.Altura), Panel);
                    Box(new Rect(inicio + 3, topo + 5, 3, caixa.Altura - 10), cor);
                    Label(caixa.Interior(inicio + 8, topo), objective, caixa.Quebrar ? textoComQuebra : centered, Paper);
                    if (relogio > 0)
                    {
                        float borda = inicio + largura - relogio;
                        Box(new Rect(borda, topo + 5, 1, caixa.Altura - 10), Edge);
                        Label(new Rect(borda, topo, relogio, caixa.Altura), timerChipText, centered, cor);
                    }
                    fimObjetivo = topo + caixa.Altura;
                }
            }

            if (cash >= 0)
            {
                if (cash != lastCash)
                {
                    if (lastCash >= 0)
                    {
                        cashAnimAmount = cash - lastCash;
                        cashAnimUntil = Time.unscaledTime + 1.55f;
                    }
                    lastCash = cash;
                    cashText = "$ " + cash.ToString("N0");
                }
                bool cashAnim = Time.unscaledTime < cashAnimUntil && cashAnimAmount != 0;
                if (CostaHudContexto.Mostrar(adaptativo, true, cashAnim, HudFixo.Dinheiro))
                {
                    float cashY = layout.Android ? layout.MiniMapa(1f).yMax + 6f : touch ? 39f + 119f * mapVisibility + meters.StackHeight + 8f : height - 54 - meters.StackHeight;
                    float cashX = layout.Android ? CostaHudLayout.MargemAndroid : 18f;
                    Rect cashRect = new(cashX, cashY, layout.Android ? layout.MiniMapa(1f).width : 152, 24);
                    Box(cashRect, Panel);
                    var cashColor = layout.Android && cashAnim && cashAnimAmount < 0 ? Danger : new Color(.46f, .88f, .56f);
                    Box(new Rect(cashX + 4, cashY + 5, 3, 14), cashColor);
                    if (cashAnim && cashDeltaAmount != cashAnimAmount)
                    {
                        cashDeltaAmount = cashAnimAmount;
                        cashDeltaText = $"{(cashAnimAmount > 0 ? "+" : "-")}${Mathf.Abs(cashAnimAmount):N0}";
                    }
                    // No toque, usar o mesmo espaço: primeiro a variação com sinal, depois o saldo.
                    bool deltaNoToque = layout.Android && cashAnim && cashAnimUntil - Time.unscaledTime > .75f;
                    Label(new Rect(cashX + 10, cashY, cashRect.width - 14, 24),
                        deltaNoToque ? cashDeltaText : cashText, centered, cashColor);
                    if (!layout.Android && cashAnim)
                    {
                        float age = 1f - (cashAnimUntil - Time.unscaledTime) / 1.55f;
                        string delta = cashDeltaText;
                        Color deltaColor = cashAnimAmount > 0
                            ? new Color(0.46f, 0.88f, 0.56f, 1f - age * .75f)
                            : new Color(1f, .49f, .39f, 1f - age * .75f);
                        Label(new Rect(cashX + 8, touch ? cashY + 24 + age * 10f : cashY - 18 - age * 10f, 150, 19), delta, small, deltaColor);
                    }
                }
            }
            if (kitVisibility > 0)
            {
                GUI.color = Fade(color, kitVisibility);
                DrawLoadout(width, height + (1 - kitVisibility) * 8, arsenal, touch, gamepad, Mathf.Max(44, statusY + 42), layout.Android);
            }
            GUI.color = color;
            var retorno = arsenal.RetornoDeAcao(reduzirMovimento);
            if (arsenal.Armed && ((!driving && full) || aiming || retorno.Tipo != CostaEcoDeAcao.Marca.Neutra))
            {
                Vector2 aim = safe.ViewportPoint(.5f, .5f);
                DrawCrosshair(aim.x, aim.y, retorno);
            }

            notice = PresentNotice(notice);
            if (layout.Android)
            {
                float yAviso = Mathf.Max(72f, fimObjetivo + 6f);
                float yAcao = 106f;
                if (notice.Length > 0)
                {
                    // Reserve o espaço do atalho antes de colocar texto sobre os controles.
                    float limite = faixaToque - (prompt.Length > 0 ? 52f : 0f);
                    float altura = DrawNotice(layout.CentroAndroid, yAviso, layout.LarguraCentral, notice,
                        safe.Scale, limite);
                    if (altura > 0f)
                        yAcao = Mathf.Max(yAcao, yAviso + altura + 3f);
                }
                yAcao = Mathf.Max(yAcao, fimObjetivo + 6f);
                if (prompt.Length > 0)
                    DrawInputPrompt(layout.CentroAndroid, yAcao, layout.LarguraCentral, prompt,
                        safe.Scale, faixaToque, manterTopo: true);
            }
            else
            {
                if (notice.Length > 0)
                {
                    float yAviso = Mathf.Max(touch ? 171f : wantedLevel > 0 ? 91f : 61f, fimObjetivo + 7f);
                    DrawNotice(width * .5f, yAviso, Mathf.Min(width - 28f, 430f), notice, safe.Scale);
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
                float topo = layout.Android ? CostaHudLayout.FaixaAndroid + 3f : layout.Xbox ? 192f : 155f;
                var selo = CostaControlesHud.Farol(point.x, point.y, width, height, margem,
                    Mathf.Max(topo, fimObjetivo + 8f), ator.x, ator.y, driving, viewport.z <= 0f, side < 0f);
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
                Label(new Rect(cx - 11, cy, 22, 18), icone, iconeDoDestino, HarborBlockout.Amber);
                Label(new Rect(cx - 44, cy + 17, 88, 16), markerText, marcadorCompacto, Color.black);
                Label(new Rect(cx - 44, cy + 16, 88, 16), markerText, marcadorCompacto, Paper);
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
        private string noticePresented = "";
        private float noticeHoldUntil;
        private int noticeFrame = -1;
        private string lastNoticeStyle;
        private CostaHudTexto.TipoAviso noticeKind;

        private string PresentNotice(string incoming)
        {
            if (noticeFrame == Time.frameCount)
                return noticePresented;
            noticeFrame = Time.frameCount;
            string proposed = incoming ?? "";
            if (string.Equals(noticePresented, proposed, System.StringComparison.Ordinal))
                return noticePresented;
            float now = Time.unscaledTime;
            bool errorInterrupt = CostaHudTexto.ClassificarAviso(proposed) == CostaHudTexto.TipoAviso.Erro &&
                CostaHudTexto.ClassificarAviso(noticePresented) != CostaHudTexto.TipoAviso.Erro;
            if (noticePresented.Length != 0 && now < noticeHoldUntil && !errorInterrupt)
                return noticePresented;
            noticePresented = proposed;
            // Repetições não reiniciam o prazo; erros assumem a frente de imediato.
            noticeHoldUntil = now + (proposed.Length == 0 ? 0f : errorInterrupt ? 1.8f : 1.25f);
            return noticePresented;
        }

        private float DrawNotice(float middle, float y, float maxWidth, string notice, float scale, float bottom = float.PositiveInfinity)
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
                return 0f;
            float width = card.Largura + iconWidth;
            float x = middle - width * .5f;
            Box(new Rect(x, y, width, card.Altura), Panel);
            Box(new Rect(x, y, 2f, card.Altura), ink);
            string sign = noticeKind == CostaHudTexto.TipoAviso.Erro ? "!" :
                noticeKind == CostaHudTexto.TipoAviso.Sucesso ? "✓" : "i";
            Label(new Rect(x + 4f, y, iconWidth - 5f, card.Altura), sign, centered, ink);
            Label(card.Interior(x + iconWidth, y), notice, card.Quebrar ? textoComQuebra : centered, Paper);
            return card.Altura;
        }

        private void DrawInputPrompt(float middle, float y, float maxWidth, string prompt, float scale, float bottom, bool manterTopo = false)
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
            var card = MedirTexto(promptAction, maxWidth - gap, 30f, scale);
            float width = card.Largura + gap;
            float x = middle - width * .5f;
            if (manterTopo && y + card.Altura > bottom)
                return;
            y = Mathf.Min(y, Mathf.Max(0f, bottom - card.Altura));
            Box(new Rect(x, y, width, card.Altura), Panel);
            Rect badge = new(x + 5f, y + (card.Altura - 23f) * .5f, glyphWidth, 23f);
            if (promptTouch && Event.current.type == EventType.Repaint)
            {
                promptTouchIcons ??= new CostaTouchIcons();
                Color old = GUI.color;
                GUI.color = old * HarborBlockout.Amber;
                GUI.DrawTexture(badge, promptTouchIcons.Rim);
                GUI.DrawTexture(badge, promptTouchIcons.Icon((int)CostaTouch.Control.Use));
                GUI.color = old;
            }
            else if (teclado)
            {
                Box(badge, Foam);
                Label(badge, promptButton, centered, Color.black);
            }
            else if (promptButton != null)
                CostaPadBindings.DesenharIcone(badge, promptButton, centered);
            Label(card.Interior(x + gap, y), promptAction, card.Quebrar ? textoComQuebra : centered, Paper);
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

        internal MissionChoice DrawMissionResult(string heading, string message, Color accent)
        {
            Matrix4x4 old = GUI.matrix;
            SafeAreaFitter safe = Begin();
            float width = safe.Width;
            float height = safe.Height;
            Box(safe.FullScreenInHud, MissionOverlay);
            Rect card = new((width - 470) / 2, (height - 184) / 2, 470, 184);
            Box(card, Panel);
            Box(new Rect(card.x, card.y, card.width, 3), accent);
            Label(new Rect(card.x + 24, card.y + 16, 422, 48), heading, resultTitle, Paper);
            Label(new Rect(card.x + 24, card.y + 68, 422, 46), message, title, Muted);
            bool tentar = CostaUi.Button(new Rect(card.x + 24, card.yMax - 58, 205, 42),
                L("Try again", "Tentar novamente"), missionButton);
            bool voltar = CostaUi.Button(new Rect(card.x + 241, card.yMax - 58, 205, 42),
                L("Back to main menu", "Voltar ao menu principal"), missionButton);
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
