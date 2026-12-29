using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace CostaLivre
{
    internal sealed partial class HarborMenu
    {
        // O teste exibe a posição crua do controle e não deve deslocar o foco.
        internal bool PercursoXbox => !testMode && !OnlinePage && !CapturingKey;
    }

    internal static class CostaUi
    {
        internal enum Origem { TecladoMouse, Controle, Toque }
        private static Origem? entrada;
        // No Xbox, eventos do ponteiro virtual não devem trocar instruções de controle pelas de PC.
        internal static Origem Entrada => Xbox ? Origem.Controle : entrada ??
            (CostaTouch.Available && Application.isMobilePlatform ? Origem.Toque : Origem.TecladoMouse);
        internal static bool DicasDeToque => Entrada == Origem.Toque;
        internal static bool DicasDeControle => Entrada == Origem.Controle;
        internal static void RegistrarEntrada(Origem origem) => entrada = origem;
        internal static void LimparOrigem() => entrada = null;

        internal static Gamepad PreferredPad { get; set; }
        internal static bool ApenasTecladoNoMenuLocal { get; set; }
        internal static Gamepad PadDosAtalhos { get; set; }
        internal static bool PadValido(Gamepad pad) => pad != null && pad.added && pad.enabled;

        internal static bool DuplaLocal(out Gamepad primeiro, out Gamepad segundo)
        {
            primeiro = segundo = null;
            foreach (Gamepad pad in Gamepad.all)
            {
                if (!PadValido(pad) || pad == primeiro) continue;
                if (primeiro == null)
                    primeiro = pad;
                else
                {
                    segundo = pad;
                    return true;
                }
            }
            primeiro = null;
            return false;
        }

        internal static void AtribuirControleLocalAusente(ref Gamepad primeiro, ref Gamepad segundo, bool primeiroUsaTeclado = false)
        {
            if (!Application.isFocused) return;
            foreach (Gamepad pad in Gamepad.all)
            {
                if (!PadValido(pad) || pad == primeiro || pad == segundo || !pad.buttonSouth.wasPressedThisFrame)
                    continue;
                if (!primeiroUsaTeclado && !PadValido(primeiro)) primeiro = pad;
                else if (!PadValido(segundo)) segundo = pad;
                else break;
            }
        }

        // Controle desconectado/desabilitado não bloqueia o fallback para o próximo controle.
        internal static Gamepad MenuPad
        {
            get
            {
                if (ApenasTecladoNoMenuLocal) return null;
                if (PreferredPad != null)
                {
                    if (PadValido(PreferredPad))
                        return PreferredPad;
                    // Não limpa a atribuição: um pad momentaneamente inválido pode voltar.
                }
                if (PadDosAtalhos != null)
                {
                    if (PadValido(PadDosAtalhos))
                        return PadDosAtalhos;
                }
                Gamepad atual = Gamepad.current;
                return PadValido(atual) ? atual : null;
            }
        }
        private static Vector2 pointer;
        private readonly struct AlvoDeFoco
        {
            internal readonly int Id;
            internal readonly Vector2 Point, Meia;
            internal AlvoDeFoco(int id, Vector2 point, Vector2 meia) => (Id, Point, Meia) = (id, point, meia);
            internal void Deconstruct(out int id, out Vector2 point) => (id, point) = (Id, Point);
        }
        private static readonly List<AlvoDeFoco> focusTargets = new();
        private static int focusFrame = -1;
        private static int focusScope = -1;
        private static int? focusedId;
        private static readonly Dictionary<int, int> focoPorTela = new();
        private static int? sliderEmEdicao;
        private static int passoSlider;
        private static Vector2 previousDirection;
        private static float nextFocusMove;
        private static bool active;
        private static bool focoTeclado, registrarTeclado;
        internal static bool ConfirmacaoDeTeclado { get; private set; }
        internal static bool TabDeMenu { get; private set; }
        private static bool click;
        private static bool held;
        private static CostaInterfaceNativa.Gesto gesto;
        private static CostaInterfaceNativa.Percurso percurso;
        private static int? sliderEmToque;
        private static int ultimoQuadro = -2;
        private static int ultimoControle = -1;
        private static Vector2 telaDoGesto;
        private static Rect recorteDoGesto;
        private static int dedoDoQuadro = -1, dispositivoDoGesto = -1;
        private static int quadroDoToqueCancelado = -1;
        private static Vector2 menuTouchStart;
        private static bool menuTouchClick, toqueIniciou, toqueTerminou;
        internal static bool TouchPointer { get; private set; }
        internal static event System.Action Clicked;
        internal static event System.Action FocusMoved;
        private static float clickedAt = -10;
        private static int lastButton;
        private const float DoubleClickWindow = .18f;
        private static readonly (int Identity, float At)[] recentButtons = new (int, float)[32];
        private static int recentButtonCount;
        private static int nextRecentButton;
        private static readonly GUIContent content = new();
        private static readonly Dictionary<int, float> buttonScales = new();
        private static float ultimoDeltaDoBotao = float.NaN, misturaDoBotao;

        internal static bool NavigatingWithPad => active && !TouchPointer;
        internal static float FocusOffsetY { get; set; }
        private static bool Xbox => CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;

        internal static bool EditandoSlider => sliderEmEdicao.HasValue;

        internal static void CancelarGestoDeToque()
        {
            gesto = default;
            sliderEmToque = null;
            dedoDoQuadro = dispositivoDoGesto = -1;
            menuTouchClick = toqueIniciou = toqueTerminou = false;
            // O Input System ainda pode publicar os flags anteriores neste mesmo quadro.
            quadroDoToqueCancelado = Time.frameCount;
            if (TouchPointer) click = held = TouchPointer = active = false;
        }

        internal static void BloquearConfirmacao()
        {
            click = menuTouchClick = false;
        }

        internal static bool VoltarDoSlider()
        {
            if (!sliderEmEdicao.HasValue)
                return false;
            sliderEmEdicao = null;
            passoSlider = 0;
            return true;
        }

        internal static void Update(bool capturing, bool confirmTouchOnRelease = false, int scope = 0,
            bool permitirTeclado = false, bool lembrarFoco = true, bool permitirPercurso = false)
        {
            Keyboard teclado = permitirTeclado && !capturing && !Xbox && !Application.isMobilePlatform
                ? Keyboard.current : null;
            registrarTeclado = teclado != null;
            ConfirmacaoDeTeclado = TabDeMenu = false;
            if (!registrarTeclado) focoTeclado = false;
            bool changedScreen = focusScope != scope || ultimoQuadro < Time.frameCount - 1;
            ultimoQuadro = Time.frameCount;
            if (changedScreen)
            {
                if (focusedId.HasValue && focusScope >= 0)
                {
                    if (focoPorTela.Count >= 256 && !focoPorTela.ContainsKey(focusScope))
                        focoPorTela.Clear();
                    focoPorTela[focusScope] = focusedId.Value;
                }
                focusScope = scope;
                focusTargets.Clear();
                focusedId = lembrarFoco && focoPorTela.TryGetValue(scope, out int salvo) ? salvo : (int?)null;
                previousDirection = Vector2.zero;
                gesto = default;
                sliderEmToque = sliderEmEdicao = null;
            }
            passoSlider = 0;
            if (TouchPointer)
                active = false;
            click = held = TouchPointer = menuTouchClick = toqueIniciou = toqueTerminou = false;
            if (Application.isFocused && CostaTouch.Available && Touchscreen.current is { added: true, enabled: true } tela &&
                LerToque(tela, confirmTouchOnRelease))
            {
                focoTeclado = false;
                sliderEmEdicao = null;
                active = TouchPointer = true;
                return;
            }
            gesto = default;
            sliderEmToque = null;
            if (capturing || !Application.isFocused)
            {
                active = false;
                sliderEmEdicao = null;
                ultimoControle = -1;
                focoTeclado = false;
                return;
            }
            Gamepad pad = MenuPad;
            int controle = pad?.deviceId ?? -1;
            bool trocouPad = ultimoControle != controle;
            ultimoControle = controle;
            Mouse mouseInput = Mouse.current;
            bool mouseReal = !Xbox && mouseInput != null && (mouseInput.delta.ReadValue().sqrMagnitude >= 9f ||
                mouseInput.leftButton.wasPressedThisFrame || mouseInput.scroll.ReadValue().sqrMagnitude > 0);
            bool usandoDesktop = Keyboard.current?.anyKey.wasPressedThisFrame == true || mouseReal;
            Vector2 move = pad != null ? pad.dpad.ReadValue() : Vector2.zero;
            if (pad != null && move.sqrMagnitude < .16f)
                move = pad.leftStick.ReadValue();
            bool cliquePad = pad != null && pad.buttonSouth.wasPressedThisFrame;
            if (mouseReal || cliquePad || move.sqrMagnitude >= .20f)
                focoTeclado = false;
            // Primeiro decida quem assumiu o foco. Um controle conectado em repouso
            // preserva a edição pelo teclado; se assumir já com A/eixo ativo,
            // não herda a confirmação nem o ajuste que pertenciam ao teclado.
            if (trocouPad && !focoTeclado)
            {
                active = false;
                sliderEmEdicao = null;
                previousDirection = Vector2.zero;
            }
            bool iniciouTeclado = false;
            int limite = 0;
            int passoTab = percurso.Ler(Xbox && pad != null ? pad.rightStick.ReadValue().y : 0f, Time.unscaledTime,
                Xbox && permitirPercurso && !changedScreen && !trocouPad && !EditandoSlider &&
                !cliquePad && move.sqrMagnitude < .20f);
            if (teclado != null && !mouseReal && !cliquePad && move.sqrMagnitude < .20f)
            {
                int dx = (teclado.rightArrowKey.isPressed ? 1 : 0) - (teclado.leftArrowKey.isPressed ? 1 : 0);
                int dy = (teclado.upArrowKey.isPressed ? 1 : 0) - (teclado.downArrowKey.isPressed ? 1 : 0);
                TabDeMenu = teclado.tabKey.wasPressedThisFrame;
                if (TabDeMenu) passoTab = teclado.shiftKey.isPressed ? -1 : 1;
                else limite = (teclado.endKey.wasPressedThisFrame ? 1 : 0) -
                    (teclado.homeKey.wasPressedThisFrame ? 1 : 0);
                bool antes = focoTeclado;
                focoTeclado |= limite != 0 || passoTab != 0 || dx != 0 || dy != 0;
                iniciouTeclado = focoTeclado && !antes;
                if (focoTeclado)
                {
                    move = new Vector2(dx, dy);
                    ConfirmacaoDeTeclado = teclado.enterKey.wasPressedThisFrame ||
                        teclado.numpadEnterKey.wasPressedThisFrame || teclado.spaceKey.wasPressedThisFrame;
                }
            }
            if (!focoTeclado && (pad == null || usandoDesktop && !Xbox))
            {
                active = false;
                sliderEmEdicao = null;
            }
            if (!focoTeclado && pad == null)
                return;
            Vector2 direction = move.sqrMagnitude < .20f ? Vector2.zero :
                Mathf.Abs(move.x) >= Mathf.Abs(move.y) ? new Vector2(Mathf.Sign(move.x), 0f) :
                new Vector2(0f, -Mathf.Sign(move.y));
            bool validTargets = focusTargets.Count > 0 && focusFrame >= Time.frameCount - 1;
            bool enteredWithPad = !active && (focoTeclado || Xbox || direction != Vector2.zero ||
                cliquePad || !usandoDesktop && DicasDeControle);
            if (enteredWithPad)
            {
                active = true;
                Vector2 mouse = mouseInput?.position.ReadValue() ?? new Vector2(Screen.width / 2f, Screen.height / 2f);
                pointer = new Vector2(mouse.x, Screen.height - mouse.y);
            }
            if (!active)
                return;
            int? focoAnterior = focusedId;
            if (validTargets)
            {
                int item = -1;
                for (int i = 0; i < focusTargets.Count; i++)
                    if (focusTargets[i].Id == focusedId)
                    {
                        item = i;
                        break;
                    }
                if (limite != 0)
                {
                    if (item >= 0 && EditandoSlider && sliderEmEdicao == focusedId)
                        passoSlider = limite * 20;
                    else
                    {
                        sliderEmEdicao = null;
                        (focusedId, pointer) = focusTargets[limite < 0 ? 0 : focusTargets.Count - 1];
                    }
                }
                else if (passoTab != 0)
                {
                    int n = focusTargets.Count;
                    int escolhido = ProximoTab(item, n, passoTab, iniciouTeclado);
                    (focusedId, pointer) = focusTargets[escolhido];
                    sliderEmEdicao = null;
                }
                else if (item < 0)
                {
                    (focusedId, pointer) = focusTargets[0];
                    sliderEmEdicao = null;
                    nextFocusMove = Time.unscaledTime + .30f;
                }
                else
                    pointer = focusTargets[item].Point;
                if (limite == 0 && passoTab == 0 && item >= 0 && direction != Vector2.zero && (direction != previousDirection || Time.unscaledTime >= nextFocusMove))
                {
                    if (sliderEmEdicao == focusedId && sliderEmEdicao.HasValue && direction.x != 0)
                        passoSlider = (int)direction.x;
                    else
                    {
                        sliderEmEdicao = null;
                        SnapToButton(direction, focusTargets[item].Meia);
                    }
                    nextFocusMove = Time.unscaledTime + (direction == previousDirection ? .14f : .30f);
                }
            }
            else
            {
                sliderEmEdicao = null;
                pointer += new Vector2(move.x, -move.y) * (Mathf.Min(Screen.width, Screen.height) * .8f * Time.unscaledDeltaTime);
                pointer.x = Mathf.Clamp(pointer.x, 2, Screen.width - 2);
                pointer.y = Mathf.Clamp(pointer.y, 2, Screen.height - 2);
            }
            previousDirection = direction;
            if (!changedScreen && focoAnterior.HasValue && focusedId.HasValue && focoAnterior.Value != focusedId.Value)
                FocusMoved?.Invoke();
            // Reconectar, trocar tela ou acordar o controle nunca confirma um botão no mesmo quadro.
            click = !changedScreen && !enteredWithPad && !iniciouTeclado && focoAnterior == focusedId &&
                limite == 0 && passoTab == 0 &&
                (focoTeclado ? validTargets && ConfirmacaoDeTeclado : cliquePad);
            held = focoTeclado ? false : pad != null && pad.buttonSouth.isPressed;
        }

        private static bool LerToque(Touchscreen tela, bool naSoltura)
        {
            Vector2 tamanho = new(Screen.width, Screen.height);
            dedoDoQuadro = -1;
            if (!naSoltura || telaDoGesto != tamanho || recorteDoGesto != Screen.safeArea ||
                dispositivoDoGesto != tela.deviceId)
            {
                gesto = default;
                sliderEmToque = null;
            }
            bool candidato = false;
            bool toqueHerdado = false;
            foreach (var dedo in tela.touches)
            {
                bool inicio = dedo.press.wasPressedThisFrame;
                bool ativo = dedo.press.isPressed;
                bool soltou = dedo.press.wasReleasedThisFrame;
                if (!(inicio || ativo || soltou)) continue;
                if (Time.frameCount == quadroDoToqueCancelado)
                {
                    toqueHerdado = true;
                    continue;
                }
                Vector2 ponto = CostaTouch.ScreenPoint(dedo.position.ReadValue());
                if (!naSoltura)
                {
                    // O mapa e o ritmo continuam imediatos. O sistema pode
                    // cancelar um toque no mesmo quadro em que ele começou.
                    if (soltou && dedo.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                    {
                        toqueHerdado = true;
                        continue;
                    }
                    if (!candidato || inicio)
                    {
                        candidato = true;
                        pointer = ponto;
                        held = ativo;
                        click = inicio;
                    }
                    if (inicio) break;
                    continue;
                }
                int id = dedo.touchId.ReadValue();
                if (inicio && (!gesto.Ativo || gesto.Dedo == id))
                {
                    // O Android pode reciclar o ID sem apresentar uma amostra intermediária vazia.
                    gesto = default;
                    dispositivoDoGesto = tela.deviceId;
                    telaDoGesto = tamanho;
                    recorteDoGesto = Screen.safeArea;
                    menuTouchStart = CostaTouch.ScreenPoint(dedo.startPosition.ReadValue());
                    gesto.Iniciar(id, menuTouchStart.x, menuTouchStart.y);
                    sliderEmToque = null;
                }
                if (!gesto.Ativo || gesto.Dedo != id)
                {
                    toqueHerdado = true;
                    continue;
                }
                dedoDoQuadro = id;
                toqueIniciou = inicio;
                pointer = ponto;
                held = ativo;
                bool terminou = toqueTerminou = soltou && dedo.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended;
                float tolerancia = Mathf.Max(12f, Mathf.Min(Screen.width, Screen.height) * .035f);
                bool toque = gesto.Atualizar(id, ponto.x, ponto.y, tolerancia, ativo, terminou);
                menuTouchClick = click = toque && !sliderEmToque.HasValue;
                return true;
            }
            if (toqueHerdado && !candidato)
            {
                // Não entregar a soltura órfã como clique de mouse em outra tela.
                gesto = default;
                sliderEmToque = null;
                pointer = new Vector2(-1, -1);
                return true;
            }
            return candidato;
        }

        internal static bool DedoDoEditor(int id) => !TouchPointer || dedoDoQuadro == id;

        internal static int ProximoTab(int atual, int quantidade, int passo, bool iniciou)
        {
            if (quantidade <= 0) return -1;
            if (atual < 0 || iniciou) return passo < 0 ? quantidade - 1 : 0;
            return (atual + passo + quantidade) % quantidade;
        }

        private static void SnapToButton(Vector2 direction, Vector2 meiaOrigem)
        {
            Vector2 best = pointer;
            float score = float.PositiveInfinity;
            bool bestAligned = false;
            bool horizontal = direction.x != 0f;
            bool xbox = Xbox;
            float tolerancia = xbox ? (horizontal ? Screen.height : Screen.width) * .036f : 0f;
            foreach (var target in focusTargets)
            {
                Vector2 offset = target.Point - pointer;
                float forward = Vector2.Dot(offset, direction);
                if (forward < 2f)
                    continue;
                var (aligned, cost) = CostaInterfaceNativa.PontuarFoco(forward, horizontal ? offset.y : offset.x,
                    horizontal ? meiaOrigem.y : meiaOrigem.x,
                    horizontal ? target.Meia.y : target.Meia.x, tolerancia, xbox);
                if (bestAligned && !aligned || bestAligned == aligned && cost >= score)
                    continue;
                bestAligned = aligned;
                score = cost;
                best = target.Point;
                focusedId = target.Id;
            }
            pointer = best;
        }

        internal static bool Pick(Rect area)
        {
            if (!active || !click || !GUI.enabled || Event.current.type != EventType.Repaint || !area.Contains(Position) ||
                menuTouchClick && !area.Contains(GUIUtility.ScreenToGUIPoint(menuTouchStart)))
                return false;
            click = false;
            return true;
        }

        internal static bool PointerActive => active;
        // A mochila precisa do gesto completo, não do clique de confirmação
        // (um arrasto legítimo ultrapassa a tolerância de um clique).
        internal static bool IniciouArrasto => TouchPointer && toqueIniciou && (held || menuTouchClick);
        internal static bool ConcluiuArrasto => TouchPointer && toqueTerminou && !toqueIniciou;
        internal static Vector2 InicioDoArrasto => GUIUtility.ScreenToGUIPoint(menuTouchStart);
        internal static bool PointerHeld => active && held;

        internal static Vector2 Position => GUIUtility.ScreenToGUIPoint(pointer);

        internal static bool Hovering(Rect area) => active && area.Contains(Position);

        internal static bool NativeButton(Rect area, string label) => Button(area, label, GUI.skin.button, nativeOnly: true);

        private static bool ControlFocused(Rect area, int id)
        {
            if (Event.current.type != EventType.Repaint || !GUI.enabled || !registrarTeclado && MenuPad == null)
                return false;
            if (focusFrame != Time.frameCount)
            {
                focusTargets.Clear();
                focusFrame = Time.frameCount;
            }
            Vector2 target = GUIUtility.GUIToScreenPoint(area.center);
            if (target.x < 0f || target.x >= Screen.width || target.y < 0f || target.y >= Screen.height)
                return false;
            if (Xbox)
            {
                Vector2 canto = GUIUtility.GUIToScreenPoint(new Vector2(area.xMax, area.yMax));
                // O canto projetado também respeita a escala do painel.
                var meia = new Vector2(Mathf.Abs(canto.x - target.x), Mathf.Abs(canto.y - target.y));
                focusTargets.Add(new AlvoDeFoco(id, target, meia));
            }
            else
                focusTargets.Add(new AlvoDeFoco(id, target, Vector2.zero));
            return NavigatingWithPad && focusedId == id;
        }

        internal static bool FocusArea(Rect area, int id)
        {
            if (!ControlFocused(area, id))
                return false;
            DrawFocus(area);
            if (!click)
                return false;
            click = false;
            Clicked?.Invoke();
            return true;
        }

        private static void DrawFocus(Rect area)
        {
            Color previous = GUI.color;
            GUI.color = new Color(.06f, .08f, .10f, previous.a);
            DrawBorder(area, Xbox ? 6f : 4f);
            GUI.color = Xbox && CostaTvSettings.ContrasteNaTv
                ? new Color(.48f, 1f, 1f, previous.a) : new Color(1f, .85f, .48f, previous.a);
            DrawBorder(area, Xbox ? 3f : 2f);
            // Os cantos da TV ficam legíveis sobre itens claros e escuros.
            // No teclado a guia lateral distingue o foco da opção já selecionada.
            if (Xbox)
            {
                float lado = Mathf.Min(14, area.width * .33f);
                GUI.DrawTexture(new Rect(area.x, area.y, lado, 5), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(area.xMax - lado, area.yMax - 5, lado, 5), Texture2D.whiteTexture);
            }
            else if (focoTeclado && area.height > 12)
                GUI.DrawTexture(new Rect(area.x, area.y + 6, 5, area.height - 12), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void DrawBorder(Rect area, float size)
        {
            Texture2D pixel = Texture2D.whiteTexture;
            GUI.DrawTexture(new Rect(area.x, area.y, area.width, size), pixel);
            GUI.DrawTexture(new Rect(area.x, area.yMax - size, area.width, size), pixel);
            GUI.DrawTexture(new Rect(area.x, area.y, size, area.height), pixel);
            GUI.DrawTexture(new Rect(area.xMax - size, area.y, size, area.height), pixel);
        }

        internal static bool Button(Rect area, string label, GUIStyle style, bool nativeOnly = false, int? focusId = null, bool animarEscala = true)
        {
            bool servico = style == EstiloDeServico;
            // A oficina muda de “Comprar” para “Confirmar” na mesma posição.
            // Não devolver o foco ao botão Fechar nem aceitar um clique duplo.
            int rotulo = servico ? 0 : label.GetHashCode();
            int id = focusId ?? (servico
                ? unchecked(0x3D000000 ^ Mathf.RoundToInt(area.x) * 8192 ^ Mathf.RoundToInt(area.y))
                : unchecked(rotulo * 397 ^ (int)area.x * 31 ^ Mathf.RoundToInt(area.y - FocusOffsetY) * 17));
            int identity = servico ? unchecked(id * 397 ^ focusScope) :
                unchecked(rotulo * 397 ^ (int)area.x * 31 ^ (int)area.y * 17 ^ (int)area.width * 13 ^ (int)area.height);
            bool focused = !nativeOnly && ControlFocused(area, id);
            bool hovering = GUI.enabled && active && area.Contains(Position);
            animarEscala &= !Xbox && !CostaTvSettings.ReduzirClaroes && !servico;
            Rect drawArea = area;
            // Menus principais têm uma hitbox fixa: o feedback visual não empurra outros controles.
            if (animarEscala)
            {
                bool jaConhecido = buttonScales.TryGetValue(identity, out float scale);
                if (!jaConhecido) scale = 1f;
                float targetScale = hovering && !Xbox ? (held ? 0.96f : 1.04f) : 1f;
                float delta = Time.unscaledDeltaTime;
                if (delta != ultimoDeltaDoBotao)
                {
                    ultimoDeltaDoBotao = delta;
                    misturaDoBotao = 1f - Mathf.Exp(-delta * 12f);
                }
                scale = Mathf.Lerp(scale, targetScale, misturaDoBotao);
                if (!jaConhecido && buttonScales.Count >= 256) buttonScales.Clear();
                buttonScales[identity] = scale;
                if (Mathf.Abs(scale - 1f) > 0.001f)
                {
                    Vector2 center = area.center;
                    drawArea = new Rect(center.x - area.width * scale * .5f, center.y - area.height * scale * .5f,
                        area.width * scale, area.height * scale);
                }
            }
            int fonte = 0;
            if (servico && Event.current.type == EventType.Repaint)
            {
                if (label.Length * style.fontSize > area.width - 10)
                {
                    fonte = style.fontSize;
                    content.text = label;
                    float largura = style.CalcSize(content).x;
                    if (largura > area.width - 8 && style.CalcHeight(content, area.width - 8) > area.height - 4)
                        style.fontSize = Mathf.Max(12, Mathf.FloorToInt(fonte * (area.width - 8) / largura));
                }
                bool apontando = hovering || !active && !Xbox && !Application.isMobilePlatform &&
                    area.Contains(Event.current.mousePosition);
                PlacaDeAcao(area, GUI.enabled && (apontando || focused), held ||
                    !active && Mouse.current?.leftButton.isPressed == true);
            }
            bool touch = CostaTouch.Available;
            bool pressed;
            if (nativeOnly)
                pressed = GUI.Button(drawArea, label, style);
            else if (!touch || !TouchPointer)
            {
                pressed = GUI.Button(drawArea, label, style);
                if (NavigatingWithPad)
                {
                    if (focused && click)
                    {
                        pressed = true;
                        click = false;
                    }
                }
                else
                    pressed |= Pick(area);
            }
            else
            {
                if (Event.current.type == EventType.Repaint)
                {
                    content.text = label;
                    style.Draw(drawArea, content, false, held && area.Contains(Position), false, false);
                }
                pressed = Pick(area);
            }
            if (fonte != 0 && style.fontSize != fonte) style.fontSize = fonte;
            if (animarEscala && Event.current.type == EventType.Repaint && hovering)
            {
                Color oldGlow = GUI.color;
                GUI.color = new Color(1f, 0.83f, 0.59f, 0.18f);
                GUI.DrawTexture(drawArea, Texture2D.whiteTexture);
                GUI.color = oldGlow;
            }
            if (pressed)
            {
                pressed = TryActivateButton(identity, Time.unscaledTime);
                if (pressed)
                    Clicked?.Invoke();
            }
            float time = (Time.unscaledTime - clickedAt) * 8f;
            if (!CostaTvSettings.ReduzirClaroes && Event.current.type == EventType.Repaint && identity == lastButton && time < 1)
            {
                Color old = GUI.color;
                GUI.color = new Color(1,.83f,.59f,old.a * .24f * (1-time));
                GUI.DrawTexture(new Rect(area.x, area.yMax - 2, area.width * Mathf.Lerp(.44f, 1, time), 2),
                    Texture2D.whiteTexture);
                GUI.color = old;
            }
            if (focused)
                DrawFocus(area);
            return pressed;
        }

        internal static bool TryActivateButton(int identity, float now)
        {
            for (int i = 0; i < recentButtonCount; i++)
            {
                var recent = recentButtons[i];
                float elapsed = now - recent.At;
                if (identity == recent.Identity && elapsed >= 0f && elapsed < DoubleClickWindow)
                    return false;
            }
            recentButtons[nextRecentButton] = (identity, now);
            nextRecentButton = (nextRecentButton + 1) % recentButtons.Length;
            recentButtonCount = Mathf.Min(recentButtonCount + 1, recentButtons.Length);
            clickedAt = now;
            lastButton = identity;
            return true;
        }

        // Só os controles do grupo de serviços adotam a superfície da plataforma.
        // A skin padrão do Unity permanece intacta nas outras telas.
        internal static GUIStyle EstiloDeServico { get; set; }

        private static void PlacaDeAcao(Rect area, bool foco, bool pressionado)
        {
            Color original = GUI.color;
            bool contraste = CostaTvSettings.ContrasteNaTv;
            GUI.color = contraste ? Color.black : foco ?
                pressionado ? new Color(.09f, .25f, .29f) : new Color(.12f, .32f, .37f) :
                new Color(.072f, .16f, .215f, GUI.enabled ? 1f : .55f);
            float raio = Xbox ? 2f : CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android ? 9f : 4f;
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Color.white, 0f, raio);
            GUI.color = contraste ? Color.white : new Color(.38f, .94f, .80f);
            if (contraste) DrawBorder(area, 1f);
            if (foco && area.height > 12f)
                GUI.DrawTexture(new Rect(area.x + 2, area.y + 6, 3, area.height - 12), Texture2D.whiteTexture);
            GUI.color = original;
        }

        private static GUIStyle thumbOrla;

        internal static float Slider(Rect area, float value, float min, float max, bool orla = false)
        {
            int id = unchecked(int.MinValue ^ (int)area.x * 31 ^ Mathf.RoundToInt(area.y - FocusOffsetY) * 17);
            float result = value;
            bool toque = TouchPointer && CostaTouch.Available;
            float raio = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android ? 10f : 7f;
            float width = Mathf.Max(1, area.width - raio * 2);
            if (toque)
            {
                if (GUI.enabled && Event.current.type == EventType.Repaint)
                {
                    // O dedo que começou na trilha continua dono dela fora dos limites.
                    // Não emprestar o arrasto a um segundo slider nem a um botão.
                    if (sliderEmToque == null && (held || menuTouchClick) &&
                        area.Contains(GUIUtility.ScreenToGUIPoint(menuTouchStart)))
                        sliderEmToque = id;
                    if (sliderEmToque == id)
                    {
                        if ((held || menuTouchClick || toqueTerminou) && float.IsFinite(Position.x))
                            result = Mathf.Lerp(min, max, (Position.x - area.x - raio) / width);
                        click = false;
                    }
                }
            }
            else
            {
                thumbOrla ??= new GUIStyle();
                thumbOrla.fixedWidth = raio * 2;
                result = GUI.HorizontalSlider(area, value, min, max, GUIStyle.none, thumbOrla);
                var e = Event.current;
                if (GUI.enabled && !Xbox && !Application.isMobilePlatform && e.type == EventType.ScrollWheel &&
                    e.delta.y != 0 && area.Contains(e.mousePosition))
                {
                    result = Mathf.Clamp(value - Mathf.Sign(e.delta.y) * (max - min) / (e.shift ? 100f : 20f), min, max);
                    e.Use();
                }
            }
            if (Event.current.type == EventType.Repaint)
            {
                float x = area.x + raio, y = area.center.y;
                float fill = width * Mathf.InverseLerp(min, max, result);
                Color antes = GUI.color;
                GUI.color = CostaTvSettings.ContrasteNaTv ? Color.gray : new Color(.18f, .31f, .38f);
                GUI.DrawTexture(new Rect(x, y - 2, width, 4), Texture2D.whiteTexture);
                GUI.color = CostaTvSettings.ContrasteNaTv ? Color.white : new Color(.38f, .94f, .8f);
                if (fill > 0)
                    GUI.DrawTexture(new Rect(x, y - 2, fill, 4), Texture2D.whiteTexture);
                GUI.color = sliderEmToque == id ? new Color(1f, .85f, .48f) : Color.white;
                GUI.DrawTexture(new Rect(x + fill - raio, y - raio, raio * 2, raio * 2), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, true, 0, Color.white, 0, raio);
                GUI.color = antes;
            }
            if (!GUI.enabled) return value;
            if (Xbox || orla && (registrarTeclado || MenuPad != null))
            {
                if (ControlFocused(area, id))
                {
                    DrawFocus(area);
                    if (click)
                    {
                        sliderEmEdicao = sliderEmEdicao == id ? null : id;
                        click = false;
                        Clicked?.Invoke();
                    }
                    if (sliderEmEdicao == id)
                    {
                        // O contorno externo indica o foco; o contorno interno e as setas indicam edição.
                        var interior = new Rect(area.x + 4, area.y + 4, area.width - 8, area.height - 8);
                        Color cor = GUI.color;
                        GUI.color = Color.white;
                        DrawBorder(interior, 1f);
                        GUI.color = cor;
                        GUI.Label(new Rect(area.x + 4, area.y, 18, area.height), "‹");
                        GUI.Label(new Rect(area.xMax - 14, area.y, 14, area.height), "›");
                        float passo = passoSlider;
                        passoSlider = 0;
                        return Mathf.Clamp(value + passo * (max - min) / 20f, min, max);
                    }
                }
            }
            return result;
        }

        internal static void DrawPointer()
        {
            if (!active || NavigatingWithPad && focusedId.HasValue || CostaTouch.Available && MenuPad == null ||
                Event.current.type != EventType.Repaint)
                return;
            Matrix4x4 matrix = GUI.matrix;
            Color color = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(1, 0.80f, 0.52f);
            GUI.DrawTexture(new Rect(pointer.x - 5, pointer.y - 1, 10, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(pointer.x - 1, pointer.y - 5, 2, 10), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.matrix = matrix;
        }
    }
}
